using Avalonia;
using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using ARPhoto.Catalogo;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using ARPhoto.Servizi.Salvataggio;
using ARPhoto.ViewModels;
using ARPhoto.ViewModels.Documenti;
using ARPhoto.ViewModels.Pannelli;
using ARPhoto.Views.Documenti;
using SkiaSharp;

namespace ARPhoto.Views;

public partial class MainWindow : Window
{
   //Scorciatoie del catalogo con almeno un modificatore o un tasto funzione (le lettere da sole sono degli strumenti)
   private readonly List<(KeyGesture Gesto, Funzione Funzione)> _scorciatoie = [];

   //Tasti da soli o con Shift che non sono strumenti (F, Shift+F, Tab, Esc): valgono solo fuori dai campi di testo
   private readonly List<(KeyGesture Gesto, Funzione Funzione)> _tastiVista = [];

   //Stato della finestra prima dello schermo intero, per tornarci col modo standard
   private WindowState _statoPrimaDelloSchermoIntero = WindowState.Maximized;
   private WindowNotificationManager? _avvisi;
   private MainWindowViewModel? _viewModel;

   //Le domande sulle modifiche non salvate hanno già avuto risposta: la finestra si chiude
   private bool _chiusuraConfermata;

   //La finestra Stile livello è aperta: di questa risponde solo il quadro
   private SoloQuadro? _soloQuadro;

   public MainWindow()
   {
      InitializeComponent();

      //Linux: titolo e pulsanti della finestra stanno nella barra del sistema, sopra quella di ARPhoto. Qui non si ripetono
      if (OperatingSystem.IsLinux())
      {
         BarraTitolo.ColumnDefinitions[^1].Width = new GridLength(8);
         TitoloAlCentro.IsVisible = false;
      }

      foreach (Funzione funzione in CatalogoFunzioni.Tutte)
      {
         if (Convertitori.ParseGesto(funzione.Scorciatoia) is not KeyGesture gesto)
         {
            continue;
         }

         if (!funzione.Id.StartsWith("tool.", StringComparison.Ordinal) && gesto.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift
             && gesto.Key is not (>= Key.F1 and <= Key.F24))
         {
            _tastiVista.Add((gesto, funzione));
         }
         else if (gesto.KeyModifiers != KeyModifiers.None || gesto.Key is >= Key.F1 and <= Key.F24)
         {
            _scorciatoie.Add((gesto, funzione));
         }
      }

      //Tasto destro sul tavolo attorno all'immagine: colori del tavolo e modo schermo
      AddHandler(ContextRequestedEvent, Finestra_ContextRequested, RoutingStrategies.Bubble);

      AscoltaTasti(this);

      //Alt tenuto premuto sul clic di una voce di menu, anche in quelli a comparsa: Unisci diventa Timbra. Vale solo per il comando di quel clic
      _ = PointerReleasedEvent.AddClassHandler<MenuItem>((_, e) =>
      {
         if (_viewModel is not null && e.KeyModifiers == KeyModifiers.Alt)
         {
            _viewModel.AltSullaVoce = true;
            Dispatcher.UIThread.Post(() => _viewModel.AltSullaVoce = false, DispatcherPriority.Background);
         }
      }, RoutingStrategies.Tunnel, handledEventsToo: true);

      //File trascinati sulla finestra (da Esplora file o da un altro programma): si aprono come con Apri…
      DragDrop.SetAllowDrop(this, true);
      AddHandler(DragDrop.DragOverEvent, Finestra_DragOver);
      AddHandler(DragDrop.DropEvent, Finestra_Drop);

      //Un menu si apre: le spunte (pannelli, barre) mostrano lo stato di adesso
      AddHandler(MenuItem.SubmenuOpenedEvent, (_, _) => _viewModel?.AggiornaSpunte(), RoutingStrategies.Bubble, handledEventsToo: true);
   }

   /// <summary>Scorciatoie, tasti della vista, strumenti, numeri dell'opacità e del riempimento e metodi di fusione valgono nella finestra principale e in quelle dei pannelli staccati</summary>
   public void AscoltaTasti(Window finestra)
   {
      //Con la finestra Stile livello, o del colore di un riempimento, aperta i tasti sono suoi
      finestra.AddHandler(KeyDownEvent, (_, e) =>
      {
         if (_soloQuadro is not null)
         {
            e.Handled = true;
            _soloQuadro.TornaAlleScelte();
         }
      }, RoutingStrategies.Tunnel);

      //Prima dei controlli: altrimenti Tab sposterebbe il fuoco al controllo successivo
      finestra.AddHandler(KeyDownEvent, Finestra_KeyDownTastiVista, RoutingStrategies.Tunnel);

      //Barra spaziatrice (mano temporanea) e modificatori tenuti premuti, prima dei controlli: un pulsante col fuoco non deve scattare
      finestra.AddHandler(KeyDownEvent, Finestra_KeyDownVista, RoutingStrategies.Tunnel, handledEventsToo: true);
      finestra.AddHandler(KeyUpEvent, Finestra_KeyUpVista, RoutingStrategies.Tunnel, handledEventsToo: true);
      //Dal pannello staccato al quadro si cambia finestra con il tasto ancora premuto: la mano resta. Altrove il rilascio non si sentirebbe
      finestra.Deactivated += (_, _) => Dispatcher.UIThread.Post(() =>
      {
         if (_viewModel is not null && !IsActive && !OwnedWindows.Any(f => f is FinestraPannello { IsActive: true }))
         {
            _viewModel.ManoTemporanea = false;
            _viewModel.ModificatoriVista = KeyModifiers.None;
         }
      }, DispatcherPriority.Background);

      //Le scorciatoie vengono gestite dopo i controlli: un campo di testo che usa il tasto ha la precedenza
      finestra.AddHandler(KeyDownEvent, Finestra_KeyDown, RoutingStrategies.Bubble);
   }

   //Si guarda il fuoco della finestra che riceve il tasto: può essere quella di un pannello staccato
   private static bool SiStaScrivendo(object? finestra) => (finestra as TopLevel)?.FocusManager?.GetFocusedElement() is TextBox;

   protected override void OnOpened(EventArgs e)
   {
      base.OnOpened(e);
      _avvisi = new WindowNotificationManager(this) { Position = NotificationPosition.BottomRight, MaxItems = 3 };
      _viewModel?.AvvisaModoAllAvvio();
      _ = _viewModel?.AvviaAggiornamenti();
   }

   protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
   {
      base.OnPropertyChanged(change);

      //Il pulsante a doppia freccia della barra del titolo cambia lo stato da solo: si avvisa il modo schermo
      if (change.Property == WindowStateProperty && _viewModel is not null && WindowState != WindowState.Minimized)
      {
         //Uscendo dallo schermo intero si torna allo stato di prima (di solito ingrandita)
         if (WindowState == WindowState.FullScreen && change.OldValue is WindowState prima and not (WindowState.Minimized or WindowState.FullScreen))
         {
            _statoPrimaDelloSchermoIntero = prima;
         }

         _viewModel.FinestraASchermoIntero(WindowState == WindowState.FullScreen);

         //A schermo intero la barra del sistema non c'è: il titolo torna in quella di ARPhoto
         if (OperatingSystem.IsLinux())
         {
            TitoloAlCentro.IsVisible = WindowState == WindowState.FullScreen;
         }
      }
   }

   protected override void OnDataContextChanged(EventArgs e)
   {
      base.OnDataContextChanged(e);
      if (_viewModel is not null)
      {
         _viewModel.Avviso -= MostraAvviso;
         _viewModel.RichiestaChiusura -= Close;
         _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
         _viewModel.RichiestaColore -= ScegliColore;
         _viewModel.RichiestaFileDaAprire -= ScegliFileDaAprire;
         _viewModel.RichiestaFileDaSalvare -= ScegliFileDaSalvare;
         _viewModel.RichiestaOpzioniFormato -= MostraOpzioniFormato;
         _viewModel.RichiestaConfermaChiusura -= ConfermaChiusura;
         _viewModel.RichiestaNuovoDocumento -= MostraNuovoDocumento;
         _viewModel.RichiestaOpzioniCronologia -= MostraOpzioniCronologia;
         _viewModel.RichiestaNuovaIstantanea -= ChiediNuovaIstantanea;
         _viewModel.RichiestaConferma -= ChiediConferma;
         _viewModel.RichiestaConfermaElimina -= ChiediConfermaElimina;
         _viewModel.RichiestaDomanda -= ChiediDomanda;
         _viewModel.RichiestaOpzioniMaschera -= MostraOpzioniMaschera;
         _viewModel.RichiestaStileLivello -= MostraStileLivello;
         _viewModel.RichiestaTinta -= ScegliTinta;
         _viewModel.RichiestaSfumatura -= ScegliSfumatura;
         _viewModel.RichiestaPattern -= ScegliPattern;
         _viewModel.RichiestaNuovoRiempimento -= ChiediNuovoRiempimento;
         _viewModel.RichiestaLuceGlobale -= MostraLuceGlobale;
         _viewModel.RichiestaOpzioniToni -= MostraOpzioniToni;
         _viewModel.RichiestaColoreToni -= ScegliColoreToni;
         _viewModel.RichiestaColoreTinte -= ScegliColoreTinte;
         _viewModel.RichiestaGradiente -= ModificaGradiente;
         _viewModel.RichiestaNomeToni -= ChiediNomeToni;
         _viewModel.RichiestaFileToni -= ScegliFileToni;
         _viewModel.RichiestaFileOcio -= ScegliFile;
         _viewModel.RichiestaScalaEffetti -= MostraScalaEffetti;
         _viewModel.RichiestaContorni -= MostraContorni;
         _viewModel.RichiestaElenco -= MostraElenco;
         _viewModel.RichiestaNuovoStile -= ChiediNuovoStile;
         _viewModel.RichiestaOpzioniLivelli -= MostraOpzioniLivelli;
         _viewModel.RichiestaBlocchi -= ChiediBlocchi;
         _viewModel.RichiestaPulizia -= ChiediPulizia;
         _viewModel.RichiestaAggiornamenti -= MostraAggiornamenti;
         _viewModel.RichiestaNuovoLivello -= ChiediNuovoLivello;
         _viewModel.RichiestaNuovoGruppo -= ChiediNuovoGruppo;
         _viewModel.RichiestaEliminaGruppo -= ChiediEliminaGruppo;
         _viewModel.RichiestaLivelloDaSfondo -= ChiediLivelloDaSfondo;
         _viewModel.RichiestaDuplicaLivello -= ChiediDuplicaLivello;
      }

      _viewModel = DataContext as MainWindowViewModel;
      if (_viewModel is not null)
      {
         _viewModel.Avviso += MostraAvviso;
         _viewModel.RichiestaChiusura += Close;
         _viewModel.PropertyChanged += ViewModel_PropertyChanged;
         _viewModel.RichiestaColore += ScegliColore;
         _viewModel.RichiestaFileDaAprire += ScegliFileDaAprire;
         _viewModel.RichiestaFileDaSalvare += ScegliFileDaSalvare;
         _viewModel.RichiestaOpzioniFormato += MostraOpzioniFormato;
         _viewModel.RichiestaConfermaChiusura += ConfermaChiusura;
         _viewModel.RichiestaNuovoDocumento += MostraNuovoDocumento;
         _viewModel.RichiestaOpzioniCronologia += MostraOpzioniCronologia;
         _viewModel.RichiestaNuovaIstantanea += ChiediNuovaIstantanea;
         _viewModel.RichiestaConferma += ChiediConferma;
         _viewModel.RichiestaConfermaElimina += ChiediConfermaElimina;
         _viewModel.RichiestaDomanda += ChiediDomanda;
         _viewModel.RichiestaOpzioniMaschera += MostraOpzioniMaschera;
         _viewModel.RichiestaStileLivello += MostraStileLivello;
         _viewModel.RichiestaTinta += ScegliTinta;
         _viewModel.RichiestaSfumatura += ScegliSfumatura;
         _viewModel.RichiestaPattern += ScegliPattern;
         _viewModel.RichiestaNuovoRiempimento += ChiediNuovoRiempimento;
         _viewModel.RichiestaLuceGlobale += MostraLuceGlobale;
         _viewModel.RichiestaOpzioniToni += MostraOpzioniToni;
         _viewModel.RichiestaColoreToni += ScegliColoreToni;
         _viewModel.RichiestaColoreTinte += ScegliColoreTinte;
         _viewModel.RichiestaGradiente += ModificaGradiente;
         _viewModel.RichiestaNomeToni += ChiediNomeToni;
         _viewModel.RichiestaFileToni += ScegliFileToni;
         _viewModel.RichiestaFileOcio += ScegliFile;
         _viewModel.RichiestaScalaEffetti += MostraScalaEffetti;
         _viewModel.RichiestaContorni += MostraContorni;
         _viewModel.RichiestaElenco += MostraElenco;
         _viewModel.RichiestaNuovoStile += ChiediNuovoStile;
         _viewModel.RichiestaOpzioniLivelli += MostraOpzioniLivelli;
         _viewModel.RichiestaBlocchi += ChiediBlocchi;
         _viewModel.RichiestaPulizia += ChiediPulizia;
         _viewModel.RichiestaAggiornamenti += MostraAggiornamenti;
         _viewModel.RichiestaNuovoLivello += ChiediNuovoLivello;
         _viewModel.RichiestaNuovoGruppo += ChiediNuovoGruppo;
         _viewModel.RichiestaEliminaGruppo += ChiediEliminaGruppo;
         _viewModel.RichiestaLivelloDaSfondo += ChiediLivelloDaSfondo;
         _viewModel.RichiestaDuplicaLivello += ChiediDuplicaLivello;
         ApplicaModoSchermo();
         ApplicaColoreTavolo();
      }
   }

   private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
   {
      if (e.PropertyName == nameof(MainWindowViewModel.ModoSchermo))
      {
         ApplicaModoSchermo();
      }
      else if (e.PropertyName == nameof(MainWindowViewModel.ColoreTavoloAttuale))
      {
         ApplicaColoreTavolo();
      }
   }

   /// <summary>
   /// Il tavolo usa la risorsa SfondoTavolo: messa qui, nelle risorse della finestra, copre quella del tema;
   /// tolta, torna quella del tema (che cambia da sola fra chiaro e scuro)
   /// </summary>
   private void ApplicaColoreTavolo()
   {
      if (_viewModel?.ColoreTavoloAttuale is Color colore)
      {
         Resources["SfondoTavolo"] = new SolidColorBrush(colore);
      }
      else
      {
         _ = Resources.Remove("SfondoTavolo");
      }
   }

   private Task<Color?> ScegliColore(Color iniziale) => SceltaColoreWindow.Scegli(this, iniziale);

   /// <summary>Finestra di Windows per scegliere uno o più file: tutti i formati insieme, poi uno per uno</summary>
   private async Task<IReadOnlyList<string>> ScegliFileDaAprire(string? cartella)
   {
      IStorageFolder? partenza = string.IsNullOrEmpty(cartella) ? null : await StorageProvider.TryGetFolderFromPathAsync(cartella);
      List<FilePickerFileType> filtri =
      [
         new(Lingua.Istanza.T("apri.tuttiIFormati", "Tutti i formati")) { Patterns = [.. LetturaImmagini.Formati.SelectMany(f => f.Estensioni).Select(e => "*." + e)] },
         .. LetturaImmagini.Formati.Select(f => new FilePickerFileType(f.Nome) { Patterns = [.. f.Estensioni.Select(e => "*." + e)] }),
         new(Lingua.Istanza.T("apri.tuttiIFile", "Tutti i file")) { Patterns = ["*.*"] }
      ];

      IReadOnlyList<IStorageFile> scelti = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
      {
         Title = Lingua.Istanza.T("apri.titolo", "Apri"),
         AllowMultiple = true,
         SuggestedStartLocation = partenza,
         FileTypeFilter = filtri
      });

      return [.. scelti.Select(f => f.TryGetLocalPath()).OfType<string>()];
   }

   /// <summary>
   /// Finestra di Windows Salva con nome: un filtro per formato, con quello proposto per primo.
   /// Il formato è quello dell'estensione scritta nel nome; senza estensione nota, quello del filtro scelto (e l'estensione si aggiunge)
   /// </summary>
   private async Task<SceltaSalvataggio?> ScegliFileDaSalvare(RichiestaSalvataggio richiesta)
   {
      IStorageFolder? partenza = string.IsNullOrEmpty(richiesta.Cartella) ? null : await StorageProvider.TryGetFolderFromPathAsync(richiesta.Cartella);
      FormatoSalvataggio[] formati = [richiesta.Formato, .. Enum.GetValues<FormatoSalvataggio>().Where(f => f != richiesta.Formato)];
      List<FilePickerFileType> filtri = [.. formati.Select(f => new FilePickerFileType(
         SalvataggioImmagini.Nome(f) + " (" + string.Join(";", SalvataggioImmagini.Estensioni(f).Select(e => "*." + e)) + ")")
      {
         Patterns = [.. SalvataggioImmagini.Estensioni(f).Select(e => "*." + e)]
      })];

      SaveFilePickerResult risultato = await StorageProvider.SaveFilePickerWithResultAsync(new FilePickerSaveOptions
      {
         Title = Lingua.Istanza.T("salva.titolo", "Salva con nome"),
         SuggestedStartLocation = partenza,
         SuggestedFileName = richiesta.Nome,
         DefaultExtension = SalvataggioImmagini.Estensioni(richiesta.Formato)[0],
         FileTypeChoices = filtri,
         ShowOverwritePrompt = true
      });

      if (risultato.File?.TryGetLocalPath() is not string percorso)
      {
         return null;
      }

      int indice = risultato.SelectedFileType is FilePickerFileType scelto ? filtri.IndexOf(scelto) : -1;
      FormatoSalvataggio delFiltro = indice >= 0 ? formati[indice] : richiesta.Formato;
      if (SalvataggioImmagini.FormatoDa(percorso) is FormatoSalvataggio dellEstensione)
      {
         return new SceltaSalvataggio(percorso, dellEstensione);
      }

      return new SceltaSalvataggio(percorso + "." + SalvataggioImmagini.Estensioni(delFiltro)[0], delFiltro);
   }

   private Task<bool> MostraOpzioniFormato(OpzioniFormato opzioni, Func<OpzioniFormato, byte[]> codifica) => OpzioniFormatoWindow.Mostra(this, opzioni, codifica);

   private Task<FormatoDocumento?> MostraNuovoDocumento(NuovoDocumentoViewModel finestra) => NuovoDocumentoWindow.Mostra(this, finestra);

   private Task<OpzioniCronologia?> MostraOpzioniCronologia(OpzioniCronologia copia) => OpzioniCronologiaWindow.Mostra(this, copia);

   private Task<SceltaIstantanea?> ChiediNuovaIstantanea(string nome) => NuovaIstantaneaWindow.Chiedi(this, nome);

   private Task<OpzioniNuovoLivello?> ChiediNuovoLivello(StatoDocumento stato, string nome, bool sotto) => NuovoLivelloWindow.Chiedi(this, stato, nome, sotto);

   private Task<OpzioniNuovoLivello?> ChiediNuovoGruppo(StatoDocumento stato, string nome, bool daLivelli) => NuovoLivelloWindow.ChiediGruppo(this, stato, nome, daLivelli);

   private Task<RispostaGruppo> ChiediEliminaGruppo(string titolo, string testo, bool tutto, bool solo) => ConfermaWindow.ChiediGruppo(this, titolo, testo, tutto, solo);

   private Task<OpzioniNuovoLivello?> ChiediLivelloDaSfondo(StatoDocumento stato, string nome) => NuovoLivelloWindow.ChiediDaSfondo(this, stato, nome);

   private Task<SceltaDuplica?> ChiediDuplicaLivello(RichiestaDuplica richiesta) => DuplicaLivelloWindow.Chiedi(this, richiesta);

   private Task<OpzioniPannelloLivelli?> MostraOpzioniLivelli(OpzioniPannelloLivelli attuali) => OpzioniLivelliWindow.Mostra(this, attuali);

   private Task<(BlocchiLivello Metti, BlocchiLivello Togli)?> ChiediBlocchi(StatoDocumento stato) => BloccaLivelliWindow.Chiedi(this, stato);

   private Task<(IReadOnlyList<VocePulizia> Voci, OpzioniPulizia Opzioni)?> ChiediPulizia(StatoDocumento stato, OpzioniPulizia opzioni) =>
      PuliziaLivelliWindow.Chiedi(this, stato, opzioni);

   private Task MostraAggiornamenti(AggiornamentiViewModel vm) => AggiornamentiWindow.Mostra(this, vm);

   private Task<bool> ChiediConferma(string titolo, string testo) => ConfermaWindow.Chiedi(this, titolo, testo);

   private Task<RispostaConferma> ChiediConfermaElimina(string titolo, string testo) => ConfermaWindow.ChiediSpegnibile(this, titolo, testo);

   private Task<RispostaDomanda> ChiediDomanda(Domanda domanda) => ConfermaWindow.Chiedi(this, domanda);

   private Task<SKColor?> MostraOpzioniMaschera(SKColor attuale, Action<SKColor> prova) => OpzioniMascheraWindow.Mostra(this, attuale, prova);

   private Task<OpzioniNuovoLivello?> ChiediNuovoRiempimento(StatoDocumento stato, string nome, bool regolazione) => NuovoLivelloWindow.ChiediRiempimento(this, stato, nome, regolazione);

   private Task<bool> MostraStileLivello(StileLivelloViewModel stile, DocumentoViewModel documento)
   {
      StileLivelloWindow finestra = new(stile);
      return ConIlQuadro(finestra, stile, documento, () => finestra.Mostra(this));
   }

   private Task<bool> ScegliTinta(SceltaTintaViewModel tinta, DocumentoViewModel documento)
   {
      SceltaColoreWindow finestra = new(tinta);
      return ConIlQuadro(finestra, tinta, documento, () => finestra.Mostra(this));
   }

   private Task<bool> ScegliSfumatura(SceltaSfumaturaViewModel sfumatura, DocumentoViewModel documento)
   {
      SfumaturaRiempimentoWindow finestra = new(sfumatura);
      return ConIlQuadro(finestra, sfumatura, documento, () => finestra.Mostra(this));
   }

   private Task<bool> ScegliPattern(SceltaPatternViewModel pattern, DocumentoViewModel documento)
   {
      PatternRiempimentoWindow finestra = new(pattern);
      return ConIlQuadro(finestra, pattern, documento, () => finestra.Mostra(this));
   }

   //Finché la finestra è aperta risponde solo lei, e il quadro
   private async Task<bool> ConIlQuadro(Window finestra, IScelteSulQuadro scelte, DocumentoViewModel documento, Func<Task<bool>> mostra)
   {
      using (_soloQuadro = new SoloQuadro(this, finestra, scelte, documento))
      {
         try
         {
            return await mostra();
         }
         finally
         {
            _soloQuadro = null;
         }
      }
   }

   private Task MostraContorni(ElencoContorniViewModel elenco, string comando) => ContorniWindow.Mostra(this, elenco, comando);

   private Task MostraElenco(ElencoGruppiViewModel elenco, string comando) => ElencoGruppiWindow.Mostra(this, elenco, comando);

   private Task<StilePronto?> ChiediNuovoStile(ElencoStiliViewModel elenco) => NuovoStileWindow.Chiedi(this, elenco);

   private Task<bool> MostraLuceGlobale(LuceGlobaleViewModel luce) => LuceGlobaleWindow.Mostra(this, luce);

   private Task<bool> MostraOpzioniToni(OpzioniToniViewModel opzioni) => OpzioniToniWindow.Mostra(this, opzioni);

   private Task<Color?> ScegliColoreToni(Color iniziale, string titolo) => SceltaColoreWindow.Scegli(this, iniziale, titolo: titolo);

   private Task<Color?> ScegliColoreTinte(Color iniziale, string titolo, Action<Color> prova) => SceltaColoreWindow.Scegli(this, iniziale, prova, titolo);

   private Task<Gradiente?> ModificaGradiente(Gradiente iniziale, MetodoSfumatura metodo, ElencoSfumatureViewModel elenco, Action<Gradiente> prova) => ModificaSfumaturaWindow.Mostra(this, iniziale, metodo, elenco, prova);

   private Task<string?> ChiediNomeToni(string titolo, string proposto) => NomeVoceWindow.Chiedi(this, titolo, proposto);

   /// <summary>Il file con i valori della regolazione che si vede, da leggere o (con <paramref name="nome"/>) da scrivere</summary>
   private async Task<string?> ScegliFileToni(string titolo, string? nome, ParteRegolazioneViewModel regolazione)
   {
      string testo = Lingua.Istanza.T(regolazione.Chiave + ".file");
      if (nome is null)
      {
         IReadOnlyList<IStorageFile> scelti = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = titolo, FileTypeFilter = [.. regolazione.TipiDaLeggere.Select(t => Tipo(t.Testo, [.. t.Estensioni]))] });
         return scelti.Count == 0 ? null : scelti[0].TryGetLocalPath();
      }

      //Prima il tipo che tiene tutto dei valori di adesso
      string prima = regolazione.Estensione;
      IStorageFile? scelto = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
      {
         Title = titolo, SuggestedFileName = string.Concat(nome.Split(Path.GetInvalidFileNameChars())), DefaultExtension = prima,
         FileTypeChoices = [.. regolazione.Estensioni.OrderBy(e => e != prima).Select(e => Tipo(testo, e))], ShowOverwritePrompt = true
      });
      return scelto?.TryGetLocalPath();
   }

   /// <summary>Un file di un tipo solo, da leggere o (con <paramref name="nome"/>) da scrivere</summary>
   private async Task<string?> ScegliFile(string titolo, string? nome, string testo, IReadOnlyList<string> estensioni)
   {
      FilePickerFileType[] tipi = [Tipo(testo, [.. estensioni])];
      if (nome is null)
      {
         IReadOnlyList<IStorageFile> scelti = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = titolo, FileTypeFilter = tipi });
         return scelti.Count == 0 ? null : scelti[0].TryGetLocalPath();
      }

      return (await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = titolo, SuggestedFileName = nome, DefaultExtension = estensioni[0], FileTypeChoices = tipi, ShowOverwritePrompt = true }))?.TryGetLocalPath();
   }

   private static FilePickerFileType Tipo(string testo, params string[] estensioni)
   {
      string[] modelli = [.. estensioni.Select(e => "*." + e)];
      return new(testo + " (" + string.Join(", ", modelli) + ")") { Patterns = modelli };
   }

   private Task<bool> MostraScalaEffetti(ScalaEffettiViewModel scala) => ScalaEffettiWindow.Mostra(this, scala);

   private Task<RispostaChiusura> ConfermaChiusura(DocumentoViewModel documento, bool altri) => DomandaChiusuraWindow.Chiedi(this, documento.Nome, altri);

   /// <summary>
   /// Chiusura dell'app (crocetta, Alt+F4, File › Esci): con documenti modificati si ferma, si chiede di ognuno
   /// e, se nessuna risposta annulla, si chiude davvero
   /// </summary>
   protected override void OnClosing(WindowClosingEventArgs e)
   {
      base.OnClosing(e);
      if (_soloQuadro is not null && e.CloseReason != WindowCloseReason.OSShutdown)
      {
         e.Cancel = true;
         _soloQuadro.TornaAlleScelte();
         return;
      }

      if (_chiusuraConfermata || _viewModel is not { CiSonoModifiche: true } || e.Cancel)
      {
         return;
      }

      e.Cancel = true;
      _ = ChiudiDopoLaDomanda(_viewModel);
   }

   private async Task ChiudiDopoLaDomanda(MainWindowViewModel viewModel)
   {
      if (await viewModel.ChiudiPerUscire())
      {
         _chiusuraConfermata = true;
         Close();
      }
   }

   private void Finestra_DragOver(object? sender, DragEventArgs e) =>
      e.DragEffects = _soloQuadro is null && e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;

   private void Finestra_Drop(object? sender, DragEventArgs e)
   {
      //Solo i file: le cartelle trascinate si ignorano
      string[] file = [.. (e.DataTransfer.TryGetFiles() ?? []).OfType<IStorageFile>().Select(f => f.TryGetLocalPath()).OfType<string>()];
      if (_soloQuadro is null && _viewModel is not null && file.Length > 0)
      {
         e.Handled = true;
         _ = _viewModel.ApriFile(file);
      }
   }

   /// <summary>Tasto destro sul tavolo (non sul quadro dell'immagine): il menu con colori del tavolo e modo schermo</summary>
   private void Finestra_ContextRequested(object? sender, ContextRequestedEventArgs e)
   {
      if (_viewModel is null || e.Source is not Control sorgente)
      {
         return;
      }

      List<Control> catena = [.. sorgente.GetSelfAndVisualAncestors().OfType<Control>()];
      if (catena.Any(c => c.Classes.Contains("quadro"))
          || !catena.Any(c => c is DocumentoView || c.Classes.Contains("soloDocumento")))
      {
         return;
      }

      MenuFlyout menu = new() { ItemsSource = _viewModel.VociTavolo() };
      menu.FlyoutPresenterClasses.Add("vociMenu");
      menu.ShowAt(sorgente, true);
      e.Handled = true;
   }

   /// <summary>I due modi a schermo intero coprono tutto lo schermo; il modo standard torna allo stato di prima (di solito massimizzata)</summary>
   private void ApplicaModoSchermo()
   {
      if (_viewModel is null)
      {
         return;
      }

      if (_viewModel.ModoSchermo == ModoSchermo.Standard)
      {
         if (WindowState == WindowState.FullScreen)
         {
            WindowState = _statoPrimaDelloSchermoIntero;
         }
      }
      else if (WindowState != WindowState.FullScreen)
      {
         _statoPrimaDelloSchermoIntero = WindowState == WindowState.Minimized ? WindowState.Maximized : WindowState;
         WindowState = WindowState.FullScreen;
      }
   }

   private void Finestra_KeyDownTastiVista(object? sender, KeyEventArgs e)
   {
      if (_viewModel is null || SiStaScrivendo(sender))
      {
         return;
      }

      //Un contagocce del pannello Proprietà si spegne prima di ogni altra cosa
      if (e is { Key: Key.Escape, KeyModifiers: KeyModifiers.None } && _viewModel.AnnullaContagocce())
      {
         e.Handled = true;
         return;
      }

      //Le frecce sulla barra delle tinte sono sue
      if (TopLevel.GetTopLevel(sender as Visual)?.FocusManager?.GetFocusedElement() is BarraTinte barra && barra.PrendeTasto(e))
      {
         return;
      }

      //Canc ed Esc nel grafico delle curve sono dei suoi punti
      if (TopLevel.GetTopLevel(sender as Visual)?.FocusManager?.GetFocusedElement() is GraficoCurve grafico && grafico.PrendeTasto(e))
      {
         return;
      }

      foreach ((KeyGesture gesto, Funzione funzione) in _tastiVista)
      {
         //Per eliminare il livello Backspace vale come Canc
         if (!Corrisponde(gesto, e) && !(funzione.Id == "layer.deleteQuick" && e is { Key: Key.Back, KeyModifiers: KeyModifiers.None }))
         {
            continue;
         }

         //Esc serve anche ad altro: lo si prende solo se c'è uno schermo intero o dei pannelli nascosti da cui uscire.
         //Sulla Home valgono solo i modi schermo: Tab sposta il fuoco come sempre e i tasti dei pannelli non servono
         if ((funzione.Id == "view.screenMode.exit" && !_viewModel.PuoUscireDaSchermoIntero)
             || (_viewModel.HomeVisibile && !funzione.Id.StartsWith("view.screenMode.", StringComparison.Ordinal)))
         {
            return;
         }

         _viewModel.EseguiCommand.Execute(funzione);
         e.Handled = true;
         return;
      }
   }

   private void Finestra_KeyDownVista(object? sender, KeyEventArgs e)
   {
      if (_viewModel is null)
      {
         return;
      }

      _viewModel.ModificatoriVista = e.KeyModifiers;
      if (e.Key == Key.Space && !SiStaScrivendo(sender) && !_viewModel.HomeVisibile && _viewModel.DocumentoAttivo is not null)
      {
         _viewModel.ManoTemporanea = true;
         e.Handled = true;
      }
   }

   private void Finestra_KeyUpVista(object? sender, KeyEventArgs e)
   {
      if (_viewModel is null)
      {
         return;
      }

      _viewModel.ModificatoriVista = e.KeyModifiers;
      if (e.Key == Key.Space && _viewModel.ManoTemporanea)
      {
         _viewModel.ManoTemporanea = false;
         e.Handled = true;
      }
   }

   /// <summary>Doppio clic sull'icona della Mano: adatta allo schermo; su quella dello Zoom: 100%</summary>
   private void Strumento_DoubleTapped(object? sender, TappedEventArgs e)
   {
      string? id = ((sender as Control)?.DataContext as GruppoStrumentiViewModel)?.Attivo.Id switch
      {
         "tool.hand" => "view.fitOnScreen",
         "tool.zoom" => "view.actualPixels",
         _ => null
      };

      if (_viewModel is not null && id is not null && CatalogoFunzioni.Trova(id) is Funzione funzione)
      {
         _viewModel.EseguiCommand.Execute(funzione);
         e.Handled = true;
      }
   }

   /// <summary>Zoom scritto nel campo della barra di stato: Invio lo applica, Esc torna a quello di prima</summary>
   private void CampoZoom_KeyDown(object? sender, KeyEventArgs e)
   {
      if (_viewModel is null || sender is not TextBox campo || e.Key is not (Key.Enter or Key.Escape))
      {
         return;
      }

      _viewModel.ImpostaZoomDaTesto(e.Key == Key.Enter ? campo.Text : null);
      e.Handled = true;

      //Il fuoco torna al documento: barra spaziatrice e lettere degli strumenti valgono di nuovo
      _ = this.GetVisualDescendants().OfType<DocumentoView>().FirstOrDefault(v => v.IsEffectivelyVisible)?.PrendiFuoco();
   }

   private void CampoZoom_LostFocus(object? sender, RoutedEventArgs e) => _viewModel?.ImpostaZoomDaTesto((sender as TextBox)?.Text);

   /// <summary>Il pulsante accanto al campo dello zoom: adatta, riempi e le percentuali più usate</summary>
   private void ZoomPronti_Click(object? sender, RoutedEventArgs e)
   {
      if (_viewModel is null || sender is not Control pulsante)
      {
         return;
      }

      MenuFlyout menu = new() { ItemsSource = _viewModel.VociZoom(), Placement = PlacementMode.TopEdgeAlignedLeft };
      menu.FlyoutPresenterClasses.Add("vociMenu");
      menu.ShowAt(pulsante);
   }

   private void MostraAvviso(string titolo, string testo) =>
      _avvisi?.Show(new Notification(titolo, testo, NotificationType.Information, TimeSpan.FromSeconds(5)));

   private void Finestra_KeyDown(object? sender, KeyEventArgs e)
   {
      if (e.Handled || _viewModel is null)
      {
         return;
      }

      foreach ((KeyGesture gesto, Funzione funzione) in _scorciatoie)
      {
         //Mentre si scrive in un campo, Ctrl+Z e Ctrl+Shift+Z annullano quello che si scrive, non il documento
         if (Corrisponde(gesto, e) && !(funzione.Id is "edit.undo" or "edit.redo" or "edit.toggleLast" && SiStaScrivendo(sender)))
         {
            _viewModel.EseguiCommand.Execute(funzione);
            e.Handled = true;
            return;
         }
      }

      //Numeri, anche del tastierino, fuori dai campi: l'opacità dei livelli selezionati; con Shift il riempimento
      if (e.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift && !SiStaScrivendo(sender) && Cifra(e.Key) is int cifra)
      {
         e.Handled = _viewModel.TastoPercento(cifra, riempimento: e.KeyModifiers == KeyModifiers.Shift);
         return;
      }

      //Shift+più e Shift+meno: il metodo di fusione dopo o prima; Shift+Alt+lettera: quello della lettera
      if (e.KeyModifiers == KeyModifiers.Shift && !SiStaScrivendo(sender) && e.Key is Key.OemPlus or Key.Add or Key.OemMinus or Key.Subtract)
      {
         e.Handled = _viewModel.TastoMetodoVicino(avanti: e.Key is Key.OemPlus or Key.Add);
         return;
      }

      if (e.KeyModifiers == (KeyModifiers.Shift | KeyModifiers.Alt) && !SiStaScrivendo(sender) && e.Key is >= Key.A and <= Key.Z)
      {
         e.Handled = _viewModel.TastoMetodo(e.Key.ToString()[0]);
         return;
      }

      //Lettere degli strumenti (V, M, L...), solo se non si sta scrivendo in un campo
      if (e.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift
          && !SiStaScrivendo(sender)
          && e.Key is >= Key.A and <= Key.Z
          && !_viewModel.HomeVisibile)
      {
         e.Handled = _viewModel.TastoStrumento(e.Key.ToString(), e.KeyModifiers == KeyModifiers.Shift);
      }
   }

   //La barra (/) del tastierino vale anche con il tasto che la scrive senza Shift (tastiere americane). Con Ctrl la tastiera non dice cosa scriverebbe
   private static bool Corrisponde(KeyGesture gesto, KeyEventArgs e) => gesto.Matches(e)
      || (gesto.Key == Key.Divide && e.Key == Key.Oem2 && gesto.KeyModifiers == e.KeyModifiers && (e.KeyModifiers != KeyModifiers.None || e.KeySymbol == "/"));

   private static int? Cifra(Key tasto) => tasto switch
   {
      >= Key.D0 and <= Key.D9 => tasto - Key.D0,
      >= Key.NumPad0 and <= Key.NumPad9 => tasto - Key.NumPad0,
      _ => null
   };
}
