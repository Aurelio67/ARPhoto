namespace ARPhoto.Enums;

/// <summary>Che cosa sembra il contenuto di un livello, guardando solo i suoi pixel</summary>
public enum FormaContenuto
{
   /// <summary>Niente da descrivere: il livello è vuoto</summary>
   Nessuna,

   /// <summary>Una tinta sola su tutto il quadro</summary>
   Riempimento,

   /// <summary>Il colore cambia poco per volta</summary>
   Gradiente,
   Rettangolo,
   Quadrato,
   Cerchio,
   Ovale,
   Triangolo,

   /// <summary>Una linea sottile</summary>
   Tratto,

   /// <summary>Una forma piena solo sul bordo: cornice, anello</summary>
   Contorno,

   /// <summary>Quasi tutto semitrasparente: ombre, bagliori, pennellate morbide</summary>
   Alone,

   /// <summary>Pochi colori e nessuna forma semplice</summary>
   Disegno,

   /// <summary>Molti colori: una fotografia o simile</summary>
   Immagine,

   /// <summary>Come Immagine, ma senza colori</summary>
   ImmagineBiancoNero,

   /// <summary>Come Immagine, ma non rettangolare: un soggetto staccato dal suo sfondo</summary>
   ImmagineScontornata
}
