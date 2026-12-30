namespace ARPhoto.Enums;

/// <summary>Come si scelgono i valori automatici dei livelli tonali</summary>
public enum AlgoritmoToni
{
   /// <summary>Lo stesso taglio per i tre canali: i colori non cambiano</summary>
   Monocromatico,

   /// <summary>Ogni canale ha il suo taglio: più contrasto, ma i colori possono cambiare</summary>
   PerCanale,

   /// <summary>Il colore medio dei punti più scuri diventa le ombre, quello dei più chiari le luci</summary>
   ScuriChiari,

   /// <summary>Guarda anche quanto l'immagine è chiara, e regola i mezzi toni</summary>
   LuminositaContrasto
}
