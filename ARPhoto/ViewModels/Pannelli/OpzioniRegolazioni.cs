using ARPhoto.Modello;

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

   /// <summary>Con i livelli tonali: muovendo il nero o il bianco si vedono i punti tagliati, senza tenere Alt</summary>
   public bool MostraTaglio { get; set; }

   /// <summary>Come si scelgono i valori automatici dei livelli tonali, e dove portano i contagocce</summary>
   public OpzioniToni Toni { get; set; } = new();

   /// <summary>I valori dei livelli tonali salvati dall'utente</summary>
   public List<PredefinitoToni> PredefinitiToni { get; set; } = [];

   /// <summary>Il pannello mostra un elenco con i nomi per intero, invece della griglia</summary>
   public bool InElenco { get; set; }
}
