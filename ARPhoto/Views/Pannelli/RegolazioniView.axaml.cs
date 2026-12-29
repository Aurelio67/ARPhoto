using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Views.Pannelli;

/// <summary>Pannello Regolazioni: le regolazioni in una griglia o in un elenco, i pulsanti dei predefiniti e il menu ☰</summary>
public partial class RegolazioniView : UserControl
{
   public RegolazioniView() => InitializeComponent();

   private void Menu_Click(object? sender, RoutedEventArgs e)
   {
      if (DataContext is RegolazioniViewModel vm && sender is Control pulsante)
      {
         MenuFlyout menu = new() { ItemsSource = vm.VociMenu(), Placement = PlacementMode.TopEdgeAlignedRight };
         menu.FlyoutPresenterClasses.Add("vociMenu");
         menu.ShowAt(pulsante);
      }
   }
}
