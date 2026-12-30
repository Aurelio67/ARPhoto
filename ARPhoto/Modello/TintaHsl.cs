using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>Un colore come tinta (gradi della ruota), saturazione e luminosità, da 0 a 100</summary>
public readonly record struct TintaHsl(int Tinta, int Saturazione, int Luminosita)
{
   public const int Massimo = 100;

   public TintaHsl NeiLimiti() => new(IntervalloTinte.Gradi(Tinta), Math.Clamp(Saturazione, 0, Massimo), Math.Clamp(Luminosita, 0, Massimo));

   public static TintaHsl Di(SKColor colore)
   {
      colore.ToHsl(out float tinta, out float saturazione, out float luminosita);
      return new TintaHsl((int)Math.Round(tinta), (int)Math.Round(saturazione), (int)Math.Round(luminosita)).NeiLimiti();
   }

   /// <summary>La tinta di un colore, in gradi; null se è un grigio, che non ne ha</summary>
   public static int? TintaDi(SKColor colore) => colore.Red == colore.Green && colore.Green == colore.Blue ? null : Di(colore).Tinta;

   public SKColor Colore => SKColor.FromHsl(Tinta, Saturazione, Luminosita);
}
