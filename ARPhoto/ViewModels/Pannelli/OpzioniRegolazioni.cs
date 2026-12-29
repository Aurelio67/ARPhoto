namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Come nascono i livelli di regolazione e come si vede il pannello Regolazioni; si salvano nelle impostazioni</summary>
public sealed class OpzioniRegolazioni
{
   /// <summary>Una regolazione nasce con una maschera bianca, pronta da dipingere</summary>
   public bool Maschera { get; set; } = true;

   /// <summary>Una regolazione nasce ritagliata: cambia solo il livello che ha sotto</summary>
   public bool Ritaglia { get; set; }

   /// <summary>Aggiungendo o aprendo una regolazione si scrive subito nel suo primo campo</summary>
   public bool SelezionaParametro { get; set; } = true;

   /// <summary>Il pannello mostra un elenco con i nomi per intero, invece della griglia</summary>
   public bool InElenco { get; set; }
}
