namespace ARPhoto.Enums;

/// <summary>Quanto in basso un livello buca quelli sotto di lui</summary>
public enum Foratura
{
   Nessuna,

   /// <summary>Fino a quello che c'è sotto il gruppo, o il gruppo di ritaglio, in cui sta il livello</summary>
   Superficiale,

   /// <summary>Fino allo Sfondo o, se non c'è, alla trasparenza</summary>
   Profonda
}
