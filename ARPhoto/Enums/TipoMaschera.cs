namespace ARPhoto.Enums;

/// <summary>Come nasce una maschera di livello</summary>
public enum TipoMaschera
{
   /// <summary>Tutta bianca: il livello si vede come prima</summary>
   MostraTutto,

   /// <summary>Tutta nera: il livello non si vede</summary>
   NascondiTutto,

   /// <summary>La trasparenza del livello passa nella maschera, e i suoi pixel diventano pieni</summary>
   DaTrasparenza
}
