using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Views.Pannelli;

/// <summary>
/// Un numero di un pannello (opacità, riempimento, densità, sfumatura): etichetta da trascinare, campo e cursore, nella tendina sotto la freccia o sempre in vista
/// </summary>
public partial class CampoNumericoView : UserControl
{
   private CampoNumerico? _collegato;
   private TopLevel? _finestra;

   public CampoNumericoView()
   {
      InitializeComponent();
      Campo.AddHandler(KeyDownEvent, Campo_KeyDown, RoutingStrategies.Tunnel);
      Campo.AddHandler(TextInputEvent, Campo_TextInput, RoutingStrategies.Tunnel);
      Campo.AddHandler(PointerWheelChangedEvent, Campo_PointerWheelChanged, RoutingStrategies.Tunnel);
      //Il doppio clic prende tutto il numero, non solo la parte prima o dopo la virgola
      Campo.DoubleTapped += (_, _) => Campo.SelectAll();
      Cursore.AddHandler(KeyDownEvent, Cursore_KeyDown, RoutingStrategies.Tunnel);
      Cursore.AddHandler(PointerWheelChangedEvent, Campo_PointerWheelChanged, RoutingStrategies.Tunnel);
      CursoreFisso.AddHandler(KeyDownEvent, CursoreFisso_KeyDown, RoutingStrategies.Tunnel);
      CursoreFisso.AddHandler(KeyUpEvent, CursoreFisso_KeyUp, RoutingStrategies.Tunnel);
      CursoreFisso.AddHandler(PointerWheelChangedEvent, Campo_PointerWheelChanged, RoutingStrategies.Tunnel);
      CursoreFisso.AddHandler(PointerReleasedEvent, CursoreFisso_PointerReleased, RoutingStrategies.Bubble, handledEventsToo: true);
      CursoreFisso.AddHandler(PointerCaptureLostEvent, CursoreFisso_PointerCaptureLost, RoutingStrategies.Bubble, handledEventsToo: true);
      //Da qui, prima che il cursore li veda
      AddHandler(PointerPressedEvent, CursoreFisso_PointerPressed, RoutingStrategies.Tunnel);
      AddHandler(PointerMovedEvent, CursoreFisso_PointerMoved, RoutingStrategies.Tunnel);
   }

   /// <summary>Finito di scrivere o chiusa la tendina: il fuoco va reso al pannello</summary>
   public event EventHandler? Finito;

   private CampoNumerico? ViewModel => DataContext as CampoNumerico;

   protected override void OnDataContextChanged(EventArgs e)
   {
      base.OnDataContextChanged(e);
      Collega(ViewModel);
   }

   protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
   {
      base.OnAttachedToVisualTree(e);
      Collega(ViewModel);
      //Alt può portare il fuoco al menu: mentre si trascina l'etichetta i tasti si ascoltano dalla finestra
      _finestra = TopLevel.GetTopLevel(this);
      _finestra?.AddHandler(KeyDownEvent, Finestra_KeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);
      _finestra?.AddHandler(KeyUpEvent, Finestra_KeyUp, RoutingStrategies.Tunnel, handledEventsToo: true);
   }

   //Il pannello vive più della sua View (schede, finestre staccate): tolta dallo schermo, smette di ascoltarlo
   protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
   {
      base.OnDetachedFromVisualTree(e);
      FineEtichetta(conferma: false);
      _finestra?.RemoveHandler(KeyDownEvent, Finestra_KeyDown);
      _finestra?.RemoveHandler(KeyUpEvent, Finestra_KeyUp);
      _finestra = null;
      Collega(null);
   }

   private void Collega(CampoNumerico? nuovo)
   {
      _collegato?.DaScrivere -= Scrivi;
      _collegato = nuovo;
      nuovo?.DaScrivere += Scrivi;
   }

   private void Finestra_KeyDown(object? sender, KeyEventArgs e) => TastoSullEtichetta(e, premuto: true);

   private void Finestra_KeyUp(object? sender, KeyEventArgs e) => TastoSullEtichetta(e, premuto: false);

   //L'etichetta premuta: dov'era il puntatore, il valore (con i decimali, per i passi fini) e se si è già mosso
   private (IPointer Puntatore, double X, double Valore, bool Mosso)? _etichetta;

   //La tendina si chiude con Esc: il valore di prima resta
   private bool _tendinaAnnullata;

   private void Etichetta_PointerPressed(object? sender, PointerPressedEventArgs e)
   {
      if (ViewModel is CampoNumerico vm && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
      {
         _etichetta = (e.Pointer, e.GetPosition(this).X, vm.Valore, false);
         e.Pointer.Capture(Etichetta);
         e.Handled = true;
      }
   }

   private void Etichetta_PointerMoved(object? sender, PointerEventArgs e)
   {
      const double soglia = 3;
      if (_etichetta is not { } etichetta || ViewModel is not CampoNumerico vm)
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
         vm.InTrascinamento(true);
         ToolTip.SetIsOpen(Gruppo, false);
         ToolTip.SetServiceEnabled(Gruppo, false);
      }

      double passo = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? 10 : e.KeyModifiers.HasFlag(KeyModifiers.Alt) ? 0.1 : 1;
      double valore = vm.Trascinato(etichetta.Valore, spostamento * passo);
      _etichetta = (etichetta.Puntatore, x, valore, true);
      vm.Prova(valore);
   }

   private void Etichetta_PointerReleased(object? sender, PointerReleasedEventArgs e)
   {
      if (_etichetta is { } etichetta && e.InitialPressMouseButton == MouseButton.Left)
      {
         FineEtichetta(conferma: true);
         e.Handled = true;
         //Un clic senza muoversi porta nel campo
         if (!etichetta.Mosso)
         {
            Scrivi();
         }
      }
   }

   private void Etichetta_PointerCaptureLost(object? sender, PointerCaptureLostEventArgs e) => FineEtichetta(conferma: false);

   private void FineEtichetta(bool conferma)
   {
      if (_etichetta is not { } etichetta)
      {
         return;
      }

      _etichetta = null;
      etichetta.Puntatore.Capture(null);
      if (!etichetta.Mosso || ViewModel is not CampoNumerico vm)
      {
         return;
      }

      vm.InTrascinamento(false);
      ToolTip.SetServiceEnabled(Gruppo, true);
      if (conferma)
      {
         vm.Conferma();
      }
      else
      {
         vm.Annulla();
      }
   }

   /// <summary>Mentre si trascina l'etichetta Esc annulla, e Alt (passi fini) non porta il fuoco al menu</summary>
   private void TastoSullEtichetta(KeyEventArgs e, bool premuto)
   {
      if (_cursorePremuto && e.Key == Key.Escape && premuto)
      {
         FineCursore(conferma: false);
         e.Handled = true;
         return;
      }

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
   private void Scrivi() => Dispatcher.UIThread.Post(() =>
   {
      _ = Campo.Focus();
      Campo.SelectAll();
   }, DispatcherPriority.Background);

   private void Campo_KeyDown(object? sender, KeyEventArgs e)
   {
      if (ViewModel is not CampoNumerico vm)
      {
         return;
      }

      if (e.Key is Key.Enter or Key.Escape)
      {
         if (e.Key == Key.Enter)
         {
            vm.Conferma();
         }
         else
         {
            vm.Annulla();
         }

         Finito?.Invoke(this, EventArgs.Empty);
         e.Handled = true;
      }
      else if (e.Key is Key.Up or Key.Down && e.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift)
      {
         vm.Passo(Passo(e.KeyModifiers, su: e.Key == Key.Up));
         Campo.SelectAll();
         e.Handled = true;
      }
      else if (e.Key == Key.Z && e.KeyModifiers is KeyModifiers.Control or (KeyModifiers.Control | KeyModifiers.Shift))
      {
         AnnullaNelCampo(vm, ripeti: e.KeyModifiers.HasFlag(KeyModifiers.Shift));
         e.Handled = true;
      }
   }

   /// <summary>Ctrl+Z nel campo: toglie quello che si sta scrivendo o provando; se non c'è niente in sospeso annulla (con Shift ripete) l'ultima operazione del documento</summary>
   private void AnnullaNelCampo(CampoNumerico vm, bool ripeti)
   {
      if (vm.InSospeso)
      {
         vm.Annulla();
      }
      else
      {
         vm.Esegui(ripeti ? "edit.redo" : "edit.undo");
      }

      Campo.SelectAll();
   }

   private static int Passo(KeyModifiers tasti, bool su) => (tasti.HasFlag(KeyModifiers.Shift) ? 10 : 1) * (su ? 1 : -1);

   //Nel campo ci stanno solo i numeri, con la loro unità
   private void Campo_TextInput(object? sender, TextInputEventArgs e) =>
      e.Handled = ViewModel is CampoNumerico vm && e.Text?.All(c => char.IsAsciiDigit(c) || vm.Segni.Contains(c)) == false;

   /// <summary>La rotella vale solo con il fuoco nel campo o sul cursore, o sulla tendina aperta: passandoci sopra per caso non cambia niente</summary>
   private void Campo_PointerWheelChanged(object? sender, PointerWheelEventArgs e)
   {
      //Con Shift la rotella può arrivare in orizzontale
      double giro = e.Delta.Y != 0 ? e.Delta.Y : e.Delta.X;
      if (giro != 0 && (sender == Cursore || (sender == CursoreFisso ? CursoreFisso.IsFocused : Campo.IsFocused)))
      {
         ViewModel?.Passo(Passo(e.KeyModifiers, su: giro > 0));
         if (sender == Campo)
         {
            Campo.SelectAll();
         }

         e.Handled = true;
      }
   }

   private void Campo_LostFocus(object? sender, RoutedEventArgs e)
   {
      //Il menu del campo (Taglia, Copia, Incolla) prende il fuoco ma non lo fa finire
      if (Campo.ContextFlyout?.IsOpen != true && Campo.ContextMenu?.IsOpen != true)
      {
         ViewModel?.Conferma();
      }
   }

   private void Freccia_Click(object? sender, RoutedEventArgs e)
   {
      _tendinaAnnullata = false;
      Tendina.IsOpen = true;
   }

   private void Tendina_Opened(object? sender, EventArgs e) => _ = Cursore.Focus();

   private void Tendina_Closed(object? sender, EventArgs e)
   {
      if (_tendinaAnnullata)
      {
         ViewModel?.Annulla();
      }
      else
      {
         ViewModel?.Conferma();
      }

      Finito?.Invoke(this, EventArgs.Empty);
   }

   private void Cursore_KeyDown(object? sender, KeyEventArgs e)
   {
      if (e.Key is Key.Enter or Key.Escape)
      {
         _tendinaAnnullata = e.Key == Key.Escape;
         Tendina.IsOpen = false;
         e.Handled = true;
      }
      else
      {
         PassoCursore(e);
      }
   }

   private void PassoCursore(KeyEventArgs e)
   {
      if (e.Key is Key.Up or Key.Down or Key.Left or Key.Right or Key.PageUp or Key.PageDown)
      {
         int passo = Passo(e.KeyModifiers, su: e.Key is Key.Up or Key.Right or Key.PageUp);
         ViewModel?.Passo(e.Key is Key.PageUp or Key.PageDown ? Math.Sign(passo) * 10 : passo);
         e.Handled = true;
      }
   }

   #region Cursore sempre in vista

   //Il cursore è premuto: rilasciandolo il valore vale. Dopo Esc, finché non si rilascia, il puntatore non lo muove più
   private bool _cursorePremuto, _cursoreAnnullato;

   private void CursoreFisso_PointerPressed(object? sender, PointerPressedEventArgs e)
   {
      _cursoreAnnullato = false;
      if (ViewModel is { Possibile: true } vm && e.Source is Visual dove && (dove == CursoreFisso || CursoreFisso.IsVisualAncestorOf(dove)) && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
      {
         _cursorePremuto = true;
         vm.InTrascinamento(true);
         ToolTip.SetIsOpen(Gruppo, false);
         ToolTip.SetServiceEnabled(Gruppo, false);
      }
   }

   private void CursoreFisso_PointerMoved(object? sender, PointerEventArgs e) => e.Handled |= _cursoreAnnullato;

   private void CursoreFisso_PointerReleased(object? sender, PointerReleasedEventArgs e)
   {
      _cursoreAnnullato = false;
      FineCursore(conferma: true);
   }

   private void CursoreFisso_PointerCaptureLost(object? sender, PointerCaptureLostEventArgs e) => FineCursore(conferma: true);

   private void FineCursore(bool conferma)
   {
      if (!_cursorePremuto)
      {
         return;
      }

      _cursorePremuto = false;
      _cursoreAnnullato = !conferma;
      ToolTip.SetServiceEnabled(Gruppo, true);
      if (ViewModel is CampoNumerico vm)
      {
         vm.InTrascinamento(false);
         if (conferma)
         {
            vm.Conferma();
         }
         else
         {
            vm.Annulla();
         }
      }
   }

   private void CursoreFisso_KeyDown(object? sender, KeyEventArgs e)
   {
      if (e.Key == Key.Enter)
      {
         ViewModel?.Conferma();
         e.Handled = true;
      }
      else if (e.Key == Key.Escape && ViewModel?.InSospeso == true)
      {
         ViewModel.Annulla();
         e.Handled = true;
      }
      else if (e.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift)
      {
         PassoCursore(e);
      }
   }

   //Tenendo premuta una freccia si prova; lasciandola il valore vale
   private void CursoreFisso_KeyUp(object? sender, KeyEventArgs e)
   {
      if (e.Key is Key.Up or Key.Down or Key.Left or Key.Right or Key.PageUp or Key.PageDown)
      {
         ViewModel?.Conferma();
      }
   }

   private void CursoreFisso_LostFocus(object? sender, RoutedEventArgs e)
   {
      if (!_cursorePremuto)
      {
         ViewModel?.Conferma();
      }
   }

   #endregion
}
