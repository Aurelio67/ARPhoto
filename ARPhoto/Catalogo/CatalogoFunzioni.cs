using System.Globalization;
using System.Text;
using ARPhoto.Localizzazione;

namespace ARPhoto.Catalogo;

/// <summary>
/// Elenco unico delle funzioni di ARPhoto.
/// Da qui nascono i menu, il pannello Roadmap e (nelle fasi successive) le scorciatoie e il registro dei comandi.
/// Ogni voce nasce "Da analizzare": quando la si affronta si studia, si decide come farla e poi si realizza.
/// </summary>
public static partial class CatalogoFunzioni
{

   #region Fasi della roadmap

   public static IReadOnlyList<FaseRoadmap> Fasi { get; } =
   [
      new(0, "Telaio e View principale", "Finestra, menu, barra opzioni, strumenti, pannelli agganciabili, schede dei documenti, barra di stato, schermata Home."),
      new(1, "Motore dei comandi ed estensioni", "Ogni funzione è un comando con ID e parametri: menu, scorciatoie personalizzabili, ricerca comandi, azioni e le tue funzioni personali passano tutti da qui."),
      new(2, "Documento e area di lavoro", "Modello a livelli su Skia, Nuovo con predefiniti, Apri/Salva PNG-JPG e formato nativo, zoom/pan/rotazione, righelli, griglia, guide, annulla/ripeti con Cronologia, Navigatore, Info."),
      new(3, "Selezioni e trasformazioni", "Selezione rettangolare/ellittica, lazo, bacchetta, selezione rapida, modifica selezione, maschera veloce, appunti, taglierina, trasformazione libera, dimensione immagine e quadro."),
      new(4, "Pittura e colore", "Motore dei pennelli, pennello, matita, gomma, secchiello, sfumature, contagocce, pannelli Colore, Campioni, Sfumature, Pattern, Pennelli, simmetria."),
      new(5, "Livelli avanzati", "Gruppi, metodi di fusione, opacità e riempimento, maschere di livello, maschere di ritaglio, stili di livello, livelli di riempimento e regolazione, composizioni, oggetti avanzati."),
      new(6, "Regolazioni e filtri", "Immagine › Regolazioni, istogramma, filtri (sfocatura, contrasta, disturbo, distorsione, stilizzazione, rendering), filtri avanzati, sviluppo RAW."),
      new(7, "Ritocco e funzioni intelligenti", "Timbro clone, pennello correttivo, toppa, sposta in base al contenuto, rimuovi, riempimento in base al contenuto, selezione soggetto, rimozione sfondo con modelli locali, Photomerge, HDR."),
      new(8, "Testo, tracciati e forme", "Strumento testo con Carattere e Paragrafo, OpenType, penna e tracciati, forme vettoriali, maschere vettoriali."),
      new(9, "Formati, colore e stampa", "PSD in lettura e scrittura, TIFF, WebP, EXR, PDF, SVG, profili ICC, metodi colore (CMYK, Lab, scala di grigi, 16/32 bit), prova colori, esportazioni, stampa."),
      new(10, "Automazione", "Azioni registrabili, batch, droplet, script, riga di comando e server MCP per farlo usare anche a Claude.")
   ];

   public static FaseRoadmap Fase(int numero) => numero >= 0 && numero < Fasi.Count ? Fasi[numero] : Fasi[0];

   #endregion

   /// <summary>Menu principali, nell'ordine della barra</summary>
   public static IReadOnlyList<GruppoCatalogo> Menu { get; }

   /// <summary>Gruppi degli strumenti della barra a sinistra (la prima funzione di ogni gruppo è quella in vista)</summary>
   public static IReadOnlyList<GruppoCatalogo> Strumenti { get; }

   /// <summary>Tutte le funzioni (menu, strumenti e comandi fuori dai menu), senza doppioni</summary>
   public static IReadOnlyList<Funzione> Tutte { get; }

   /// <summary>Tutti i menu e sottomenu (per l'esportazione dei testi da tradurre)</summary>
   public static IReadOnlyList<GruppoCatalogo> Gruppi => _gruppi;

   private static readonly List<GruppoCatalogo> _gruppi = [];

   private static readonly Dictionary<string, Funzione> _perId = new(StringComparer.Ordinal);

   public static Funzione? Trova(string id) => _perId.GetValueOrDefault(id);

   static CatalogoFunzioni()
   {
      Menu =
      [
         MenuFile(), MenuModifica(), MenuImmagine(), MenuLivello(), MenuTesto(), MenuSelezione(), MenuFiltro(),
         MenuVista(), MenuMieFunzioni(), MenuFinestra(), MenuAiuto()
      ];
      Strumenti = GruppiStrumenti();

      List<Funzione> tutte = [];
      foreach (GruppoCatalogo menu in Menu)
      {
         Raccogli(menu, "menu." + Slug(menu.TitoloBase), [], tutte);
      }

      foreach (GruppoCatalogo gruppo in Strumenti)
      {
         Raccogli(gruppo, "toolgroup." + Slug(gruppo.TitoloBase), [], tutte);
      }

      //Comandi fuori dai menu (pannelli, tastiera, script): dopo menu e strumenti, così un ID già usato là resta lì
      Comandi = GruppiComandi();
      foreach (GruppoCatalogo gruppo in Comandi)
      {
         Raccogli(gruppo, "comandi." + Slug(gruppo.TitoloBase), [], tutte);
      }

      Tutte = tutte;

      //Lingua cambiata: titoli, percorsi e fasi vanno riletti da chi li mostra
      Lingua.Istanza.Cambiata += () =>
      {
         foreach (Funzione funzione in Tutte)
         {
            funzione.AggiornaTesti();
         }
      };
   }

   private static void Raccogli(GruppoCatalogo gruppo, string id, IReadOnlyList<GruppoCatalogo> genitori, List<Funzione> tutte)
   {
      gruppo.Id = id;
      _gruppi.Add(gruppo);
      IReadOnlyList<GruppoCatalogo> percorso = [.. genitori, gruppo];
      foreach (VoceCatalogo voce in gruppo.Voci)
      {
         switch (voce)
         {
            case VoceFunzione { Funzione: var f } when _perId.TryAdd(f.Id, f):
               f.Gruppi = percorso;
               tutte.Add(f);
               break;
            case GruppoCatalogo sotto:
               Raccogli(sotto, id + "." + Slug(sotto.TitoloBase), percorso, tutte);
               break;
         }
      }
   }

   #region Costruzione

   private static VoceFunzione F(string id, string titolo, int fase, string? scorciatoia = null, MaterialIconKind? icona = null,
      StatoFunzione stato = StatoFunzione.DaAnalizzare) =>
      new(new Funzione { Id = id, TitoloBase = titolo, Fase = fase, Scorciatoia = scorciatoia, Icona = icona, Stato = stato });

   private static SeparatoreCatalogo S => SeparatoreCatalogo.Istanza;

   private static GruppoCatalogo G(string titolo, params VoceCatalogo[] voci) => new(titolo, null, voci);

   private static GruppoCatalogo G(string titolo, MaterialIconKind icona, params VoceCatalogo[] voci) => new(titolo, icona, voci);

   /// <summary>Gruppo con voci singole ed elenchi (L) mescolati</summary>
   private static GruppoCatalogo G(string titolo, params object[] voci) => new(titolo, null, Appiattisci(voci));

   private static GruppoCatalogo G(string titolo, MaterialIconKind icona, params object[] voci) => new(titolo, icona, Appiattisci(voci));

   private static VoceCatalogo[] Appiattisci(object[] voci) =>
      [.. voci.SelectMany(v => v switch
      {
         VoceCatalogo voce => [voce],
         IEnumerable<VoceCatalogo> elenco => elenco,
         _ => throw new ArgumentException($"Voce di catalogo non valida: {v}")
      })];

   /// <summary>Elenco di voci della stessa fase con l'Id ricavato dal titolo ("-" = separatore)</summary>
   private static VoceCatalogo[] L(string prefisso, int fase, params string[] titoli) =>
      [.. titoli.Select(t => t == "-" ? (VoceCatalogo)S : F(prefisso + "." + Slug(t), t, fase))];

   private static string Slug(string testo)
   {
      string senzaAccenti = new([.. testo.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)]);
      StringBuilder sb = new();
      bool maiuscola = false;
      foreach (char c in senzaAccenti)
      {
         if (char.IsLetterOrDigit(c))
         {
            _ = sb.Append(maiuscola && sb.Length > 0 ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c));
            maiuscola = false;
         }
         else
         {
            maiuscola = true;
         }
      }

      return sb.ToString();
   }

   #endregion

   #region Menu

   private static readonly string[] _regolazioni =
   [
      "Luminosità/contrasto…", "Livelli…", "Curve…", "Esposizione…", "-", "Vividezza…", "Tonalità/saturazione…",
      "Bilanciamento colore…", "Bianco e nero…", "Filtro fotografico…", "Miscelatore canale…", "Ricerca colore…", "-",
      "Inverti", "Posterizza…", "Soglia…", "Mappa sfumatura…", "Colore selettivo…"
   ];

   private static GruppoCatalogo MenuFile() => G("File",
      F("file.new", "Nuovo…", 2, "Ctrl+N", MaterialIconKind.FilePlusOutline, stato: StatoFunzione.Completata),
      F("file.newFromClipboard", "Nuovo dagli appunti", 3),
      F("file.open", "Apri…", 2, "Ctrl+O", MaterialIconKind.FolderOpenOutline, StatoFunzione.Completata),
      F("file.openAs", "Apri come…", 2, "Ctrl+Alt+Shift+O"),
      F("file.openImageSequence", "Apri sequenza di immagini…", 8),
      F("file.openAsSmartObject", "Apri come oggetto avanzato…", 5),
      F("file.openExrParts", "Apri parti EXR…", 9),
      F("file.newOpenColorIO", "Nuovo con gestione colore OpenColorIO…", 9),
      F("file.openOpenColorIO", "Apri con gestione colore OpenColorIO…", 9),
      //Riempito dalla finestra con i file aperti di recente, prima di questa voce
      G(GruppoRecenti, MaterialIconKind.History, F("file.recent.clear", "Cancella elenco file recenti", 2, stato: StatoFunzione.Completata)),
      S,
      F("file.close", "Chiudi", 0, "Ctrl+W", stato: StatoFunzione.Completata),
      F("file.closeAll", "Chiudi tutto", 0, "Ctrl+Alt+W", stato: StatoFunzione.Completata),
      F("file.closeOthers", "Chiudi altri", 0, "Ctrl+Alt+P", stato: StatoFunzione.Completata),
      S,
      F("file.save", "Salva", 2, "Ctrl+S", MaterialIconKind.ContentSaveOutline, stato: StatoFunzione.Completata),
      F("file.saveAs", "Salva con nome…", 2, "Ctrl+Shift+S", stato: StatoFunzione.Completata),
      F("file.saveCopy", "Salva una copia…", 2, "Ctrl+Alt+S"),
      F("file.revert", "Ripristina", 2, "F12"),
      F("file.versionHistory", "Cronologia versioni", 2),
      F("file.revealInExplorer", "Mostra in Esplora file", 2),
      S,
      G("Esporta", MaterialIconKind.Export,
         F("file.export.quick", "Esportazione rapida come PNG", 9),
         F("file.export.as", "Esporta come…", 9, "Ctrl+Alt+Shift+W"),
         S,
         F("file.export.layersToFiles", "Livelli in file…", 9),
         F("file.export.layerCompsToFiles", "Composizioni livelli in file…", 9),
         F("file.export.artboardsToFiles", "Tavole da disegno in file…", 9),
         F("file.export.artboardsToPdf", "Tavole da disegno in PDF…", 9),
         F("file.export.colorLookupTables", "Tabelle di ricerca colore…", 9),
         F("file.export.paths", "Tracciati in SVG…", 9),
         F("file.export.pathsToAi", "Tracciati in file AI…", 9),
         F("file.export.dataSetsAsFiles", "Set di dati come file…", 10),
         F("file.export.renderVideo", "Rendering video…", 9),
         S,
         F("file.export.saveForWeb", "Salva per Web (legacy)…", 9, "Ctrl+Alt+Shift+S"),
         F("file.export.share", "Condividi…", 9),
         F("file.export.exportPreferences", "Preferenze di esportazione…", 9)),
      G("Genera", F("file.generate.imageAssets", "Risorse immagine", 10)),
      S,
      F("file.place", "Inserisci incorporato…", 5),
      F("file.placeLinked", "Inserisci collegato…", 5),
      F("file.package", "Pacchetto…", 9),
      S,
      G("Automatizza",
         F("file.automate.batch", "Batch…", 10),
         F("file.automate.droplet", "Crea droplet…", 10),
         F("file.automate.runDroplet", "Esegui droplet…", 10),
         S,
         F("file.automate.conditionalModeChange", "Cambio metodo condizionale…", 10),
         F("file.automate.contactSheet", "Provino II…", 10),
         F("file.automate.fitImage", "Adatta immagine…", 10),
         F("file.automate.lensCorrection", "Correzione obiettivo…", 6),
         F("file.automate.mergeToHdrPro", "Unisci come HDR Pro…", 7),
         F("file.automate.photomerge", "Photomerge…", 7),
         F("file.automate.cropAndStraightenPhotos", "Ritaglia e raddrizza foto", 7),
         F("file.automate.pdfPresentation", "Presentazione PDF…", 9)),
      G("Script",
         F("file.scripts.imageProcessor", "Processore immagini…", 10),
         F("file.scripts.deleteAllEmptyLayers", "Elimina tutti i livelli vuoti", 10),
         F("file.scripts.flattenAllLayerEffects", "Unisci tutti gli effetti di livello", 10),
         F("file.scripts.flattenAllMasks", "Unisci tutte le maschere", 10),
         S,
         F("file.scripts.loadFilesIntoStack", "Carica file in serie…", 10),
         F("file.scripts.statistics", "Statistiche…", 10),
         F("file.scripts.loadMultipleDicomFiles", "Carica più file DICOM…", 9),
         F("file.scripts.eventsManager", "Gestione eventi script…", 10),
         S,
         F("file.scripts.run", "Sfoglia…", 10)),
      G("Importa",
         F("file.import.pdf", "Pagine PDF…", 9),
         F("file.import.variables", "Set di dati variabili…", 10),
         F("file.import.videoFramesToLayers", "Fotogrammi video in livelli…", 9),
         F("file.import.wia", "Supporto WIA…", 9)),
      S,
      F("file.info", "Info file…", 9, "Ctrl+Alt+Shift+I"),
      S,
      F("file.print", "Stampa…", 9, "Ctrl+P", MaterialIconKind.PrinterOutline),
      F("file.printOne", "Stampa una copia", 9, "Ctrl+Alt+Shift+P"),
      F("file.print.page", "Imposta pagina…", 9),
      F("file.print.printers", "Stampanti…", 9),
      S,
      F("file.exit", "Esci", 0, "Ctrl+Q", MaterialIconKind.ExitToApp, stato: StatoFunzione.Completata));

   private static GruppoCatalogo MenuModifica() => G("Modifica",
      F("edit.undo", "Annulla", 2, "Ctrl+Z", MaterialIconKind.Undo, stato: StatoFunzione.Completata),
      F("edit.redo", "Ripeti", 2, "Ctrl+Shift+Z", MaterialIconKind.Redo, stato: StatoFunzione.Completata),
      F("edit.toggleLast", "Attiva/disattiva ultimo stato", 2, "Ctrl+Alt+Z", MaterialIconKind.SwapHorizontal, stato: StatoFunzione.Completata),
      F("history.stepForward", "Passo avanti", 2, icona: MaterialIconKind.StepForward, stato: StatoFunzione.Completata),
      F("history.stepBackward", "Passo indietro", 2, icona: MaterialIconKind.StepBackward, stato: StatoFunzione.Completata),
      S,
      F("edit.fade", "Dissolvi…", 6, "Ctrl+Shift+F"),
      S,
      F("edit.cut", "Taglia", 3, "Ctrl+X", MaterialIconKind.ContentCut),
      F("edit.copy", "Copia", 3, "Ctrl+C", MaterialIconKind.ContentCopy),
      F("edit.copyMerged", "Copia unito", 3, "Ctrl+Shift+C"),
      F("edit.paste", "Incolla", 3, "Ctrl+V", MaterialIconKind.ContentPaste),
      G("Incolla speciale",
         F("edit.pasteInPlace", "Incolla sul posto", 3, "Ctrl+Shift+V"),
         F("edit.pasteInto", "Incolla dentro", 3, "Ctrl+Alt+Shift+V"),
         F("edit.pasteOutside", "Incolla fuori", 3),
         S,
         F("edit.pasteWithoutFormatting", "Incolla senza formattazione", 8),
         F("edit.pasteTextAttributes", "Incolla attributi testo", 8)),
      F("edit.clear", "Cancella", 3),
      S,
      F("edit.search", "Cerca comando…", 1, "Ctrl+F", MaterialIconKind.Magnify),
      F("edit.checkSpelling", "Controllo ortografia…", 8),
      F("edit.findReplaceText", "Trova e sostituisci testo…", 8),
      S,
      F("edit.fill", "Riempi…", 4, "Shift+F5", MaterialIconKind.FormatColorFill),
      F("edit.stroke", "Traccia…", 4),
      G("Riempimento rapido",
         F("edit.fillForeground", "Riempi con colore di primo piano", 4, "Alt+Back"),
         F("edit.fillBackground", "Riempi con colore di sfondo", 4, "Ctrl+Back"),
         F("edit.fillForegroundPreserve", "Riempi con colore di primo piano, mantieni trasparenza", 4, "Alt+Shift+Back"),
         F("edit.fillBackgroundPreserve", "Riempi con colore di sfondo, mantieni trasparenza", 4, "Ctrl+Shift+Back"),
         F("edit.fillHistory", "Riempi dalla cronologia", 4, "Ctrl+Alt+Back"),
         S,
         F("edit.deleteAndFillSelection", "Elimina e riempi selezione", 7, "Shift+Back")),
      F("edit.contentAwareFill", "Riempimento in base al contenuto…", 7),
      F("edit.generativeFill", "Riempimento generativo…", 7),
      F("edit.generateImage", "Genera immagine…", 7),
      F("edit.generativeRecompose", "Ricomponi…", 7),
      F("edit.promptToEdit", "Modifica con una descrizione…", 7),
      F("edit.reflectionRemoval", "Rimozione riflessi…", 7),
      S,
      F("edit.contentAwareScale", "Scala in base al contenuto", 7, "Ctrl+Alt+Shift+C"),
      F("edit.puppetWarp", "Alterazione burattino", 3),
      F("edit.perspectiveWarp", "Alterazione prospettica", 3),
      F("edit.freeTransform", "Trasformazione libera", 3, "Ctrl+T"),
      G("Trasforma", L("edit.transform", 3,
         "Ripeti", "-", "Scala", "Ruota", "Inclina", "Distorci", "Prospettiva", "Altera", "Dividi alterazione", "-",
         "Ruota di 180°", "Ruota di 90° in senso orario", "Ruota di 90° in senso antiorario", "-",
         "Rifletti orizzontale", "Rifletti verticale"),
         S,
         F("edit.transform.againCopy", "Ripeti su una copia", 3, "Ctrl+Alt+Shift+T"),
         F("edit.transform.warpGrid", "Griglia di alterazione", 3),
         F("edit.transform.splitWarpCrosswise", "Dividi alterazione in croce", 3),
         F("edit.transform.splitWarpHorizontally", "Dividi alterazione orizzontalmente", 3),
         F("edit.transform.splitWarpVertically", "Dividi alterazione verticalmente", 3),
         F("edit.transform.removeWarpSplit", "Rimuovi divisione alterazione", 3),
         F("edit.transform.convertWarpAnchor", "Converti punto di ancoraggio dell'alterazione", 3),
         F("edit.transform.toggleGuides", "Mostra/nascondi guide di trasformazione", 3)),
      F("edit.autoAlignLayers", "Allineamento automatico livelli…", 7),
      F("edit.autoBlendLayers", "Fusione automatica livelli…", 7),
      F("edit.skyReplacement", "Sostituzione cielo…", 7),
      F("edit.rotateObject", "Ruota oggetto…", 7),
      S,
      F("edit.defineBrush", "Definisci predefinito pennello…", 4),
      F("edit.definePattern", "Definisci pattern…", 4),
      F("edit.defineShape", "Definisci forma personale…", 8),
      S,
      G("Elimina dalla memoria",
         F("edit.purge.appunti", "Appunti", 3),
         F("edit.purge.cronologia", "Cronologia", 2, icona: MaterialIconKind.DeleteClockOutline, stato: StatoFunzione.Completata),
         F("edit.purge.tutto", "Tutto", 2, stato: StatoFunzione.Completata),
         S,
         F("edit.purge.cacheVideo", "Cache video", 9)),
      S,
      G("Predefiniti",
         F("edit.presetManager", "Gestione predefiniti…", 4),
         F("edit.presets.exportImportPresets", "Esporta/importa predefiniti…", 4),
         F("edit.presets.migratePresets", "Migra predefiniti", 4)),
      F("edit.pdfPresets", "Predefiniti PDF…", 9),
      F("edit.colorSettings", "Impostazioni colore…", 9, "Ctrl+Shift+K"),
      F("edit.assignProfile", "Assegna profilo…", 9),
      F("edit.convertToProfile", "Converti in profilo…", 9),
      F("edit.profileInfo", "Info profilo…", 9),
      F("edit.installedProfiles", "Profili installati…", 9),
      F("edit.importProfile", "Importa profilo…", 9),
      F("edit.openColorIOSettings", "Impostazioni OpenColorIO…", 9),
      F("edit.convertToOpenColorIO", "Converti in OpenColorIO…", 9),
      F("edit.customizeSaveFormats", "Personalizza formati di salvataggio…", 9),
      S,
      F("edit.keyboardShortcuts", "Scelte rapide da tastiera…", 1, "Ctrl+Alt+Shift+K", MaterialIconKind.KeyboardOutline),
      F("edit.menus", "Menu…", 1, "Ctrl+Alt+Shift+M"),
      F("edit.toolbar", "Barra degli strumenti…", 1),
      S,
      G("Preferenze", MaterialIconKind.CogOutline, L("edit.preferences", 1,
         "Generali…", "Interfaccia…", "Area di lavoro…", "Strumenti…", "Cronologia…", "Gestione file…", "Esportazione…",
         "Prestazioni…", "Dischi di memoria virtuale…", "Cursori…", "Trasparenza e gamma…", "Unità di misura e righelli…",
         "Guide, griglia e sezioni…", "Plug-in…", "Testo…", "-", "Integrazioni e agenti…"),
         F("edit.preferences.historyLog", "Registro della cronologia…", 1),
         F("edit.preferences.enhancedControls", "Controlli avanzati…", 1),
         F("edit.preferences.imageProcessing", "Elaborazione immagini…", 1),
         F("edit.preferences.notifications", "Notifiche…", 1),
         F("edit.preferences.technologyPreviews", "Funzioni in anteprima…", 1),
         F("edit.preferences.rawDefaults", "Impostazioni predefinite RAW…", 6),
         S,
         F("prefs.resetWarningDialogs", "Ripristina tutte le finestre di avviso", 1),
         F("prefs.reset", "Ripristina preferenze…", 1)),
      //Riempito dalla finestra con le lingue disponibili (incluse e aggiunte nella cartella Lingue)
      G(GruppoLingua, MaterialIconKind.Translate));

   /// <summary>Titolo del sottomenu dei file recenti: la finestra mette i file prima delle voci del catalogo</summary>
   public const string GruppoRecenti = "Apri recenti";

   /// <summary>Titolo del sottomenu delle lingue: la finestra lo riempie con le lingue disponibili</summary>
   public const string GruppoLingua = "Lingua";

   private static GruppoCatalogo MenuImmagine() => G("Immagine",
      G("Metodo", L("image.mode", 9,
         "Bitmap…", "Scala di grigi", "Due tonalità…", "Colore indicizzato…", "Colore RGB", "Colore CMYK", "Colore Lab", "Multicanale", "-",
         "8 bit/canale", "16 bit/canale", "32 bit/canale", "-", "Tabella colori…")),
      S,
      G("Regolazioni", MaterialIconKind.Tune,
      [
         .. L("image.adjustments", 6, _regolazioni), S,
         .. L("image.adjustments", 6, "Ombre/luci…", "Viraggio HDR…", "-", "Togli saturazione", "Corrispondenza colore…", "Sostituisci colore…", "Equalizza"), S,
         F("image.adjustments.blackWhite.auto", "Bianco e nero automatico", 6),
         F("image.adjustments.openColorIO", "Trasformazione OpenColorIO…", 9)
      ]),
      S,
      F("image.autoTone", "Tono automatico", 6, "Ctrl+Shift+L"),
      F("image.autoContrast", "Contrasto automatico", 6, "Ctrl+Alt+Shift+L"),
      F("image.autoColor", "Colore automatico", 6, "Ctrl+Shift+B"),
      S,
      F("image.imageSize", "Dimensione immagine…", 3, "Ctrl+Alt+I", MaterialIconKind.ImageSizeSelectLarge),
      F("image.canvasSize", "Dimensione quadro…", 3, "Ctrl+Alt+C"),
      G("Rotazione immagine", MaterialIconKind.RotateRight,
         F("image.rotation.180", "180°", 3, icona: MaterialIconKind.Rotate3dVariant, stato: StatoFunzione.Completata),
         F("image.rotation.90InSensoOrario", "90° in senso orario", 3, icona: MaterialIconKind.RotateRight, stato: StatoFunzione.Completata),
         F("image.rotation.90InSensoAntiorario", "90° in senso antiorario", 3, icona: MaterialIconKind.RotateLeft, stato: StatoFunzione.Completata),
         F("image.rotation.arbitraria", "Arbitraria…", 3),
         S,
         F("image.rotation.riflettiQuadroOrizzontale", "Rifletti quadro orizzontale", 3, icona: MaterialIconKind.FlipHorizontal, stato: StatoFunzione.Completata),
         F("image.rotation.riflettiQuadroVerticale", "Rifletti quadro verticale", 3, icona: MaterialIconKind.FlipVertical, stato: StatoFunzione.Completata)),
      F("image.crop", "Ritaglia", 3, icona: MaterialIconKind.Crop),
      F("image.trim", "Rifila…", 3),
      F("image.revealAll", "Mostra tutto", 3),
      F("image.perspectiveCrop", "Ritaglio prospettico", 3),
      S,
      F("image.duplicate", "Duplica…", 2),
      F("image.applyImage", "Applica immagine…", 6),
      F("image.calculations", "Calcoli…", 6),
      F("image.generativeUpscale", "Ingrandimento con AI…", 7),
      S,
      G("Variabili", L("image.variables", 10, "Definisci…", "Set di dati…")),
      F("image.applyDataSet", "Applica set di dati…", 10),
      S,
      F("image.trap", "Abbondanza…", 9),
      S,
      G("Analisi", L("image.analysis", 6,
         "Imposta scala di misurazione…", "Seleziona punti dati…", "Registra misurazioni", "-", "Strumento righello", "Strumento conteggio"),
         S,
         F("image.analysis.defaultScale", "Scala di misurazione predefinita", 6),
         F("image.analysis.placeScaleMarker", "Inserisci indicatore di scala…", 6),
         F("image.analysis.straightenLayer", "Raddrizza livello", 6)));

   private static GruppoCatalogo MenuLivello() => G("Livello",
      G("Nuovo",
         F("layer.new.layer", "Livello…", 2, "Ctrl+Shift+N", MaterialIconKind.LayersPlus, StatoFunzione.Completata),
         F("layer.new.backgroundFromLayer", "Sfondo da livello", 2, icona: MaterialIconKind.ArrowCollapseDown, stato: StatoFunzione.Completata),
         F("layer.new.layerFromBackground", "Livello da sfondo…", 2, icona: MaterialIconKind.LockOpenVariantOutline, stato: StatoFunzione.Completata),
         S,
         F("layer.new.group", "Gruppo…", 5, icona: MaterialIconKind.FolderOutline, stato: StatoFunzione.Completata),
         F("layer.new.groupFromLayers", "Gruppo da livelli…", 5, icona: MaterialIconKind.FolderPlusOutline, stato: StatoFunzione.Completata),
         F("layer.new.artboard", "Tavola da disegno…", 5),
         F("layer.new.frame", "Cornice…", 5),
         F("layer.new.artboardFromGroup", "Tavola da disegno da gruppo", 5),
         F("layer.new.artboardFromLayers", "Tavola da disegno da livelli…", 5),
         F("layer.new.frameFromLayers", "Cornice da livelli", 5),
         F("layer.frame.convert", "Converti in cornice", 5),
         S,
         F("type.create", "Livello di testo", 8),
         F("shape.create", "Livello forma", 8),
         S,
         //Per ora copia tutto il livello: quando ci saranno le selezioni, solo la parte selezionata
         F("layer.new.viaCopy", "Livello tramite copia", 3, "Ctrl+J", MaterialIconKind.LayersPlus, StatoFunzione.InSviluppo),
         F("layer.new.viaCut", "Livello tramite taglio", 3, "Ctrl+Shift+J")),
      F("layer.copyCss", "Copia CSS", 9),
      F("layer.copySvg", "Copia SVG", 9),
      F("layer.duplicate", "Duplica livello…", 2, icona: MaterialIconKind.LayersPlus, stato: StatoFunzione.Completata),
      F("layer.copyToDocument", "Copia livelli nel documento…", 2, icona: MaterialIconKind.FileExportOutline, stato: StatoFunzione.Completata),
      G("Elimina", 
         F("layer.delete", "Livello", 2, icona: MaterialIconKind.DeleteOutline, stato: StatoFunzione.Completata),
         F("layer.deleteHidden", "Livelli nascosti", 2, icona: MaterialIconKind.EyeRemoveOutline, stato: StatoFunzione.Completata)),
      F("layer.quickExportAsPng", "Esportazione rapida come PNG", 9),
      F("layer.exportAs", "Esporta come…", 9),
      S,
      F("layer.rename", "Rinomina livello…", 2, "F2", MaterialIconKind.RenameOutline, StatoFunzione.Completata),
      G("Stile livello", MaterialIconKind.AutoFix, L("layer.layerStyle", 5,
         "Opzioni di fusione…", "-", "Smusso ed effetto rilievo…", "Traccia…", "Ombra interna…", "Bagliore interno…", "Finitura lucida…",
         "Sovrapposizione colore…", "Sovrapposizione sfumatura…", "Sovrapposizione pattern…", "Bagliore esterno…", "Ombra esterna…", "-",
         "Copia stile livello", "Incolla stile livello", "Cancella stile livello", "-", "Crea livello", "Nascondi tutti gli effetti", "Scala effetti…"),
         F("layer.layerStyle.showAllEffects", "Mostra tutti gli effetti", 5),
         F("layer.layerStyle.clearDisabled", "Cancella stili di livello disattivati", 5),
         F("layer.layerStyle.transferEffects", "Sposta effetti di livello", 5),
         S,
         F("layer.layerStyle.globalLight", "Luce globale…", 5),
         F("layer.layerStyle.makeDefault", "Imposta come stile predefinito", 5),
         F("layer.layerStyle.defaultFor", "Ripristina stile predefinito", 5)),
      G("Filtro avanzato", [
         .. L("layer.smartFilter", 6, "Disattiva filtri avanzati", "Elimina maschera filtro", "Disattiva maschera filtro", "Cancella filtri avanzati"), S,
         F("layer.smartFilter.setParams", "Modifica filtro avanzato…", 6),
         F("layer.smartFilter.setVisible", "Mostra/nascondi filtro avanzato", 6),
         F("layer.smartFilter.delete", "Elimina filtro avanzato", 6),
         F("layer.smartFilter.move", "Sposta filtro avanzato", 6),
         F("layer.smartFilter.transfer", "Sposta o copia filtri avanzati", 6)]),
      S,
      G("Nuovo livello di riempimento", L("layer.newFillLayer", 5, "Tinta unita…", "Sfumatura…", "Pattern…")),
      G("Nuovo livello di regolazione", [
         .. L("layer.newAdjustmentLayer", 5, _regolazioni), S,
         F("layer.newAdjustmentLayer.light", "Luce…", 5),
         F("layer.newAdjustmentLayer.colorVibrance", "Colore e vividezza…", 5),
         F("layer.newAdjustmentLayer.clarityDehaze", "Chiarezza e rimozione foschia…", 5),
         F("layer.newAdjustmentLayer.grain", "Grana…", 5),
         F("layer.newAdjustmentLayer.openColorIO", "Trasformazione OpenColorIO…", 9)]),
      F("layer.contentOptions", "Opzioni contenuto livello…", 5),
      S,
      G("Maschera di livello", L("layer.layerMask", 5,
         "Mostra tutto", "Nascondi tutto", "Mostra selezione", "Nascondi selezione", "Da trasparenza", "-", "Elimina", "Applica", "-", "Disattiva", "Scollega"),
         S,
         F("layer.layerMask.enhanceEdge", "Migliora bordo…", 7),
         F("layer.layerMask.edit", "Modifica maschera di livello", 5),
         F("view.layerMask", "Mostra solo la maschera", 5),
         F("layer.toggleMaskOverlay", "Sovrapposizione maschera", 5),
         F("layer.layerMask.moveTo", "Sposta maschera su un altro livello", 5)),
      G("Maschera vettoriale", [
         F("layer.vectorMask.add", "Aggiungi maschera vettoriale", 8), S,
         .. L("layer.vectorMask", 8, "Mostra tutto", "Nascondi tutto", "Tracciato corrente", "-", "Elimina", "-", "Disattiva", "Scollega"), S,
         F("layer.vectorMask.edit", "Modifica maschera vettoriale", 8),
         F("layer.vectorMask.moveTo", "Sposta maschera vettoriale", 8)]),
      F("layer.createClippingMask", "Crea maschera di ritaglio", 5, "Ctrl+Alt+G"),
      F("layer.releaseClippingMask", "Rilascia maschera di ritaglio", 5),
      F("layer.maskAllObjects", "Maschera tutti gli oggetti", 7),
      S,
      G("Oggetti avanzati", L("layer.smartObjects", 5,
         "Converti in oggetto avanzato", "-", "Nuovo oggetto avanzato tramite copia", "Modifica contenuto", "Esporta contenuto…", "Sostituisci contenuto…",
         "-", "Aggiorna contenuto modificato", "Mostra in Esplora file", "-", "Converti in livelli", "Rasterizza"),
         S,
         F("layer.smartObjects.updateAllModifiedContent", "Aggiorna tutto il contenuto modificato", 5),
         F("layer.smartObjects.relinkToFile", "Ricollega a file…", 5),
         F("layer.smartObjects.convertToEmbedded", "Incorpora collegato", 5),
         F("layer.smartObjects.embedAllLinked", "Incorpora tutti i collegati", 5),
         F("layer.smartObjects.convertToLinked", "Converti in collegato…", 5),
         F("layer.smartObjects.resetTransform", "Ripristina trasformazione", 5),
         F("layer.smartObjects.exportSvg", "Esporta contenuto SVG…", 9),
         F("layer.smartObjects.updateVectorSource", "Aggiorna contenuto vettoriale", 9),
         G("Metodo serie",
            F("layer.smartObjects.stackMode.none", "Nessuno", 7),
            S,
            F("layer.smartObjects.stackMode.entropy", "Entropia", 7),
            F("layer.smartObjects.stackMode.kurtosis", "Curtosi", 7),
            F("layer.smartObjects.stackMode.maximum", "Massimo", 7),
            F("layer.smartObjects.stackMode.mean", "Media", 7),
            F("layer.smartObjects.stackMode.median", "Mediana", 7),
            F("layer.smartObjects.stackMode.minimum", "Minimo", 7),
            F("layer.smartObjects.stackMode.range", "Intervallo", 7),
            F("layer.smartObjects.stackMode.skewness", "Asimmetria", 7),
            F("layer.smartObjects.stackMode.standardDeviation", "Deviazione standard", 7),
            F("layer.smartObjects.stackMode.summation", "Somma", 7),
            F("layer.smartObjects.stackMode.variance", "Varianza", 7))),
      G("Livelli video", [
         .. L("layer.videoLayers", 9, "Nuovo livello video da file…", "Nuovo livello video vuoto", "Inserisci fotogramma vuoto", "Duplica fotogramma", "Elimina fotogramma"), S,
         F("layer.videoLayers.replaceFootage", "Sostituisci metraggio…", 9),
         F("layer.videoLayers.interpretFootage", "Interpreta metraggio…", 9),
         F("layer.videoLayers.showAlteredVideo", "Mostra video modificato", 9),
         F("layer.videoLayers.restoreFrame", "Ripristina fotogramma", 9),
         F("layer.videoLayers.restoreAllFrames", "Ripristina tutti i fotogrammi", 9),
         F("layer.videoLayers.reloadFrame", "Ricarica fotogramma", 9), S,
         .. L("layer.videoLayers", 9, "Rasterizza")]),
      G("Rasterizza", [
         .. L("layer.rasterize", 5, "Testo", "Forma", "Riempimento", "Maschera vettoriale", "Oggetto avanzato", "Video"),
         F("layer.rasterize.layerStyle", "Stile livello", 5),
         F("layer.rasterize.dynamic", "Testo dinamico", 8), S,
         .. L("layer.rasterize", 5, "Livello", "Tutti i livelli")]),
      S,
      F("layer.newSlice", "Nuova sezione basata su livelli", 9),
      S,
      F("layer.groupLayers", "Raggruppa livelli", 5, "Ctrl+G", MaterialIconKind.FolderOutline, StatoFunzione.Completata),
      F("layer.ungroupLayers", "Separa livelli", 5, "Ctrl+Shift+G", MaterialIconKind.FolderRemoveOutline, StatoFunzione.Completata),
      F("layer.hideLayers", "Nascondi livelli", 2, "Ctrl+OemComma", MaterialIconKind.EyeOffOutline, StatoFunzione.Completata),
      F("layer.showLayers", "Mostra livelli", 2, icona: MaterialIconKind.EyeOutline, stato: StatoFunzione.Completata),
      F("layer.showOnly", "Mostra solo questo livello", 2, stato: StatoFunzione.Completata),
      F("layer.setLabelColor", "Colore del livello", 2, icona: MaterialIconKind.TagOutline, stato: StatoFunzione.Completata),
      S,
      G("Disponi",
         F("layer.arrange.portaInPrimoPiano", "Porta in primo piano", 2, "Ctrl+Shift+OemCloseBrackets", MaterialIconKind.ArrangeBringToFront, StatoFunzione.Completata),
         F("layer.arrange.portaAvanti", "Porta avanti", 2, "Ctrl+OemCloseBrackets", MaterialIconKind.ArrangeBringForward, StatoFunzione.Completata),
         F("layer.arrange.portaIndietro", "Porta indietro", 2, "Ctrl+OemOpenBrackets", MaterialIconKind.ArrangeSendBackward, StatoFunzione.Completata),
         F("layer.arrange.portaInFondo", "Porta in fondo", 2, "Ctrl+Shift+OemOpenBrackets", MaterialIconKind.ArrangeSendToBack, StatoFunzione.Completata),
         S,
         F("layer.arrange.inverti", "Inverti", 2, icona: MaterialIconKind.SwapVertical, stato: StatoFunzione.Completata)),
      G("Combina forme", [
         .. L("layer.combineShapes", 8, "Unisci forme", "Sottrai forma anteriore", "Interseca aree forme", "Escludi sovrapposizione"), S,
         F("layer.combineShapes.uniteAtOverlap", "Unisci forme nella sovrapposizione", 8),
         F("layer.combineShapes.subtractAtOverlap", "Sottrai forme nella sovrapposizione", 8),
         F("layer.combineShapes.mergeShapeComponents", "Unisci componenti forma", 8)]),
      F("layer.copyShapeAttributes", "Copia attributi forma", 8),
      F("layer.pasteShapeAttributes", "Incolla attributi forma", 8),
      S,
      G("Allinea", MaterialIconKind.AlignHorizontalLeft, L("layer.align", 3,
         "Bordi superiori", "Centri verticali", "Bordi inferiori", "-", "Bordi sinistri", "Centri orizzontali", "Bordi destri")),
      G("Distribuisci", L("layer.distribute", 3,
         "Bordi superiori", "Centri verticali", "Bordi inferiori", "-", "Bordi sinistri", "Centri orizzontali", "Bordi destri", "-", "Orizzontalmente", "Verticalmente")),
      S,
      F("layer.lockLayers", "Blocca livelli…", 2, icona: MaterialIconKind.LockOutline, stato: StatoFunzione.Completata),
      F("layer.toggleLockAll", "Blocca tutto", 2, "Ctrl+Divide", MaterialIconKind.Lock, StatoFunzione.Completata),
      F("layer.toggleLock", "Blocca o sblocca", 2, "Divide", stato: StatoFunzione.Completata),
      S,
      F("layer.linkLayers", "Collega livelli", 5, icona: MaterialIconKind.LinkVariant, stato: StatoFunzione.Completata),
      F("layer.selectLinked", "Seleziona livelli collegati", 5, icona: MaterialIconKind.SelectGroup, stato: StatoFunzione.Completata),
      S,
      F("layer.mergeDown", "Unisci sotto", 2, "Ctrl+E", MaterialIconKind.ArrowCollapseDown, StatoFunzione.Completata),
      F("layer.mergeGroup", "Unisci gruppo", 5, icona: MaterialIconKind.FolderDownloadOutline, stato: StatoFunzione.Completata),
      F("layer.mergeVisible", "Unisci visibili", 2, "Ctrl+Shift+E", MaterialIconKind.LayersOutline, StatoFunzione.Completata),
      F("layer.flattenImage", "Unisci immagine", 2, icona: MaterialIconKind.ImageOutline, stato: StatoFunzione.Completata),
      F("layer.stampVisible", "Timbra visibili", 2, "Ctrl+Alt+Shift+E", stato: StatoFunzione.Completata),
      F("layer.stampDown", "Timbra sotto", 2, "Ctrl+Alt+E", stato: StatoFunzione.Completata),
      S,
      G("Alone", L("layer.matting", 7, "Decontamina colori", "Rimuovi frangia…", "Rimuovi alone nero", "Rimuovi alone bianco")),
      S,
      F("layer.removeBackground", "Rimuovi sfondo", 7),
      F("layer.harmonize", "Armonizza", 7),
      F("layer.relight", "Nuovo livello di illuminazione", 7));

   private static GruppoCatalogo MenuTesto() => G("Testo",
      F("type.moreFonts", "Gestione font…", 8),
      G("Pannelli", L("type.panels", 8, "Carattere", "Paragrafo", "Glifi", "Stili carattere", "Stili paragrafo")),
      G("Anti-alias", L("type.antiAlias", 8, "Nessuno", "Nitido", "Forte", "Arrotondato", "Uniforme", "-", "LCD Windows", "Windows")),
      G("Orientamento", L("type.orientation", 8, "Orizzontale", "Verticale")),
      G("OpenType", [
         .. L("type.openType", 8,
            "Legature standard", "Legature contestuali", "Legature discrezionali", "Lettere ornate", "Alternative stilistiche", "Alternative per titoli",
            "Ornamenti", "Ordinali", "Frazioni"),
         F("type.openType.oldstyle", "Stile antico", 8),
         F("type.openType.justificationAlternates", "Alternative di giustificazione", 8),
         F("type.openType.proportionalMetrics", "Metrica proporzionale", 8),
         F("type.openType.romanItalics", "Corsivo romano", 8),
         S,
         F("type.openType.japanese78", "Giapponese 78", 8),
         F("type.openType.japaneseExpert", "Giapponese esperto", 8),
         F("type.openType.japaneseTraditional", "Giapponese tradizionale", 8),
         F("type.openType.kana", "Kana", 8),
         S,
         G("Set stilistici", [.. Enumerable.Range(1, 20).Select(n => (VoceCatalogo)F($"type.openType.stylisticSets.set{n}", $"Set {n}", 8))]),
         G("Numeri",
            F("type.openType.numerals.default", "Predefiniti", 8),
            S,
            F("type.openType.numerals.lining", "Allineati", 8),
            F("type.openType.numerals.oldstyle", "Stile antico", 8),
            F("type.openType.numerals.proportional", "Proporzionali", 8),
            F("type.openType.numerals.tabular", "Tabulari", 8),
            S,
            F("type.openType.numerals.proportionalLining", "Proporzionali allineati", 8),
            F("type.openType.numerals.tabularLining", "Tabulari allineati", 8),
            F("type.openType.numerals.proportionalOldstyle", "Proporzionali stile antico", 8),
            F("type.openType.numerals.tabularOldstyle", "Tabulari stile antico", 8))]),
      G("Testo dinamico", L("type.dynamic", 8, "Arco", "Blocco", "Curva", "Cerchio", "-", "Rilascia adattamento dinamico")),
      G("Dimensione anteprima font", L("type.fontPreviewSize", 8, "Piccola", "Media", "Grande", "Molto grande", "Enorme")),
      G("Opzioni lingua",
         F("type.languageOptions.defaultFeatures", "Funzioni predefinite", 8),
         F("type.languageOptions.eastAsian", "Funzioni per lingue asiatiche", 8),
         F("type.languageOptions.middleEastern", "Funzioni per lingue mediorientali", 8),
         S,
         F("type.languageOptions.verticalRomanAlignment", "Allineamento verticale standard dei caratteri latini", 8),
         F("type.languageOptions.tateChuYoko", "Tate-chu-yoko", 8),
         F("type.languageOptions.topToTopLeading", "Interlinea dall'alto all'alto", 8),
         F("type.languageOptions.bottomToBottomLeading", "Interlinea dal basso al basso", 8),
         S,
         F("type.languageOptions.ltrArabicDigits", "Cifre arabe da sinistra a destra", 8),
         F("type.languageOptions.rtlArabicDigits", "Cifre arabe da destra a sinistra", 8),
         F("type.languageOptions.hindiDigits", "Cifre hindi", 8),
         F("type.languageOptions.farsiDigits", "Cifre persiane", 8),
         F("type.languageOptions.kashidas", "Kashida", 8),
         S,
         F("type.languageOptions.defaultDirection", "Direzione predefinita", 8),
         F("type.languageOptions.ltrDirection", "Caratteri da sinistra a destra", 8),
         F("type.languageOptions.rtlDirection", "Caratteri da destra a sinistra", 8)),
      S,
      F("type.createWorkPath", "Crea tracciato di lavoro", 8),
      F("type.convertToShape", "Converti in forma", 8),
      F("type.rasterize", "Rasterizza livello testo", 8),
      S,
      F("type.convertToParagraph", "Converti in testo di paragrafo", 8),
      F("type.convertToPoint", "Converti in testo punto", 8),
      F("type.convertTextShapeType", "Converti tipo di forma del testo", 8),
      F("type.attachToPath", "Testo su tracciato", 8),
      F("type.fillPath", "Testo in area", 8),
      F("type.detachFromPath", "Rilascia testo dal tracciato", 8),
      F("type.warp", "Altera testo…", 8),
      S,
      F("type.matchFont", "Corrispondenza font…", 8),
      F("type.resolveMissingFonts", "Risolvi font mancanti…", 8),
      F("type.replaceAllMissingFonts", "Sostituisci tutti i font mancanti", 8),
      F("type.font.library", "Libreria font…", 8),
      F("type.pastePlaceholder", "Incolla testo segnaposto", 8),
      S,
      F("type.updateAll", "Aggiorna tutti i livelli di testo", 8),
      S,
      F("type.saveDefaultTypeStyles", "Salva stili di testo predefiniti", 8),
      F("type.loadDefaultTypeStyles", "Carica stili di testo predefiniti", 8));

   private static GruppoCatalogo MenuSelezione() => G("Selezione",
      F("select.all", "Tutto", 3, "Ctrl+A", MaterialIconKind.SelectAll),
      F("select.deselect", "Deseleziona", 3, "Ctrl+D", MaterialIconKind.SelectOff),
      F("select.reselect", "Riseleziona", 3, "Ctrl+Shift+D"),
      F("select.inverse", "Inversa", 3, "Ctrl+Shift+I", MaterialIconKind.SelectInverse),
      S,
      F("select.allLayers", "Tutti i livelli", 2, "Ctrl+Alt+A", stato: StatoFunzione.Completata),
      F("select.deselectLayers", "Deseleziona livelli", 2, stato: StatoFunzione.Completata),
      F("select.findLayers", "Trova livelli", 2, "Ctrl+Alt+Shift+F", MaterialIconKind.LayersSearchOutline, StatoFunzione.Completata),
      F("select.isolateLayers", "Isola livelli", 2, stato: StatoFunzione.Completata),
      S,
      F("select.colorRange", "Intervallo colori…", 3),
      F("select.focusArea", "Area a fuoco…", 7),
      F("select.subject", "Soggetto", 7, icona: MaterialIconKind.AccountOutline),
      F("select.sky", "Cielo", 7),
      F("select.detectFaces", "Rileva volti", 7),
      S,
      F("select.selectAndMask", "Seleziona e maschera…", 3, "Ctrl+Alt+R"),
      G("Modifica", L("select.modify", 3, "Bordo…", "Arrotonda…", "Espandi…", "Contrai…", "Sfuma…")),
      F("select.grow", "Estendi", 3),
      F("select.similar", "Simile", 3),
      F("select.float", "Rendi mobile la selezione", 3),
      F("select.drop", "Rilascia la selezione mobile", 3),
      F("select.refineEdge", "Migliora bordo (classico)…", 3),
      F("select.loadLuminosity", "Carica luminosità come selezione", 6),
      S,
      F("select.transform", "Trasforma selezione", 3),
      S,
      F("select.quickMask", "Modifica in modalità maschera veloce", 3, "Q"),
      S,
      F("select.load", "Carica selezione…", 3),
      F("select.save", "Salva selezione…", 3));

   private static GruppoCatalogo MenuFiltro() => G("Filtro",
      F("filter.last", "Ultimo filtro", 6, "Ctrl+Alt+F"),
      S,
      F("filter.convertForSmartFilters", "Converti per filtri avanzati", 6),
      S,
      F("filter.gallery", "Galleria filtri…", 6),
      F("filter.adaptiveWideAngle", "Grandangolo adattivo…", 6, "Ctrl+Alt+Shift+A"),
      F("filter.rawDevelop", "Filtro sviluppo RAW…", 6, "Ctrl+Shift+A"),
      F("filter.lensCorrection", "Correzione obiettivo…", 6, "Ctrl+Shift+R"),
      F("filter.liquify", "Fluidifica…", 6, "Ctrl+Shift+X"),
      F("filter.vanishingPoint", "Punto di fuga…", 6, "Ctrl+Alt+V"),
      F("filter.aiDenoise", "Riduzione disturbo con AI…", 7),
      F("filter.aiSharpen", "Nitidezza con AI…", 7),
      F("filter.neural", "Filtri neurali…", 7),
      F("filter.parametric", "Filtri parametrici…", 6),
      F("filter.lightLeaks", "Infiltrazioni di luce…", 6),
      S,
      G("Galleria sfocatura", L("filter.blurGallery", 6, "Sfocatura campo…", "Sfocatura iride…", "Spostamento inclinazione…", "Sfocatura tracciato…", "Sfocatura rotazione…")),
      G("Sfocatura", L("filter.blur", 6,
         "Controllo sfocatura…", "Effetto sfocatura", "Effetto sfocatura maggiore", "Sfocatura a riquadri…", "Sfocatura gaussiana…", "Sfocatura con obiettivo…",
         "Sfocatura in movimento…", "Sfocatura radiale…", "Sfocatura forma…", "Sfocatura migliore…", "Sfocatura superficie…")),
      G("Distorsione", L("filter.distort", 6,
         "Coordinate polari…", "Increspatura…", "Muovi…", "Onda…", "Pizzica…", "Ripple…", "Sfera…", "Spirale…", "Zigzag…"),
         S,
         F("filter.distort.shear", "Deformazione…", 6),
         F("filter.gallery.diffuseGlow", "Bagliore diffuso…", 6),
         F("filter.gallery.glass", "Vetro…", 6)),
      G("Disturbo", L("filter.noise", 6, "Aggiungi disturbo…", "Antipolvere", "Mediana…", "Polvere e grana…", "Riduci disturbo…")),
      G("Effetto pixel", L("filter.pixelate", 6, "Colore mezzetinte…", "Cristallizza…", "Frammento", "Mezzatinta…", "Mosaico…", "Puntinismo…", "Sfaccettatura")),
      G("Rendering", L("filter.render", 6,
         "Fiamma…", "Cornice…", "Albero…", "-", "Nuvole", "Nuvole in differenza", "Fibre…", "Effetti di luce…", "Riflesso lente…", "Reilluminazione…")),
      G("Contrasta", L("filter.sharpen", 6, "Contrasta", "Contrasta bordi", "Contrasta maggiormente", "Contrasta migliore…", "Maschera di contrasto…", "Riduci vibrazione…")),
      G("Stilizzazione", L("filter.stylize", 6,
         "Diffusione…", "Rilievo…", "Estrusione…", "Trova bordi", "Bordi brillanti…", "Solarizza", "Porzioni…", "Traccia contorno…", "Vento…", "Pittura a olio…")),
      G("Video", L("filter.video", 9, "Colori NTSC", "De-interlaccia…")),
      G("Artistico",
         F("filter.gallery.coloredPencil", "Matite colorate…", 6),
         F("filter.gallery.cutout", "Ritaglio…", 6),
         F("filter.gallery.dryBrush", "Pennello a secco…", 6),
         F("filter.gallery.filmGrain", "Grana pellicola…", 6),
         F("filter.gallery.fresco", "Affresco…", 6),
         F("filter.gallery.neonGlow", "Bagliore neon…", 6),
         F("filter.gallery.paintDaubs", "Colpi di pennello…", 6),
         F("filter.gallery.paletteKnife", "Spatola…", 6),
         F("filter.gallery.plasticWrap", "Pellicola plastica…", 6),
         F("filter.gallery.posterEdges", "Bordi poster…", 6),
         F("filter.gallery.roughPastels", "Pastelli su ruvido…", 6),
         F("filter.gallery.smudgeStick", "Sfumino a bastoncino…", 6),
         F("filter.gallery.underpainting", "Pittura di fondo…", 6),
         F("filter.gallery.watercolor", "Acquerello…", 6)),
      G("Pennellate",
         F("filter.gallery.accentedEdges", "Bordi accentuati…", 6),
         F("filter.gallery.angledStrokes", "Tratti angolati…", 6),
         F("filter.gallery.crosshatch", "Tratteggio incrociato…", 6),
         F("filter.gallery.darkStrokes", "Tratti scuri…", 6),
         F("filter.gallery.inkOutlines", "Contorni a inchiostro…", 6),
         F("filter.gallery.spatter", "Spruzzo…", 6),
         F("filter.gallery.sprayedStrokes", "Tratti spruzzati…", 6),
         F("filter.gallery.sumiE", "Sumi-e…", 6)),
      G("Schizzo",
         F("filter.gallery.basRelief", "Bassorilievo…", 6),
         F("filter.gallery.chalkCharcoal", "Gesso e carboncino…", 6),
         F("filter.gallery.charcoal", "Carboncino…", 6),
         F("filter.gallery.chrome", "Cromato…", 6),
         F("filter.gallery.conteCrayon", "Pastello Conté…", 6),
         F("filter.gallery.graphicPen", "Penna grafica…", 6),
         F("filter.gallery.halftonePattern", "Pattern mezzetinte…", 6),
         F("filter.gallery.notePaper", "Carta da lettere…", 6),
         F("filter.gallery.photocopy", "Fotocopia…", 6),
         F("filter.gallery.plaster", "Gesso…", 6),
         F("filter.gallery.reticulation", "Reticolo…", 6),
         F("filter.gallery.stamp", "Timbro…", 6),
         F("filter.gallery.tornEdges", "Bordi strappati…", 6),
         F("filter.gallery.waterPaper", "Carta bagnata…", 6)),
      G("Texture",
         F("filter.gallery.craquelure", "Craquelé…", 6),
         F("filter.gallery.grain", "Grana…", 6),
         F("filter.gallery.mosaicTiles", "Tessere di mosaico…", 6),
         F("filter.gallery.patchwork", "Patchwork…", 6),
         F("filter.gallery.stainedGlass", "Vetro colorato…", 6),
         F("filter.gallery.texturizer", "Applica texture…", 6)),
      G("Altro", L("filter.other", 6, "Accentua passaggio…", "HSB/HSL", "Massimo…", "Minimo…", "Personale…", "Sposta…", "-", "Colore in trasparenza…")),
      S,
      G("Plug-in",
         F("plugin.install", "Installa plug-in…", 1),
         F("plugin.manage", "Gestione plug-in…", 1),
         F("plugin.browse", "Sfoglia plug-in…", 1),
         F("plugin.panel", "Pannello plug-in", 1),
         S,
         F("plugin.reload", "Ricarica plug-in", 1),
         F("plugin.remove", "Rimuovi plug-in…", 1)));

   private static GruppoCatalogo MenuVista() => G("Vista",
      G("Imposta prova", L("view.proofSetup", 9,
         "Personale…", "-", "CMYK di lavoro", "Lastra ciano di lavoro", "Lastra magenta di lavoro", "Lastra gialla di lavoro", "Lastra nera di lavoro", "-",
         "RGB monitor", "RGB standard Internet (sRGB)", "-", "Daltonismo: protanopia", "Daltonismo: deuteranopia"),
         S,
         F("view.proofSetup.workingCmyPlate", "Lastre CMY di lavoro", 9),
         F("view.proofSetup.legacyMacintoshRgb", "RGB Macintosh legacy (gamma 1,8)", 9)),
      F("view.proofColors", "Colori di prova", 9, "Ctrl+Y"),
      F("view.gamutWarning", "Avviso gamma", 9, "Ctrl+Shift+Y"),
      G("Proporzioni pixel", [
         .. L("view.pixelAspectRatio", 9, "Quadrato", "Personalizzate…"), S,
         F("view.pixelAspectRatio.delete", "Elimina proporzioni pixel…", 9),
         F("view.pixelAspectRatio.reset", "Ripristina proporzioni pixel…", 9)]),
      F("view.pixelAspectRatioCorrection", "Correzione proporzioni pixel", 9),
      F("view.thirtyTwoBitPreviewOptions", "Opzioni anteprima 32 bit…", 9),
      S,
      F("view.zoomIn", "Ingrandisci", 2, "Ctrl+OemPlus", MaterialIconKind.MagnifyPlusOutline, stato: StatoFunzione.Completata),
      F("view.zoomOut", "Riduci", 2, "Ctrl+OemMinus", MaterialIconKind.MagnifyMinusOutline, stato: StatoFunzione.Completata),
      F("view.fitOnScreen", "Adatta allo schermo", 2, "Ctrl+D0", MaterialIconKind.FitToScreenOutline, stato: StatoFunzione.Completata),
      F("view.fitLayers", "Adatta livelli allo schermo", 2),
      F("view.fitArtboard", "Adatta tavola da disegno allo schermo", 5),
      F("view.actualPixels", "100%", 2, "Ctrl+D1", stato: StatoFunzione.Completata),
      F("view.zoom200", "200%", 2, stato: StatoFunzione.Completata),
      F("view.printSize", "Dimensioni di stampa", 2, stato: StatoFunzione.Completata),
      F("view.quickCompare", "Confronto rapido", 2),
      S,
      F("view.flipHorizontal", "Rifletti vista orizzontale", 2),
      F("view.rotateLeft", "Ruota vista a sinistra", 2),
      F("view.rotateRight", "Ruota vista a destra", 2),
      F("view.resetView", "Reimposta vista", 2),
      G("Modo schermo",
         F("view.screenMode.standard", "Modo schermo standard", 0, icona: MaterialIconKind.Monitor, stato: StatoFunzione.Completata),
         F("view.screenMode.fullWithMenu", "Modo a schermo intero con barra dei menu", 0, icona: MaterialIconKind.MonitorScreenshot, stato: StatoFunzione.Completata),
         F("view.screenMode.full", "Modo a schermo intero", 0, icona: MaterialIconKind.Fullscreen, stato: StatoFunzione.Completata),
         S,
         G("Colore del tavolo", MaterialIconKind.FormatColorFill,
            F("view.pasteboard.default", "Predefinito", 0, stato: StatoFunzione.Completata),
            F("view.pasteboard.black", "Nero", 0, stato: StatoFunzione.Completata),
            F("view.pasteboard.darkGray", "Grigio scuro", 0, stato: StatoFunzione.Completata),
            F("view.pasteboard.mediumGray", "Grigio medio", 0, stato: StatoFunzione.Completata),
            F("view.pasteboard.lightGray", "Grigio chiaro", 0, stato: StatoFunzione.Completata),
            F("view.pasteboard.custom", "Personale", 0, stato: StatoFunzione.Completata),
            S,
            F("view.pasteboard.selectCustom", "Scegli colore personale…", 0, icona: MaterialIconKind.Palette, stato: StatoFunzione.Completata))),
      S,
      F("view.extras", "Extra", 2, "Ctrl+H"),
      G("Mostra", [.. L("view.show", 2,
         "Bordi livello", "Bordi selezione", "Tracciato di destinazione", "Griglia", "Guide", "Guide della tavola", "Guide avanzate", "Sezioni", "Griglia pixel", "Conteggio", "Note"),
         F("view.show.canvasGuides", "Guide del quadro", 2),
         F("view.show.artboardNames", "Nomi delle tavole da disegno", 5),
         F("view.show.patternTileBounds", "Limiti della tessera del pattern", 4),
         F("view.show.mesh", "Rete", 3),
         F("view.show.editPins", "Spilli di modifica", 3),
         S,
         .. L("view.show", 2, "Opzioni extra…")]),
      S,
      F("view.rulers", "Righelli", 2, "Ctrl+R"),
      S,
      F("view.snap", "Ancoraggio", 2, "Ctrl+Shift+OemSemicolon"),
      G("Ancora a", L("view.snapTo", 2, "Guide", "Griglia", "Livelli", "Sezioni", "Limiti documento", "-", "Tutto", "Niente")),
      S,
      G("Guide", L("view.guides", 2,
         "Blocca guide", "Cancella guide", "Cancella guide selezionate", "-", "Nuova guida…", "Nuovo layout guide…", "Nuove guide da forma"),
         S,
         F("view.guides.editSelected", "Modifica guide selezionate…", 2),
         F("view.clearCanvasGuides", "Cancella guide del quadro", 2),
         F("view.clearSelectedArtboardGuides", "Cancella guide della tavola selezionata", 5)),
      S,
      F("view.lockSlices", "Blocca sezioni", 9),
      F("view.clearSlices", "Cancella sezioni", 9),
      S,
      F("view.patternPreview", "Anteprima pattern", 4),
      F("view.pixelArtPreview", "Anteprima pixel art", 2),
      S,
      F("view.theme", "Tema chiaro / scuro", 0, icona: MaterialIconKind.ThemeLightDark, stato: StatoFunzione.Completata));

   /// <summary>Il motivo per cui nasce ARPhoto: qui finiranno le funzioni personali dell'utente</summary>
   private static GruppoCatalogo MenuMieFunzioni() => G("Mie funzioni",
      F("ext.manager", "Gestione estensioni…", 1, icona: MaterialIconKind.PuzzleOutline),
      F("ext.reload", "Ricarica estensioni", 1, icona: MaterialIconKind.Refresh),
      S,
      F("ext.newCommand", "Nuova funzione personale…", 1, icona: MaterialIconKind.PlusBoxOutline));

   private static GruppoCatalogo MenuFinestra() => G("Finestra",
      G("Disponi", L("window.arrange", 2,
         "Affianca tutto verticalmente", "Affianca tutto orizzontalmente", "2 in orizzontale", "2 in verticale", "3 in orizzontale", "3 in verticale",
         "3 in pila", "4 affiancati", "6 affiancati", "-",
         "Riunisci tutto in schede", "-", "A cascata", "Affianca", "Rendi mobile nella finestra", "Rendi tutto mobile nelle finestre", "-",
         "Corrispondenza zoom", "Corrispondenza posizione", "Corrispondenza rotazione", "Corrispondenza tutto", "-", "Nuova finestra per il documento")),
      G("Area di lavoro",
         F("window.workspace.essentials", "Essenziali (predefinita)", 0, stato: StatoFunzione.Completata),
         F("window.workspace.photography", "Fotografia", 1),
         F("window.workspace.painting", "Pittura", 1),
         F("window.workspace.graphicWeb", "Grafica e Web", 1),
         F("window.workspace.motion", "Movimento", 1),
         F("window.workspace.coreTools", "Strumenti di base", 1),
         S,
         F("window.workspace.reset", "Ripristina Essenziali", 0, stato: StatoFunzione.Completata),
         F("window.workspace.new", "Nuova area di lavoro…", 1),
         F("window.workspace.delete", "Elimina area di lavoro…", 1),
         F("window.workspace.lock", "Blocca area di lavoro", 1)),
      S,
      F("window.panel.azioni", "Azioni", 10, "Alt+F9"),
      F("window.panel.regolazioni", "Regolazioni", 5),
      F("window.panel.impostazioniPennello", "Impostazioni pennello", 4, "F5"),
      F("window.panel.pennelli", "Pennelli", 4),
      F("window.panel.canali", "Canali", 5),
      F("window.panel.carattere", "Carattere", 8),
      F("window.panel.stiliCarattere", "Stili carattere", 8),
      F("window.panel.origineClone", "Origine clone", 7),
      F("window.panel.colore", "Colore", 4, "F6"),
      F("window.panel.glifi", "Glifi", 8),
      F("window.panel.sfumature", "Sfumature", 4),
      F("window.panel.istogramma", "Istogramma", 6),
      F("window.panel.cronologia", "Cronologia", 2, stato: StatoFunzione.Completata),
      F("window.panel.info", "Info", 2, "F8"),
      F("window.panel.composizioni", "Composizioni livelli", 5),
      F("window.panel.livelli", "Livelli", 2, "F7", stato: StatoFunzione.Completata),
      F("window.panel.misurazioni", "Registro misurazioni", 6),
      F("window.panel.tastiModificatori", "Tasti modificatori", 1),
      F("window.panel.navigatore", "Navigatore", 2),
      F("window.panel.note", "Note", 9),
      F("window.panel.paragrafo", "Paragrafo", 8),
      F("window.panel.stiliParagrafo", "Stili paragrafo", 8),
      F("window.panel.tracciati", "Tracciati", 8),
      F("window.panel.pattern", "Pattern", 4),
      F("window.panel.proprieta", "Proprietà", 2),
      F("window.panel.forme", "Forme", 8),
      F("window.panel.stili", "Stili", 5),
      F("window.panel.campioni", "Campioni", 4),
      F("window.panel.timeline", "Timeline", 9),
      F("window.panel.predefinitiStrumento", "Predefiniti strumento", 4),
      F("window.panel.roadmap", "Roadmap funzioni", 0, stato: StatoFunzione.Completata),
      S,
      F("window.options", "Opzioni", 0, stato: StatoFunzione.Completata),
      F("window.tools", "Strumenti", 0, stato: StatoFunzione.Completata),
      F("window.contextualTaskBar", "Barra delle attività contestuale", 7));

   private static GruppoCatalogo MenuAiuto() => G("Aiuto",
      F("help.home", "Home", 0, icona: MaterialIconKind.HomeOutline, stato: StatoFunzione.Completata),
      F("help.roadmap", "Roadmap funzioni", 0, icona: MaterialIconKind.MapOutline, stato: StatoFunzione.Completata),
      S,
      F("help.guide", "Guida di ARPhoto", 1, "F1", MaterialIconKind.HelpCircleOutline),
      F("help.tutorials", "Esercitazioni", 1),
      F("help.whatsNew", "Novità", 1),
      S,
      F("help.updates", "Aggiornamenti…", 1, icona: MaterialIconKind.Update, stato: StatoFunzione.Completata),
      F("help.gpuCompatibility", "Compatibilità GPU…", 2),
      F("help.pluginsInfo", "Informazioni sui plug-in…", 1),
      S,
      F("help.systemInfo", "Info sistema…", 1),
      F("help.log", "Apri cartella dei log", 1),
      F("help.exportLanguage", "Esporta testi da tradurre", 0, icona: MaterialIconKind.Translate, stato: StatoFunzione.Completata),
      S,
      F("help.about", "Informazioni su ARPhoto", 0, icona: MaterialIconKind.InformationOutline, stato: StatoFunzione.Completata));

   #endregion

   #region Strumenti

   private static List<GruppoCatalogo> GruppiStrumenti() =>
   [
      G("Sposta", MaterialIconKind.CursorMove,
         F("tool.move", "Strumento Sposta", 3, "V", MaterialIconKind.CursorMove),
         F("tool.artboard", "Strumento Tavola da disegno", 5, "V", MaterialIconKind.ViewGridPlusOutline)),
      G("Selezione", MaterialIconKind.SelectionDrag,
         F("tool.rectMarquee", "Selezione rettangolare", 3, "M", MaterialIconKind.SelectionDrag),
         F("tool.ellipseMarquee", "Selezione ellittica", 3, "M", MaterialIconKind.SelectionEllipse),
         F("tool.rowMarquee", "Selezione riga singola", 3, icona: MaterialIconKind.ArrowExpandHorizontal),
         F("tool.columnMarquee", "Selezione colonna singola", 3, icona: MaterialIconKind.ArrowExpandVertical)),
      G("Lazo", MaterialIconKind.Lasso,
         F("tool.lasso", "Lazo", 3, "L", MaterialIconKind.Lasso),
         F("tool.polygonLasso", "Lazo poligonale", 3, "L", MaterialIconKind.VectorPolygon),
         F("tool.magneticLasso", "Lazo magnetico", 3, "L", MaterialIconKind.Magnet),
         F("tool.selectionBrush", "Pennello selezione", 3, icona: MaterialIconKind.BrushVariant)),
      G("Selezione oggetto", MaterialIconKind.AutoFix,
         F("tool.objectSelection", "Selezione oggetto", 7, "W", MaterialIconKind.SelectionSearch),
         F("tool.quickSelection", "Selezione rapida", 3, "W", MaterialIconKind.BrushOutline),
         F("tool.magicWand", "Bacchetta magica", 3, "W", MaterialIconKind.AutoFix)),
      G("Taglierina", MaterialIconKind.Crop,
         F("tool.crop", "Taglierina", 3, "C", MaterialIconKind.Crop),
         F("tool.perspectiveCrop", "Taglierina prospettica", 3, "C", MaterialIconKind.CropFree),
         F("tool.slice", "Sezione", 9, "C", MaterialIconKind.Knife),
         F("tool.sliceSelect", "Selezione sezione", 9, "C", MaterialIconKind.CursorDefaultOutline)),
      G("Cornice", MaterialIconKind.ImageFilterCenterFocus,
         F("tool.frame", "Strumento Cornice", 5, "K", MaterialIconKind.ImageFilterCenterFocus)),
      G("Contagocce", MaterialIconKind.Eyedropper,
         F("tool.eyedropper", "Contagocce", 4, "I", MaterialIconKind.Eyedropper),
         F("tool.colorSampler", "Campionatore colore", 4, "I", MaterialIconKind.EyedropperPlus),
         F("tool.ruler", "Righello", 6, "I", MaterialIconKind.Ruler),
         F("tool.note", "Nota", 9, "I", MaterialIconKind.NoteOutline),
         F("tool.count", "Conteggio", 6, "I", MaterialIconKind.Counter)),
      G("Correttivo", MaterialIconKind.Bandage,
         F("tool.spotHealing", "Pennello correttivo al volo", 7, "J", MaterialIconKind.Bandage),
         F("tool.remove", "Rimuovi", 7, "J", MaterialIconKind.Eraser),
         F("tool.healingBrush", "Pennello correttivo", 7, "J", MaterialIconKind.Bandage),
         F("tool.patch", "Toppa", 7, "J", MaterialIconKind.Texture),
         F("tool.contentAwareMove", "Sposta in base al contenuto", 7, "J", MaterialIconKind.ArrowAll),
         F("tool.redEye", "Occhi rossi", 7, "J", MaterialIconKind.EyeOutline)),
      G("Pennello", MaterialIconKind.Brush,
         F("tool.brush", "Pennello", 4, "B", MaterialIconKind.Brush),
         F("tool.pencil", "Matita", 4, "B", MaterialIconKind.Pencil),
         F("tool.colorReplacement", "Sostituzione colore", 4, "B", MaterialIconKind.Palette),
         F("tool.mixerBrush", "Pennello miscela", 4, "B", MaterialIconKind.BrushVariant),
         F("tool.adjustmentBrush", "Pennello regolazione", 6, "B", MaterialIconKind.Tune)),
      G("Timbro", MaterialIconKind.Stamper,
         F("tool.cloneStamp", "Timbro clone", 7, "S", MaterialIconKind.Stamper),
         F("tool.patternStamp", "Timbro con pattern", 7, "S", MaterialIconKind.Texture)),
      G("Pennello storia", MaterialIconKind.History,
         F("tool.historyBrush", "Pennello storia", 4, "Y", MaterialIconKind.History),
         F("tool.artHistoryBrush", "Pennello artistico storia", 4, "Y", MaterialIconKind.Draw)),
      G("Gomma", MaterialIconKind.Eraser,
         F("tool.eraser", "Gomma", 4, "E", MaterialIconKind.Eraser),
         F("tool.backgroundEraser", "Gomma per sfondo", 4, "E", MaterialIconKind.EraserVariant),
         F("tool.magicEraser", "Gomma magica", 4, "E", MaterialIconKind.AutoFix)),
      G("Sfumatura", MaterialIconKind.GradientHorizontal,
         F("tool.gradient", "Sfumatura", 4, "G", MaterialIconKind.GradientHorizontal),
         F("tool.paintBucket", "Secchiello", 4, "G", MaterialIconKind.FormatColorFill)),
      G("Sfocatura", MaterialIconKind.WaterOutline,
         F("tool.blur", "Sfoca", 4, icona: MaterialIconKind.WaterOutline),
         F("tool.sharpen", "Nitidezza", 4, icona: MaterialIconKind.TriangleOutline),
         F("tool.smudge", "Sfumino", 4, icona: MaterialIconKind.HandPointingUp)),
      G("Scherma", MaterialIconKind.CircleHalfFull,
         F("tool.dodge", "Scherma", 4, "O", MaterialIconKind.CircleHalfFull),
         F("tool.burn", "Brucia", 4, "O", MaterialIconKind.Fire),
         F("tool.sponge", "Spugna", 4, "O", MaterialIconKind.WaterPercent)),
      G("Penna", MaterialIconKind.FountainPenTip,
         F("tool.pen", "Penna", 8, "P", MaterialIconKind.FountainPenTip),
         F("tool.freeformPen", "Penna a mano libera", 8, "P", MaterialIconKind.Draw),
         F("tool.curvaturePen", "Penna curvatura", 8, "P", MaterialIconKind.VectorCurve),
         F("tool.addAnchor", "Aggiungi punto di ancoraggio", 8, icona: MaterialIconKind.VectorPointPlus),
         F("tool.deleteAnchor", "Elimina punto di ancoraggio", 8, icona: MaterialIconKind.VectorPointMinus),
         F("tool.convertPoint", "Converti punto", 8, icona: MaterialIconKind.VectorPoint)),
      G("Testo", MaterialIconKind.FormatText,
         F("tool.typeHorizontal", "Testo orizzontale", 8, "T", MaterialIconKind.FormatText),
         F("tool.typeVertical", "Testo verticale", 8, "T", MaterialIconKind.FormatTextRotationVertical),
         F("tool.typeMaskHorizontal", "Maschera testo orizzontale", 8, "T", MaterialIconKind.FormatTextVariantOutline),
         F("tool.typeMaskVertical", "Maschera testo verticale", 8, "T", MaterialIconKind.FormatTextVariant)),
      G("Selezione tracciato", MaterialIconKind.CursorDefaultOutline,
         F("tool.pathSelection", "Selezione tracciato", 8, "A", MaterialIconKind.CursorDefault),
         F("tool.directSelection", "Selezione diretta", 8, "A", MaterialIconKind.CursorDefaultOutline)),
      G("Forme", MaterialIconKind.ShapeOutline,
         F("tool.rectangle", "Rettangolo", 8, "U", MaterialIconKind.RectangleOutline),
         F("tool.ellipse", "Ellisse", 8, "U", MaterialIconKind.EllipseOutline),
         F("tool.triangle", "Triangolo", 8, "U", MaterialIconKind.TriangleOutline),
         F("tool.polygon", "Poligono", 8, "U", MaterialIconKind.HexagonOutline),
         F("tool.line", "Linea", 8, "U", MaterialIconKind.VectorLine),
         F("tool.customShape", "Forma personale", 8, "U", MaterialIconKind.StarOutline)),
      G("Mano", MaterialIconKind.HandBackRightOutline,
         F("tool.hand", "Mano", 2, "H", MaterialIconKind.HandBackRightOutline, stato: StatoFunzione.Completata),
         F("tool.rotateView", "Ruota vista", 2, "R", MaterialIconKind.RotateLeft)),
      G("Zoom", MaterialIconKind.MagnifyPlusOutline,
         F("tool.zoom", "Zoom", 2, "Z", MaterialIconKind.MagnifyPlusOutline, stato: StatoFunzione.Completata))
   ];

   #endregion
}
