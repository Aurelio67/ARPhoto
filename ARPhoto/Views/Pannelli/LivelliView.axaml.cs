using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Views.Pannelli;

/// <summary>
/// Pannello Livelli: clic su una riga per lavorare su quel livello (Ctrl aggiunge o toglie, Shift prende quelli in mezzo, clic sotto le righe nessuno), clic sull'occhio per mostrarlo o nasconderlo
/// (trascinando sugli occhi, più livelli insieme; con Alt, solo quello), doppio clic sul nome per cambiarlo, doppio clic sullo Sfondo o clic sul suo lucchetto per farne un livello, clic sulla freccia di un gruppo per aprirlo o chiuderlo, Alt+clic sul bordo fra due righe per creare o rilasciare la maschera di ritaglio, righe trascinate fra le altre per cambiare l'ordine (con Alt, per metterci una copia) o su un gruppo per metterle dentro, sul cestino per eliminarle o sul pulsante Nuovo livello per duplicarle, tasto destro per i menu; frecce, Inizio e Fine cambiano livello, destra e sinistra aprono e chiudono un gruppo, Shift+frecce ne aggiunge.
/// Gli effetti di un livello hanno le loro righe sotto di lui: occhio, doppio clic per cambiarli, trascinati sul cestino si eliminano.
/// La miniatura della maschera ha i suoi clic, il suo menu e si trascina su un altro livello o sul cestino.
/// In cima il filtro sceglie quali righe si vedono.
/// In alto il metodo di fusione dei livelli selezionati, che si prova passando sulle voci dell'elenco, e la loro opacità e il loro riempimento (<see cref="CampoNumericoView"/>).
/// </summary>
public partial class LivelliView : UserControl
{
   //Spostamento oltre il quale un clic su una riga diventa un trascinamento
   private const double SogliaTrascinamento = 6;

   private LivelliViewModel? _collegato;

   //Riga premuta, o la sua maschera: da dove è partita, la selezione di prima e i livelli che si trascinerebbero (tutti i selezionati, se la riga è fra loro)
   private (RigaLivello Riga, Avalonia.Point Inizio, IReadOnlyList<int> Prima, IReadOnlyList<int> Trascinati, bool Maschera)? _premuta;
   private bool _trascina;

   //Alt+clic sul bordo fra due righe: quella sopra, che al rilascio si ritaglia o torna libera (se invece si trascina ci va una copia)
   private RigaLivello? _bordoPremuto;

   //Puntatore sul bordo con Alt: la riga che ne ha preso il cursore, l'altezza del bordo, e se ritaglia (true), libera (false) o niente
   private (Control Riga, double Y, bool? Crea)? _suBordo;

   //L'ultimo clic su una riga era con Ctrl o Shift
   private bool _dopoTasti;

   //Durante il trascinamento: la riga presa e il puntatore che la tiene, dov'è (nel pannello), lo spazio della pila su cui sta e se ci va una copia
   private (Control Riga, IPointer Puntatore)? _trascinato;
   private Avalonia.Point _ultimo;
   private PostoPila? _posto;
   private bool _copia;
   private StandardCursorType? _cursore;
   private readonly DispatcherTimer _scorrimentoAutomatico = new() { Interval = TimeSpan.FromMilliseconds(30) };

   //Finestra del pannello (può essere staccato): i suoi clic fuori dal campo confermano il nome che si sta scrivendo
   private TopLevel? _finestra;

   public LivelliView()
   {
      InitializeComponent();
      Scorrimento.AddHandler(KeyDownEvent, Elenco_KeyDown, RoutingStrategies.Tunnel);
      //Alt e Ctrl sul pulsante Nuovo livello: il clic del pulsante non li dice
      AddHandler(PointerPressedEvent, (_, e) => RicordaTasti(e.KeyModifiers), RoutingStrategies.Tunnel, handledEventsToo: true);
      AddHandler(KeyDownEvent, (_, e) => RicordaTasti(e.KeyModifiers), RoutingStrategies.Tunnel, handledEventsToo: true);
      //I tasti numerici e le frecce tornano ai livelli
      Opacita.Finito += (_, _) => Scorrimento.Focus();
      Riempimento.Finito += (_, _) => Scorrimento.Focus();
      ElencoMetodi.ContainerPrepared += ElencoMetodi_ContainerPrepared;
      CampoFiltro.AddHandler(KeyDownEvent, CampoFiltro_KeyDown, RoutingStrategies.Tunnel);
      _scorrimentoAutomatico.Tick += (_, _) => ScorriDaSolo();
      DragDrop.SetAllowDrop(Area, true);
      Area.AddHandler(DragDrop.DragOverEvent, Stile_DragOver);
      Area.AddHandler(DragDrop.DragLeaveEvent, (_, _) => ViewModel?.SegnaBersaglio(null));
      Area.AddHandler(DragDrop.DropEvent, Stile_Drop);
   }

   private LivelliViewModel? ViewModel => DataContext as LivelliViewModel;

   private void RicordaTasti(KeyModifiers tasti)
   {
      if (ViewModel is LivelliViewModel vm)
      {
         vm.ConAlt = tasti.HasFlag(KeyModifiers.Alt);
         vm.ConCtrl = tasti.HasFlag(KeyModifiers.Control);
      }
   }

   protected override void OnDataContextChanged(EventArgs e)
   {
      base.OnDataContextChanged(e);
      Collega(ViewModel);
   }

   protected override void OnAttachedToVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
   {
      base.OnAttachedToVisualTree(e);
      Collega(ViewModel);
      _finestra = TopLevel.GetTopLevel(this);
      _finestra?.AddHandler(PointerPressedEvent, Finestra_PointerPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
      //Alt può portare il fuoco al menu: durante un trascinamento i tasti si ascoltano dalla finestra
      _finestra?.AddHandler(KeyDownEvent, Finestra_KeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);
      _finestra?.AddHandler(KeyUpEvent, Finestra_KeyUp, RoutingStrategies.Tunnel, handledEventsToo: true);
   }

   //Il pannello vive più della sua View (schede, finestre staccate): tolta dallo schermo, smette di ascoltarlo
   protected override void OnDetachedFromVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
   {
      base.OnDetachedFromVisualTree(e);
      FineTrascinamento();
      FineEffetto();
      NascondiBordo();
      _finestra?.RemoveHandler(PointerPressedEvent, Finestra_PointerPressed);
      _finestra?.RemoveHandler(KeyDownEvent, Finestra_KeyDown);
      _finestra?.RemoveHandler(KeyUpEvent, Finestra_KeyUp);
      _finestra = null;
      Collega(null);
   }

   private void Collega(LivelliViewModel? nuovo)
   {
      if (_collegato is not null)
      {
         _collegato.AttivoDaMostrare -= MostraRiga;
         _collegato.MetodoDaScegliere -= ScegliMetodo;
         _collegato.NomeDaScrivere -= ScriviNomeFiltro;
      }

      _collegato = nuovo;
      if (nuovo is not null)
      {
         nuovo.AttivoDaMostrare += MostraRiga;
         nuovo.MetodoDaScegliere += ScegliMetodo;
         nuovo.NomeDaScrivere += ScriviNomeFiltro;
      }
   }

   //Dopo l'impaginazione: la riga può essere appena nata
   private void MostraRiga(RigaLivello riga) =>
      Dispatcher.UIThread.Post(() => Elenco.ContainerFromItem(riga)?.BringIntoView(), DispatcherPriority.Background);

   private static RigaLivello? Riga(object? sender) => (sender as Control)?.DataContext as RigaLivello;

   private void Riga_PointerPressed(object? sender, PointerPressedEventArgs e)
   {
      if (ViewModel is not LivelliViewModel vm || Riga(sender) is not RigaLivello riga)
      {
         return;
      }

      //I clic nel campo del nome sono suoi
      if (riga.InModifica && NelCampo(e.Source))
      {
         return;
      }

      _ = Scorrimento.Focus();
      if (sender is Control bordo && BordoPremuto(vm, bordo, e))
      {
         e.Handled = true;
         return;
      }

      if (Sulla(e.Source, "maschera"))
      {
         Maschera_PointerPressed(vm, riga, sender, e);
         e.Handled = true;
         return;
      }

      bool suiPixel = Sulla(e.Source, "miniatura");
      IReadOnlyList<int> prima = vm.Selezionati;
      bool sinistro = e.GetCurrentPoint(this).Properties.IsLeftButtonPressed;
      if (sinistro && (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Shift)) != 0)
      {
         if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
         {
            vm.SelezionaFinoA(riga, aggiungi: e.KeyModifiers.HasFlag(KeyModifiers.Control));
         }
         else
         {
            vm.Alterna(riga);
         }

         _dopoTasti = true;
         e.Handled = true;
         return;
      }

      //Subito dopo un Ctrl+clic sulla stessa riga Windows conta un doppio clic: qui è il primo
      int clic = _dopoTasti ? 1 : e.ClickCount;
      _dopoTasti = false;

      //Una riga di un gruppo selezionato può essere l'inizio di un trascinamento, o del menu, di tutto il gruppo: resta sola al rilascio
      bool nelGruppo = riga.Attivo && prima.Count > 1 && clic == 1;
      if (!nelGruppo)
      {
         if (suiPixel)
         {
            vm.SelezionaPixel(riga);
         }
         else
         {
            vm.Seleziona(riga);
         }
      }

      if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && clic == 2 && riga.Sfondo && e.KeyModifiers is KeyModifiers.None or KeyModifiers.Alt)
      {
         vm.LivelloDaSfondo?.Invoke(e.KeyModifiers == KeyModifiers.None);
      }
      else if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && clic == 2 && e.KeyModifiers == KeyModifiers.None
         && e.Source is TextBlock testo && testo.Classes.Contains("nome"))
      {
         vm.IniziaRinomina(riga);
      }
      else if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && clic == 2 && e.KeyModifiers == KeyModifiers.None && !riga.Sfondo)
      {
         //Sulla miniatura di un riempimento il suo contenuto; sulle altre, o dove la riga è vuota, lo stile. Dopo il clic: la finestra non deve aprirsi con il tasto ancora premuto
         string comando = suiPixel && riga.Riempimento ? "layer.contentOptions" : "layer.layerStyle.opzioniDiFusione";
         Dispatcher.UIThread.Post(() => vm.Comando?.Invoke(comando), DispatcherPriority.Background);
      }
      else if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && sender is Control controllo)
      {
         _premuta = (riga, e.GetPosition(this), prima, nelGruppo ? prima : [riga.Indice], false);
         e.Pointer.Capture(controllo);
      }
      else if (e.GetCurrentPoint(this).Properties.IsRightButtonPressed)
      {
         MostraMenu(this, vm.VociLivello(), PlacementMode.Pointer);
      }

      e.Handled = true;
   }

   private static bool Sulla(object? origine, string classe)
   {
      for (Avalonia.Visual? visuale = origine as Avalonia.Visual; visuale is Control controllo and not LivelliView; visuale = visuale.GetVisualParent())
      {
         if (controllo is Border && controllo.Classes.Contains(classe))
         {
            return true;
         }
      }

      return false;
   }

   /// <summary>
   /// Miniatura della maschera: clic per lavorare su di lei, Shift la disattiva, Alt mostra solo lei sul quadro e Alt+Shift in sovrapposizione.
   /// Con Ctrl diventerebbe una selezione, con il doppio clic si aprirebbe Seleziona e maschera: quando ci saranno
   /// </summary>
   private void Maschera_PointerPressed(LivelliViewModel vm, RigaLivello riga, object? sender, PointerPressedEventArgs e)
   {
      _dopoTasti = false;
      PointerPointProperties tasti = e.GetCurrentPoint(this).Properties;
      if (tasti.IsRightButtonPressed)
      {
         vm.SelezionaMaschera(riga);
         MostraMenu(this, vm.VociMaschera(), PlacementMode.Pointer);
         return;
      }

      if (!tasti.IsLeftButtonPressed || sender is not Control controllo)
      {
         return;
      }

      if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
      {
         vm.Comando?.Invoke("select.loadLayerMask");
      }
      else if (e.KeyModifiers == KeyModifiers.Shift)
      {
         vm.DisattivaMaschera?.Invoke(riga.Indice);
      }
      else if (e.KeyModifiers.HasFlag(KeyModifiers.Alt))
      {
         VistaMaschera vista = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? VistaMaschera.Sovrapposta : VistaMaschera.Sola;
         bool sua = riga.SuMaschera;
         vm.SelezionaMaschera(riga);
         //Passando dalla maschera di un altro livello la vista l'ha già seguita
         if (sua || vm.Documento?.VistaMaschera != vista)
         {
            vm.VediMaschera?.Invoke(vista);
         }
      }
      else if (e.ClickCount == 2)
      {
         vm.Comando?.Invoke("select.selectAndMask");
      }
      else
      {
         IReadOnlyList<int> prima = vm.Selezionati;
         vm.SelezionaMaschera(riga);
         _premuta = (riga, e.GetPosition(this), prima, [riga.Indice], true);
         e.Pointer.Capture(controllo);
      }
   }

   /// <summary>La catena fra le miniature: la maschera segue il livello, o no. Non sceglie la riga</summary>
   private void Legame_PointerPressed(object? sender, PointerPressedEventArgs e)
   {
      if (ViewModel is LivelliViewModel vm && Riga(sender) is RigaLivello riga && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && e.KeyModifiers == KeyModifiers.None)
      {
         _ = Scorrimento.Focus();
         vm.ScollegaMaschera?.Invoke(riga.Indice);
         e.Handled = true;
      }
   }

   //Clic sotto le righe (le righe si tengono i loro clic, la barra di scorrimento i suoi)
   private void Vuoto_PointerPressed(object? sender, PointerPressedEventArgs e)
   {
      if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Shift)) == 0
         && (e.Source as Avalonia.Visual)?.FindAncestorOfType<ScrollBar>(includeSelf: true) is null)
      {
         _ = Scorrimento.Focus();
         ViewModel?.Deseleziona();
      }
   }

   //Lo Sfondo diventa un livello, gli altri si sbloccano
   private void Lucchetto_Click(object? sender, RoutedEventArgs e)
   {
      if (sender is Control { DataContext: RigaLivello riga } && ViewModel is LivelliViewModel vm)
      {
         if (riga.Sfondo)
         {
            vm.LivelloDaSfondo?.Invoke(false);
         }
         else if (riga.BloccatoSoloDalGruppo)
         {
            vm.Avvisa?.Invoke(riga.SuggerimentoLucchetto);
         }
         else
         {
            vm.Sblocca?.Invoke([riga.Indice]);
         }
      }
   }

   /// <summary>Con Shift o Alt il clic è della catena; senza tasti, o con Ctrl, sceglie la riga come sempre</summary>
   private void Catena_PointerPressed(object? sender, PointerPressedEventArgs e)
   {
      if (ViewModel is not LivelliViewModel vm || Riga(sender) is not RigaLivello riga || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed
          || e.KeyModifiers is not (KeyModifiers.Shift or KeyModifiers.Alt) || SulBordo(e))
      {
         return;
      }

      _ = Scorrimento.Focus();
      if (riga.CatenaDelGruppo)
      {
         vm.Avvisa?.Invoke(riga.SuggerimentoCatena);
      }
      else if (e.KeyModifiers == KeyModifiers.Shift)
      {
         vm.CommutaCollegamento?.Invoke([riga.Indice]);
      }
      else
      {
         vm.SelezionaCollegati?.Invoke([riga.Indice]);
      }

      e.Handled = true;
   }

   /// <summary>La freccia apre e chiude il gruppo senza selezionarlo; i doppi clic veloci contano come due clic</summary>
   private void Freccia_PointerPressed(object? sender, PointerPressedEventArgs e)
   {
      if (ViewModel is LivelliViewModel vm && Riga(sender) is RigaLivello riga && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && !SulBordo(e))
      {
         _ = Scorrimento.Focus();
         vm.ApriChiudi(riga, conContenuto: e.KeyModifiers.HasFlag(KeyModifiers.Alt), tutti: e.KeyModifiers.HasFlag(KeyModifiers.Control));
         e.Handled = true;
      }
   }

   #region Maschera di ritaglio: Alt sul bordo fra due righe

   //Quanto si può essere lontani dal bordo, sopra e sotto
   private const double TolleranzaBordo = 4;

   /// <summary>Le righe sopra e sotto il bordo a cui si è vicini, e l'altezza del bordo nell'elenco</summary>
   private (RigaLivello Sopra, RigaLivello Sotto, double Y)? Bordo(double y)
   {
      IReadOnlyList<RigaLivello> righe = [.. ViewModel?.Righe ?? []];
      double fine = 0;
      for (int i = 0; i + 1 < righe.Count; i++)
      {
         fine += righe[i].Altezza;
         if (Math.Abs(y - fine) <= TolleranzaBordo)
         {
            return (righe[i], righe[i + 1], fine);
         }
      }

      return null;
   }

   //Alt+clic sul bordo: anche dove la riga ha i suoi pulsanti il clic è del ritaglio
   private bool SulBordo(PointerEventArgs e) => e.KeyModifiers == KeyModifiers.Alt && Bordo(e.GetPosition(Elenco).Y) is not null;

   private bool BordoPremuto(LivelliViewModel vm, Control riga, PointerPressedEventArgs e)
   {
      if (e.KeyModifiers != KeyModifiers.Alt || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || Bordo(e.GetPosition(Elenco).Y) is not { } bordo || Riga(riga) is not RigaLivello premuta)
      {
         return false;
      }

      _dopoTasti = false;
      _bordoPremuto = bordo.Sopra;
      _premuta = (premuta, e.GetPosition(this), vm.Selezionati, premuta.Attivo ? vm.Selezionati : [premuta.Indice], false);
      e.Pointer.Capture(riga);
      return true;
   }

   private void RilasciaBordo(LivelliViewModel vm, RigaLivello sopra, Avalonia.Point elenco)
   {
      if (Bordo(elenco.Y) is not { } bordo || bordo.Sopra != sopra)
      {
         return;
      }

      if (vm.ProvaRitaglio(bordo.Sopra, bordo.Sotto, out string motivo) is null)
      {
         vm.Avvisa?.Invoke(motivo);
      }
      else
      {
         vm.CommutaRitaglio?.Invoke(sopra.Indice);
      }
   }

   /// <summary>Con Alt sul bordo fra due righe il puntatore e una linea dicono che cosa farebbe il clic; altrimenti torna tutto com'era</summary>
   private void MostraBordo(Control? riga, bool alt)
   {
      if (!alt || riga is null || ViewModel is not LivelliViewModel vm || this.TranslatePoint(_ultimo, Elenco) is not Avalonia.Point punto || Bordo(punto.Y) is not { } bordo)
      {
         NascondiBordo();
         return;
      }

      bool? crea = vm.ProvaRitaglio(bordo.Sopra, bordo.Sotto, out _);
      if (_suBordo is { } prima && prima.Riga == riga && prima.Y == bordo.Y && prima.Crea == crea && Indicatore.IsVisible == crea is not null)
      {
         return;
      }

      NascondiBordo();
      _suBordo = (riga, bordo.Y, crea);
      riga.Cursor = crea is bool si ? CursoreRitaglio.Di(si, TopLevel.GetTopLevel(this)?.RenderScaling ?? 1) : new Cursor(StandardCursorType.No);
      ToolTip.SetServiceEnabled(Elenco, false);
      if (crea is not null)
      {
         Indicatore.Margin = new Avalonia.Thickness(32 + bordo.Sopra.Livello.Profondita * RigaLivello.Passo + (crea == true ? 22 : 0), Math.Max(0, bordo.Y - 2), 0, 0);
         Indicatore.IsVisible = true;
      }
   }

   private void NascondiBordo()
   {
      if (_suBordo is { } bordo)
      {
         _suBordo = null;
         bordo.Riga.Cursor = null;
         Indicatore.IsVisible = false;
         ToolTip.SetServiceEnabled(Elenco, true);
      }
   }

   private void Riga_PointerExited(object? sender, PointerEventArgs e)
   {
      _rigaSotto = null;
      NascondiBordo();
   }

   //Alt premuto o lasciato a mouse fermo
   private Control? _rigaSotto;

   #endregion

   #region Trascinamento: nella pila, in un gruppo, sul cestino, su Nuovo livello e su Nuovo gruppo

   private void Riga_PointerMoved(object? sender, PointerEventArgs e)
   {
      _ultimo = e.GetPosition(this);
      if (_premuta is not { } premuta || sender is not Control controllo || ViewModel is not LivelliViewModel vm)
      {
         _rigaSotto = sender as Control;
         MostraBordo(_rigaSotto, e.KeyModifiers == KeyModifiers.Alt);
         return;
      }

      if (!_trascina)
      {
         Avalonia.Point spostamento = _ultimo - premuta.Inizio;
         if (Math.Max(Math.Abs(spostamento.X), Math.Abs(spostamento.Y)) < SogliaTrascinamento)
         {
            return;
         }

         //Trascinare un livello non lo sceglie: torna la selezione di prima
         _trascina = true;
         _bordoPremuto = null;
         NascondiBordo();
         _trascinato = (controllo, e.Pointer);
         vm.InTrascinamento = true;
         vm.SegnaTrascinate(premuta.Maschera ? [] : premuta.Trascinati);
         //I suggerimenti coprirebbero le righe e i pulsanti
         ToolTip.SetServiceEnabled(Barra, false);
         ToolTip.SetServiceEnabled(Elenco, false);
         vm.RipristinaSelezione(premuta.Prima);
         FantasmaImmagine.Source = premuta.Maschera ? premuta.Riga.MiniaturaMaschera : premuta.Riga.Miniatura;
         FantasmaImmagine.IsVisible = premuta.Maschera || premuta.Riga.HaMiniatura;
         FantasmaNome.Text = premuta.Maschera ? Lingua.Istanza.F("livelli.maschera.di", premuta.Riga.Nome) : premuta.Trascinati.Count == 1 ? premuta.Riga.Nome : Lingua.Istanza.F("livelli.quanti", premuta.Trascinati.Count);
         _scorrimentoAutomatico.Start();
      }

      AggiornaTrascinamento(e.KeyModifiers.HasFlag(KeyModifiers.Alt));
   }

   /// <summary>Il puntatore si è mosso, l'elenco è scorso o è cambiato Alt: dice dove finirebbero le righe</summary>
   private void AggiornaTrascinamento(bool copia)
   {
      if (!_trascina || _premuta is not { } premuta || ViewModel is not LivelliViewModel vm)
      {
         return;
      }

      _copia = copia;
      if (premuta.Maschera)
      {
         AggiornaMascheraTrascinata(vm, premuta.Riga, copia);
         return;
      }

      bool sulCestino = SulCestino(premuta.Trascinati);
      bool suNuovo = Sopra(vm.Nuovo);
      vm.Cestino.Bersaglio = sulCestino;
      vm.Nuovo.Bersaglio = suNuovo;
      bool suGruppo = Sopra(vm.Gruppo);
      vm.Gruppo.Bersaglio = suGruppo;

      RigaLivello? gruppo = null;
      _posto = sulCestino || suNuovo || suGruppo ? null : PostoSotto(out gruppo);
      (bool Ritagliati, int Profondita)? arrivo = _posto is PostoPila posto ? vm.ProvaPosto(premuta.Trascinati, posto, copia) : null;
      if (_posto is null)
      {
         vm.FermaAnteprima();
      }

      //In un gruppo si va dal centro della sua riga, che si evidenzia, o da uno spazio fra le righe
      vm.SegnaBersaglio(arrivo is null ? null : gruppo);
      Indicatore.IsVisible = arrivo is not null && gruppo is null;
      if (arrivo is { } dove)
      {
         //Rientrata secondo il gruppo; dopo la colonna dell'occhio se le righe ci entrano ritagliate
         double y = vm.Righe.Where(r => r.Indice >= _posto!.Value.Posto).Sum(r => r.Altezza);
         double rientro = dove.Profondita == 0 && !dove.Ritagliati ? 0 : 32 + dove.Profondita * RigaLivello.Passo + (dove.Ritagliati ? 22 : 0);
         Indicatore.Margin = new Avalonia.Thickness(rientro, Math.Clamp(y - 2, 0, Math.Max(0, vm.Righe.Sum(r => r.Altezza) - 4)), 0, 0);
      }

      Avalonia.Point area = this.TranslatePoint(_ultimo, Area) ?? default;
      Fantasma.RenderTransform = new TranslateTransform(area.X + 14, area.Y + 10);
      Fantasma.IsVisible = true;
      FantasmaCopia.IsVisible = (copia && !suGruppo) || suNuovo;

      //Lo Sfondo non si sposta, se ne può solo mettere una copia
      bool fermo = _posto is not null && arrivo is null && premuta.Trascinati.Any(i => vm.Righe.Any(r => r.Indice == i && r.Sfondo));
      ImpostaCursore(sulCestino ? StandardCursorType.DragMove
         : suNuovo ? StandardCursorType.DragCopy
         : suGruppo ? StandardCursorType.DragMove
         : _posto is null || fermo ? StandardCursorType.No
         : copia ? StandardCursorType.DragCopy : StandardCursorType.DragMove);
   }

   /// <summary>La maschera va su un'altra riga, che si evidenzia, o sul cestino</summary>
   private void AggiornaMascheraTrascinata(LivelliViewModel vm, RigaLivello da, bool copia)
   {
      bool sulCestino = Sopra(vm.Cestino) && vm.PuoTogliereMaschera(da.Indice);
      vm.Cestino.Bersaglio = sulCestino;
      RigaLivello? a = RigaSotto(vm) is RigaLivello riga && vm.PuoSpostareMaschera(da, riga, copia) ? riga : null;
      vm.SegnaBersaglio(a);
      Avalonia.Point area = this.TranslatePoint(_ultimo, Area) ?? default;
      Fantasma.RenderTransform = new TranslateTransform(area.X + 14, area.Y + 10);
      Fantasma.IsVisible = true;
      FantasmaCopia.IsVisible = copia && !sulCestino;
      ImpostaCursore(sulCestino ? StandardCursorType.DragMove : a is null ? StandardCursorType.No : copia ? StandardCursorType.DragCopy : StandardCursorType.DragMove);
   }

   private RigaLivello? RigaSotto(LivelliViewModel vm)
   {
      if (this.TranslatePoint(_ultimo, Scorrimento) is not Avalonia.Point qui || !new Avalonia.Rect(Scorrimento.Bounds.Size).Contains(qui)
          || this.TranslatePoint(_ultimo, Elenco) is not Avalonia.Point punto || punto.Y < 0)
      {
         return null;
      }

      double fine = 0;
      return vm.Righe.FirstOrDefault(r => punto.Y < (fine += r.Altezza));
   }

   private void ImpostaCursore(StandardCursorType tipo)
   {
      if (_cursore != tipo && _trascinato is { } trascinato)
      {
         _cursore = tipo;
         trascinato.Riga.Cursor = new Cursor(tipo);
      }
   }

   private void Riga_PointerReleased(object? sender, PointerReleasedEventArgs e)
   {
      if (_premuta is not { } premuta || e.InitialPressMouseButton != MouseButton.Left)
      {
         return;
      }

      LivelliViewModel? vm = ViewModel;
      bool clic = !_trascina;
      bool conAlt = e.KeyModifiers.HasFlag(KeyModifiers.Alt);
      _ultimo = e.GetPosition(this);
      if (clic && _bordoPremuto is RigaLivello sopra)
      {
         Avalonia.Point elenco = e.GetPosition(Elenco);
         FineTrascinamento();
         e.Pointer.Capture(null);
         if (vm is not null)
         {
            RilasciaBordo(vm, sopra, elenco);
            MostraBordo(sender as Control, conAlt);
         }

         return;
      }

      AggiornaTrascinamento(conAlt);
      if (premuta.Maschera)
      {
         RilasciaMaschera(vm, premuta.Riga, !clic, conAlt, e);
         return;
      }

      //Anche se non si può: la barra di stato dice perché
      bool elimina = _trascina && vm is not null && Sopra(vm.Cestino);
      bool duplica = _trascina && vm is not null && Sopra(vm.Nuovo);
      bool raggruppa = _trascina && vm is not null && Sopra(vm.Gruppo);
      if (_posto is PostoPila posto)
      {
         //Prima si riordina, poi finisce l'anteprima: così il quadro non torna un attimo all'ordine di prima
         vm?.Riordina?.Invoke(premuta.Trascinati, posto, conAlt);
      }

      FineTrascinamento();
      e.Pointer.Capture(null);
      if (clic)
      {
         //La riga di più selezionate resta sola solo adesso; se lo era già non cambia su che cosa si lavora
         vm?.Seleziona(premuta.Riga);
      }
      else if (elimina)
      {
         vm?.EliminaSubito?.Invoke(premuta.Trascinati);
      }
      else if (duplica)
      {
         vm?.DuplicaTrascinato?.Invoke(premuta.Trascinati, conAlt);
      }
      else if (raggruppa)
      {
         vm?.RaggruppaTrascinati?.Invoke(premuta.Trascinati, conAlt);
      }
   }

   private void RilasciaMaschera(LivelliViewModel? vm, RigaLivello da, bool trascinata, bool conAlt, PointerReleasedEventArgs e)
   {
      bool togli = trascinata && vm is not null && Sopra(vm.Cestino);
      RigaLivello? a = trascinata && vm is not null ? RigaSotto(vm) : null;
      FineTrascinamento();
      e.Pointer.Capture(null);
      if (togli)
      {
         vm!.TogliMaschera?.Invoke(da.Indice, !conAlt);
      }
      else if (a is not null)
      {
         vm!.SpostaMaschera?.Invoke(da.Indice, a.Indice, conAlt, e.KeyModifiers.HasFlag(KeyModifiers.Shift));
      }
   }

   private void Riga_PointerCaptureLost(object? sender, PointerCaptureLostEventArgs e) => FineTrascinamento();

   private void FineTrascinamento()
   {
      bool trascinava = _trascina;
      _premuta = null;
      _bordoPremuto = null;
      _trascina = false;
      _posto = null;
      _cursore = null;
      _scorrimentoAutomatico.Stop();
      Indicatore.IsVisible = false;
      Fantasma.IsVisible = false;
      FantasmaImmagine.Source = null;
      if (ViewModel is LivelliViewModel vm && trascinava)
      {
         vm.InTrascinamento = false;
         vm.Cestino.Bersaglio = false;
         vm.Nuovo.Bersaglio = false;
         vm.Gruppo.Bersaglio = false;
         vm.SegnaBersaglio(null);
         vm.SegnaTrascinate([]);
         vm.FermaAnteprima();
      }

      ToolTip.SetServiceEnabled(Barra, true);
      ToolTip.SetServiceEnabled(Elenco, true);
      if (_trascinato is { } trascinato)
      {
         trascinato.Riga.Cursor = null;
         _trascinato = null;
      }
   }

   private void Finestra_KeyDown(object? sender, KeyEventArgs e)
   {
      if (e.Key == Key.Escape && _effetto is { Trascina: true } effetto)
      {
         FineEffetto();
         effetto.Puntatore.Capture(null);
         e.Handled = true;
         return;
      }

      TastoNelTrascinamento(e, premuto: true);
   }

   private void Finestra_KeyUp(object? sender, KeyEventArgs e)
   {
      TastoNelTrascinamento(e, premuto: false);
   }

   /// <summary>Durante un trascinamento Esc lo annulla e Alt, premuto o lasciato senza muovere il mouse, passa da spostare a copiare</summary>
   private void TastoNelTrascinamento(KeyEventArgs e, bool premuto)
   {
      if (_effetto is { Trascina: true })
      {
         if (e.Key is Key.LeftAlt or Key.RightAlt)
         {
            AggiornaEffettoTrascinato(premuto);
            e.Handled = true;
         }

         return;
      }

      if (!_trascina)
      {
         if (e.Key is Key.LeftAlt or Key.RightAlt && _premuta is null)
         {
            MostraBordo(_rigaSotto, premuto && (e.KeyModifiers & ~KeyModifiers.Alt) == 0);
         }

         return;
      }

      if (e.Key == Key.Escape && premuto)
      {
         IPointer? puntatore = _trascinato?.Puntatore;
         FineTrascinamento();
         puntatore?.Capture(null);
         e.Handled = true;
      }
      else if (e.Key is Key.LeftAlt or Key.RightAlt)
      {
         AggiornaTrascinamento(premuto);
         e.Handled = true;
      }
   }

   //Vicino al bordo dell'elenco le righe scorrono da sole
   private void ScorriDaSolo()
   {
      const double bordo = 18, passo = 8, massimoFuori = 30;
      double y = (this.TranslatePoint(_ultimo, Scorrimento) ?? default).Y, altezza = Scorrimento.Bounds.Height;
      double sposta = y < bordo && y > -massimoFuori ? -passo : y > altezza - bordo && y < altezza ? passo : 0;
      Avalonia.Vector prima = Scorrimento.Offset;
      if (sposta != 0)
      {
         Scorrimento.Offset = prima.WithY(Math.Clamp(prima.Y + sposta, 0, Math.Max(0, Scorrimento.Extent.Height - Scorrimento.Viewport.Height)));
         if (Scorrimento.Offset != prima)
         {
            AggiornaTrascinamento(_copia);
            AggiornaEffettoTrascinato(_copia);
         }
      }
   }

   //Quanto è alta, sopra e sotto, la parte della riga di un gruppo che vale come spazio fra le righe: il centro è il gruppo
   private const double BordoGruppo = 0.27;

   //Lo spazio fra due righe più vicino al puntatore, o il gruppo su cui sta; null fuori dall'elenco. Sopra lo Sfondo e sotto di lui vale lo spazio subito sopra
   private PostoPila? PostoSotto(out RigaLivello? gruppo)
   {
      gruppo = null;
      const double tolleranza = 30;
      if (ViewModel is not LivelliViewModel vm || vm.Righe.Count == 0 || this.TranslatePoint(_ultimo, Scorrimento) is not Avalonia.Point qui
          || this.TranslatePoint(_ultimo, Elenco) is not Avalonia.Point punto
          || qui.X < 0 || qui.X > Scorrimento.Bounds.Width || qui.Y < -tolleranza || qui.Y >= Scorrimento.Bounds.Height)
      {
         return null;
      }

      IReadOnlyList<int> trascinati = _premuta?.Trascinati ?? [];
      RigaLivello? sopra = null;
      double inizio = 0;
      foreach (RigaLivello riga in vm.Righe)
      {
         double dentro = (punto.Y - inizio) / riga.Altezza;
         if (riga.Gruppo && dentro is > BordoGruppo and < 1 - BordoGruppo && !trascinati.Contains(riga.Indice))
         {
            gruppo = riga;
            return new PostoPila(riga.Indice, riga.Livello.Profondita + 1);
         }

         if (dentro < 0.5 || riga.Sfondo)
         {
            return vm.PostoFra(sopra, riga, trascinati, Profondita(riga.Livello.Profondita, punto.Y < inizio));
         }

         sopra = riga;
         inizio += riga.Altezza;
      }

      return vm.PostoFra(sopra, null, trascinati, Profondita(0, punto.Y < inizio));

      //Fra due righe di gruppi diversi si resta con quella su cui sta il puntatore; se in mezzo ce ne sono altri decide quanto è a destra
      Func<int, int, int> Profondita(int sotto, bool sullaRigaSopra) => (minima, massima) =>
         massima - minima > 1 ? (int)Math.Floor((punto.X - 32) / RigaLivello.Passo)
         : !sullaRigaSopra ? sotto
         : sotto == minima ? massima : minima;
   }

   //Il puntatore è della riga premuta: il pulsante si trova dalla posizione
   private bool SulCestino(IReadOnlyList<int> trascinati) => ViewModel is LivelliViewModel vm && vm.PuoEliminareQuesti(trascinati) && Sopra(vm.Cestino);

   private bool Sopra(PulsanteLivelli pulsante) =>
      Barra.ContainerFromItem(pulsante) is Control controllo && this.TranslatePoint(_ultimo, controllo) is Avalonia.Point punto
      && new Avalonia.Rect(controllo.Bounds.Size).Contains(punto);

   #endregion

   #region Effetti

   //L'effetto premuto (posto -1 = tutti quelli del livello): da dove è partito e se lo si sta già trascinando
   private (RigaLivello Riga, int Posto, Control Controllo, IPointer Puntatore, Avalonia.Point Inizio, bool Trascina)? _effetto;

   private static (RigaLivello Riga, int Posto, TipoEffetto? Tipo)? Effetto(object? sender) => (sender as Control)?.DataContext switch
   {
      RigaEffetto effetto => (effetto.Livello, effetto.Posto, effetto.Tipo),
      RigaLivello riga => (riga, -1, null),
      _ => null
   };

   /// <summary>Un effetto, l'intestazione o il segno fx: clic sceglie il livello, doppio clic apre la sua pagina, tasto destro il menu degli effetti</summary>
   private void Effetto_PointerPressed(object? sender, PointerPressedEventArgs e)
   {
      if (ViewModel is not LivelliViewModel vm || sender is not Control controllo || Effetto(sender) is not { } effetto || SulBordo(e))
      {
         return;
      }

      PointerPointProperties tasti = e.GetCurrentPoint(this).Properties;
      //Con Ctrl e Shift è un clic sulla riga, come altrove
      if (tasti.IsLeftButtonPressed && (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Shift)) != 0)
      {
         return;
      }

      _ = Scorrimento.Focus();
      _dopoTasti = false;
      e.Handled = true;
      //Il menu vale per tutti i livelli selezionati, se la riga è fra loro
      if (!tasti.IsRightButtonPressed || !effetto.Riga.Attivo)
      {
         vm.Seleziona(effetto.Riga);
      }

      if (tasti.IsRightButtonPressed)
      {
         MostraMenu(this, vm.VociEffetti(), PlacementMode.Pointer);
      }
      else if (tasti.IsLeftButtonPressed && e.ClickCount == 2)
      {
         //Dopo il clic: la finestra non deve aprirsi con il tasto ancora premuto
         (int indice, int posto) = (effetto.Riga.Indice, effetto.Posto);
         Dispatcher.UIThread.Post(() =>
         {
            if (posto < 0)
            {
               vm.Comando?.Invoke("layer.layerStyle.opzioniDiFusione");
            }
            else
            {
               vm.ApriEffetto?.Invoke(indice, posto);
            }
         }, DispatcherPriority.Background);
      }
      else if (tasti.IsLeftButtonPressed)
      {
         _effetto = (effetto.Riga, effetto.Posto, controllo, e.Pointer, e.GetPosition(this), false);
         e.Pointer.Capture(controllo);
      }
   }

   private void OcchioEffetto_PointerPressed(object? sender, PointerPressedEventArgs e)
   {
      if (Effetto(sender) is { } effetto && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && !SulBordo(e))
      {
         _ = Scorrimento.Focus();
         ViewModel?.CommutaEffetto?.Invoke(effetto.Riga.Indice, effetto.Posto);
         e.Handled = true;
      }
   }

   private void FrecciaEffetti_PointerPressed(object? sender, PointerPressedEventArgs e)
   {
      if (ViewModel is LivelliViewModel vm && Riga(sender) is RigaLivello riga && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && !SulBordo(e))
      {
         _ = Scorrimento.Focus();
         vm.ApriChiudiEffetti(riga, tutti: e.KeyModifiers.HasFlag(KeyModifiers.Alt));
         e.Handled = true;
      }
   }

   private void Effetto_PointerMoved(object? sender, PointerEventArgs e)
   {
      if (_effetto is not { } effetto || ViewModel is not LivelliViewModel vm)
      {
         return;
      }

      _ultimo = e.GetPosition(this);
      e.Handled = true;
      if (!effetto.Trascina)
      {
         Avalonia.Point spostamento = _ultimo - effetto.Inizio;
         if (Math.Max(Math.Abs(spostamento.X), Math.Abs(spostamento.Y)) < SogliaTrascinamento)
         {
            return;
         }

         _effetto = effetto with { Trascina = true };
         ToolTip.SetServiceEnabled(Barra, false);
         ToolTip.SetServiceEnabled(Elenco, false);
         FantasmaImmagine.IsVisible = false;
         _scorrimentoAutomatico.Start();
         FantasmaNome.Text = "fx " + (effetto.Posto < 0 ? Lingua.Istanza.T("effetti.titolo", "Effetti") : VoceStile.Nome(effetto.Riga.Livello.Effetti.Elenco[effetto.Posto].Tipo));
      }

      AggiornaEffettoTrascinato(e.KeyModifiers.HasFlag(KeyModifiers.Alt));
   }

   /// <summary>L'effetto va su un altro livello, che si evidenzia, o sul cestino. Con Alt se ne porta una copia</summary>
   private void AggiornaEffettoTrascinato(bool copia)
   {
      if (_effetto is not { Trascina: true } effetto || ViewModel is not LivelliViewModel vm)
      {
         return;
      }

      _copia = copia;
      bool sulCestino = Sopra(vm.Cestino) && vm.PuoTogliereEffetti(effetto.Riga);
      vm.Cestino.Bersaglio = sulCestino;
      RigaLivello? a = RigaSotto(vm) is RigaLivello riga && vm.PuoSpostareEffetti(effetto.Riga, riga, copia) ? riga : null;
      vm.SegnaBersaglio(a);
      Avalonia.Point area = this.TranslatePoint(_ultimo, Area) ?? default;
      Fantasma.RenderTransform = new TranslateTransform(area.X + 14, area.Y + 10);
      Fantasma.IsVisible = true;
      FantasmaCopia.IsVisible = copia && !sulCestino;
      StandardCursorType cursore = sulCestino ? StandardCursorType.DragMove : a is null ? StandardCursorType.No : copia ? StandardCursorType.DragCopy : StandardCursorType.DragMove;
      if (_cursore != cursore)
      {
         _cursore = cursore;
         effetto.Controllo.Cursor = new Cursor(cursore);
      }
   }

   private void Effetto_PointerReleased(object? sender, PointerReleasedEventArgs e)
   {
      if (_effetto is not { } effetto || e.InitialPressMouseButton != MouseButton.Left)
      {
         return;
      }

      _ultimo = e.GetPosition(this);
      LivelliViewModel? vm = ViewModel;
      FineEffetto();
      e.Pointer.Capture(null);
      e.Handled = true;
      if (!effetto.Trascina || vm is null)
      {
         return;
      }

      if (Sopra(vm.Cestino))
      {
         vm.EliminaEffetto?.Invoke(effetto.Riga.Indice, effetto.Posto);
      }
      else if (RigaSotto(vm) is RigaLivello altra && altra != effetto.Riga)
      {
         vm.SpostaEffetto?.Invoke(effetto.Riga.Indice, effetto.Posto, altra.Indice, e.KeyModifiers.HasFlag(KeyModifiers.Alt));
      }
   }

   private void Effetto_PointerCaptureLost(object? sender, PointerCaptureLostEventArgs e) => FineEffetto();

   private void FineEffetto()
   {
      if (_effetto is not { } effetto)
      {
         return;
      }

      _effetto = null;
      _cursore = null;
      _scorrimentoAutomatico.Stop();
      effetto.Controllo.Cursor = null;
      Fantasma.IsVisible = false;
      ToolTip.SetServiceEnabled(Barra, true);
      ToolTip.SetServiceEnabled(Elenco, true);
      if (ViewModel is LivelliViewModel vm)
      {
         vm.Cestino.Bersaglio = false;
         vm.SegnaBersaglio(null);
      }
   }

   #endregion

   #region Uno stile trascinato dal suo elenco

   private static StilePronto? Stile(DragEventArgs e) => e.DataTransfer.TryGetValue(ElencoGruppiView.Portato) is { Voci: [VoceStilePronto voce] } ? voce.Stile : null;

   //Vicino ai bordi l'elenco scorre; la riga che lo prenderebbe si evidenzia
   private void Stile_DragOver(object? sender, DragEventArgs e)
   {
      if (e.DataTransfer.TryGetValue(ElencoGruppiView.Portato) is null || ViewModel is not LivelliViewModel vm)
      {
         return;
      }

      e.Handled = true;
      _ultimo = e.GetPosition(this);
      double y = e.GetPosition(Scorrimento).Y;
      if (y < 14)
      {
         Scorrimento.LineUp();
      }
      else if (y > Scorrimento.Bounds.Height - 14)
      {
         Scorrimento.LineDown();
      }

      RigaLivello? riga = Stile(e) is not null && RigaSotto(vm) is RigaLivello sotto && vm.Documento is not null && GestioneStile.Modificabile(vm.Documento.Documento.Stato, sotto.Indice) ? sotto : null;
      vm.SegnaBersaglio(riga);
      e.DragEffects = riga is null ? DragDropEffects.None : DragDropEffects.Copy;
   }

   /// <summary>Lo stile va al livello su cui si lascia; con Shift gli effetti si aggiungono ai suoi</summary>
   private void Stile_Drop(object? sender, DragEventArgs e)
   {
      if (Stile(e) is not StilePronto stile || ViewModel is not LivelliViewModel vm)
      {
         return;
      }

      e.Handled = true;
      _ultimo = e.GetPosition(this);
      vm.SegnaBersaglio(null);
      if (RigaSotto(vm) is RigaLivello riga)
      {
         vm.ApplicaStile?.Invoke(stile, riga.Indice, e.KeyModifiers.HasFlag(KeyModifiers.Shift));
      }
   }

   #endregion

   #region Filtro

   //Il pannello può essersi appena aperto, e chiudendosi un menu rimette il fuoco dov'era
   private void ScriviNomeFiltro() => Dispatcher.UIThread.Post(() =>
   {
      _ = CampoFiltro.Focus();
      CampoFiltro.SelectAll();
   }, DispatcherPriority.Background);

   /// <summary>Invio e freccia giù portano alle righe trovate; Esc vuota il campo e, se è già vuoto, ne esce</summary>
   private void CampoFiltro_KeyDown(object? sender, KeyEventArgs e)
   {
      if (e.Key == Key.Escape && !string.IsNullOrEmpty(CampoFiltro.Text))
      {
         CampoFiltro.Text = string.Empty;
         e.Handled = true;
      }
      else if (e.Key is Key.Enter or Key.Escape or Key.Down)
      {
         _ = Scorrimento.Focus();
         e.Handled = true;
      }
   }

   //Scelto il criterio o il valore, i tasti tornano ai livelli; con il criterio Nome si scrive subito
   private void ElencoFiltro_DropDownClosed(object? sender, EventArgs e)
   {
      if (ViewModel?.PerNome == true)
      {
         ScriviNomeFiltro();
      }
      else
      {
         _ = Scorrimento.Focus();
      }
   }

   private void Filtro_Click(object? sender, RoutedEventArgs e) => ViewModel?.CommutaFiltro();

   #endregion

   #region Metodo di fusione

   //Il pannello può essersi appena aperto, e chiudendosi un menu rimette il fuoco dov'era
   private void ScegliMetodo() => Dispatcher.UIThread.Post(() =>
   {
      _ = ElencoMetodi.Focus();
      ElencoMetodi.IsDropDownOpen = true;
   }, DispatcherPriority.Background);

   /// <summary>Le voci dell'elenco si provano sul quadro passandoci sopra, con il puntatore o con le frecce</summary>
   private void ElencoMetodi_ContainerPrepared(object? sender, ContainerPreparedEventArgs e)
   {
      e.Container.PointerEntered -= VoceMetodo_PointerEntered;
      e.Container.PointerEntered += VoceMetodo_PointerEntered;
      e.Container.GotFocus -= VoceMetodo_GotFocus;
      e.Container.GotFocus += VoceMetodo_GotFocus;
   }

   private void VoceMetodo_PointerEntered(object? sender, PointerEventArgs e) => ProvaMetodo(sender);

   //Aprendosi l'elenco dà il fuoco a una voce da solo: con metodi diversi il quadro cambierebbe senza motivo
   private void VoceMetodo_GotFocus(object? sender, FocusChangedEventArgs e)
   {
      if (e.NavigationMethod == NavigationMethod.Directional)
      {
         ProvaMetodo(sender);
      }
   }

   private void ProvaMetodo(object? sender)
   {
      if (ElencoMetodi.IsDropDownOpen && (sender as Control)?.DataContext is VoceFiltro voce)
      {
         ViewModel?.ProvaMetodo(voce);
      }
   }

   //Scelto o no, il quadro torna al documento e i tasti ai livelli
   private void ElencoMetodi_DropDownClosed(object? sender, EventArgs e)
   {
      ViewModel?.FermaProvaMetodo();
      _ = Scorrimento.Focus();
   }

   #endregion

   #region Rinomina

   private static bool NelCampo(object? origine) => (origine as Avalonia.Visual)?.FindAncestorOfType<TextBox>(includeSelf: true) is not null;

   //Non tutto prende il fuoco (il tavolo, le barre): il clic conferma comunque
   private void Finestra_PointerPressed(object? sender, PointerPressedEventArgs e)
   {
      if (!NelCampo(e.Source))
      {
         ViewModel?.ConfermaInSospeso();
      }
   }

   private void Nome_AttachedToVisualTree(object? sender, Avalonia.VisualTreeAttachmentEventArgs e)
   {
      if (sender is TextBox campo)
      {
         campo.PropertyChanged -= Nome_PropertyChanged;
         campo.PropertyChanged += Nome_PropertyChanged;
         //Il pannello era chiuso e si apre già con il campo
         PreparaCampo(campo);
      }
   }

   private void Nome_PropertyChanged(object? sender, Avalonia.AvaloniaPropertyChangedEventArgs e)
   {
      if (e.Property == IsVisibleProperty && sender is TextBox campo)
      {
         PreparaCampo(campo);
      }
   }

   //Il campo compare con il nome già selezionato e il fuoco dentro. Dopo il resto: un menu che si chiude rimette il fuoco dov'era
   private static void PreparaCampo(TextBox campo)
   {
      if (campo.IsVisible)
      {
         Dispatcher.UIThread.Post(() =>
         {
            if (campo.IsVisible)
            {
               _ = campo.Focus();
               campo.SelectAll();
            }
         }, DispatcherPriority.Background);
      }
   }

   private void Nome_KeyDown(object? sender, KeyEventArgs e)
   {
      if (ViewModel is not LivelliViewModel vm || Riga(sender) is not RigaLivello riga)
      {
         return;
      }

      if (e.Key is Key.Enter or Key.Escape)
      {
         vm.FinisciRinomina(riga, conferma: e.Key == Key.Enter);
         //Le frecce tornano a cambiare livello
         _ = Scorrimento.Focus();
         e.Handled = true;
      }
      else if (e.Key == Key.Tab && e.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift)
      {
         vm.RinominaVicino(riga, sopra: e.KeyModifiers == KeyModifiers.Shift);
         e.Handled = true;
      }
   }

   private void Nome_LostFocus(object? sender, RoutedEventArgs e)
   {
      //Il menu del campo (Taglia, Copia, Incolla) prende il fuoco ma non lo fa finire
      if (sender is TextBox campo && campo.ContextFlyout?.IsOpen != true && campo.ContextMenu?.IsOpen != true && Riga(sender) is RigaLivello riga)
      {
         ViewModel?.FinisciRinomina(riga, conferma: true);
      }
   }

   #endregion

   private void Elenco_KeyDown(object? sender, KeyEventArgs e)
   {
      //Nel campo del nome frecce, Inizio e Fine spostano il cursore
      if (NelCampo(e.Source))
      {
         return;
      }

      string? id = e.KeyModifiers == KeyModifiers.Shift ? e.Key switch
      {
         Key.Up => "layer.addAboveToSelection",
         Key.Down => "layer.addBelowToSelection",
         _ => null
      }
      : e.KeyModifiers != KeyModifiers.None ? null : e.Key switch
      {
         Key.Up => "layer.selectAbove",
         Key.Down => "layer.selectBelow",
         Key.Home => "layer.selectTop",
         Key.End => "layer.selectBottom",
         _ => null
      };
      if (e.KeyModifiers == KeyModifiers.None && e.Key is Key.Left or Key.Right)
      {
         ViewModel?.FrecciaLato(destra: e.Key == Key.Right);
         e.Handled = true;
         return;
      }

      if (id is not null)
      {
         ViewModel?.Comando?.Invoke(id);
         e.Handled = true;
      }
   }

   private void Menu_Click(object? sender, RoutedEventArgs e)
   {
      if (ViewModel is LivelliViewModel vm && sender is Control pulsante)
      {
         MostraMenu(pulsante, vm.VociMenu(), PlacementMode.TopEdgeAlignedRight);
      }
   }

   //Due pulsanti non hanno un comando loro: aprono il menu degli effetti e quello dei riempimenti e delle regolazioni
   private void Pulsante_Click(object? sender, RoutedEventArgs e)
   {
      if (ViewModel is LivelliViewModel vm && sender is Control { DataContext: PulsanteLivelli pulsante } bottone && (pulsante == vm.Stile || pulsante == vm.Regolazione))
      {
         MostraMenu(bottone, pulsante == vm.Stile ? vm.VociStile() : vm.VociRegolazione(), PlacementMode.TopEdgeAlignedLeft);
      }
   }

   private static void MostraMenu(Control dove, IReadOnlyList<VoceMenu> voci, PlacementMode posizione)
   {
      MenuFlyout menu = new() { ItemsSource = voci, Placement = posizione };
      menu.FlyoutPresenterClasses.Add("vociMenu");
      if (voci.Any(v => v.Scorciatoia is not null))
      {
         menu.FlyoutPresenterClasses.Add("conScorciatoie");
      }

      menu.ShowAt(dove, showAtPointer: posizione == PlacementMode.Pointer);
   }

   #region Occhio

   private void Occhio_PointerPressed(object? sender, PointerPressedEventArgs e)
   {
      if (ViewModel is not LivelliViewModel vm || sender is not Control occhio || Riga(sender) is not RigaLivello riga)
      {
         return;
      }

      //Con il tasto sinistro l'occhio non cambia i livelli selezionati
      e.Handled = true;
      if (e.GetCurrentPoint(this).Properties.IsRightButtonPressed)
      {
         //I colori vanno ai livelli selezionati: se la riga non è fra loro diventa quella scelta
         if (!riga.Attivo)
         {
            vm.Seleziona(riga);
         }

         MostraMenu(this, vm.VociOcchio(riga), PlacementMode.Pointer);
      }
      else if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
      {
         if (vm.EsciDallaVista())
         {
            return;
         }

         if (e.KeyModifiers.HasFlag(KeyModifiers.Alt))
         {
            vm.MostraSolo?.Invoke(riga.Indice);
            return;
         }

         vm.PremiOcchio(riga);
         e.Pointer.Capture(occhio);
      }
   }

   //Il puntatore è dell'occhio premuto: la riga sotto si trova dall'altezza
   private void Occhio_PointerMoved(object? sender, PointerEventArgs e)
   {
      if (ViewModel is not LivelliViewModel vm || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
      {
         return;
      }

      double y = e.GetPosition(Elenco).Y, inizio = 0;
      foreach (RigaLivello riga in vm.Righe)
      {
         if (y >= inizio && y < inizio + riga.Altezza)
         {
            vm.PassaSuOcchio(riga);
            return;
         }

         inizio += riga.Altezza;
      }
   }

   private void Occhio_PointerReleased(object? sender, PointerReleasedEventArgs e)
   {
      if (e.InitialPressMouseButton == MouseButton.Left)
      {
         ViewModel?.RilasciaOcchio(conferma: true);
         e.Pointer.Capture(null);
         e.Handled = true;
      }
   }

   //Cattura persa senza rilascio (altra finestra davanti...): non cambia niente
   private void Occhio_PointerCaptureLost(object? sender, PointerCaptureLostEventArgs e) => ViewModel?.RilasciaOcchio(conferma: false);

   #endregion
}
