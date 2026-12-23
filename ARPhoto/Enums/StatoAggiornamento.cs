namespace ARPhoto.Enums;

/// <summary>A che punto è l'aggiornamento di ARPhoto</summary>
public enum StatoAggiornamento
{
   /// <summary>Non si è ancora controllato</summary>
   Fermo,

   Controllo,

   /// <summary>La versione in uso è l'ultima</summary>
   Aggiornato,

   /// <summary>C'è una versione nuova, da scaricare</summary>
   Disponibile,

   Scaricamento,

   /// <summary>Scaricata e controllata: manca solo l'installazione</summary>
   Pronto,

   Errore
}
