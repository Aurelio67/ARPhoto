namespace ARPhoto.Enums;

/// <summary>Cosa fa Unisci sotto (Ctrl+E) con i livelli selezionati</summary>
public enum TipoUnione
{
   /// <summary>Niente da unire: la voce è spenta</summary>
   Nessuna,

   /// <summary>Il livello selezionato entra in quello sotto</summary>
   Sotto,

   /// <summary>I livelli selezionati diventano uno</summary>
   Livelli,

   /// <summary>Il fondo selezionato assorbe i livelli ritagliati su di lui</summary>
   Ritaglio,

   /// <summary>Il gruppo selezionato diventa un livello con quello che contiene</summary>
   Gruppo
}
