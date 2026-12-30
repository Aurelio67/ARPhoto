using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>I toni di quello che un livello ha sotto, dove la sua maschera lo lascia vedere: per ogni tono da 0 a 255, quanto pesa</summary>
/// <param name="Grigi">Quanto è chiaro ogni punto</param>
/// <param name="Canali">Rosso, verde e blu, ognuno per conto suo</param>
/// <param name="Somme">Per ogni tono di grigio, la somma del rosso, del verde e del blu dei suoi punti: diviso il peso, il loro colore medio</param>
public sealed record ToniSotto(double[] Grigi, double[][] Canali, double[][] Somme)
{
   /// <summary>Quanto è intenso il colore di ogni punto, da 0 (grigio) a 255, misurato sulla luce e non sui toni; i punti quasi neri non contano</summary>
   public double[] Intensita { get; init; } = new double[ToniCanale.Toni];

   /// <summary>Il colore medio dei punti quasi grigi, che dice se c'è una dominante: quelli scuri, quelli di mezzo e quelli chiari; null = ce ne sono troppo pochi</summary>
   public SKColor?[] QuasiGrigi { get; init; } = new SKColor?[3];

   /// <summary>Quanto pesa ogni colore, con i canali ridotti a 32 toni: il posto di un colore è <see cref="PostoDi"/></summary>
   public double[] Colori { get; init; } = new double[QuantiColori];

   /// <summary>Quanti posti ha <see cref="Colori"/></summary>
   public const int QuantiColori = ToniColore * ToniColore * ToniColore;

   private const int ToniColore = 32, Largo = ToniCanale.Toni / ToniColore;

   /// <summary>Il posto di un colore in <see cref="Colori"/></summary>
   public static int PostoDi(int rosso, int verde, int blu) => (((rosso / Largo * ToniColore) + (verde / Largo)) * ToniColore) + (blu / Largo);

   /// <summary>Il colore in mezzo a quelli di quel posto</summary>
   public static (int Rosso, int Verde, int Blu) ColoreDi(int posto) => (Mezzo(posto / ToniColore / ToniColore), Mezzo(posto / ToniColore % ToniColore), Mezzo(posto % ToniColore));

   private static int Mezzo(int tono) => tono * (ToniCanale.Toni - 1) / (ToniColore - 1);

   /// <summary>I tre canali insieme</summary>
   public double[] Insieme => [.. Enumerable.Range(0, ToniCanale.Toni).Select(v => Canali.Sum(c => c[v]))];

   /// <summary>I tre canali insieme dopo che ognuno è cambiato: è quello che arriva ai valori di tutti</summary>
   /// <param name="tabelle">Quello che diventa ogni tono del rosso, del verde e del blu</param>
   public double[] Dopo(IReadOnlyList<byte[]> tabelle)
   {
      double[] insieme = new double[ToniCanale.Toni];
      for (int c = 0; c < Canali.Length; c++)
      {
         byte[] tabella = tabelle[c];
         for (int v = 0; v < tabella.Length; v++)
         {
            insieme[tabella[v]] += Canali[c][v];
         }
      }

      return insieme;
   }
}
