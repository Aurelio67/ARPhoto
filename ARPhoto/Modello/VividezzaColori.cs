using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Vividezza: rende più o meno intensi i colori senza cambiarne la tinta. <paramref name="Vividezza"/> lavora soprattutto su quelli spenti, frena vicino al nero e, quando aumenta, sulle tinte della pelle;
/// <paramref name="Saturazione"/> allontana o avvicina tutti i colori al loro grigio nello stesso modo. Un grigio resta com'è.
/// Un canale dipende dagli altri due, quindi non basta una tabella per canale: il conto si fa per ogni punto, in quantità di luce
/// </summary>
public sealed record VividezzaColori(int Vividezza, int Saturazione) : RegolazioneLivello
{
   public const int Massimo = 100;

   //"v" va da -1 a 1 e "x" è in quantità di luce. Il colore si descrive con il canale più chiaro (alto), il più scuro (basso) e quanto è saturo; quello di mezzo tiene il suo posto fra i due, così la tinta non cambia
   internal const string Vivi = """
      uniform float v;

      float3 vivi(float3 x) {
         float alto = max(x.r, max(x.g, x.b)), basso = min(x.r, min(x.g, x.b)), largo = alto - basso;
         if (v == 0.0 || largo <= 0.0) {
            return x;
         }
         float saturo = largo / alto, buio = 1.0 - min(1.0, 16.0 * alto), piena = 1.0 - buio * buio;
         float mezzo = 1.0 - saturo * (1.0 - saturo), luce = piena * (1.0 - mezzo * mezzo) * (1.0 - alto), nuovo, volte;
         if (v < 0.0) {
            nuovo = alto * (1.0 + v * luce);
            volte = (1.0 + 0.25 * v) * (1.0 + v * (1.0 - piena * saturo * (1.0 + saturo) * 0.5));
         } else {
            float pelle = 0.0;
            if (alto == x.r) {
               float tinta = (x.g - x.b) / largo;
               pelle = tinta >= 0.0 ? clamp((0.75 - tinta) * 4.0, 0.0, 1.0) : 1.0 + tinta;
            }
            float frena = pelle * (1.0 - saturo * saturo), quanto = v * (1.0 - frena * (1.0 - v));
            nuovo = alto * (1.0 + 0.25 * quanto * luce);
            volte = 1.0 / (1.0 - mix(5.0 / 6.0, 3.0 / 7.0, frena) * quanto * piena * (1.0 - saturo) * (1.0 - basso));
         }
         float fondo = nuovo * (1.0 - saturo * volte);
         return fondo + (nuovo - fondo) * (x - basso) / largo;
      }
      """;

   //"s" va da -1 a 1
   private const string Conto = Vivi + """

      uniform float s;
      const float curva = 563.0 / 256.0;

      half4 main(half4 c) {
         float3 x = vivi(pow(clamp(float3(c.rgb) / max(float(c.a), 0.001), 0.0, 1.0), float3(curva)));
         float grigio = 0.288 * x.r + 0.712 * x.g;
         x = grigio + (x - grigio) * (1.0 + s);
         return half4(half3(pow(clamp(x, 0.0, 1.0), float3(1.0 / curva))), 1.0);
      }
      """;

   private static readonly Lazy<SKRuntimeEffect> _programma = new(() =>
      SKRuntimeEffect.CreateColorFilter(Conto, out string errori) ?? throw new InvalidOperationException(errori));

   private static readonly byte[] _uguali = [.. Enumerable.Range(0, 256).Select(v => (byte)v)];
   private static readonly byte[] _piena = [.. Enumerable.Repeat(byte.MaxValue, 256)];

   public static VividezzaColori Neutri { get; } = new(0, 0);

   public override bool Neutra => this == Neutri;

   public override RegolazioneLivello Ripristinata => Neutri;

   public VividezzaColori NeiLimiti() => new(Math.Clamp(Vividezza, -Massimo, Massimo), Math.Clamp(Saturazione, -Massimo, Massimo));

   public override SKColorFilter Filtro()
   {
      VividezzaColori valori = NeiLimiti();
      if (valori.Neutra)
      {
         return SKColorFilter.CreateTable(_piena, _uguali, _uguali, _uguali);
      }

      using SKRuntimeEffectUniforms numeri = new(_programma.Value)
      {
         ["v"] = valori.Vividezza / (float)Massimo,
         ["s"] = valori.Saturazione / (float)Massimo
      };
      return _programma.Value.ToColorFilter(numeri);
   }

   /// <summary>
   /// La vividezza che porta i colori a metà strada fra come sono e un'intensità media giusta; la saturazione torna a zero. Un'immagine quasi senza colori resta com'è: accenderli mostrerebbe solo i difetti
   /// </summary>
   /// <param name="intensita">Quanto pesano i punti di ogni intensità di colore, da 0 (grigio) a 255 (pieno), con la luce già resa lineare</param>
   public static VividezzaColori Automatica(IReadOnlyList<double> intensita)
   {
      const double Giusta = 0.62, SenzaColori = 0.03;
      const int Meno = -50, Piu = 70;
      double somma = intensita.Sum();
      double media = somma <= 0 ? 0 : Enumerable.Range(0, intensita.Count).Sum(i => intensita[i] * i) / (somma * (intensita.Count - 1));
      if (media < SenzaColori)
      {
         return Neutri;
      }

      double verso = (media + Giusta) / 2;
      return new(Enumerable.Range(Meno, Piu - Meno + 1).MinBy(v => Math.Abs(Dopo(v / (double)Massimo) - verso)), 0);

      //L'intensità media con quella vividezza, per punti di luce media
      double Dopo(double v)
      {
         double totale = 0;
         for (int i = 1; i < intensita.Count; i++)
         {
            double saturo = i / (double)(intensita.Count - 1), basso = (1 - saturo) / 3;
            double volte = v < 0 ? (1 + (0.25 * v)) * (1 + (v * (1 - (saturo * (1 + saturo) / 2)))) : 1 / (1 - (5.0 / 6 * v * (1 - saturo) * (1 - basso)));
            totale += intensita[i] * Math.Min(1, saturo * volte);
         }

         return totale / somma;
      }
   }
}
