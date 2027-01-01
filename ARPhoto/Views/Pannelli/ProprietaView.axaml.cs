using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using ARPhoto.ViewModels;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Views.Pannelli;

/// <summary>
/// Pannello Proprietà: il contenuto di un livello di riempimento, i valori di uno di regolazione e la maschera dei livelli selezionati, con densità e sfumatura (<see cref="CampoNumericoView"/>) e i suoi comandi.
/// La miniatura ha gli stessi clic di quella del pannello Livelli
/// </summary>
public partial class ProprietaView : UserControl
{
   public ProprietaView()
   {
      InitializeComponent();
      //Invio o Esc in un campo: il fuoco lascia il campo, così i tasti tornano ai comandi
      Densita.Finito += (_, _) => _ = Focus();
      Sfumatura.Finito += (_, _) => _ = Focus();
      Gradiente.Finito += (_, _) => _ = Focus();
      Pattern.Finito += (_, _) => _ = Focus();
      Regolazione.Finito += (_, _) => _ = Focus();
      Regolazione.Menu += pulsante => MostraMenu(pulsante, ViewModel?.VociRegolazione());
      Regolazione.Pronti += pulsante => MostraMenu(pulsante, ViewModel?.VociToniPronti(), PlacementMode.BottomEdgeAlignedLeft);
      Regolazione.Scelta += (pulsante, voci) => MostraMenu(pulsante, voci, PlacementMode.BottomEdgeAlignedLeft);
      Focusable = true;
   }

   private ProprietaViewModel? ViewModel => DataContext as ProprietaViewModel;

   private void Miniatura_PointerPressed(object? sender, PointerPressedEventArgs e)
   {
      if (ViewModel is not ProprietaViewModel vm || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
      {
         return;
      }

      bool alt = e.KeyModifiers.HasFlag(KeyModifiers.Alt), shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
      vm.Comando?.Invoke(alt ? shift ? "layer.toggleMaskOverlay" : "view.layerMask" : shift ? "layer.layerMask.disattiva" : "layer.layerMask.edit");
      e.Handled = true;
   }

   private void Menu_Click(object? sender, RoutedEventArgs e)
   {
      if (sender is Control pulsante)
      {
         MostraMenu(pulsante, ViewModel?.VociMenu());
      }
   }

   private static void MostraMenu(Control pulsante, IReadOnlyList<VoceMenu>? voci, PlacementMode dove = PlacementMode.TopEdgeAlignedRight)
   {
      if (voci is not null)
      {
         MenuFlyout menu = new() { ItemsSource = voci, Placement = dove };
         menu.FlyoutPresenterClasses.Add("vociMenu");
         menu.ShowAt(pulsante);
      }
   }
}
