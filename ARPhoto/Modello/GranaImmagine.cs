using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Grana: dà all'immagine i punti di una pellicola. Sono grigi, si sommano ai colori e sono gli stessi finché non cambia il <paramref name="Seme"/>: sul quadro, nei file salvati e in ogni ridisegno.
/// Nero e bianco pieni restano puliti. I conti sono in <see cref="ProgrammaGrana"/>, il disegno dei punti in <see cref="TesseraGrana"/>
/// </summary>
/// <param name="Quantita">Quanto si vede</param>
/// <param name="Dimensione">Quanto sono grandi i punti; conta anche quanto è grande l'immagine, così una foto grande e la sua copia ridotta si somigliano</param>
/// <param name="Ruvidita">A zero i punti sono fitti e regolari, al massimo formano macchie irregolari</param>
/// <param name="Seme">Quale disegno: due livelli con lo stesso numero hanno gli stessi punti</param>
public sealed record GranaImmagine(int Quantita = 0, int Dimensione = GranaImmagine.DimensioneIniziale, int Ruvidita = GranaImmagine.RuviditaIniziale, int Seme = 1) : RegolazioneLivello
{
   /// <summary>Fin dove arriva ognuno dei tre valori; partono da zero</summary>
   public const int Massimo = 100;

   public const int DimensioneIniziale = 25, RuviditaIniziale = 50;

   /// <summary>I disegni fra cui scegliere vanno da 1 a questo</summary>
   public const int SemeMassimo = 65535;

   private static readonly byte[] _uguali = [.. Enumerable.Range(0, 256).Select(v => (byte)v)];
   private static readonly byte[] _piena = [.. Enumerable.Repeat(byte.MaxValue, 256)];

   /// <summary>Valori pronti, con la chiave del loro nome</summary>
   public static IReadOnlyList<(string Chiave, GranaImmagine Valori)> Predefiniti { get; } =
   [
      ("fasce", new(6, 0, 50)),
      ("appena", new(10, 20, 40)),
      ("fine", new(18, 15, 35)),
      ("media", new(28, 30, 50)),
      ("sensibile", new(40, 40, 55)),
      ("spinta", new(65, 55, 65)),
      ("biancoENero", new(38, 35, 70)),
      ("morbida", new(30, 70, 100)),
      ("grossa", new(45, 100, 80)),
      ("consumata", new(80, 80, 95))
   ];

   public static GranaImmagine Neutri { get; } = new();

   /// <summary>I valori di partenza con un disegno a caso: due livelli nuovi non hanno gli stessi punti</summary>
   public static GranaImmagine Nuova() => Neutri.ConAltroDisegno();

   /// <summary>Quanto è grande l'immagine intera. La mette <see cref="Fusione"/> quando compone, perché una miniatura abbia gli stessi punti in piccolo: nel documento non c'è mai</summary>
   internal SKSizeI? Misura { get; init; }

   public override bool Neutra => Quantita == 0;

   //Il disegno non è un valore da riportare com'era: tornando a dare grana i punti sono quelli di prima
   public override RegolazioneLivello Ripristinata => Neutri with { Seme = Seme };

   public GranaImmagine NeiLimiti() => this with
   {
      Quantita = Math.Clamp(Quantita, 0, Massimo), Dimensione = Math.Clamp(Dimensione, 0, Massimo), Ruvidita = Math.Clamp(Ruvidita, 0, Massimo), Seme = Math.Clamp(Seme, 1, SemeMassimo)
   };

   /// <summary>La stessa grana con i punti in altri posti</summary>
   public GranaImmagine ConAltroDisegno()
   {
      //Uno qualunque degli altri
      int altro = Random.Shared.Next(1, SemeMassimo);
      return this with { Seme = altro < Seme ? altro : altro + 1 };
   }

   //Un colore da solo non è in nessun posto: senza un'immagine resta com'è
   public override SKColorFilter Filtro() => SKColorFilter.CreateTable(_piena, _uguali, _uguali, _uguali);

   public override SKShader Applica(SKShader colori, SKRect quadro) => Neutra || quadro.IsEmpty ? base.Applica(colori, quadro) : ProgrammaGrana.Applica(NeiLimiti(), colori, quadro);
}
