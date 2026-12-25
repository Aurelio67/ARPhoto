using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>Il colore di un effetto nella finestra Stile livello, uguale in ogni pagina: il campione con il suo codice e gli ultimi colori scelti</summary>
public partial class ColoreEffettoView : UserControl
{
   public ColoreEffettoView() => InitializeComponent();

   //Il colore si prova mentre lo si sceglie; annullando torna quello di prima
   private async void Tinta_Click(object? sender, RoutedEventArgs e)
   {
      if (DataContext is not StileLivelloViewModel vm || TopLevel.GetTopLevel(this) is not Window finestra)
      {
         return;
      }

      Color prima = vm.TintaScelta;
      if (await SceltaColoreWindow.Scegli(finestra, prima, colore => vm.TintaScelta = colore, vm.TitoloTinta) is Color scelto)
      {
         vm.TintaScelta = scelto;
         vm.Ricorda(scelto);
      }
      else
      {
         vm.TintaScelta = prima;
      }
   }
}
