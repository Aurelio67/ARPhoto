namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Come si vede il grafico delle curve nelle Proprietà; si salva nelle impostazioni</summary>
public sealed class OpzioniCurve
{
   /// <summary>I valori sono la percentuale d'inchiostro, dal bianco al nero, invece della luce da 0 a 255</summary>
   public bool Inchiostro { get; set; }

   /// <summary>La griglia divide la scala in dieci parti, invece che in quattro</summary>
   public bool GrigliaFitta { get; set; }

   /// <summary>Con tutti i canali insieme si vedono anche le curve di ogni canale</summary>
   public bool AltriCanali { get; set; } = true;

   public bool Istogramma { get; set; } = true;

   /// <summary>La diagonale: dov'era la curva all'inizio</summary>
   public bool Diagonale { get; set; } = true;

   /// <summary>Mentre si muove un punto due linee lo portano fino alle scale</summary>
   public bool Incrocio { get; set; } = true;

   /// <summary>Lo sfondo del grafico prende il colore del canale</summary>
   public bool SfondoCanale { get; set; } = true;

   /// <summary>Selezionando delle curve si accende subito lo strumento che le regola sull'immagine</summary>
   public bool SubitoSullImmagine { get; set; }
}
