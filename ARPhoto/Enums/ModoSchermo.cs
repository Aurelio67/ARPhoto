namespace ARPhoto.Enums;

/// <summary>Quanto spazio prende l'immagine sullo schermo (Vista › Modo schermo, tasto F)</summary>
public enum ModoSchermo
{
   /// <summary>Finestra normale con menu, barre e pannelli</summary>
   Standard,

   /// <summary>Finestra a tutto schermo (copre anche la barra di Windows) con menu, barre e pannelli</summary>
   InteroConMenu,

   /// <summary>Solo l'immagine su fondo uniforme: niente menu, barre né pannelli</summary>
   Intero
}
