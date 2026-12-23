using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Views.Pannelli;

/// <summary>
/// Opacità o riempimento nel pannello Livelli: etichetta da trascinare, campo e cursore sotto la freccia
/// </summary>
public partial class CampoPercentoView : UserControl
{
   private CampoPercento? _collegato;
   private TopLevel? _finestra;

   public CampoPercentoView()
   {
      InitializeComponent();
      Campo.AddHandler(KeyDownEvent, Campo_KeyDown, RoutingStrategies.Tunnel);
      Campo.AddHandler(TextInputEvent, Campo_TextInput, RoutingStrategies.Tunnel);
      Campo.AddHandler(PointerWheelChangedEvent, Campo_PointerWheelChanged, RoutingStrategies.Tunnel);
      Cursore.AddHandler(KeyDownEvent, Cursore_KeyDown, RoutingStrategies.Tunnel);
      Cursore.AddHandler(PointerWheelChangedEvent, Campo_PointerWheelChanged, RoutingStrategies.Tunnel);
   }

   /// <summary>Finito di scrivere o chiusa la tendina: il fuoco va reso al pannello</summary>
   public event EventHandler? Finito;

   private CampoPercento? ViewModel => DataContext as CampoPercento;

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

   private void Collega(CampoPercento? nuovo)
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
      if (ViewModel is CampoPercento vm && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
      {
         _etichetta = (e.Pointer, e.GetPosition(this).X, vm.Valore, false);
         e.Pointer.Capture(Etichetta);
         e.Handled = true;
      }
   }

   private void Etichetta_PointerMoved(object? sender, PointerEventArgs e)
   {
      const double soglia = 3;
      if (_etichetta is not { } etichetta || ViewModel is not CampoPercento vm)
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
         vm.Pannello.InTrascinamento = true;
         ToolTip.SetIsOpen(Gruppo, false);
         ToolTip.SetServiceEnabled(Gruppo, false);
      }

      double passo = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? 10 : e.KeyModifiers.HasFlag(KeyModifiers.Alt) ? 0.1 : 1;
      double valore = Math.Clamp(etichetta.Valore + spostamento * passo, 0, 100);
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
      if (!etichetta.Mosso || ViewModel is not CampoPercento vm)
      {
         return;
      }

      vm.Pannello.InTrascinamento = false;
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
      if (ViewModel is not CampoPercento vm)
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
   private void AnnullaNelCampo(CampoPercento vm, bool ripeti)
   {
      if (vm.InSospeso)
      {
         vm.Annulla();
      }
      else
      {
         vm.Pannello.Comando?.Invoke(ripeti ? "edit.redo" : "edit.undo");
      }

      Campo.SelectAll();
   }

   private static int Passo(KeyModifiers tasti, bool su) => (tasti.HasFlag(KeyModifiers.Shift) ? 10 : 1) * (su ? 1 : -1);

   //Nel campo ci stanno solo i numeri
   private void Campo_TextInput(object? sender, TextInputEventArgs e) =>
      e.Handled = e.Text?.All(c => char.IsAsciiDigit(c) || c is ',' or '.' or '%' or '-') == false;

   /// <summary>La rotella vale solo con il fuoco nel campo, o sul cursore aperto: passandoci sopra per caso non cambia niente</summary>
   private void Campo_PointerWheelChanged(object? sender, PointerWheelEventArgs e)
   {
      //Con Shift la rotella può arrivare in orizzontale
      double giro = e.Delta.Y != 0 ? e.Delta.Y : e.Delta.X;
      if (giro != 0 && (sender == Cursore || Campo.IsFocused))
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
      else if (e.Key is Key.Up or Key.Down or Key.Left or Key.Right or Key.PageUp or Key.PageDown)
      {
         int passo = Passo(e.KeyModifiers, su: e.Key is Key.Up or Key.Right or Key.PageUp);
         ViewModel?.Passo(e.Key is Key.PageUp or Key.PageDown ? Math.Sign(passo) * 10 : passo);
         e.Handled = true;
      }
   }
}
