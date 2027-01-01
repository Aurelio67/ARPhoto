namespace ARPhoto.Enums;

/// <summary>Che cosa fa una trasformazione OpenColorIO</summary>
public enum TipoTrasformazione
{
   /// <summary>Porta i colori da uno spazio a un altro</summary>
   Spazi,

   /// <summary>Fa vedere uno spazio come lo mostra uno schermo</summary>
   Schermo,

   /// <summary>Pendenza, somma, potenza e saturazione</summary>
   Cdl,

   /// <summary>Una trasformazione che la configurazione ha già pronta, con un nome</summary>
   Nominata
}
