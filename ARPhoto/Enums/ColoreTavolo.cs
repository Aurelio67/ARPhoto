namespace ARPhoto.Enums;

/// <summary>Colore del tavolo attorno all'immagine; ogni modo schermo ha il suo (tasto destro sul tavolo)</summary>
public enum ColoreTavolo
{
   /// <summary>Quello del tema nei modi con i menu, nero a schermo intero</summary>
   Predefinito,
   Nero,
   GrigioScuro,
   GrigioMedio,
   GrigioChiaro,

   /// <summary>Colore scelto con "Scegli colore personale…", ricordato per ogni modo</summary>
   Personale
}
