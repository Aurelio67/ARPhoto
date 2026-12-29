using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;
using ARPhoto.ViewModels.Pannelli;
using Dock.Avalonia.Controls;
using Dock.Model.Controls;
using Dock.Model.Core;
using Dock.Model.Mvvm;
using Dock.Model.Mvvm.Controls;

namespace ARPhoto.ViewModels.Dock;

/// <summary>
/// Disposizione dei pannelli dell'area di lavoro "Essenziali":
/// documenti al centro; a destra Colore/Campioni/Sfumature/Pattern, Proprietà/Regolazioni/Stili, Livelli/Canali/Tracciati;
/// sul bordo destro, a scomparsa, la colonna dei pannelli usati meno spesso (Cronologia, Navigatore, Info...).
/// </summary>
public sealed class ARPhotoDockFactory : Factory
{
   public const string ZonaAlto = "DestraAlto";
   public const string ZonaMedio = "DestraMedio";
   public const string ZonaBasso = "DestraBasso";
   public const string ZonaLaterale = "Laterale";

   //Ogni pannello ricorda la sua zona: chiuso e poi riaperto dal menu Finestra torna lì
   private readonly Dictionary<string, (PannelloViewModel Pannello, string Zona)> _pannelli = [];
   private readonly Dictionary<string, ToolDock> _zone = [];
   private IDocumentDock? _documenti;
   //Contatore dei documenti nuovi ("Senza titolo-N") e di tutte le schede aperte (Id della scheda)
   private int _numeroSenzaTitolo;
   private int _numeroSchede;

   public ARPhotoDockFactory()
   {
      Lingua.Istanza.Cambiata += () =>
      {
         foreach ((PannelloViewModel pannello, _) in _pannelli.Values)
         {
            pannello.AggiornaTesti();
         }

         if (_documenti is DocumentDock documenti)
         {
            documenti.EmptyContent = TestoNessunDocumento;
         }
      };
   }

   private static string TestoNessunDocumento => Lingua.Istanza.T("documenti.nessuno");

   /// <summary>Si è aperto o chiuso un documento, o è cambiato quello attivo</summary>
   public event Action? DocumentiCambiati;

   /// <summary>Una scheda con modifiche non salvate chiede di chiudersi (crocetta, Chiudi): va chiesto cosa fare</summary>
   public event Action<DocumentoViewModel>? ChiusuraDaConfermare;

   /// <summary>Tutti i pannelli, anche quelli chiusi</summary>
   public IEnumerable<PannelloViewModel> Pannelli => _pannelli.Values.Select(v => v.Pannello);

   /// <summary>Il pannello Cronologia, che segue il documento attivo</summary>
   public CronologiaViewModel Cronologia { get; private set; } = new() { Id = "cronologia", TitoloBase = "Cronologia", Icona = MaterialIconKind.History };

   /// <summary>Il pannello Livelli, che segue il documento attivo</summary>
   public LivelliViewModel Livelli { get; private set; } = new() { Id = "livelli", TitoloBase = "Livelli", Icona = MaterialIconKind.LayersOutline };

   /// <summary>Il pannello Proprietà, che segue il documento attivo</summary>
   public ProprietaViewModel Proprieta { get; private set; } = new() { Id = "proprieta", TitoloBase = "Proprietà", Icona = MaterialIconKind.TuneVariant };

   /// <summary>Il pannello Regolazioni, che aggiunge al documento attivo</summary>
   public RegolazioniViewModel Regolazioni { get; private set; } = new() { Id = "regolazioni", TitoloBase = "Regolazioni", Icona = MaterialIconKind.CircleHalfFull };

   /// <summary>Il pannello Stili, che segue il documento attivo</summary>
   public StiliViewModel Stili { get; private set; } = new() { Id = "stili", TitoloBase = "Stili", Icona = MaterialIconKind.AutoFix };

   public DocumentoViewModel? DocumentoAttivo => _documenti?.ActiveDockable as DocumentoViewModel;

   public int NumeroDocumenti => _documenti?.VisibleDockables?.OfType<DocumentoViewModel>().Count() ?? 0;

   public override IRootDock CreateLayout()
   {
      _pannelli.Clear();
      _zone.Clear();

      #region Pannelli

      //Colonna principale di destra
      PannelloViewModel colore = Pannello("colore", "Colore", MaterialIconKind.Palette, ZonaAlto, 4,
         "Colore di primo piano e di sfondo, scelto con lo spettro o con i valori.",
         "Quadrato colore, ruota e cursori (HSB, RGB, Lab, CMYK)", "Valore esadecimale da copiare e incollare", "Avviso colore fuori gamma di stampa",
         "Colori recenti (miglioria: storico dei colori usati)");
      PannelloViewModel campioni = Pannello("campioni", "Campioni", MaterialIconKind.GridLarge, ZonaAlto, 4,
         "Raccolte di colori salvati, in gruppi.",
         "Gruppi di campioni con ricerca", "Aggiungi il colore attuale", "Importa ed esporta ACO e ASE");
      PannelloViewModel sfumature = Pannello("sfumature", "Sfumature", MaterialIconKind.GradientHorizontal, ZonaAlto, 4,
         "Sfumature predefinite da usare con lo strumento e i livelli di riempimento.",
         "Gruppi di sfumature con anteprima", "Trascina sul quadro per creare un livello sfumatura", "Importa sfumature GRD");
      PannelloViewModel pattern = Pannello("pattern", "Pattern", MaterialIconKind.Texture, ZonaAlto, 4,
         "Motivi ripetibili per riempimenti, timbro e stili.",
         "Gruppi di pattern con ricerca", "Definisci pattern dalla selezione", "Importa pattern PAT");

      ProprietaViewModel proprieta = new()
      {
         Id = "proprieta",
         TitoloBase = "Proprietà",
         Title = "Proprietà",
         Icona = MaterialIconKind.TuneVariant,
         Fase = 5,
         DescrizioneBase = "Densità, sfumatura e comandi della maschera di livello; poi le proprietà del livello o dello strumento attivo, senza aprire finestre.",
         ContenutiBase =
         [
            "Trasforma: larghezza, altezza, X, Y, rotazione, rifletti", "Allinea e distribuisci", "Azioni rapide: rimuovi sfondo, seleziona soggetto",
            "Parametri del livello di testo selezionato"
         ],
         CanClose = true,
         CanFloat = true
      };
      _pannelli[proprieta.Id] = (proprieta, ZonaMedio);
      Proprieta = proprieta;
      RegolazioniViewModel regolazioni = new()
      {
         Id = "regolazioni",
         TitoloBase = "Regolazioni",
         Title = "Regolazioni",
         Icona = MaterialIconKind.CircleHalfFull,
         Fase = 5,
         CanClose = true,
         CanFloat = true
      };
      _pannelli[regolazioni.Id] = (regolazioni, ZonaMedio);
      Regolazioni = regolazioni;
      StiliViewModel stili = new()
      {
         Id = "stili",
         TitoloBase = "Stili",
         Title = "Stili",
         Icona = MaterialIconKind.AutoFix,
         Fase = 5,
         CanClose = true,
         CanFloat = true
      };
      _pannelli[stili.Id] = (stili, ZonaMedio);
      Stili = stili;

      LivelliViewModel livelli = new()
      {
         Id = "livelli",
         TitoloBase = "Livelli",
         Title = "Livelli",
         Icona = MaterialIconKind.LayersOutline,
         Fase = 2,
         CanClose = true,
         CanFloat = true
      };
      _pannelli[livelli.Id] = (livelli, ZonaBasso);
      Livelli = livelli;
      PannelloViewModel canali = Pannello("canali", "Canali", MaterialIconKind.Tune, ZonaBasso, 5,
         "Canali di colore e canali alfa (selezioni salvate).",
         "Composito RGB e singoli canali", "Canali alfa e tinte piatte", "Carica il canale come selezione");
      PannelloViewModel tracciati = Pannello("tracciati", "Tracciati", MaterialIconKind.VectorCurve, ZonaBasso, 8,
         "Tracciati vettoriali creati con la penna o dalle forme.",
         "Tracciato di lavoro e tracciati salvati", "Riempi, traccia, converti in selezione", "Tracciato di ritaglio");

      //Colonna a scomparsa sul bordo
      CronologiaViewModel cronologia = new()
      {
         Id = "cronologia",
         TitoloBase = "Cronologia",
         Title = "Cronologia",
         Icona = MaterialIconKind.History,
         Fase = 2,
         CanClose = true,
         CanFloat = true
      };
      _pannelli[cronologia.Id] = (cronologia, ZonaLaterale);
      Cronologia = cronologia;
      PannelloViewModel navigatore = Pannello("navigatore", "Navigatore", MaterialIconKind.Compass, ZonaLaterale, 2,
         "Miniatura del documento con il riquadro della parte in vista.",
         "Trascina il riquadro per spostarti", "Cursore e campo dello zoom");
      PannelloViewModel istogramma = Pannello("istogramma", "Istogramma", MaterialIconKind.ChartBar, ZonaLaterale, 6,
         "Distribuzione dei toni del documento o della selezione.",
         "Canali RGB, luminosità e colori", "Statistiche: media, deviazione, mediana, pixel");
      PannelloViewModel info = Pannello("info", "Info", MaterialIconKind.InformationOutline, ZonaLaterale, 2,
         "Valori del colore sotto il puntatore e misure della selezione.",
         "RGB e CMYK sotto il puntatore", "Posizione X, Y e dimensioni della selezione", "Campionatori colore fissi");
      PannelloViewModel pennelli = Pannello("pennelli", "Pennelli", MaterialIconKind.Brush, ZonaLaterale, 4,
         "Raccolta delle punte e dei predefiniti dei pennelli.",
         "Gruppi di pennelli con ricerca e anteprima del tratto", "Importa pennelli ABR", "Pennello da immagine");
      PannelloViewModel impostazioniPennello = Pannello("impostazioniPennello", "Impostazioni pennello", MaterialIconKind.BrushVariant, ZonaLaterale, 4,
         "Dinamiche della punta: forma, dispersione, trama, colore, trasferimento, levigatura.",
         "Forma e spaziatura della punta", "Pressione e inclinazione della penna", "Anteprima del tratto dal vivo");
      PannelloViewModel azioni = Pannello("azioni", "Azioni", MaterialIconKind.PlaylistPlay, ZonaLaterale, 10,
         "Sequenze di comandi registrate da ripetere su altre immagini.",
         "Registra, esegui, modifica i passi", "Set di azioni, importa ATN", "Batch e droplet");
      PannelloViewModel carattere = Pannello("carattere", "Carattere", MaterialIconKind.FormatFont, ZonaLaterale, 8,
         "Font, dimensione, interlinea, crenatura e colore del testo.",
         "Famiglia e stile del font con anteprima", "Interlinea, crenatura, spaziatura, scala", "Funzioni OpenType");
      PannelloViewModel paragrafo = Pannello("paragrafo", "Paragrafo", MaterialIconKind.FormatParagraph, ZonaLaterale, 8,
         "Allineamento, rientri e spaziatura dei paragrafi.",
         "Allineamento e giustificazione", "Rientri e spazio prima/dopo", "Sillabazione");
      PannelloViewModel glifi = Pannello("glifi", "Glifi", MaterialIconKind.Alphabetical, ZonaLaterale, 8,
         "Tutti i caratteri del font, da inserire con un clic.",
         "Ricerca per nome o codice Unicode", "Glifi usati di recente");
      RoadmapViewModel roadmap = new()
      {
         Id = "roadmap",
         TitoloBase = "Roadmap funzioni",
         Icona = MaterialIconKind.MapOutline,
         Fase = 0,
         CanClose = true,
         CanFloat = true
      };
      _pannelli[roadmap.Id] = (roadmap, ZonaLaterale);

      //Pannelli che non stanno nell'area di lavoro iniziale: dal menu Finestra si aprono come schede accanto a Proprietà
      _ = Pannello("stiliCarattere", "Stili carattere", MaterialIconKind.FormatLetterCase, ZonaMedio, 8, "Stili di carattere riutilizzabili.");
      _ = Pannello("stiliParagrafo", "Stili paragrafo", MaterialIconKind.FormatPilcrow, ZonaMedio, 8, "Stili di paragrafo riutilizzabili.");
      _ = Pannello("composizioni", "Composizioni livelli", MaterialIconKind.LayersTripleOutline, ZonaMedio, 5,
         "Stati salvati di visibilità, posizione e stile dei livelli, per varianti dello stesso documento.");
      _ = Pannello("origineClone", "Origine clone", MaterialIconKind.Stamper, ZonaMedio, 7,
         "Fino a cinque origini per il timbro clone e il pennello correttivo, con sovrapposizione.");
      _ = Pannello("misurazioni", "Registro misurazioni", MaterialIconKind.Ruler, ZonaMedio, 6,
         "Misure fatte con righello, conteggio e selezioni, esportabili.");
      _ = Pannello("tastiModificatori", "Tasti modificatori", MaterialIconKind.KeyboardOutline, ZonaMedio, 1,
         "Shift, Ctrl e Alt da toccare: per tavolette e schermi touch senza tastiera.");
      _ = Pannello("note", "Note", MaterialIconKind.NoteOutline, ZonaMedio, 9, "Note di testo appuntate sul documento.");
      _ = Pannello("forme", "Forme", MaterialIconKind.ShapeOutline, ZonaMedio, 8, "Forme personali predefinite, importa forme CSH.");
      _ = Pannello("timeline", "Timeline", MaterialIconKind.Filmstrip, ZonaMedio, 9, "Animazione a fotogrammi e livelli video.");
      _ = Pannello("predefinitiStrumento", "Predefiniti strumento", MaterialIconKind.ToolboxOutline, ZonaMedio, 4,
         "Impostazioni salvate degli strumenti (es. pennello 30 px al 50%).");

      #endregion

      #region Zone

      ToolDock alto = Zona(ZonaAlto, 0.28, colore, colore, campioni, sfumature, pattern);
      ToolDock medio = Zona(ZonaMedio, 0.32, proprieta, proprieta, regolazioni, stili);
      ToolDock basso = Zona(ZonaBasso, 0.40, livelli, livelli, canali, tracciati);
      ToolDock laterale = Zona(ZonaLaterale, 0.2, cronologia,
         cronologia, navigatore, istogramma, info, pennelli, impostazioniPennello, azioni, carattere, paragrafo, glifi, roadmap);
      laterale.IsCollapsable = true;

      #endregion

      DocumentDock documenti = new()
      {
         Id = "Documenti",
         Title = "Documenti",
         IsCollapsable = false,
         Proportion = 0.78,
         CanCreateDocument = false,
         //Al posto del testo inglese del componente: si vede quando l'area di lavoro è aperta senza documenti
         EmptyContent = TestoNessunDocumento
      };
      _documenti = documenti;

      ProportionalDock destra = new()
      {
         Id = "Destra",
         Orientation = Orientation.Vertical,
         Proportion = 0.22,
         VisibleDockables = CreateList<IDockable>(alto, new ProportionalDockSplitter(), medio, new ProportionalDockSplitter(), basso)
      };

      ProportionalDock principale = new()
      {
         Id = "Principale",
         Orientation = Orientation.Horizontal,
         VisibleDockables = CreateList<IDockable>(documenti, new ProportionalDockSplitter(), destra, laterale)
      };

      IRootDock root = CreateRootDock();
      root.Id = "Root";
      root.IsCollapsable = false;
      root.VisibleDockables = CreateList<IDockable>(principale);
      root.ActiveDockable = principale;
      root.DefaultDockable = principale;
      return root;
   }

   public override void InitLayout(IDockable layout)
   {
      HostWindowLocator = new Dictionary<string, Func<IHostWindow?>>
      {
         [nameof(IDockWindow)] = () => new Views.FinestraPannello()
      };

      base.InitLayout(layout);

      //Titoli nella lingua in uso
      foreach ((PannelloViewModel pannello, _) in _pannelli.Values)
      {
         pannello.AggiornaTesti();
      }

      //Colonna laterale a scomparsa: si apre sopra i pannelli solo quando serve
      if (_zone.TryGetValue(ZonaLaterale, out ToolDock? laterale))
      {
         foreach (PannelloViewModel pannello in laterale.VisibleDockables?.OfType<PannelloViewModel>().ToList() ?? [])
         {
            pannello.SetPinnedBounds(0, 0, 340, 520);
            PinDockable(pannello);
         }
      }
   }

   public override void OnActiveDockableChanged(IDockable? dockable)
   {
      base.OnActiveDockableChanged(dockable);
      if (dockable is DocumentoViewModel)
      {
         DocumentiCambiati?.Invoke();
      }
   }

   public override void OnDockableClosed(IDockable? dockable)
   {
      base.OnDockableClosed(dockable);
      if (dockable is DocumentoViewModel documento)
      {
         //I pixel di un documento chiuso non servono più: si libera subito la memoria
         documento.Dispose();
         DocumentiCambiati?.Invoke();
      }
   }

   /// <summary>Nuovo documento con lo Sfondo bianco in una nuova scheda</summary>
   public DocumentoViewModel NuovoDocumento(int larghezza, int altezza, double risoluzione) =>
      NuovoDocumento(new FormatoDocumento { Larghezza = larghezza, Altezza = altezza, Risoluzione = risoluzione }, null);

   /// <summary>Nome del prossimo documento senza titolo ("Senza titolo-3"), proposto dalla finestra Nuovo</summary>
   public string ProssimoSenzaTitolo => Lingua.Istanza.F("documento.senzaTitolo", _numeroSenzaTitolo + 1);

   /// <summary>
   /// Nuovo documento nel formato, in una nuova scheda. Senza nome (o con quello proposto) prende il prossimo "Senza titolo";
   /// il numero va avanti solo quando lo si usa
   /// </summary>
   public DocumentoViewModel NuovoDocumento(FormatoDocumento formato, string? nome)
   {
      DocumentoViewModel documento = DocumentoViewModel.Nuovo(NomeNuovo(nome, usa: false), formato);
      _ = NomeNuovo(nome, usa: true);
      return AggiungiDocumento(documento);
   }

   /// <summary>Il nome di un documento nuovo: quello scritto o, se manca, il prossimo "Senza titolo" (<paramref name="usa"/> manda avanti il numero)</summary>
   public string NomeNuovo(string? nome, bool usa = true)
   {
      if (!string.IsNullOrWhiteSpace(nome) && nome.Trim() != ProssimoSenzaTitolo)
      {
         return nome.Trim();
      }

      string prossimo = ProssimoSenzaTitolo;
      if (usa)
      {
         _numeroSenzaTitolo++;
      }

      return prossimo;
   }

   /// <summary>Documento aperto da un file, già aperto in una scheda (stesso percorso), o null</summary>
   public DocumentoViewModel? TrovaDocumento(string percorso)
   {
      string completo = Path.GetFullPath(percorso);
      return _documenti?.VisibleDockables?.OfType<DocumentoViewModel>()
         .FirstOrDefault(d => Servizi.Sistema.Percorsi.Equals(d.Percorso, completo));
   }

   /// <summary>Porta in primo piano la scheda del documento</summary>
   public void AttivaDocumento(DocumentoViewModel documento)
   {
      if (_documenti is not null)
      {
         SetActiveDockable(documento);
         SetFocusedDockable(_documenti, documento);
      }
   }

   /// <summary>Mette il documento in una nuova scheda e la rende attiva</summary>
   public DocumentoViewModel AggiungiDocumento(DocumentoViewModel documento)
   {
      _numeroSchede++;
      documento.Id = "documento" + _numeroSchede;
      documento.CanClose = true;
      documento.CanFloat = true;
      documento.ChiusuraDaConfermare += d => ChiusuraDaConfermare?.Invoke(d);

      if (_documenti is not null)
      {
         AddDockable(_documenti, documento);
         SetActiveDockable(documento);
         SetFocusedDockable(_documenti, documento);
      }

      DocumentiCambiati?.Invoke();
      return documento;
   }

   /// <summary>Le schede dei documenti, nell'ordine in cui stanno</summary>
   public IReadOnlyList<DocumentoViewModel> Documenti => [.. _documenti?.VisibleDockables?.OfType<DocumentoViewModel>() ?? []];

   /// <summary>Chiude la scheda (con modifiche non salvate solo se la chiusura è già confermata)</summary>
   public void Chiudi(DocumentoViewModel documento) => CloseDockable(documento);

   /// <summary>Il pannello è nell'area di lavoro (anche a scomparsa o in una finestra separata)</summary>
   public bool PannelloAperto(string id) =>
      _pannelli.TryGetValue(id, out (PannelloViewModel Pannello, string Zona) voce)
      && voce.Pannello.Owner is IDock proprietario
      && (proprietario.VisibleDockables?.Contains(voce.Pannello) == true || IsPinned(voce.Pannello));

   /// <summary>Mostra il pannello: lo porta davanti se è aperto, altrimenti lo rimette nella sua zona</summary>
   public void MostraPannello(string id)
   {
      if (!_pannelli.TryGetValue(id, out (PannelloViewModel Pannello, string Zona) voce))
      {
         return;
      }

      PannelloViewModel pannello = voce.Pannello;
      if (IsPinned(pannello))
      {
         PreviewPinnedDockable(pannello);
         return;
      }

      if (pannello.Owner is not IDock owner || owner.VisibleDockables?.Contains(pannello) != true)
      {
         //La colonna a scomparsa sparisce quando si svuota: il pannello va accanto a Proprietà
         ToolDock zona = _zone[voce.Zona];
         if (zona.Owner is null)
         {
            zona = _zone[ZonaMedio];
         }

         AddDockable(zona, pannello);
      }

      SetActiveDockable(pannello);
      if (pannello.Owner is IDock contenitore)
      {
         SetFocusedDockable(contenitore, pannello);
      }
   }

   private bool IsPinned(PannelloViewModel pannello) =>
      pannello.Owner is IDock proprietario && FindRoot(proprietario) is IRootDock radice && IsDockablePinned(pannello, radice);

   private PannelloViewModel Pannello(string id, string titolo, MaterialIconKind icona, string zona, int fase, string descrizione, params string[] contenuti)
   {
      PannelloViewModel pannello = new()
      {
         Id = id,
         TitoloBase = titolo,
         Title = titolo,
         Icona = icona,
         Fase = fase,
         DescrizioneBase = descrizione,
         ContenutiBase = contenuti,
         CanClose = true,
         CanFloat = true
      };
      _pannelli[id] = (pannello, zona);
      return pannello;
   }

   private ToolDock Zona(string id, double proporzione, IDockable attivo, params IDockable[] pannelli)
   {
      ToolDock zona = new()
      {
         Id = id,
         Proportion = proporzione,
         //La zona resta anche con tutti i pannelli chiusi: il menu Finestra li rimette qui
         IsCollapsable = false,
         ActiveDockable = attivo,
         VisibleDockables = CreateList(pannelli),
         Alignment = Alignment.Right
      };
      _zone[id] = zona;
      return zona;
   }
}
