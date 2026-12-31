using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Soglia: ogni punto diventa bianco o nero. È bianco se la sua luminosità, da 0 a 255, arriva a <paramref name="Soglia"/>, altrimenti è nero; la trasparenza resta com'è
/// </summary>
public sealed record SogliaColori(int Soglia) : RegolazioneLivello
{
   public const int Minima = 1, Massima = 255, Meta = 128;

   private const int Toni = 256;

   //La luminosità è fra numeri interi, 30% rosso, 59% verde e 11% blu in sedicimillesimi, arrotondata: tutti i conti stanno in un float senza perdere niente
   private const string Conto = """
      uniform float soglia;

      half4 main(half4 c) {
         float3 x = floor(clamp(float3(c.rgb) / max(float(c.a), 0.001), 0.0, 1.0) * 255.0 + 0.5);
         float luce = floor((dot(x, float3(4915.0, 9667.0, 1802.0)) + 8192.0) / 16384.0);
         return half4(half3(luce >= soglia ? 1.0 : 0.0), 1.0);
      }
      """;

   private static readonly Lazy<SKRuntimeEffect> _programma = new(() => SKRuntimeEffect.CreateColorFilter(Conto, out string errori) ?? throw new InvalidOperationException(errori));

   public static SogliaColori Iniziale { get; } = new(Meta);

   /// <summary>Cambia i colori sempre, con qualunque soglia</summary>
   public override bool Neutra => false;

   public override RegolazioneLivello Ripristinata => Iniziale;

   /// <summary>Lo stesso valore dentro i limiti</summary>
   public SogliaColori NeiLimiti() => new(Math.Clamp(Soglia, Minima, Massima));

   public override SKColorFilter Filtro()
   {
      using SKRuntimeEffectUniforms numeri = new(_programma.Value) { ["soglia"] = (float)NeiLimiti().Soglia };
      return _programma.Value.ToColorFilter(numeri);
   }

   /// <summary>
   /// La soglia che separa meglio le parti scure da quelle chiare: quella con le due medie più lontane, contando quanti punti stanno da ogni parte. Se in mezzo c'è un vuoto sta al centro.
   /// null se c'è un tono solo, e non c'è niente da separare
   /// </summary>
   /// <param name="grigi">Quanti punti ci sono per ogni luminosità</param>
   public static SogliaColori? Automatica(IReadOnlyList<double> grigi)
   {
      const double Uguali = 1e-9;
      double tutti = grigi.Sum(), somma = grigi.Select((quanti, tono) => quanti * tono).Sum();
      double sotto = 0, sommaSotto = 0, migliore = 0;
      int prima = 0, ultima = 0;
      for (int soglia = Minima; soglia < Toni; soglia++)
      {
         sotto += grigi[soglia - 1];
         sommaSotto += grigi[soglia - 1] * (soglia - 1);
         double sopra = tutti - sotto;
         if (sotto <= 0 || sopra <= tutti * Uguali)
         {
            continue;
         }

         double distanza = ((somma - sommaSotto) / sopra) - (sommaSotto / sotto), separa = sotto / tutti * (sopra / tutti) * distanza * distanza;
         if (separa > migliore * (1 + Uguali))
         {
            (migliore, prima, ultima) = (separa, soglia, soglia);
         }
         else if (separa >= migliore * (1 - Uguali))
         {
            ultima = soglia;
         }
      }

      return prima == 0 ? null : new((prima + ultima + 1) / 2);
   }
}
