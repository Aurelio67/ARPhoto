using System.Collections.Concurrent;
using System.Globalization;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// I conti di una <see cref="ChiarezzaFoschia"/> pronti per Skia: prima il velo della foschia (<see cref="VeloFoschia"/>), poi la chiarezza (<see cref="ZoneChiarezza"/>). Quello che dipende dall'immagine
/// intera è già in due immagini piccole, lette nel posto di ogni punto. I colori passano in uno spazio più largo e la chiarezza cambia solo la luce: la tinta resta
/// </summary>
internal sealed class ProgrammaChiarezza : IEquatable<ProgrammaChiarezza>
{
   private const string Conto = """
      uniform shader colori;
      uniform shader velo;
      uniform shader zone;
      uniform float3 aria;
      uniform float2 forze;
      uniform float2 toni;
      uniform float2 piccola;
      uniform float2 angolo;
      uniform float2 scala;
      uniform float quanto;
      uniform float3 parte;
      uniform float4 posti;
      uniform float4 piega;

      float3 inLuce(float3 x) { return mix(x / 12.92, pow((x + 0.055) / 1.055, float3(2.4)), step(0.04045, x)); }
      float3 inTono(float3 x) { return mix(x * 12.92, 1.055 * pow(x, float3(1.0 / 2.4)) - 0.055, step(0.0031308, x)); }

      //Lo spostamento di un tono in una zona: le quattro immagini vicine sono i quattro canali, e la quarta è la prima della pila dopo
      float sposta(float stop, float2 p) {
         float t = clamp((stop - toni.x) * toni.y, 0.0, ULTIMO), pila = min(floor(t / 3.0), ULTIMAPILA), f = t - pila * 3.0;
         float2 dove = clamp((p - angolo) * scala, float2(0.5), piccola - 0.5);
         float4 q = float4(zone.eval(float2(dove.x, dove.y + pila * piccola.y)));
         return f < 1.0 ? mix(q.r, q.g, f) : f < 2.0 ? mix(q.g, q.b, f - 1.0) : mix(q.b, q.a, f - 2.0);
      }

      half4 main(float2 p) {
         float4 c = float4(colori.eval(p));
         float3 luce = inLuce(clamp(c.rgb / max(c.a, 0.001), 0.0, 1.0));
         float3 x = inTono(max(float3(dot(luce, float3(LARGHI0)), dot(luce, float3(LARGHI1)), dot(luce, float3(LARGHI2))), 0.0));
         if (FOSCHIA) {
            float2 retta = float4(velo.eval((p - angolo) * scala)).rg;
            float3 r = x / aria;
            float v = max(retta.x * dot(r, float3(PESI)) + retta.y, 0.0), forza = forze.x - forze.y * pow(min(max(r.r, max(r.g, r.b)), 1.0), POTENZA);
            float3 y = TOGLI ? x * pow(clamp((aria - (aria - x) / (1.0 - min(v, 0.95))) / max(x, 1e-5), 1e-6, 1.0), float3(forza)) : aria - (aria - x) * exp(-v * forza);
            x = clamp(mix(y, x, step(aria, x)), 0.0, 1.0);
         }
         if (CHIAREZZA) {
            float3 l = inLuce(x);
            float y = dot(l, float3(PESI)), stop = log2(y + FONDO);
            stop += sposta(stop, p);
            if (CURVA) {
               stop = parte.x + parte.y * (stop - parte.z) + dot(piega, max(stop - posti, 0.0));
            }
            float nuova = clamp(exp2(min(stop, 0.001)) - FONDO, 0.0, 1.0);
            float3 dopo = inTono(clamp(l * (nuova / max(y, 1e-6)), 0.0, 1.0));
            x = mix(x, dopo, CURVA ? quanto * (1.0 - smoothstep(QUASIBIANCO, 1.0, y)) : quanto);
         }
         luce = inLuce(x);
         x = clamp(float3(dot(luce, float3(STRETTI0)), dot(luce, float3(STRETTI1)), dot(luce, float3(STRETTI2))), 0.0, 1.0);
         return half4(half3(inTono(x)), 1.0);
      }
      """;

   private static readonly double[] _stretti = ProgrammaLuce.Inversa(ProgrammaLuce.Larghi);
   private static readonly ConcurrentDictionary<(bool Foschia, bool Togli, bool Chiarezza, bool Curva), SKRuntimeEffect> _programmi = new();
   private static readonly Lazy<SKImage> _niente = new(() => ProgrammaLuce.Numeri(new float[4], 1, 1));

   private readonly ScenaLuce _scena;
   private readonly CopiaPiccola? _copia;
   private readonly VeloFoschia? _velo;
   private readonly ZoneChiarezza? _zone;
   private readonly SKImage? _mappa;
   private readonly float _quanto;

   public ProgrammaChiarezza(ChiarezzaFoschia valori, ScenaLuce scena)
   {
      _scena = scena;
      _copia = scena.Copia;
      if (_copia is null)
      {
         return;
      }

      if (valori.Foschia != 0)
      {
         _velo = new(_copia, valori.Foschia, valori.Chiarezza);
         _mappa = _velo.Mappa(_copia);
      }

      if (valori.Chiarezza != 0)
      {
         //Le zone non dipendono da quanta chiarezza c'è, solo dal verso: mentre si trascina il cursore, senza foschia, sono sempre le stesse
         bool su = valori.Chiarezza > 0;
         _zone = _velo is null ? scena.Zone(su) : ZoneChiarezza.Di(_velo.Su(_copia), su);
         double t = Math.Abs(valori.Chiarezza) / (double)ChiarezzaFoschia.Massimo;
         _quanto = (float)(su ? t * (1.05 - (0.05 * t)) : t * (1.332 - (0.332 * t)));
      }
   }

   /// <param name="quadro">Dove sta l'immagine intera, nelle misure in cui si disegna</param>
   public SKShader Applica(SKShader colori, SKRect quadro)
   {
      if (_copia is null)
      {
         using SKColorFilter niente = ChiarezzaFoschia.Neutri.Filtro();
         return colori.WithColorFilter(niente);
      }

      SKRuntimeEffect programma = Programma((_velo is not null, _velo?.Togli == true, _zone is not null, _zone?.Curva is not null));
      using SKRuntimeEffectUniforms numeri = new(programma)
      {
         ["aria"] = _velo is null ? [1, 1, 1] : _velo.Aria.Select(v => (float)v).ToArray(),
         ["forze"] = new[] { (float)(_velo?.Forza ?? 1), (float)(_velo?.MenoSuiChiari ?? 0) },
         ["toni"] = new[] { (float)(_zone?.Primo ?? 0), (float)(1 / (_zone?.Passo ?? 1)) },
         ["piccola"] = new float[] { _copia.Larghezza, _copia.Altezza },
         ["angolo"] = new[] { quadro.Left, quadro.Top },
         ["scala"] = new[] { _copia.Larghezza / quadro.Width, _copia.Altezza / quadro.Height },
         ["quanto"] = _quanto
      };
      (float[] parte, float[] posti, float[] piega) = Pieghe(_zone?.Curva);
      numeri["parte"] = parte;
      numeri["posti"] = posti;
      numeri["piega"] = piega;
      SKSamplingOptions morbido = new(SKFilterMode.Linear);
      using SKShader velo = (_mappa ?? _niente.Value).ToRawShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, morbido), zone = (_zone?.Immagine ?? _niente.Value).ToRawShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, morbido);
      using SKRuntimeEffectChildren figli = new(programma) { ["colori"] = colori, ["velo"] = velo, ["zone"] = zone };
      return programma.ToShader(numeri, figli);
   }

   //La curva come una retta che a ogni posto di mezzo cambia pendenza: così il programma la calcola senza cercare
   private static (float[] Parte, float[] Posti, float[] Piega) Pieghe((double[] Da, double[] A)? curva)
   {
      if (curva is not (double[] da, double[] a))
      {
         return ([0, 1, 0], [0, 0, 0, 0], [0, 0, 0, 0]);
      }

      double[] pendenze = [.. Enumerable.Range(0, da.Length - 1).Select(i => (a[i + 1] - a[i]) / (da[i + 1] - da[i]))];
      return ([(float)a[0], (float)pendenze[0], (float)da[0]], [.. da[1..^1].Select(v => (float)v)], [.. pendenze.Skip(1).Zip(pendenze, (dopo, prima) => (float)(dopo - prima))]);
   }

   private static SKRuntimeEffect Programma((bool Foschia, bool Togli, bool Chiarezza, bool Curva) quale) => _programmi.GetOrAdd(quale, q =>
   {
      //Prima i nomi più lunghi, che contengono gli altri
      string testo = Conto.Replace("QUASIBIANCO", Numero(ZoneChiarezza.QuasiBianco)).Replace("FOSCHIA", Vero(q.Foschia)).Replace("TOGLI", Vero(q.Togli)).Replace("CHIAREZZA", Vero(q.Chiarezza)).Replace("CURVA", Vero(q.Curva))
         .Replace("ULTIMAPILA", Numero(ZoneChiarezza.Pile - 1)).Replace("ULTIMO", Numero(ZoneChiarezza.Toni - 1)).Replace("FONDO", Numero(ZoneChiarezza.Fondo)).Replace("POTENZA", Numero(VeloFoschia.PotenzaTono))
         .Replace("PESI", Tre(VeloFoschia.Pesi, 0)).Replace("LARGHI0", Tre(ProgrammaLuce.Larghi, 0)).Replace("LARGHI1", Tre(ProgrammaLuce.Larghi, 1)).Replace("LARGHI2", Tre(ProgrammaLuce.Larghi, 2))
         .Replace("STRETTI0", Tre(_stretti, 0)).Replace("STRETTI1", Tre(_stretti, 1)).Replace("STRETTI2", Tre(_stretti, 2));
      return SKRuntimeEffect.CreateShader(testo, out string errori) ?? throw new InvalidOperationException(errori);

      static string Vero(bool si) => si ? "true" : "false";

      static string Numero(double v) => v.ToString("F8", CultureInfo.InvariantCulture);

      static string Tre(double[] v, int riga) => string.Join(", ", v.Skip(riga * 3).Take(3).Select(Numero));
   });

   //I valori sono già nella regolazione: qui conta solo se la scena è la stessa, così le forme degli effetti tenute in memoria restano buone
   public bool Equals(ProgrammaChiarezza? altro) => altro is not null && ReferenceEquals(altro._scena, _scena);

   public override bool Equals(object? altro) => Equals(altro as ProgrammaChiarezza);

   public override int GetHashCode() => _scena.GetHashCode();
}
