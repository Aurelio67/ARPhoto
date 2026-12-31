using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Colore e vividezza: in un livello solo la <paramref name="Temperatura"/> (sotto zero più fredda, sopra più calda) e la <paramref name="Tinta"/> (verso il verde o verso il magenta) della luce,
/// la <paramref name="Vividezza"/>, che lavora soprattutto sui colori spenti, e la <paramref name="Saturazione"/>, che li accende o spegne tutti nello stesso modo.
/// I conti sono in <see cref="ProgrammaColore"/>, sulla luce della scena; con il modo precedente gli ultimi due sono quelli di <see cref="VividezzaColori"/>
/// </summary>
public sealed record ColoreVividezza(int Temperatura = 0, int Tinta = 0, int Vividezza = 0, int Saturazione = 0, bool ModoPrecedente = false) : RegolazioneLivello
{
   /// <summary>Fin dove arriva ogni valore, verso il basso e verso l'alto</summary>
   public const int Massimo = 100;

   //Un punto più scuro di così non dice di che colore è la luce
   private const int TroppoScuro = 4;

   private static readonly byte[] _uguali = [.. Enumerable.Range(0, 256).Select(v => (byte)v)];
   private static readonly byte[] _piena = [.. Enumerable.Repeat(byte.MaxValue, 256)];

   /// <summary>Valori pronti, con la chiave del loro nome</summary>
   public static IReadOnlyList<(string Chiave, ColoreVividezza Valori)> Predefiniti { get; } =
   [
      ("tramonto", new(38, 8, 22)),
      ("mattino", new(16, 2, 12)),
      ("lampadina", new(-42, -4)),
      ("neon", new(6, 24)),
      ("ombra", new(26, 4, 8)),
      ("notte", new(-38, 4, -10, -8)),
      ("vivaci", new(0, 0, 45, 5)),
      ("natura", new(4, -6, 35)),
      ("ritratto", new(8, 3, 14, -4)),
      ("pastello", new(6, 4, -18, -22)),
      ("sbiadito", new(10, -2, -30, -25))
   ];

   public static ColoreVividezza Neutri { get; } = new();

   public override bool Neutra => (Temperatura, Tinta, Vividezza, Saturazione) == (0, 0, 0, 0);

   /// <summary>Il modo di fare i conti è una scelta, non un valore: resta</summary>
   public override RegolazioneLivello Ripristinata => new ColoreVividezza(ModoPrecedente: ModoPrecedente);

   public ColoreVividezza NeiLimiti() => new(Intero(Temperatura), Intero(Tinta), Intero(Vividezza), Intero(Saturazione), ModoPrecedente);

   private static int Intero(int valore) => Math.Clamp(valore, -Massimo, Massimo);

   public override SKColorFilter Filtro()
   {
      ColoreVividezza valori = NeiLimiti();
      if (valori.Neutra)
      {
         return SKColorFilter.CreateTable(_piena, _uguali, _uguali, _uguali);
      }

      if (!valori.ModoPrecedente)
      {
         return ProgrammaColore.Filtro(valori);
      }

      //Prima il colore della luce, con i conti di sempre, poi vividezza e saturazione di una volta
      VividezzaColori prima = valori.InVividezza();
      ColoreVividezza luce = valori with { Vividezza = 0, Saturazione = 0 };
      if (prima.Neutra || luce.Neutra)
      {
         return prima.Neutra ? ProgrammaColore.Filtro(luce) : prima.Filtro();
      }

      using SKColorFilter dentro = ProgrammaColore.Filtro(luce), fuori = prima.Filtro();
      return SKColorFilter.CreateCompose(fuori, dentro);
   }

   #region La Vividezza di prima

   /// <summary>Quello che resta passando alla sola Vividezza: temperatura e tinta non ci sono</summary>
   public VividezzaColori InVividezza() => new VividezzaColori(Vividezza, Saturazione).NeiLimiti();

   /// <summary>Una Vividezza com'è: con il modo precedente l'immagine non cambia</summary>
   public static ColoreVividezza Da(VividezzaColori valori, bool modoPrecedente) => new ColoreVividezza(Vividezza: valori.Vividezza, Saturazione: valori.Saturazione, ModoPrecedente: modoPrecedente).NeiLimiti();

   #endregion

   #region Il bianco

   /// <summary>Temperatura e tinta che rendono grigio quel colore, o ci arrivano più vicino che possono; il resto non cambia. null se è troppo scuro per dirlo</summary>
   public ColoreVividezza? ConBianco(SKColor colore) =>
      Math.Max(colore.Red, Math.Max(colore.Green, colore.Blue)) < TroppoScuro ? null : ConBianco(colore, 1);

   /// <param name="quanto">Quanta parte del cammino fare, da 0 (niente) a 1 (fino al grigio)</param>
   private ColoreVividezza ConBianco(SKColor colore, double quanto)
   {
      (double temperatura, double tinta) = ProgrammaColore.PerGrigio(colore);
      return (this with { Temperatura = Tondo(temperatura * quanto), Tinta = Tondo(tinta * quanto) }).NeiLimiti();

      static int Tondo(double v) => (int)Math.Round(v, MidpointRounding.AwayFromZero);
   }

   /// <summary>
   /// Toglie gran parte della dominante che c'è nei colori quasi grigi e porta la vividezza verso un'intensità giusta; la saturazione torna a zero. Un tramonto resta caldo: la dominante non se ne va
   /// tutta, e più è forte meno è un difetto
   /// </summary>
   /// <param name="grigi">Il colore medio dei punti quasi grigi, dalle ombre alle luci; null dove non ce ne sono</param>
   /// <param name="intensita">Quanto pesano i punti di ogni intensità di colore, da 0 (grigio) a 255 (pieno)</param>
   public static ColoreVividezza Automatica(IReadOnlyList<SKColor?> grigi, IReadOnlyList<double> intensita, ColoreVividezza adesso)
   {
      const double Quanto = 0.75;
      const int Lontano = 30;
      ColoreVividezza nuova = new(Vividezza: VividezzaColori.Automatica(intensita).Vividezza, ModoPrecedente: adesso.ModoPrecedente);
      ColoreVividezza[] bianchi = [.. grigi.OfType<SKColor>().Select(g => nuova.ConBianco(g)).OfType<ColoreVividezza>()];
      if (bianchi.Length == 0)
      {
         return nuova;
      }

      return nuova with { Temperatura = Verso(bianchi.Average(b => b.Temperatura)), Tinta = Verso(bianchi.Average(b => b.Tinta)) };

      //Vicino a zero quasi tutto, lontano sempre meno: oltre "Lontano" non arriva
      static int Verso(double v) => (int)Math.Round(Lontano * Math.Tanh(v * Quanto / Lontano), MidpointRounding.AwayFromZero);
   }

   #endregion
}
