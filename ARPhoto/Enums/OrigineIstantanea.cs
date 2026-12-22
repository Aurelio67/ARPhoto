namespace ARPhoto.Enums;

/// <summary>Cosa prende una nuova istantanea della cronologia (finestra Nuova istantanea, campo "Da")</summary>
public enum OrigineIstantanea
{
   /// <summary>Tutti i livelli così come sono</summary>
   DocumentoIntero,

   /// <summary>Un solo livello con i livelli visibili uniti</summary>
   LivelliUniti,

   /// <summary>Solo il livello attivo</summary>
   LivelloAttivo
}
