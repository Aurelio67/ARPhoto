using System.Collections.Concurrent;
using System.Globalization;
using System.Runtime.InteropServices;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// I conti di una <see cref="LuceImmagine"/> pronti per Skia. Si lavora con la luce, in uno spazio di colori più largo: ogni passaggio cambia il canale più alto e quello più basso, e quello in mezzo
/// resta in proporzione, così la tinta non si sposta. I passaggi di <see cref="ContoLuce"/> diventano due tabelle, una per luce e una per stop, e il programma ha solo quelli che servono, uniti dove si può
/// </summary>
internal sealed class ProgrammaLuce : IEquatable<ProgrammaLuce>
{
   private const int Largo = 4096;

   //Le luci della prima tabella vanno da 2 alla meno 24 a 1, e gli stop della seconda da -24 a 12
   private const double MinimaLuce = -24, MinimoStop = -24, MassimoStop = 12;

   //Dai colori dell'immagine a quelli larghi, e ritorno; ogni riga somma a 1, così un grigio resta un grigio. Li usa anche ProgrammaColore
   internal static readonly double[] Larghi = [0.5293459267, 0.3300727994, 0.140581274, 0.0983743425, 0.873461024, 0.0281646335, 0.0168832176, 0.1176724712, 0.8654443111];
   private static readonly double[] _stretti = Inversa(Larghi);

   private const string Conto = """
      uniform shader luci;
      uniform shader stop;

      float4 perLuce(float x) {
         float t = clamp((log2(max(x, 1e-7)) - MINIMALUCE) * PASSILUCE, 0.0, ULTIMO), i = floor(t);
         return mix(float4(luci.eval(float2(i + 0.5, 0.5))), float4(luci.eval(float2(i + 1.5, 0.5))), t - i);
      }

      float4 perStop(float u) {
         float t = clamp((u - MINIMOSTOP) * PASSISTOP, 0.0, ULTIMO), i = floor(t);
         return mix(float4(stop.eval(float2(i + 0.5, 0.5))), float4(stop.eval(float2(i + 1.5, 0.5))), t - i);
      }

      float3 inLuce(float3 x) { return mix(x / 12.92, pow((x + 0.055) / 1.055, float3(2.4)), step(0.04045, x)); }
      float3 inTono(float3 x) { return mix(x * 12.92, 1.055 * pow(x, float3(1.0 / 2.4)) - 0.055, step(0.0031308, x)); }

      //I tre canali fra i due estremi nuovi, con le stesse proporzioni di prima
      float3 fra(float3 p, float2 prima, float2 dopo) { return dopo.y + (p - prima.y) * (dopo.x - dopo.y) / max(prima.x - prima.y, 1e-9); }
      float2 estremi(float3 p) { return float2(max(p.r, max(p.g, p.b)), min(p.r, min(p.g, p.b))); }

      half4 cambia(float4 c, float2 vicini) {
         float3 x = inLuce(clamp(c.rgb / max(c.a, 0.001), 0.0, 1.0));
         float3 p = max(float3(dot(x, float3(LARGHI0)), dot(x, float3(LARGHI1)), dot(x, float3(LARGHI2))), 0.0);
         if (DIRETTA) {
            float2 e = estremi(p);
            p = fra(p, e, exp2(float2(perLuce(e.x).r, perLuce(e.y).r)));
         }
         if (VICINI) {
            float2 e = estremi(p);
            float4 alto = perLuce(e.x), basso = perLuce(e.y);
            float sposta = perStop(vicini.x * max(perLuce(dot(p, float3(PESI))).r, NERO) + vicini.y).g;
            float2 dopo = float2(perStop(alto.r + sposta).r, perStop(basso.r + sposta).r);
            p = fra(p, e, BAGLIORE ? inLuce(min(dopo + float2(alto.a, basso.a), 1.0).xyy).xy : exp2(dopo));
         }
         if (MEZZO) {
            p *= exp2(perLuce(dot(p, float3(PESI))).g);
         }
         if (FINE) {
            float2 e = estremi(p);
            p = fra(p, e, exp2(float2(perLuce(e.x).b, perLuce(e.y).b)));
         }
         x = clamp(float3(dot(p, float3(STRETTI0)), dot(p, float3(STRETTI1)), dot(p, float3(STRETTI2))), 0.0, 1.0);
         return half4(half3(inTono(x)), 1.0);
      }

      """;

   private const string InFiltro = "half4 main(half4 c) { return cambia(float4(c), float2(1.0, 0.0)); }";

   private const string SulPosto = """
      uniform shader colori;
      uniform shader intorno;
      half4 main(float2 p) { return cambia(float4(colori.eval(p)), float4(intorno.eval(p)).rg); }
      """;

   private static readonly ConcurrentDictionary<(bool, bool, bool, bool, bool, bool), SKRuntimeEffect> _programmi = new();

   private readonly ScenaLuce _scena;
   private readonly bool _diretta, _vicini, _bagliore, _mezzo, _fine;
   private readonly SKImage _luci, _stop;

   public ProgrammaLuce(LuceImmagine valori, ScenaLuce scena)
   {
      ContoLuce conto = new(valori, scena);
      _scena = scena;
      _vicini = valori.GuardaIVicini;
      _bagliore = _vicini && conto.Bagliore(1) > 0;
      _mezzo = conto.ConMezzo;
      //Un passaggio che segue subito quello prima sta nella stessa tabella: tutti e due cambiano solo i due canali estremi, che restano gli estremi
      bool insieme = conto.ConFine && !_mezzo && !_bagliore;
      _fine = conto.ConFine && !insieme;
      _diretta = !_vicini && (conto.ConPrima || insieme);
      float[] luci = new float[Largo * 4], stop = new float[Largo * 4];
      for (int i = 0; i < Largo; i++)
      {
         double luce = Math.Pow(2, MinimaLuce - (i * MinimaLuce / (Largo - 1))), u = MinimoStop + (i * (MassimoStop - MinimoStop) / (Largo - 1));
         Span<float> perLuce = luci.AsSpan(i * 4, 4), perStop = stop.AsSpan(i * 4, 4);
         perLuce[0] = (float)(_diretta ? InDoppi(Poi(conto.ConPrima ? conto.Prima(luce, 0) : luce)) : ContoLuce.InStop(luce));
         perLuce[1] = _mezzo ? (float)conto.Volte(luce) : 0;
         perLuce[2] = _fine ? (float)InDoppi(conto.Finita(luce)) : 0;
         perLuce[3] = _bagliore ? (float)conto.Bagliore(luce) : 0;
         if (_vicini)
         {
            perStop[0] = (float)(_bagliore ? conto.Esposto(u) : InDoppi(Poi(ContoLuce.InLuce(conto.Esposto(u)))));
            perStop[1] = (float)conto.LuciEOmbre(u);
         }
      }

      (_luci, _stop) = (Numeri(luci, Largo, 1), Numeri(stop, Largo, 1));

      double Poi(double luce) => insieme ? conto.Finita(luce) : luce;

      //Sotto non si vede più niente: una tabella che scende all'infinito non si può leggere fra un posto e l'altro
      static double InDoppi(double luce) => Math.Max(Math.Log2(Math.Max(luce, 1e-9)), -18);
   }

   public SKColorFilter Filtro()
   {
      SKRuntimeEffect programma = Programma(suiPunti: false);
      using SKRuntimeEffectUniforms numeri = new(programma);
      using SKShader luci = _luci.ToRawShader(), stop = _stop.ToRawShader();
      using SKRuntimeEffectChildren figli = new(programma) { ["luci"] = luci, ["stop"] = stop };
      return programma.ToColorFilter(numeri, figli);
   }

   /// <param name="quadro">Dove sta l'immagine intera, nelle misure in cui si disegna</param>
   public SKShader Applica(SKShader colori, SKRect quadro)
   {
      if (!_vicini || _scena.Vicini is not SKImage vicini)
      {
         using SKColorFilter filtro = Filtro();
         return colori.WithColorFilter(filtro);
      }

      SKRuntimeEffect programma = Programma(suiPunti: true);
      SKMatrix posto = SKMatrix.CreateScaleTranslation(quadro.Width / vicini.Width, quadro.Height / vicini.Height, quadro.Left, quadro.Top);
      using SKRuntimeEffectUniforms numeri = new(programma);
      using SKShader luci = _luci.ToRawShader(), stop = _stop.ToRawShader(), intorno = vicini.ToRawShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, new SKSamplingOptions(SKFilterMode.Linear), posto);
      using SKRuntimeEffectChildren figli = new(programma) { ["luci"] = luci, ["stop"] = stop, ["colori"] = colori, ["intorno"] = intorno };
      return programma.ToShader(numeri, figli);
   }

   /// <summary>Un colore dell'immagine, già in luce, nei colori larghi</summary>
   public static double[] InLarghi(double r, double g, double b) =>
      [(Larghi[0] * r) + (Larghi[1] * g) + (Larghi[2] * b), (Larghi[3] * r) + (Larghi[4] * g) + (Larghi[5] * b), (Larghi[6] * r) + (Larghi[7] * g) + (Larghi[8] * b)];

   /// <summary>Un'immagine di numeri con la virgola, quattro per punto</summary>
   public static SKImage Numeri(float[] numeri, int larghezza, int altezza)
   {
      SKImageInfo info = new(larghezza, altezza, SKColorType.RgbaF32, SKAlphaType.Unpremul);
      using SKData dati = SKData.CreateCopy(MemoryMarshal.AsBytes(numeri.AsSpan()));
      return SKImage.FromPixels(info, dati, info.RowBytes);
   }

   private SKRuntimeEffect Programma(bool suiPunti) => _programmi.GetOrAdd((_diretta, _vicini, _bagliore, _mezzo, _fine, suiPunti), p =>
   {
      string testo = Conto.Replace("DIRETTA", Vero(p.Item1)).Replace("VICINI", Vero(p.Item2)).Replace("BAGLIORE", Vero(p.Item3)).Replace("MEZZO", Vero(p.Item4)).Replace("FINE", Vero(p.Item5))
         .Replace("MINIMALUCE", Numero(MinimaLuce)).Replace("PASSILUCE", Numero((Largo - 1) / -MinimaLuce)).Replace("MINIMOSTOP", Numero(MinimoStop)).Replace("PASSISTOP", Numero((Largo - 1) / (MassimoStop - MinimoStop)))
         .Replace("ULTIMO", Numero(Largo - 1.001)).Replace("NERO", Numero(ContoLuce.Nero)).Replace("PESI", Tre(ScenaLuce.Pesi, 0))
         .Replace("LARGHI0", Tre(Larghi, 0)).Replace("LARGHI1", Tre(Larghi, 1)).Replace("LARGHI2", Tre(Larghi, 2))
         .Replace("STRETTI0", Tre(_stretti, 0)).Replace("STRETTI1", Tre(_stretti, 1)).Replace("STRETTI2", Tre(_stretti, 2)), errori;
      return (p.Item6 ? SKRuntimeEffect.CreateShader(testo + SulPosto, out errori) : SKRuntimeEffect.CreateColorFilter(testo + InFiltro, out errori)) ?? throw new InvalidOperationException(errori);

      static string Vero(bool si) => si ? "true" : "false";

      static string Numero(double v) => v.ToString("F8", CultureInfo.InvariantCulture);

      static string Tre(double[] v, int riga) => string.Join(", ", v.Skip(riga * 3).Take(3).Select(Numero));
   });

   internal static double[] Inversa(double[] m)
   {
      double a = (m[4] * m[8]) - (m[5] * m[7]), b = (m[5] * m[6]) - (m[3] * m[8]), c = (m[3] * m[7]) - (m[4] * m[6]), tutto = (m[0] * a) + (m[1] * b) + (m[2] * c);
      return
      [
         a / tutto, ((m[2] * m[7]) - (m[1] * m[8])) / tutto, ((m[1] * m[5]) - (m[2] * m[4])) / tutto,
         b / tutto, ((m[0] * m[8]) - (m[2] * m[6])) / tutto, ((m[2] * m[3]) - (m[0] * m[5])) / tutto,
         c / tutto, ((m[1] * m[6]) - (m[0] * m[7])) / tutto, ((m[0] * m[4]) - (m[1] * m[3])) / tutto
      ];
   }

   //I valori sono già nella regolazione: qui conta solo se la scena è la stessa, così le forme degli effetti tenute in memoria restano buone
   public bool Equals(ProgrammaLuce? altro) => altro is not null && ReferenceEquals(altro._scena, _scena);

   public override bool Equals(object? altro) => Equals(altro as ProgrammaLuce);

   public override int GetHashCode() => _scena.GetHashCode();
}
