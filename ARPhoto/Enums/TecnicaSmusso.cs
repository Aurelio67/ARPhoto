namespace ARPhoto.Enums;

/// <summary>Come il rilievo segue il bordo del livello</summary>
public enum TecnicaSmusso
{
   /// <summary>Sfumato: gli spigoli si arrotondano e i dettagli si perdono</summary>
   Morbida,

   /// <summary>Misurato dal bordo, con gli spigoli netti</summary>
   ScalpelloNetto,

   /// <summary>Misurato dal bordo, con i pixel semitrasparenti ammorbiditi</summary>
   ScalpelloMorbido
}
