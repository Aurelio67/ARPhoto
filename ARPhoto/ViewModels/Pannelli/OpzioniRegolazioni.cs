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

   /// <summary>Con i livelli tonali e le curve: muovendo il nero o il bianco si vedono i punti tagliati, senza tenere Alt</summary>
   public bool MostraTaglio { get; set; }

   /// <summary>Come si scelgono i valori automatici dei livelli tonali e delle curve, e dove portano i contagocce</summary>
   public OpzioniToni Toni { get; set; } = new();

   /// <summary>I valori dei livelli tonali salvati dall'utente</summary>
   public List<PredefinitoToni> PredefinitiToni { get; set; } = [];

   /// <summary>Come si vede il grafico delle curve</summary>
   public OpzioniCurve Curve { get; set; } = new();

   /// <summary>Le curve salvate dall'utente</summary>
   public List<PredefinitoCurve> PredefinitiCurve { get; set; } = [];

   /// <summary>I valori dell'esposizione salvati dall'utente</summary>
   public List<PredefinitoEsposizione> PredefinitiEsposizione { get; set; } = [];

   /// <summary>I valori di Tonalità/saturazione salvati dall'utente</summary>
   public List<PredefinitoTonalita> PredefinitiTonalita { get; set; } = [];

   /// <summary>I valori di Bilanciamento colore salvati dall'utente</summary>
   public List<PredefinitoBilanciamento> PredefinitiBilanciamento { get; set; } = [];

   /// <summary>I valori di Bianco e nero salvati dall'utente</summary>
   public List<PredefinitoBiancoENero> PredefinitiBiancoENero { get; set; } = [];

   /// <summary>I filtri fotografici salvati dall'utente</summary>
   public List<PredefinitoFiltro> PredefinitiFiltro { get; set; } = [];

   /// <summary>I valori del Miscelatore canale salvati dall'utente</summary>
   public List<PredefinitoMiscela> PredefinitiMiscela { get; set; } = [];

   /// <summary>Le tabelle di Ricerca colore salvate dall'utente. Si cambiano con <see cref="Servizi.ArchivioTabelle.Aggiorna"/></summary>
   public List<PredefinitoRicerca> PredefinitiRicerca { get; set; } = [];

   /// <summary>I valori di Colore selettivo salvati dall'utente</summary>
   public List<PredefinitoSelettivo> PredefinitiSelettivo { get; set; } = [];

   /// <summary>I valori di Colore e vividezza salvati dall'utente</summary>
   public List<PredefinitoColore> PredefinitiColore { get; set; } = [];

   /// <summary>I valori di Chiarezza e rimozione foschia salvati dall'utente</summary>
   public List<PredefinitoChiarezza> PredefinitiChiarezza { get; set; } = [];

   /// <summary>I valori di Grana salvati dall'utente</summary>
   public List<PredefinitoGrana> PredefinitiGrana { get; set; } = [];

   /// <summary>Le trasformazioni OpenColorIO salvate dall'utente</summary>
   public List<PredefinitoOcio> PredefinitiOcio { get; set; } = [];

   /// <summary>I file di configurazione OpenColorIO usati per ultimi</summary>
   public List<string> ConfigurazioniOcio { get; set; } = [];

   /// <summary>La configurazione delle trasformazioni OpenColorIO nuove: il nome di una inclusa o un file; null = quella di partenza</summary>
   public string? ConfigurazioneOcio { get; set; }

   /// <summary>Selezionando un Bianco e nero si accende subito lo strumento che lo regola sull'immagine</summary>
   public bool BiancoENeroSullImmagine { get; set; }

   /// <summary>Selezionando una Tonalità/saturazione si accende subito lo strumento che la regola sull'immagine</summary>
   public bool TonalitaSullImmagine { get; set; }

   /// <summary>Selezionando un Colore selettivo si accende subito lo strumento che trova i colori sull'immagine</summary>
   public bool SelettivoSullImmagine { get; set; }

   /// <summary>Il pannello mostra un elenco con i nomi per intero, invece della griglia</summary>
   public bool InElenco { get; set; }
}
