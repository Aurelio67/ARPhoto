using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Views.Pannelli;

/// <summary>
/// Pannello Livelli: clic su una riga per lavorare su quel livello (Ctrl aggiunge o toglie, Shift prende quelli in mezzo, clic sotto le righe nessuno), clic sull'occhio per mostrarlo o nasconderlo
/// (trascinando sugli occhi, più livelli insieme; con Alt, solo quello), doppio clic sul nome per cambiarlo, doppio clic sullo Sfondo o clic sul suo lucchetto per farne un livello, righe trascinate fra le altre per cambiare l'ordine (con Alt, per metterci una copia), sul cestino per eliminarle o sul pulsante Nuovo livello per duplicarle, tasto destro per i menu; frecce, Inizio e Fine cambiano livello, Shift+frecce ne aggiunge.
/// In cima il filtro sceglie quali righe si vedono.
/// In alto l'opacità dei livelli selezionati: campo, etichetta da trascinare, cursore sotto la freccia.
/// </summary>
public partial class LivelliView : UserControl
{
   //Spostamento oltre il quale un clic su una riga diventa un trascinamento
   private const double SogliaTrascinamento = 6;

   private LivelliViewModel? _collegato;

   //Riga premuta: da dove è partita, la selezione di prima e i livelli che si trascinerebbero (tutti i selezionati, se la riga è fra loro)
   private (RigaLivello Riga, Avalonia.Point Inizio, IReadOnlyList<int> Prima, IReadOnlyList<int> Trascinati)? _premuta;
   private bool _trascina;

   //L'ultimo clic su una riga era con Ctrl o Shift
   private bool _dopoTasti;

   //Durante il trascinamento: la riga presa e il puntatore che la tiene, dov'è (nel pannello), lo spazio della pila su cui sta e se ci va una copia
   private (Control Riga, IPointer Puntatore)? _trascinato;
   private Avalonia.Point _ultimo;
   private int? _posto;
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
      CampoOpacita.AddHandler(KeyDownEvent, CampoOpacita_KeyDown, RoutingStrategies.Tunnel);
      CampoOpacita.AddHandler(TextInputEvent, CampoOpacita_TextInput, RoutingStrategies.Tunnel);
      CampoOpacita.AddHandler(PointerWheelChangedEvent, CampoOpacita_PointerWheelChanged, RoutingStrategies.Tunnel);
      CursoreOpacita.AddHandler(KeyDownEvent, CursoreOpacita_KeyDown, RoutingStrategies.Tunnel);
      CampoFiltro.AddHandler(KeyDownEvent, CampoFiltro_KeyDown, RoutingStrategies.Tunnel);
      CursoreOpacita.AddHandler(PointerWheelChangedEvent, CampoOpacita_PointerWheelChanged, RoutingStrategies.Tunnel);
      _scorrimentoAutomatico.Tick += (_, _) => ScorriDaSolo();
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
      FineEtichetta(conferma: false);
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
         _collegato.OpacitaDaScrivere -= ScriviOpacita;
         _collegato.NomeDaScrivere -= ScriviNomeFiltro;
      }

      _collegato = nuovo;
      if (nuovo is not null)
      {
         nuovo.AttivoDaMostrare += MostraRiga;
         nuovo.OpacitaDaScrivere += ScriviOpacita;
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
         vm.Seleziona(riga);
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
      else if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && sender is Control controllo)
      {
         _premuta = (riga, e.GetPosition(this), prima, nelGruppo ? prima : [riga.Indice]);
         e.Pointer.Capture(controllo);
      }
      else if (e.GetCurrentPoint(this).Properties.IsRightButtonPressed)
      {
         MostraMenu(this, vm.VociLivello(), PlacementMode.Pointer);
      }

      e.Handled = true;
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
         else
         {
            vm.Sblocca?.Invoke([riga.Indice]);
         }
      }
   }

   #region Trascinamento: nella pila, sul cestino e su Nuovo livello

   private void Riga_PointerMoved(object? sender, PointerEventArgs e)
   {
      if (_premuta is not { } premuta || sender is not Control controllo || ViewModel is not LivelliViewModel vm)
      {
         return;
      }

      _ultimo = e.GetPosition(this);
      if (!_trascina)
      {
         Avalonia.Point spostamento = _ultimo - premuta.Inizio;
         if (Math.Max(Math.Abs(spostamento.X), Math.Abs(spostamento.Y)) < SogliaTrascinamento)
         {
            return;
         }

         //Trascinare un livello non lo sceglie: torna la selezione di prima
         _trascina = true;
         _trascinato = (controllo, e.Pointer);
         vm.InTrascinamento = true;
         vm.SegnaTrascinate(premuta.Trascinati);
         //I suggerimenti coprirebbero i pulsanti
         ToolTip.SetServiceEnabled(Barra, false);
         vm.RipristinaSelezione(premuta.Prima);
         FantasmaImmagine.Source = premuta.Riga.Miniatura;
         FantasmaImmagine.IsVisible = premuta.Riga.HaMiniatura;
         FantasmaNome.Text = premuta.Trascinati.Count == 1 ? premuta.Riga.Nome : Lingua.Istanza.F("livelli.quanti", premuta.Trascinati.Count);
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
      bool sulCestino = SulCestino(premuta.Trascinati);
      bool suNuovo = Sopra(vm.Nuovo);
      vm.Cestino.Bersaglio = sulCestino;
      vm.Nuovo.Bersaglio = suNuovo;

      _posto = sulCestino || suNuovo ? null : PostoSotto();
      bool? ritagliate = _posto is int posto ? vm.ProvaPosto(premuta.Trascinati, posto, copia) : null;
      if (_posto is null)
      {
         vm.FermaAnteprima();
      }

      Indicatore.IsVisible = ritagliate is not null;
      if (ritagliate is not null)
      {
         //Dopo la colonna dell'occhio se le righe ci entrano ritagliate
         double y = vm.Righe.Where(r => r.Indice >= _posto).Sum(r => r.Altezza);
         Indicatore.Margin = new Avalonia.Thickness(ritagliate == true ? 54 : 0, Math.Clamp(y - 2, 0, Math.Max(0, vm.Righe.Sum(r => r.Altezza) - 4)), 0, 0);
      }

      Avalonia.Point area = this.TranslatePoint(_ultimo, Area) ?? default;
      Fantasma.RenderTransform = new TranslateTransform(area.X + 14, area.Y + 10);
      Fantasma.IsVisible = true;
      FantasmaCopia.IsVisible = copia || suNuovo;

      //Lo Sfondo non si sposta, se ne può solo mettere una copia
      bool fermo = _posto is not null && ritagliate is null && premuta.Trascinati.Any(i => vm.Righe.Any(r => r.Indice == i && r.Sfondo));
      ImpostaCursore(sulCestino ? StandardCursorType.DragMove
         : suNuovo ? StandardCursorType.DragCopy
         : _posto is null || fermo ? StandardCursorType.No
         : copia ? StandardCursorType.DragCopy : StandardCursorType.DragMove);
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
      AggiornaTrascinamento(conAlt);
      //Anche se non si può: la barra di stato dice perché
      bool elimina = _trascina && vm is not null && Sopra(vm.Cestino);
      bool duplica = _trascina && vm is not null && Sopra(vm.Nuovo);
      if (_posto is int posto)
      {
         //Prima si riordina, poi finisce l'anteprima: così il quadro non torna un attimo all'ordine di prima
         vm?.Riordina?.Invoke(premuta.Trascinati, posto, conAlt);
      }

      FineTrascinamento();
      e.Pointer.Capture(null);
      if (clic)
      {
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
   }

   private void Riga_PointerCaptureLost(object? sender, PointerCaptureLostEventArgs e) => FineTrascinamento();

   private void FineTrascinamento()
   {
      bool trascinava = _trascina;
      _premuta = null;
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
         vm.SegnaTrascinate([]);
         vm.FermaAnteprima();
      }

      ToolTip.SetServiceEnabled(Barra, true);
      if (_trascinato is { } trascinato)
      {
         trascinato.Riga.Cursor = null;
         _trascinato = null;
      }
   }

   private void Finestra_KeyDown(object? sender, KeyEventArgs e)
   {
      TastoNelTrascinamento(e, premuto: true);
      TastoSullEtichetta(e, premuto: true);
   }

   private void Finestra_KeyUp(object? sender, KeyEventArgs e)
   {
      TastoNelTrascinamento(e, premuto: false);
      TastoSullEtichetta(e, premuto: false);
   }

   /// <summary>Durante un trascinamento Esc lo annulla e Alt, premuto o lasciato senza muovere il mouse, passa da spostare a copiare</summary>
   private void TastoNelTrascinamento(KeyEventArgs e, bool premuto)
   {
      if (!_trascina)
      {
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
         }
      }
   }

   //Lo spazio fra due righe più vicino al puntatore, contato dal basso; null fuori dall'elenco. Sopra lo Sfondo e sotto di lui vale lo spazio subito sopra
   private int? PostoSotto()
   {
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
         if (punto.Y < inizio + riga.Altezza / 2 || riga.Sfondo)
         {
            return DisponiLivelli.PostoFraRighe(sopra?.Indice, riga.Indice, trascinati);
         }

         sopra = riga;
         inizio += riga.Altezza;
      }

      return DisponiLivelli.PostoFraRighe(sopra?.Indice, null, trascinati);
   }

   //Il puntatore è della riga premuta: il pulsante si trova dalla posizione
   private bool SulCestino(IReadOnlyList<int> trascinati) => ViewModel is LivelliViewModel vm && vm.PuoEliminareQuesti(trascinati) && Sopra(vm.Cestino);

   private bool Sopra(PulsanteLivelli pulsante) =>
      Barra.ContainerFromItem(pulsante) is Control controllo && this.TranslatePoint(_ultimo, controllo) is Avalonia.Point punto
      && new Avalonia.Rect(controllo.Bounds.Size).Contains(punto);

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

   #region Opacità

   //L'etichetta premuta: dov'era il puntatore, il valore (con i decimali, per i passi fini) e se si è già mosso
   private (IPointer Puntatore, double X, double Valore, bool Mosso)? _etichetta;

   //La tendina si chiude con Esc: il valore di prima resta
   private bool _tendinaAnnullata;

   private void Opacita_PointerPressed(object? sender, PointerPressedEventArgs e)
   {
      if (ViewModel is LivelliViewModel vm && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
      {
         _etichetta = (e.Pointer, e.GetPosition(this).X, vm.ValoreOpacita, false);
         e.Pointer.Capture(EtichettaOpacita);
         e.Handled = true;
      }
   }

   private void Opacita_PointerMoved(object? sender, PointerEventArgs e)
   {
      const double soglia = 3;
      if (_etichetta is not { } etichetta || ViewModel is not LivelliViewModel vm)
      {
         return;
      }

      double x = e.GetPosition(this).X, spostamento = x - etichetta.X;
      if (!etichetta.Mosso && Math.Abs(spostamento) < soglia)
      {
         return;
      }

      if (!etichetta.Mosso)
      {
         vm.InTrascinamento = true;
         ToolTip.SetIsOpen(GruppoOpacita, false);
         ToolTip.SetServiceEnabled(GruppoOpacita, false);
      }

      double passo = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? 10 : e.KeyModifiers.HasFlag(KeyModifiers.Alt) ? 0.1 : 1;
      double valore = Math.Clamp(etichetta.Valore + spostamento * passo, 0, 100);
      _etichetta = (etichetta.Puntatore, x, valore, true);
      vm.ProvaOpacita(valore);
   }

   private void Opacita_PointerReleased(object? sender, PointerReleasedEventArgs e)
   {
      if (_etichetta is { } etichetta && e.InitialPressMouseButton == MouseButton.Left)
      {
         FineEtichetta(conferma: true);
         e.Handled = true;
         //Un clic senza muoversi porta nel campo
         if (!etichetta.Mosso)
         {
            ScriviOpacita();
         }
      }
   }

   private void Opacita_PointerCaptureLost(object? sender, PointerCaptureLostEventArgs e) => FineEtichetta(conferma: false);

   private void FineEtichetta(bool conferma)
   {
      if (_etichetta is not { } etichetta)
      {
         return;
      }

      _etichetta = null;
      etichetta.Puntatore.Capture(null);
      if (!etichetta.Mosso || ViewModel is not LivelliViewModel vm)
      {
         return;
      }

      vm.InTrascinamento = false;
      ToolTip.SetServiceEnabled(GruppoOpacita, true);
      if (conferma)
      {
         vm.ConfermaOpacita();
      }
      else
      {
         vm.AnnullaOpacita();
      }
   }

   /// <summary>Mentre si trascina l'etichetta Esc annulla, e Alt (passi fini) non porta il fuoco al menu</summary>
   private void TastoSullEtichetta(KeyEventArgs e, bool premuto)
   {
      if (_etichetta is null)
      {
         return;
      }

      if (e.Key == Key.Escape && premuto)
      {
         FineEtichetta(conferma: false);
         e.Handled = true;
      }
      else if (e.Key is Key.LeftAlt or Key.RightAlt)
      {
         e.Handled = true;
      }
   }

   //Dopo il resto: il pannello può essersi appena aperto, e il clic che porta qui sposta il fuoco
   private void ScriviOpacita() => Dispatcher.UIThread.Post(() =>
   {
      _ = CampoOpacita.Focus();
      CampoOpacita.SelectAll();
   }, DispatcherPriority.Background);

   private void CampoOpacita_KeyDown(object? sender, KeyEventArgs e)
   {
      if (ViewModel is not LivelliViewModel vm)
      {
         return;
      }

      if (e.Key is Key.Enter or Key.Escape)
      {
         if (e.Key == Key.Enter)
         {
            vm.ConfermaOpacita();
         }
         else
         {
            vm.AnnullaOpacita();
         }

         //I tasti numerici e le frecce tornano ai livelli
         _ = Scorrimento.Focus();
         e.Handled = true;
      }
      else if (e.Key is Key.Up or Key.Down && e.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift)
      {
         vm.PassoOpacita(Passo(e.KeyModifiers, su: e.Key == Key.Up));
         CampoOpacita.SelectAll();
         e.Handled = true;
      }
      else if (e.Key == Key.Z && e.KeyModifiers is KeyModifiers.Control or (KeyModifiers.Control | KeyModifiers.Shift))
      {
         AnnullaNelCampo(vm, ripeti: e.KeyModifiers.HasFlag(KeyModifiers.Shift));
         e.Handled = true;
      }
   }

   /// <summary>Ctrl+Z nel campo: toglie quello che si sta scrivendo o provando; se non c'è niente in sospeso annulla (con Shift ripete) l'ultima operazione del documento</summary>
   private void AnnullaNelCampo(LivelliViewModel vm, bool ripeti)
   {
      if (vm.OpacitaInSospeso)
      {
         vm.AnnullaOpacita();
      }
      else
      {
         vm.Comando?.Invoke(ripeti ? "edit.redo" : "edit.undo");
      }

      CampoOpacita.SelectAll();
   }

   private static int Passo(KeyModifiers tasti, bool su) => (tasti.HasFlag(KeyModifiers.Shift) ? 10 : 1) * (su ? 1 : -1);

   //Nel campo ci stanno solo i numeri
   private void CampoOpacita_TextInput(object? sender, TextInputEventArgs e) =>
      e.Handled = e.Text?.All(c => char.IsAsciiDigit(c) || c is ',' or '.' or '%' or '-') == false;

   /// <summary>La rotella vale solo con il fuoco nel campo, o sul cursore aperto: passandoci sopra per caso non cambia niente</summary>
   private void CampoOpacita_PointerWheelChanged(object? sender, PointerWheelEventArgs e)
   {
      //Con Shift la rotella può arrivare in orizzontale
      double giro = e.Delta.Y != 0 ? e.Delta.Y : e.Delta.X;
      if (giro != 0 && (sender == CursoreOpacita || CampoOpacita.IsFocused))
      {
         ViewModel?.PassoOpacita(Passo(e.KeyModifiers, su: giro > 0));
         if (sender == CampoOpacita)
         {
            CampoOpacita.SelectAll();
         }

         e.Handled = true;
      }
   }

   private void CampoOpacita_LostFocus(object? sender, RoutedEventArgs e)
   {
      //Il menu del campo (Taglia, Copia, Incolla) prende il fuoco ma non lo fa finire
      if (CampoOpacita.ContextFlyout?.IsOpen != true && CampoOpacita.ContextMenu?.IsOpen != true)
      {
         ViewModel?.ConfermaOpacita();
      }
   }

   private void FrecciaOpacita_Click(object? sender, RoutedEventArgs e)
   {
      _tendinaAnnullata = false;
      TendinaOpacita.IsOpen = true;
   }

   private void TendinaOpacita_Opened(object? sender, EventArgs e) => _ = CursoreOpacita.Focus();

   private void TendinaOpacita_Closed(object? sender, EventArgs e)
   {
      if (_tendinaAnnullata)
      {
         ViewModel?.AnnullaOpacita();
      }
      else
      {
         ViewModel?.ConfermaOpacita();
      }

      _ = Scorrimento.Focus();
   }

   private void CursoreOpacita_KeyDown(object? sender, KeyEventArgs e)
   {
      if (e.Key is Key.Enter or Key.Escape)
      {
         _tendinaAnnullata = e.Key == Key.Escape;
         TendinaOpacita.IsOpen = false;
         e.Handled = true;
      }
      else if (e.Key is Key.Up or Key.Down or Key.Left or Key.Right or Key.PageUp or Key.PageDown)
      {
         int passo = Passo(e.KeyModifiers, su: e.Key is Key.Up or Key.Right or Key.PageUp);
         ViewModel?.PassoOpacita(e.Key is Key.PageUp or Key.PageDown ? Math.Sign(passo) * 10 : passo);
         e.Handled = true;
      }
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
