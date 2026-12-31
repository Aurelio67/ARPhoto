using System.Text.Json;
using System.Text.Json.Serialization;
using ARPhoto.Enums;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Servizi;

/// <summary>Preferenze dell'utente che restano fra una sessione e l'altra</summary>
public sealed class Impostazioni
{
   /// <summary>Codice della lingua dell'interfaccia; vuoto = lingua di Windows</summary>
   public string Lingua { get; set; } = string.Empty;

   public bool TemaScuro { get; set; } = true;

   /// <summary>Modo schermo dell'ultima sessione (Standard, InteroConMenu, Intero)</summary>
   public string ModoSchermo { get; set; } = "Standard";

   /// <summary>Colore del tavolo per ogni modo schermo (Predefinito, Nero, GrigioScuro, GrigioMedio, GrigioChiaro, Personale)</summary>
   public Dictionary<string, string> ColoriTavolo { get; set; } = [];

   /// <summary>Colore personale del tavolo per ogni modo schermo, in esadecimale (#RRGGBB)</summary>
   public Dictionary<string, string> ColoriTavoloPersonali { get; set; } = [];

   /// <summary>Cartella da cui riparte la finestra Apri</summary>
   public string? UltimaCartella { get; set; }

   /// <summary>Ultime opzioni scelte per ogni formato di Salva con nome (formato → chiave dell'opzione → valore)</summary>
   public Dictionary<FormatoSalvataggio, Dictionary<string, string>> OpzioniFormati { get; set; } = [];

   /// <summary>Formato dell'ultimo documento creato: la finestra Nuovo riparte da qui</summary>
   public FormatoDocumento? UltimoNuovo { get; set; }

   /// <summary>Formati dei documenti creati di recente, dal più recente (finestra Nuovo › Recenti)</summary>
   public List<FormatoDocumento> FormatiRecenti { get; set; } = [];

   /// <summary>Predefiniti salvati dall'utente nella finestra Nuovo</summary>
   public List<FormatoDocumento> PredefinitiPersonali { get; set; } = [];

   /// <summary>Formati segnati con la stella nella finestra Nuovo (con il nome della scheda)</summary>
   public List<FormatoDocumento> PreferitiNuovo { get; set; } = [];

   /// <summary>Opzioni della cronologia dei documenti (Opzioni cronologia, numero di stati, memoria)</summary>
   public OpzioniCronologia Cronologia { get; set; } = new();

   /// <summary>Miniature del pannello Livelli (Opzioni pannello)</summary>
   public OpzioniPannelloLivelli PannelloLivelli { get; set; } = new();

   /// <summary>Come nascono i livelli di regolazione e il loro pannello</summary>
   public OpzioniRegolazioni Regolazioni { get; set; } = new();

   /// <summary>Le ultime scelte di Pulizia livelli</summary>
   public OpzioniPulizia PuliziaLivelli { get; set; } = new();

   /// <summary>I valori con cui nasce una Sovrapposizione colore (Imposta come predefinito); null = quelli dell'app</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public ValoriSovrapposizioneColore? SovrapposizioneColore { get; set; }

   /// <summary>I valori con cui nasce una Traccia (Imposta come predefinito); null = quelli dell'app</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public ValoriTraccia? Traccia { get; set; }

   /// <summary>I valori con cui nasce un'Ombra esterna (Imposta come predefinito); null = quelli dell'app</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public ValoriOmbra? OmbraEsterna { get; set; }

   /// <summary>I valori con cui nasce un'Ombra interna (Imposta come predefinito); null = quelli dell'app</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public ValoriOmbra? OmbraInterna { get; set; }

   /// <summary>I valori con cui nasce un Bagliore esterno (Imposta come predefinito); null = quelli dell'app</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public ValoriBagliore? BaglioreEsterno { get; set; }

   /// <summary>I valori con cui nasce un Bagliore interno (Imposta come predefinito); null = quelli dell'app</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public ValoriBagliore? BaglioreInterno { get; set; }

   /// <summary>I valori con cui nasce una Finitura lucida (Imposta come predefinito); null = quelli dell'app</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public ValoriFinitura? Finitura { get; set; }

   /// <summary>I valori con cui nasce uno Smusso (Imposta come predefinito); null = quelli dell'app</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public ValoriSmusso? Smusso { get; set; }

   /// <summary>L'elenco dei contorni, se l'utente l'ha cambiato; null = quelli inclusi</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public List<Contorno>? Contorni { get; set; }

   /// <summary>Come si vede l'elenco dei contorni</summary>
   public VistaContorni VistaContorni { get; set; }

   /// <summary>I valori con cui nasce una Sovrapposizione sfumatura (Imposta come predefinito); null = quelli dell'app</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public ValoriSovrapposizioneSfumatura? SovrapposizioneSfumatura { get; set; }

   /// <summary>L'ultima sfumatura confermata per un livello di riempimento: da lì parte il prossimo</summary>
   public StesuraSfumatura? RiempimentoSfumatura { get; set; }

   /// <summary>L'ultimo pattern confermato per un livello di riempimento: da lì parte il prossimo. Si cambia con <see cref="ArchivioPattern.Aggiorna"/></summary>
   public StesuraPattern? RiempimentoPattern { get; set; }

   /// <summary>I gruppi di sfumature, se l'utente li ha cambiati; null = quelli inclusi</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public List<GruppoGradienti>? Sfumature { get; set; }

   /// <summary>Come si vede l'elenco delle sfumature</summary>
   public VistaContorni VistaSfumature { get; set; }

   /// <summary>I valori con cui nasce una Sovrapposizione pattern (Imposta come predefinito); null = quelli dell'app</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public ValoriSovrapposizionePattern? SovrapposizionePattern { get; set; }

   /// <summary>I gruppi di pattern, se l'utente li ha cambiati; null = quelli inclusi. I disegni stanno in <see cref="ArchivioPattern"/></summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public List<GruppoPattern>? Pattern { get; set; }

   /// <summary>Come si vede l'elenco dei pattern</summary>
   public VistaContorni VistaPattern { get; set; }

   /// <summary>I gruppi di stili, se l'utente li ha cambiati; null = quelli inclusi</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public List<GruppoStili>? Stili { get; set; }

   /// <summary>Gli ultimi stili usati, dal più recente</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public List<StilePronto>? StiliRecenti { get; set; }

   /// <summary>Come si vede l'elenco degli stili</summary>
   public VistaContorni VistaStili { get; set; } = VistaContorni.MiniatureGrandi;

   /// <summary>Le scelte della finestra Nuovo stile: con gli effetti del livello, con le sue opzioni di fusione</summary>
   public bool NuovoStileConEffetti { get; set; } = true;

   public bool NuovoStileConOpzioni { get; set; } = true;

   /// <summary>Nell'elenco degli stili si vedono il campo per cercare e gli ultimi usati</summary>
   public bool RicercaStili { get; set; } = true;

   public bool RecentiStili { get; set; } = true;

   /// <summary>Passando sopra uno stile si vede il risultato sul quadro</summary>
   public bool AnteprimaStili { get; set; } = true;

   /// <summary>Gli ultimi colori scelti per gli effetti, dal più recente (#RRGGBB)</summary>
   public List<string> ColoriRecenti { get; set; } = [];

   /// <summary>Le righe dell'elenco della finestra Stile livello, con le copie; null = una per effetto</summary>
   public List<TipoEffetto>? ElencoEffetti { get; set; }

   /// <summary>Che cosa fare all'avvio se c'è una versione nuova di ARPhoto</summary>
   public ControlloAggiornamenti Aggiornamenti { get; set; } = ControlloAggiornamenti.Scarica;

   /// <summary>Versione che l'utente non vuole (o che non si è installata): all'avvio non si propone</summary>
   public string? VersioneSaltata { get; set; }

   /// <summary>File aperti di recente, dal più recente (File › Apri recenti, Home): vedi FileRecentiService</summary>
   public List<FileRecente> Recenti { get; set; } = [];

   /// <summary>Elenco dei recenti delle prime versioni (solo i percorsi): letto una volta e passato in Recenti</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public List<string>? FileRecenti { get; set; }
}

/// <summary>I valori di una Sovrapposizione colore, come si salvano nelle impostazioni</summary>
public sealed class ValoriSovrapposizioneColore
{
   public MetodoFusione Metodo { get; set; }

   /// <summary>#RRGGBB</summary>
   public string Colore { get; set; } = string.Empty;

   /// <summary>Da 0 a 100</summary>
   public int Opacita { get; set; } = 100;
}

/// <summary>I valori di una Sovrapposizione sfumatura, come si salvano nelle impostazioni</summary>
public sealed class ValoriSovrapposizioneSfumatura
{
   public MetodoFusione Metodo { get; set; }

   /// <summary>Da 0 a 100</summary>
   public int Opacita { get; set; } = 100;

   public StesuraSfumatura? Stesura { get; set; }
}

/// <summary>I valori di una Sovrapposizione pattern, come si salvano nelle impostazioni</summary>
public sealed class ValoriSovrapposizionePattern
{
   public MetodoFusione Metodo { get; set; }

   /// <summary>Da 0 a 100</summary>
   public int Opacita { get; set; } = 100;

   public StesuraPattern? Stesura { get; set; }
}

/// <summary>I valori di una Traccia, come si salvano nelle impostazioni</summary>
public sealed class ValoriTraccia
{
   /// <summary>In pixel</summary>
   public int Dimensione { get; set; } = 3;

   public PosizioneTraccia Posizione { get; set; }

   public MetodoFusione Metodo { get; set; }

   public bool Sovrastampa { get; set; }

   public RiempimentoTraccia Riempimento { get; set; }

   /// <summary>Null = quella di partenza</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public StesuraSfumatura? Stesura { get; set; }

   /// <summary>Null = quello di partenza</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public StesuraPattern? Disegno { get; set; }

   /// <summary>#RRGGBB</summary>
   public string Colore { get; set; } = string.Empty;

   /// <summary>Da 0 a 100</summary>
   public int Opacita { get; set; } = 100;
}

/// <summary>I valori di un'ombra, esterna o interna, come si salvano nelle impostazioni</summary>
public sealed class ValoriOmbra
{
   public MetodoFusione Metodo { get; set; }

   /// <summary>#RRGGBB</summary>
   public string Colore { get; set; } = string.Empty;

   /// <summary>Da 0 a 100</summary>
   public int Opacita { get; set; } = 100;

   /// <summary>In gradi; conta senza la luce globale</summary>
   public int Angolo { get; set; }

   public bool UsaLuceGlobale { get; set; } = true;

   /// <summary>In pixel</summary>
   public int Distanza { get; set; }

   /// <summary>Estensione o, per l'ombra interna, riduzione, da 0 a 100</summary>
   public int Estensione { get; set; }

   /// <summary>In pixel</summary>
   public int Dimensione { get; set; }

   /// <summary>Da 0 a 100</summary>
   public int Disturbo { get; set; }

   /// <summary>Solo per l'ombra esterna: il livello la fora</summary>
   public bool Fora { get; set; } = true;

   /// <summary>Null = senza cambiamenti</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public Contorno? Contorno { get; set; }

   public bool AntiAlias { get; set; }
}

/// <summary>I valori di un bagliore, esterno o interno, come si salvano nelle impostazioni</summary>
public sealed class ValoriBagliore
{
   public MetodoFusione Metodo { get; set; }

   /// <summary>#RRGGBB</summary>
   public string Colore { get; set; } = string.Empty;

   /// <summary>Da 0 a 100</summary>
   public int Opacita { get; set; } = 100;

   /// <summary>Da 0 a 100</summary>
   public int Disturbo { get; set; }

   public TecnicaBagliore Tecnica { get; set; }

   /// <summary>Solo per il bagliore interno</summary>
   public OrigineBagliore Origine { get; set; }

   /// <summary>Estensione o, per il bagliore interno, riduzione, da 0 a 100</summary>
   public int Estensione { get; set; }

   /// <summary>In pixel</summary>
   public int Dimensione { get; set; }

   /// <summary>Null = senza cambiamenti</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public Contorno? Contorno { get; set; }

   public bool AntiAlias { get; set; }

   /// <summary>Da 1 a 100</summary>
   public int Intervallo { get; set; } = 50;

   /// <summary>Conta con una sfumatura, da 0 a 100</summary>
   public int Variazione { get; set; }

   public bool ConSfumatura { get; set; }

   /// <summary>Null = quella di partenza</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public Gradiente? Gradiente { get; set; }

   public MetodoSfumatura MetodoColori { get; set; } = MetodoSfumatura.Uniforme;
}

/// <summary>I valori di una finitura lucida come si salvano nelle impostazioni</summary>
public sealed class ValoriFinitura
{
   public MetodoFusione Metodo { get; set; }

   /// <summary>#RRGGBB</summary>
   public string Colore { get; set; } = string.Empty;

   /// <summary>Da 0 a 100</summary>
   public int Opacita { get; set; } = 100;

   /// <summary>In gradi</summary>
   public int Angolo { get; set; }

   /// <summary>In pixel</summary>
   public int Distanza { get; set; }

   /// <summary>In pixel</summary>
   public int Dimensione { get; set; }

   /// <summary>Null = senza cambiamenti</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public Contorno? Contorno { get; set; }

   public bool AntiAlias { get; set; }

   public bool Inverti { get; set; }
}

/// <summary>I valori di uno smusso con il suo rilievo come si salvano nelle impostazioni</summary>
public sealed class ValoriSmusso
{
   public StileSmusso Stile { get; set; } = StileSmusso.Interno;

   public TecnicaSmusso Tecnica { get; set; }

   /// <summary>In percento, da 1 a 1000</summary>
   public int Profondita { get; set; } = 100;

   public bool Giu { get; set; }

   /// <summary>In pixel</summary>
   public int Dimensione { get; set; }

   /// <summary>In pixel</summary>
   public int Attenua { get; set; }

   /// <summary>In gradi</summary>
   public int Angolo { get; set; }

   /// <summary>In gradi, da 0 a 90</summary>
   public int Altezza { get; set; }

   public bool UsaLuceGlobale { get; set; } = true;

   /// <summary>Null = senza cambiamenti</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public Contorno? Contorno { get; set; }

   public bool AntiAlias { get; set; }

   /// <summary>Il contorno del rilievo; null = quello di partenza, spento</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public ProfiloRilievo? Profilo { get; set; }

   /// <summary>La texture del rilievo; null = quella di partenza, spenta</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
   public TramaRilievo? Trama { get; set; }

   public MetodoFusione MetodoLuci { get; set; }

   /// <summary>#RRGGBB</summary>
   public string ColoreLuci { get; set; } = string.Empty;

   /// <summary>Da 0 a 100</summary>
   public int OpacitaLuci { get; set; } = 100;

   public MetodoFusione MetodoOmbre { get; set; }

   /// <summary>#RRGGBB</summary>
   public string ColoreOmbre { get; set; } = string.Empty;

   /// <summary>Da 0 a 100</summary>
   public int OpacitaOmbre { get; set; } = 100;
}

/// <summary>Un file aperto di recente e quando è stato aperto l'ultima volta</summary>
public sealed class FileRecente
{
   public required string Percorso { get; set; }

   public DateTime Aperto { get; set; }
}

/// <summary>Legge e salva le impostazioni in %APPDATA%\ARPhoto\impostazioni.json (su Linux ~/.config/ARPhoto)</summary>
public sealed class ImpostazioniService
{
   private static readonly JsonSerializerOptions _opzioni = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter(), new ArchivioPattern(), new ArchivioStili(), new ArchivioTabelle() } };

   private readonly string _percorso = Path.Combine(
      Sistema.CartellaUtente(Environment.SpecialFolder.ApplicationData), "impostazioni.json");

   public Impostazioni Impostazioni { get; }

   public ImpostazioniService()
   {
      Impostazioni = Leggi();
   }

   public void Salva()
   {
      try
      {
         _ = Directory.CreateDirectory(Path.GetDirectoryName(_percorso)!);
         File.WriteAllText(_percorso, JsonSerializer.Serialize(Impostazioni, _opzioni));
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         Log.Warning(ex, "Impostazioni non salvate in {File}", _percorso);
      }
   }

   private Impostazioni Leggi()
   {
      try
      {
         if (File.Exists(_percorso))
         {
            Impostazioni lette = JsonSerializer.Deserialize<Impostazioni>(File.ReadAllText(_percorso), _opzioni) ?? new Impostazioni();
            if (lette.FileRecenti is { } vecchi)
            {
               lette.Recenti = [.. vecchi.Select(p => new FileRecente { Percorso = p, Aperto = DateTime.Now })];
               lette.FileRecenti = null;
            }

            return lette;
         }
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
      {
         Log.Warning(ex, "Impostazioni non leggibili in {File}: si usano quelle predefinite", _percorso);
         TieniCopia();
      }

      return new Impostazioni();
   }

   //Il prossimo salvataggio scrive sopra al file che non si legge: la copia lascia recuperare quello che c'era
   private void TieniCopia()
   {
      string copia = Path.ChangeExtension(_percorso, ".illeggibili.json");
      try
      {
         File.Copy(_percorso, copia, true);
         Log.Warning("Le impostazioni non lette restano in {File}", copia);
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         Log.Warning(ex, "Impostazioni non copiate in {File}", copia);
      }
   }
}
