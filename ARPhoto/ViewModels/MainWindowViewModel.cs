using System.Globalization;
using Avalonia;
using Avalonia.Styling;
using ARPhoto.Catalogo;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using ARPhoto.ViewModels.Dock;
using ARPhoto.ViewModels.Documenti;
using ARPhoto.ViewModels.Pannelli;
using Dock.Model.Controls;

namespace ARPhoto.ViewModels;

/// <summary>
/// Finestra principale: menu, barra delle opzioni, strumenti, pannelli e documenti.
/// Le voci vengono dal catalogo delle funzioni; quelle non ancora realizzate dicono in che fase della roadmap arrivano.
/// </summary>
public sealed partial class MainWindowViewModel : ObservableObject
{
   private readonly ImpostazioniService _impostazioni;
   private readonly ARPhotoDockFactory _factory;
   private readonly FileRecentiService _recenti;

   public MainWindowViewModel(ImpostazioniService impostazioni, ARPhotoDockFactory factory, FileRecentiService recenti,
      AggiornamentiViewModel aggiornamenti)
   {
      _impostazioni = impostazioni;
      _factory = factory;
      _recenti = recenti;
      Aggiornamenti = aggiornamenti;
      Aggiornamenti.RichiestaRiavvio += () => _ = RiavviaAggiornato();

      Strumenti = [.. CatalogoFunzioni.Strumenti.Select(g => new GruppoStrumentiViewModel(g))];
      GruppoAttivo = Strumenti[0];
      GruppoAttivo.Selezionato = true;

      Predefiniti = PredefinitiDocumento.Rapidi;

      Layout = _factory.CreateLayout();
      _factory.InitLayout(Layout);
      _factory.DocumentiCambiati += AggiornaDocumenti;
      _factory.ChiusuraDaConfermare += d => _ = ChiudiDocumenti([d]);
      InizializzaCronologia();
      InizializzaLivelli();
      InizializzaStili();

      Lingua.Istanza.Cambiata += AggiornaTesti;
      _recenti.Cambiato += AggiornaRecenti;
      AggiornaRecenti();
      CostruisciMenu();
      AggiornaDocumenti();
      InizializzaModoSchermo();
   }

   public IRootDock Layout { get; }

   public ObservableCollection<VoceMenu> Menu { get; } = [];

   public IReadOnlyList<GruppoStrumentiViewModel> Strumenti { get; }

   public IReadOnlyList<PredefinitoDocumento> Predefiniti { get; }

   /// <summary>Messaggio da mostrare in un avviso a comparsa (titolo, testo)</summary>
   public event Action<string, string>? Avviso;

   /// <summary>La finestra mostra la scelta dei file da aprire: riceve la cartella di partenza, restituisce i file scelti</summary>
   public event Func<string?, Task<IReadOnlyList<string>>>? RichiestaFileDaAprire;

   /// <summary>La finestra deve chiudersi (File › Esci)</summary>
   public event Action? RichiestaChiusura;

   #region Stato della finestra

   /// <summary>Schermata Home al posto dell'area di lavoro: all'avvio e quando non ci sono documenti</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(BarraTitoloVisibile))]
   public partial bool HomeVisibile { get; set; } = true;

   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(BarraOpzioniMostrata))]
   public partial bool OpzioniVisibili { get; set; } = true;

   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(BarraStrumentiMostrata))]
   public partial bool StrumentiVisibili { get; set; } = true;

   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(StrumentoAttivo), nameof(TestoOpzioni))]
   public partial GruppoStrumentiViewModel GruppoAttivo { get; set; }

   public Funzione StrumentoAttivo => GruppoAttivo.Attivo;

   /// <summary>Barra delle opzioni: per ora dice in che fase arrivano le opzioni dello strumento</summary>
   public string TestoOpzioni => StrumentoAttivo.Id switch
   {
      //Strumenti già pronti senza opzioni proprie: come si usano
      "tool.hand" => Lingua.Istanza.T("opzioni.tool.hand", "Trascina per spostare la vista · doppio clic sull'icona: adatta allo schermo"),
      "tool.zoom" => Lingua.Istanza.T("opzioni.tool.zoom", "Clic: ingrandisci · Alt+clic: riduci · trascina a destra o a sinistra per uno zoom continuo · doppio clic sull'icona: 100%"),
      _ => Lingua.Istanza.F("opzioni.daDefinire", StrumentoAttivo.FaseRoadmap.TitoloCompleto)
   };

   [ObservableProperty]
   public partial string TestoZoom { get; set; } = string.Empty;

   [ObservableProperty]
   public partial string TestoDimensioni { get; set; } = string.Empty;

   [ObservableProperty]
   public partial string Messaggio { get; set; } = string.Empty;

   /// <summary>C'è almeno un documento aperto: la Home offre di tornare all'area di lavoro</summary>
   [ObservableProperty]
   public partial bool HaDocumenti { get; set; }

   public string TitoloFinestra => _factory.DocumentoAttivo is DocumentoViewModel d && !HomeVisibile ? $"{d.Title} — ARPhoto" : "ARPhoto";

   public bool TemaScuro => Application.Current?.ActualThemeVariant != ThemeVariant.Light;

   #endregion

   #region Comandi

   /// <summary>Esegue una funzione del catalogo (menu, scorciatoia, pulsante)</summary>
   [RelayCommand]
   private void Esegui(Funzione? funzione)
   {
      if (funzione is null)
      {
         return;
      }

      Log.Debug("Comando {Comando}", funzione.Id);
      ConfermaPannelli();
      if (EseguiModoSchermo(funzione) || EseguiVista(funzione) || EseguiCronologia(funzione) || EseguiMaschere(funzione) || EseguiRiempimento(funzione) || EseguiRegolazioni(funzione) || EseguiLivelli(funzione) || EseguiStili(funzione))
      {
         return;
      }

      switch (funzione.Id)
      {
         case "file.new":
            _ = NuovoConFinestra();
            return;
         case "file.open":
            _ = ScegliEApri();
            return;
         case "file.recent.clear":
            _recenti.Svuota();
            return;
         case "file.save":
            _ = SalvaAttivo(conNome: false);
            return;
         case "file.saveAs":
            _ = SalvaAttivo(conNome: true);
            return;
         case "file.close":
            DocumentoViewModel? attivo = _factory.DocumentoAttivo;
            Chiudi(d => d == attivo);
            return;
         case "file.closeAll":
            Chiudi(_ => true);
            return;
         case "file.closeOthers":
            DocumentoViewModel? tenuto = _factory.DocumentoAttivo;
            Chiudi(d => d != tenuto);
            return;
         case "file.exit":
            RichiestaChiusura?.Invoke();
            return;
         case "help.home":
            HomeVisibile = true;
            return;
         case "help.roadmap" or "window.panel.roadmap":
            MostraAreaDiLavoro();
            _factory.MostraPannello("roadmap");
            return;
         case "help.updates":
            _ = MostraAggiornamenti();
            return;
         case "help.about":
            Avviso?.Invoke("ARPhoto", Lingua.Istanza.F("about.testo", typeof(MainWindowViewModel).Assembly.GetName().Version?.ToString(3)));
            return;
         case "help.exportLanguage":
            string codice = Lingua.Istanza.Codice == Lingua.Italiano ? "en" : Lingua.Istanza.Codice;
            Avviso?.Invoke(funzione.Titolo, Lingua.Istanza.F("lingua.esportate", App.EsportaTestiDaTradurre(codice)));
            return;
         case "view.theme":
            AlternaTema();
            return;
         case "window.options":
            OpzioniVisibili = !OpzioniVisibili;
            return;
         case "window.tools":
            StrumentiVisibili = !StrumentiVisibili;
            return;
         case "window.workspace.essentials" or "window.workspace.reset":
            Avviso?.Invoke(funzione.Titolo, Lingua.Istanza.T("avviso.areaRipristinata"));
            return;
      }

      if (funzione.Id.StartsWith("window.panel.", StringComparison.Ordinal))
      {
         MostraAreaDiLavoro();
         _factory.MostraPannello(funzione.Id["window.panel.".Length..]);
         return;
      }

      if (funzione.Id.StartsWith("tool.", StringComparison.Ordinal))
      {
         SelezionaVariante(funzione);
         return;
      }

      //Funzione ancora da realizzare: si dice quando arriva
      Avviso?.Invoke(funzione.Titolo, Lingua.Istanza.F("avviso.daRealizzare", funzione.FaseRoadmap.TitoloCompleto));
   }

   [RelayCommand]
   private void Apri() => Esegui(CatalogoFunzioni.Trova("file.open"));

   //File › Apri…: la finestra di scelta riparte dall'ultima cartella usata
   private async Task ScegliEApri()
   {
      if (RichiestaFileDaAprire is null)
      {
         return;
      }

      IReadOnlyList<string> scelti = await RichiestaFileDaAprire(_impostazioni.Impostazioni.UltimaCartella);
      if (scelti.Count == 0)
      {
         return;
      }

      _impostazioni.Impostazioni.UltimaCartella = Path.GetDirectoryName(scelti[0]);
      await ApriFile(scelti);
   }

   /// <summary>
   /// Apre i file, ognuno nella sua scheda (Apri…, trascinamento sulla finestra). Un file già aperto non si riapre:
   /// la sua scheda torna in primo piano. La lettura avviene fuori dal thread dell'interfaccia;
   /// i file che non si aprono finiscono in un solo avviso alla fine.
   /// </summary>
   public async Task ApriFile(IEnumerable<string> percorsi)
   {
      List<string> errori = [];
      foreach (string percorso in percorsi)
      {
         if (_factory.TrovaDocumento(percorso) is DocumentoViewModel aperto)
         {
            _factory.AttivaDocumento(aperto);
            HomeVisibile = false;
            continue;
         }

         string nome = Path.GetFileName(percorso);
         Messaggio = Lingua.Istanza.F("apri.inCorso", nome);
         try
         {
            Documento documento = await Task.Run(() => LetturaImmagini.Leggi(percorso));
            _factory.AggiungiDocumento(new DocumentoViewModel(documento, nome));
            HomeVisibile = false;
            _recenti.Aggiungi(documento.Percorso!);
            Log.Information("Aperto {File} ({Larghezza} × {Altezza})", percorso, documento.Larghezza, documento.Altezza);
         }
         catch (ImmagineNonLeggibileException ex)
         {
            Log.Warning(ex, "Non aperto {File}", percorso);
            errori.Add(Lingua.Istanza.F("apri.erroreFile", nome, ex.Message));
         }
      }

      Messaggio = string.Empty;
      _impostazioni.Salva();
      if (errori.Count > 0)
      {
         string titolo = CatalogoFunzioni.Trova("file.open")?.Titolo ?? "ARPhoto";
         Avviso?.Invoke(titolo, errori.Count == 1
            ? Lingua.Istanza.F("apri.errore", errori[0])
            : Lingua.Istanza.F("apri.errori", errori.Count, string.Join(Environment.NewLine, errori)));
      }
   }

   #region File recenti

   /// <summary>Schede dei file recenti nella Home, dal più recente</summary>
   public ObservableCollection<RecenteViewModel> Recenti { get; } = [];

   /// <summary>C'è almeno un file recente: la Home mostra le schede invece del messaggio</summary>
   public bool HaRecenti => Recenti.Count > 0;

   /// <summary>Riallinea le schede della Home e il menu Apri recenti all'elenco salvato</summary>
   private void AggiornaRecenti()
   {
      Dictionary<string, RecenteViewModel> esistenti = Recenti.ToDictionary(r => r.Percorso, Sistema.Percorsi);
      List<RecenteViewModel> nuovi = [];
      foreach (FileRecente file in _recenti.Elenco)
      {
         //La scheda già pronta si tiene (con la sua miniatura) se il file non è stato riaperto nel frattempo
         if (esistenti.Remove(file.Percorso, out RecenteViewModel? scheda) && scheda.Aperto == file.Aperto)
         {
            scheda.AggiornaTesti();
            nuovi.Add(scheda);
         }
         else
         {
            scheda?.Dispose();
            nuovi.Add(new RecenteViewModel(file)
            {
               ComandoApri = ApriRecenteCommand,
               ComandoMostraNellaCartella = MostraNellaCartellaCommand,
               ComandoRimuovi = RimuoviRecenteCommand
            });
         }
      }

      foreach (RecenteViewModel tolta in esistenti.Values)
      {
         tolta.Dispose();
      }

      Recenti.Clear();
      foreach (RecenteViewModel scheda in nuovi)
      {
         Recenti.Add(scheda);
      }

      OnPropertyChanged(nameof(HaRecenti));
      CostruisciMenu();
      _ = CaricaMiniature();
   }

   //Una alla volta, per non leggere insieme tante foto grandi; le schede si riempiono man mano
   private async Task CaricaMiniature()
   {
      foreach (RecenteViewModel scheda in Recenti.Where(r => r.Miniatura is null).ToList())
      {
         await scheda.CaricaMiniatura();
      }

      MiniatureService.TieniSolo(_recenti.Elenco.Select(f => f.Percorso));
   }

   [RelayCommand]
   private async Task ApriRecente(RecenteViewModel? scheda)
   {
      if (scheda is not null)
      {
         await ApriFile([scheda.Percorso]);
      }
   }

   /// <summary>Gestore di file del sistema nella cartella del file, con il file selezionato</summary>
   [RelayCommand]
   private static async Task MostraNellaCartella(RecenteViewModel? scheda)
   {
      if (scheda is not null)
      {
         await Sistema.MostraNellaCartella(scheda.Percorso);
      }
   }

   [RelayCommand]
   private void RimuoviRecente(RecenteViewModel? scheda)
   {
      if (scheda is not null)
      {
         _recenti.Rimuovi(scheda.Percorso);
      }
   }

   //Sottomenu File › Apri recenti: i file numerati come scorciatoia (il numero sottolineato si preme col menu aperto),
   //il percorso nel suggerimento, poi la voce per cancellare l'elenco
   private VoceMenu VociRecenti(GruppoCatalogo gruppo)
   {
      List<VoceMenu> voci = [];
      for (int i = 0; i < _recenti.Elenco.Count; i++)
      {
         string percorso = _recenti.Elenco[i].Percorso;
         bool esiste = File.Exists(percorso);
         //Il trattino basso nei nomi va raddoppiato, altrimenti diventa il tasto di accesso
         string nome = Path.GetFileName(percorso).Replace("_", "__", StringComparison.Ordinal);
         voci.Add(new VoceMenu
         {
            Titolo = (i < 10 ? "_" : string.Empty) + i.ToString(CultureInfo.InvariantCulture) + "  " + nome,
            Comando = new AsyncRelayCommand(() => ApriFile([percorso])),
            Suggerimento = esiste ? percorso : Lingua.Istanza.F("recenti.nonTrovato", percorso),
            Attiva = esiste
         });
      }

      if (voci.Count == 0)
      {
         voci.Add(new VoceMenu { Titolo = Lingua.Istanza.T("recenti.nessuno", "Nessun file recente"), Attiva = false });
      }

      voci.Add(VoceMenu.Separatore);
      voci.AddRange(gruppo.Voci.Select(Voce));
      return new VoceMenu { Titolo = gruppo.Titolo, Icona = gruppo.Icona, Voci = voci };
   }

   #endregion

   /// <summary>Torna all'area di lavoro dalla Home (solo se c'è qualcosa da mostrare)</summary>
   [RelayCommand]
   private void MostraAreaDiLavoro() => HomeVisibile = false;

   [RelayCommand]
   private void AlternaHome() => HomeVisibile = !HomeVisibile;

   [RelayCommand]
   private void SelezionaStrumento(GruppoStrumentiViewModel? gruppo)
   {
      if (gruppo is null)
      {
         return;
      }

      GruppoAttivo.Selezionato = false;
      GruppoAttivo = gruppo;
      gruppo.Selezionato = true;
      Messaggio = gruppo.Attivo.Titolo;
   }

   /// <summary>Strumento scelto dal menu delle varianti di un gruppo</summary>
   [RelayCommand]
   private void SelezionaVariante(Funzione? strumento)
   {
      GruppoStrumentiViewModel? gruppo = Strumenti.FirstOrDefault(g => g.Varianti.Contains(strumento!));
      if (strumento is null || gruppo is null)
      {
         return;
      }

      gruppo.Attivo = strumento;
      SelezionaStrumento(gruppo);
      OnPropertyChanged(nameof(StrumentoAttivo));
      OnPropertyChanged(nameof(TestoOpzioni));
   }

   /// <summary>
   /// Tasto di uno strumento (V, M, L...): sceglie il gruppo con quel tasto;
   /// con Shift passa alla variante successiva dello stesso gruppo
   /// </summary>
   public bool TastoStrumento(string tasto, bool shift)
   {
      List<GruppoStrumentiViewModel> gruppi = [.. Strumenti.Where(g => g.Varianti.Any(v => string.Equals(v.Scorciatoia, tasto, StringComparison.OrdinalIgnoreCase)))];
      if (gruppi.Count == 0)
      {
         return false;
      }

      GruppoStrumentiViewModel gruppo = gruppi.Contains(GruppoAttivo) ? GruppoAttivo : gruppi[0];
      if (shift && gruppo == GruppoAttivo)
      {
         List<Funzione> conTasto = [.. gruppo.Varianti.Where(v => string.Equals(v.Scorciatoia, tasto, StringComparison.OrdinalIgnoreCase))];
         int indice = conTasto.IndexOf(gruppo.Attivo);
         SelezionaVariante(conTasto[(indice + 1) % conTasto.Count]);
      }
      else
      {
         SelezionaStrumento(gruppo);
      }

      return true;
   }

   private void ScegliLingua(string codice)
   {
      _impostazioni.Impostazioni.Lingua = codice;
      _impostazioni.Salva();
      Lingua.Istanza.Imposta(codice);
   }

   private void AlternaTema()
   {
      if (Application.Current is not Application app)
      {
         return;
      }

      bool scuro = !TemaScuro;
      app.RequestedThemeVariant = scuro ? ThemeVariant.Dark : ThemeVariant.Light;
      _impostazioni.Impostazioni.TemaScuro = scuro;
      _impostazioni.Salva();
      OnPropertyChanged(nameof(TemaScuro));
   }

   #endregion

   #region Aggiornamenti

   /// <remarks>
   /// La Home è la schermata d'avvio e torna quando si chiude l'ultimo documento (vedi AggiornaDocumenti),
   /// ma l'area di lavoro si può aprire anche senza documenti: per esempio per la Roadmap o un pannello chiesti dalla Home.
   /// </remarks>
   partial void OnHomeVisibileChanged(bool value)
   {
      OnPropertyChanged(nameof(TitoloFinestra));
      if (value)
      {
         //"22 minuti fa" e i file spariti: si ricontrolla ogni volta che si torna alla Home
         foreach (RecenteViewModel scheda in Recenti)
         {
            scheda.AggiornaTesti();
            scheda.Esiste = File.Exists(scheda.Percorso);
         }
      }
   }

   private void AggiornaDocumenti()
   {
      DocumentoViewModel? attivo = _factory.DocumentoAttivo;
      SeguiDocumentoAttivo();
      _factory.Cronologia.Documento = attivo;
      _factory.Livelli.Documento = attivo;
      _factory.Proprieta.Documento = attivo;
      _factory.Stili.Documento = attivo;
      _factory.Regolazioni.Documento = attivo;
      AggiornaTestoZoom();
      TestoDimensioni = attivo?.TestoDimensioni ?? string.Empty;
      HaDocumenti = _factory.NumeroDocumenti > 0;
      OnPropertyChanged(nameof(DocumentoAttivo));
      OnPropertyChanged(nameof(SchedeNascoste));
      if (_factory.NumeroDocumenti == 0)
      {
         HomeVisibile = true;
      }

      OnPropertyChanged(nameof(TitoloFinestra));
   }

   private void AggiornaTesti()
   {
      foreach (GruppoStrumentiViewModel gruppo in Strumenti)
      {
         gruppo.AggiornaTesti();
      }

      AggiornaRecenti();
      CostruisciVociModoSchermo();
      OnPropertyChanged(nameof(TestoOpzioni));
      OnPropertyChanged(nameof(Predefiniti));
      Messaggio = string.Empty;
   }

   #endregion

   #region Menu

   private void CostruisciMenu()
   {
      Menu.Clear();
      foreach (GruppoCatalogo menu in CatalogoFunzioni.Menu)
      {
         Menu.Add(VoceGruppo(menu));
      }
   }

   private VoceMenu VoceGruppo(GruppoCatalogo gruppo)
   {
      //Lingue: generate dalle lingue disponibili, con la spunta su quella in uso
      if (gruppo.TitoloBase == CatalogoFunzioni.GruppoRecenti)
      {
         return VociRecenti(gruppo);
      }

      if (gruppo.TitoloBase == CatalogoFunzioni.GruppoLingua)
      {
         return new VoceMenu
         {
            Titolo = gruppo.Titolo,
            Icona = gruppo.Icona,
            Voci = [.. Lingua.Istanza.Disponibili().Select(l => new VoceMenu
            {
               Titolo = l.Nome,
               Comando = new RelayCommand(() => ScegliLingua(l.Codice)),
               Spuntata = string.Equals(l.Codice, Lingua.Istanza.Codice, StringComparison.OrdinalIgnoreCase)
            })]
         };
      }

      return new VoceMenu
      {
         Titolo = gruppo.Titolo,
         Icona = gruppo.Icona,
         Voci = [.. gruppo.Voci.Select(Voce)]
      };
   }

   private VoceMenu Voce(VoceCatalogo voce) => voce switch
   {
      GruppoCatalogo gruppo => VoceGruppo(gruppo),
      //Il sottomenu dei colori non viene dal catalogo: la funzione è una sola
      VoceFunzione { Funzione: { Id: "layer.setLabelColor" } f } => new VoceMenu
      {
         Titolo = f.Titolo,
         Funzione = f,
         Icona = f.Icona,
         Voci = LivelliViewModel.VociColore(DocumentoPerCronologia?.Documento.Stato, ImpostaColore)
      },
      VoceFunzione { Funzione: var f } => new VoceMenu
      {
         Titolo = f.Titolo,
         Funzione = f,
         Icona = f.Icona,
         Comando = EseguiCommand,
         Parametro = f,
         Suggerimento = f.Stato == StatoFunzione.Completata ? null : Lingua.Istanza.F("menu.suggerimentoFase", f.FaseRoadmap.TitoloCompleto)
      },
      _ => VoceMenu.Separatore
   };

   /// <summary>Prima di aprire un menu: spunte dei pannelli aperti e delle barre visibili</summary>
   public void AggiornaSpunte()
   {
      foreach (VoceMenu voce in Menu.Concat(VociModoSchermo).SelectMany(Tutte))
      {
         if (voce.Funzione is not Funzione f)
         {
            continue;
         }

         AggiornaVociCronologia(voce, f);
         AggiornaVociLivelli(voce, f);
         AggiornaVociMaschere(voce, f);
         AggiornaVociRiempimento(voce, f, DocumentoPerCronologia?.Documento.Stato);
         AggiornaVociRegolazioni(voce, f, DocumentoPerCronologia?.Documento.Stato);
         if (f.Id.StartsWith("window.panel.", StringComparison.Ordinal))
         {
            voce.Spuntata = _factory.PannelloAperto(f.Id["window.panel.".Length..]);
         }
         else if (f.Id == "window.options")
         {
            voce.Spuntata = OpzioniVisibili;
         }
         else if (f.Id == "window.tools")
         {
            voce.Spuntata = StrumentiVisibili;
         }
         else if (SpuntaModoSchermo(f.Id) is bool spuntata)
         {
            voce.Spuntata = spuntata;
         }
      }
   }

   private static IEnumerable<VoceMenu> Tutte(VoceMenu voce) => voce.Voci.SelectMany(Tutte).Prepend(voce);

   #endregion
}
