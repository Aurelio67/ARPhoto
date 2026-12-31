using System.Collections.Concurrent;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Ricerca colore: ogni colore diventa quello che dice una tabella (<see cref="TabellaColori"/>). La tabella ha i colori di una griglia, e quelli in mezzo si trovano fra i quattro nodi più vicini.
/// Con il <paramref name="Dithering"/> l'arrotondamento a 8 bit cambia da un punto all'altro: le sfumature lente non diventano a strisce
/// </summary>
/// <param name="Tabella">null = nessuna: i colori restano come sono</param>
/// <param name="DatiBgr">I colori scritti nella tabella hanno il blu per primo</param>
/// <param name="TabellaRgb">Nella tabella cambia per primo il blu invece del rosso</param>
public sealed record RicercaColore(TabellaColori? Tabella, bool Dithering = true, bool DatiBgr = false, bool TabellaRgb = false) : RegolazioneLivello
{
   //Le parole in maiuscolo diventano vero o falso: ogni tabella usa solo quello che ha
   private const string Conto = """
      uniform shader nodi;
      uniform shader curve;
      uniform float lato;
      uniform float largo;
      uniform float dati;
      uniform float tabella;
      const float passi = 4080.0;

      float3 nodo(float3 i) {
         float posto = (i.r * lato + i.g) * lato + i.b, riga = floor(posto / largo);
         return float3(nodi.eval(float2(posto - riga * largo + 0.5, riga + 0.5)).rgb);
      }

      float3 curva(float3 x, float riga) {
         float3 t = clamp(x, 0.0, 1.0) * passi, i = min(floor(t), passi - 1.0), f = t - i, da, a;
         da = float3(curve.eval(float2(i.r + 0.5, riga)).r, curve.eval(float2(i.g + 0.5, riga)).g, curve.eval(float2(i.b + 0.5, riga)).b);
         a = float3(curve.eval(float2(i.r + 1.5, riga)).r, curve.eval(float2(i.g + 1.5, riga)).g, curve.eval(float2(i.b + 1.5, riga)).b);
         return da + f * (a - da);
      }

      float3 cerca(float3 x) {
         if (INGRESSO) {
            x = clamp(curva(x, 0.5), 0.0, 1.0);
         }
         if (NODI) {
            float3 t = (tabella > 0.5 ? x.bgr : x) * (lato - 1.0), i = min(floor(t), lato - 2.0), f = t - i;
            //Il canale più lungo e i due più lunghi: sono i nodi in mezzo del tetraedro
            float3 g = step(f.yzx, f), l = 1.0 - g, primo = min(g, l.zxy), secondo = max(g, l.zxy);
            float alto = max(f.r, max(f.g, f.b)), basso = min(f.r, min(f.g, f.b)), mezzo = f.r + f.g + f.b - alto - basso;
            x = (1.0 - alto) * nodo(i) + (alto - mezzo) * nodo(i + primo) + (mezzo - basso) * nodo(i + secondo) + basso * nodo(i + 1.0);
            if (USCITA) {
               x = curva(x, 1.5);
            }
            x = clamp(dati > 0.5 ? x.bgr : x, 0.0, 1.0);
         }
         return x;
      }

      """;

   private const string InFiltro = """
      half4 main(half4 c) {
         float3 x = cerca(clamp(float3(c.rgb) / max(float(c.a), 0.001), 0.0, 1.0));
         return half4(half3(floor(x * 255.0 + 0.5) / 255.0), 1.0);
      }
      """;

   //Il rumore dipende solo dal posto: l'immagine è la stessa ogni volta che si ricompone. È lo stesso per i tre canali, così un grigio resta un grigio
   private const string ConRumore = """
      uniform shader colori;
      half4 main(float2 p) {
         float4 c = float4(colori.eval(p));
         float3 x = cerca(clamp(c.rgb / max(c.a, 0.001), 0.0, 1.0));
         float2 q = floor(p);
         float rumore = fract(52.9829189 * fract(dot(q, float2(0.06711056, 0.00583715))));
         return half4(half3(floor(x * 255.0 + 0.002 + 0.996 * rumore) / 255.0), 1.0);
      }
      """;

   private static readonly ConcurrentDictionary<(bool, bool, bool, bool), SKRuntimeEffect> _programmi = new();

   private static readonly byte[] _uguali = [.. Enumerable.Range(0, 256).Select(v => (byte)v)];
   private static readonly byte[] _piena = [.. Enumerable.Repeat(byte.MaxValue, 256)];

   /// <summary>Nessuna tabella, e il dithering pronto</summary>
   public static RicercaColore Neutri { get; } = new((TabellaColori?)null);

   public override bool Neutra => Tabella is null;

   public override RegolazioneLivello Ripristinata => Neutri;

   /// <summary>La stessa regolazione con un'altra tabella, scritta nell'ordine normale</summary>
   public RicercaColore Con(TabellaColori? tabella) => this with { Tabella = tabella, DatiBgr = false, TabellaRgb = false };

   /// <summary>Che cosa diventa un colore, senza dithering</summary>
   public (double R, double G, double B) Cambiato(double r, double g, double b) => Tabella is null ? (r, g, b) : Tabella.Contenuto.Colore(r, g, b, DatiBgr, TabellaRgb);

   public override SKColorFilter Filtro()
   {
      if (Tabella is null)
      {
         return SKColorFilter.CreateTable(_piena, _uguali, _uguali, _uguali);
      }

      SKRuntimeEffect programma = Programma(Tabella, conRumore: false);
      using SKRuntimeEffectUniforms numeri = Numeri(programma, Tabella);
      using SKShader nodi = Nodi(Tabella), curve = Tabella.ImmagineCurve.ToRawShader();
      using SKRuntimeEffectChildren figli = new(programma) { ["nodi"] = nodi, ["curve"] = curve };
      return programma.ToColorFilter(numeri, figli);
   }

   public override SKShader Applica(SKShader colori)
   {
      if (Tabella is null || !Dithering)
      {
         return base.Applica(colori);
      }

      SKRuntimeEffect programma = Programma(Tabella, conRumore: true);
      using SKRuntimeEffectUniforms numeri = Numeri(programma, Tabella);
      using SKShader nodi = Nodi(Tabella), curve = Tabella.ImmagineCurve.ToRawShader();
      using SKRuntimeEffectChildren figli = new(programma) { ["nodi"] = nodi, ["curve"] = curve, ["colori"] = colori };
      return programma.ToShader(numeri, figli);
   }

   private static SKShader Nodi(TabellaColori tabella) => tabella.Contenuto.Lato > 0 ? tabella.ImmagineNodi.ToRawShader() : SKShader.CreateEmpty();

   private SKRuntimeEffectUniforms Numeri(SKRuntimeEffect programma, TabellaColori tabella) => new(programma)
   {
      ["lato"] = (float)tabella.Contenuto.Lato, ["largo"] = (float)tabella.Largo, ["dati"] = DatiBgr ? 1f : 0f, ["tabella"] = TabellaRgb ? 1f : 0f
   };

   private static SKRuntimeEffect Programma(TabellaColori tabella, bool conRumore)
   {
      ContenutoTabella c = tabella.Contenuto;
      return _programmi.GetOrAdd((c.Ingresso is not null, c.Lato > 0, c.Uscita is not null, conRumore), p =>
      {
         string testo = Conto.Replace("INGRESSO", Vero(p.Item1)).Replace("NODI", Vero(p.Item2)).Replace("USCITA", Vero(p.Item3)), errori;
         return (p.Item4 ? SKRuntimeEffect.CreateShader(testo + ConRumore, out errori) : SKRuntimeEffect.CreateColorFilter(testo + InFiltro, out errori)) ?? throw new InvalidOperationException(errori);
      });

      static string Vero(bool si) => si ? "true" : "false";
   }
}
