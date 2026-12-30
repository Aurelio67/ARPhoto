namespace ARPhoto.Enums;

/// <summary>Che cosa fa il mouse sul quadro con Tonalità/saturazione</summary>
public enum StrumentoTinte
{
   Nessuno,

   /// <summary>Trascinando a destra o a sinistra cambia la saturazione della fascia del punto premuto; con Ctrl la tonalità</summary>
   SullImmagine,

   /// <summary>La fascia si sposta sulla tinta del punto premuto</summary>
   Scegli,

   /// <summary>La fascia si allarga fino a quella tinta</summary>
   Aggiungi,

   /// <summary>La fascia si stringe e lascia fuori quella tinta</summary>
   Togli
}
