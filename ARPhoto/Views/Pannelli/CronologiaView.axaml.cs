using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using ARPhoto.ViewModels;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Views.Pannelli;

/// <summary>
/// Pannello Cronologia: clic su una riga per tornare lì, doppio clic su un'istantanea per rinominarla,
/// tasto destro per il menu della riga; Alt+clic sulla fotocamera chiede nome e contenuto dell'istantanea.
/// </summary>
public partial class CronologiaView : UserControl
{
   //Alt tenuto premuto all'ultimo clic (l'evento Click non lo dice)
   private bool _alt;

   public CronologiaView()
   {
      InitializeComponent();
      AddHandler(PointerPressedEvent, (_, e) => _alt = e.KeyModifiers.HasFlag(KeyModifiers.Alt), RoutingStrategies.Tunnel, handledEventsToo: true);
   }

   private CronologiaViewModel? ViewModel => DataContext as CronologiaViewModel;

   private void Riga_PointerPressed(object? sender, PointerPressedEventArgs e)
   {
      if (ViewModel is not CronologiaViewModel vm || (sender as Control)?.DataContext is not VoceCronologia riga || riga.InModifica)
      {
         return;
      }

      PointerPointProperties tasti = e.GetCurrentPoint(this).Properties;
      if (tasti.IsLeftButtonPressed && e.ClickCount == 2 && riga.Istantanea)
      {
         vm.IniziaRinomina(riga);
         e.Handled = true;
         return;
      }

      //Anche il tasto destro porta a quella riga: il menu lavora su di lei
      vm.Seleziona(riga);
      if (tasti.IsRightButtonPressed)
      {
         //Dopo il clic le righe si rifanno e quella cliccata non è più sullo schermo: il menu si apre sul pannello, sotto il puntatore
         VoceCronologia? nuova = vm.Istantanee.Concat(vm.Stati).FirstOrDefault(v => v.Voce == riga.Voce);
         MostraMenu(this, vm.VociContestuali(nuova ?? riga), PlacementMode.Pointer);
      }

      e.Handled = true;
   }

   private void Istantanea_Click(object? sender, RoutedEventArgs e)
   {
      ViewModel?.IstantaneaDalPulsante?.Invoke(_alt);
      _alt = false;
   }

   private void Menu_Click(object? sender, RoutedEventArgs e)
   {
      if (ViewModel is CronologiaViewModel vm && sender is Control pulsante)
      {
         MostraMenu(pulsante, vm.VociMenu(), PlacementMode.TopEdgeAlignedRight);
      }
   }

   private static void MostraMenu(Control dove, IReadOnlyList<VoceMenu> voci, PlacementMode posizione)
   {
      MenuFlyout menu = new() { ItemsSource = voci, Placement = posizione };
      menu.FlyoutPresenterClasses.Add("vociMenu");
      menu.ShowAt(dove, showAtPointer: posizione == PlacementMode.Pointer);
   }

   #region Rinomina

   //Il campo compare con il nome già selezionato e il fuoco dentro
   private void Nome_AttachedToVisualTree(object? sender, Avalonia.VisualTreeAttachmentEventArgs e)
   {
      if (sender is TextBox campo)
      {
         campo.PropertyChanged += (_, args) =>
         {
            if (args.Property == IsVisibleProperty && campo.IsVisible)
            {
               Avalonia.Threading.Dispatcher.UIThread.Post(() =>
               {
                  _ = campo.Focus();
                  campo.SelectAll();
               });
            }
         };
      }
   }

   private void Nome_KeyDown(object? sender, KeyEventArgs e)
   {
      if ((sender as Control)?.DataContext is VoceCronologia riga && e.Key is Key.Enter or Key.Escape)
      {
         ViewModel?.FinisciRinomina(riga, e.Key == Key.Enter);
         e.Handled = true;
      }
   }

   private void Nome_LostFocus(object? sender, RoutedEventArgs e)
   {
      if ((sender as Control)?.DataContext is VoceCronologia riga)
      {
         ViewModel?.FinisciRinomina(riga, conferma: true);
      }
   }

   #endregion
}
