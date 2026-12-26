namespace ARPhoto.Enums;

/// <summary>Da che parte del bordo del livello sta il rilievo</summary>
public enum StileSmusso
{
   /// <summary>Fuori dai suoi pixel</summary>
   Esterno,

   /// <summary>Sui suoi pixel</summary>
   Interno,

   /// <summary>Metà fuori e metà dentro: il livello sporge da quello che ha sotto</summary>
   Rilievo,

   /// <summary>Metà fuori e metà dentro, con la parte fuori al contrario: il bordo è premuto dentro quello che c'è sotto</summary>
   Cuscinetto,

   /// <summary>Solo sulla traccia del livello, dalla parte del bordo in cui sta lei: senza una traccia non si vede</summary>
   Traccia
}
