namespace ARPhoto.Enums;

/// <summary>Come i colori di un livello si mescolano con quelli sotto, nell'ordine dell'elenco (sei gruppi)</summary>
public enum MetodoFusione
{
   Normale,
   Dissolvi,

   //Scuriscono
   Scurisci,
   Moltiplica,
   ColoreBrucia,
   LineareBrucia,
   ColorePiuScuro,

   //Schiariscono
   Schiarisci,
   Scolora,
   ColoreScherma,
   LineareScherma,
   ColorePiuChiaro,

   //Contrasto
   Sovrapponi,
   LuceSoffusa,
   LuceIntensa,
   LuceVivida,
   LuceLineare,
   LucePuntiforme,
   MiscelaDura,

   //Confronto
   Differenza,
   Esclusione,
   Sottrai,
   Dividi,

   //Componenti del colore
   Tonalita,
   Saturazione,
   Colore,
   Luminosita,

   /// <summary>Solo per i gruppi: i livelli che contengono si mescolano direttamente con quelli sotto, come se il gruppo non ci fosse</summary>
   Attraversa
}
