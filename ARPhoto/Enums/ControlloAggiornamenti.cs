namespace ARPhoto.Enums;

/// <summary>Cosa fa ARPhoto all'avvio quando c'è una versione nuova</summary>
public enum ControlloAggiornamenti
{
   /// <summary>La scarica in sottofondo e avvisa quando è pronta</summary>
   Scarica,

   /// <summary>Avvisa soltanto: si scarica dalla finestra Aggiornamenti</summary>
   Avvisa,

   /// <summary>Nessun controllo all'avvio, solo da Aiuto › Aggiornamenti</summary>
   Mai
}
