namespace ARPhoto.Enums;

/// <summary>La forma con cui una sfumatura si stende</summary>
public enum StileSfumatura
{
   Lineare,

   /// <summary>In cerchio, dal centro verso fuori</summary>
   Radiale,

   /// <summary>In senso orario intorno al centro</summary>
   Angolo,

   /// <summary>Lineare, uguale dai due lati del centro</summary>
   Riflessa,

   Rombo,

   /// <summary>Solo per una traccia: segue la sua larghezza, da fuori a dentro</summary>
   EsplosioneForma
}
