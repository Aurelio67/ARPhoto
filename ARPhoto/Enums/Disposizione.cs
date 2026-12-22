namespace ARPhoto.Enums;

/// <summary>Dove vanno i livelli con Livello › Disponi</summary>
public enum Disposizione
{
   /// <summary>In cima alla pila</summary>
   PrimoPiano,

   /// <summary>Sopra il livello che sta subito sopra</summary>
   Avanti,

   /// <summary>Sotto il livello che sta subito sotto</summary>
   Indietro,

   /// <summary>In fondo alla pila, sopra lo Sfondo</summary>
   InFondo,

   /// <summary>I livelli si scambiano i posti: il più alto diventa il più basso</summary>
   Inverti
}
