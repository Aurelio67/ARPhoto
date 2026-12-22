namespace ARPhoto.Enums;

/// <summary>Risposta alla domanda sulle modifiche non salvate quando si chiude un documento o l'app</summary>
public enum RispostaChiusura
{
   /// <summary>Salvare il documento, poi chiuderlo</summary>
   Salva,

   /// <summary>Chiudere il documento perdendo le modifiche</summary>
   NonSalvare,

   /// <summary>Chiudere questo e gli altri documenti ancora da chiudere senza salvare nessuno</summary>
   NonSalvareNessuno,

   /// <summary>Non chiudere niente</summary>
   Annulla
}
