namespace ARPhoto.Enums;

/// <summary>Cosa non si può cambiare di un livello. I valori sono gli stessi che il PSD usa nel blocco "lspf", tranne <see cref="Tutto"/></summary>
[Flags]
public enum BlocchiLivello
{
   Nessuno = 0,

   /// <summary>Le parti trasparenti restano trasparenti: si dipinge solo dove c'è già qualcosa</summary>
   Trasparenza = 1,

   /// <summary>I pixel non si toccano (comprende la trasparenza)</summary>
   Immagine = 2,

   /// <summary>Il livello non si sposta e non si trasforma</summary>
   Posizione = 4,

   /// <summary>Spostandolo, il livello non entra e non esce da solo da tavole da disegno e cornici</summary>
   Annidamento = 8,

   /// <summary>Tutti insieme, e in più il livello non si elimina e non cambia opacità, riempimento, metodo, stile e maschere. Gli altri blocchi restano ricordati</summary>
   Tutto = 16
}
