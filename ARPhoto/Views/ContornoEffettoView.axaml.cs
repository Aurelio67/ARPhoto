using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.Modello;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>
/// Il contorno di un effetto nella finestra Stile livello, uguale in ogni pagina che ne ha uno: un clic sul disegno lo modifica, la freccia apre l'elenco. Accanto c'è l'anti-alias
/// </summary>
public partial class ContornoEffettoView : UserControl
{
   public ContornoEffettoView()
   {
      InitializeComponent();
      Elenco.Scelta += () => Apri.Flyout?.Hide();
      Elenco.Finito += () => Apri.Flyout?.ShowAt(Apri);
   }

   private void Elenco_Opened(object? sender, EventArgs e)
   {
      if (DataContext is StileLivelloViewModel vm)
      {
         Elenco.Proprietaria = TopLevel.GetTopLevel(this) as Window;
         Elenco.Attuale = vm.Contorno;
         vm.Contorni.Evidenzia(vm.Contorno);
         Elenco.VaiAllaScelta();
      }
   }

   //La curva si prova mentre la si disegna; annullando torna quella di prima
   private async void Modifica_Click(object? sender, RoutedEventArgs e)
   {
      if (DataContext is not StileLivelloViewModel vm || TopLevel.GetTopLevel(this) is not Window finestra)
      {
         return;
      }

      Contorno prima = vm.Contorno;
      vm.Contorno = await ModificaContornoWindow.Mostra(finestra, prima, vm.Contorni, contorno => vm.Contorno = contorno) ?? prima;
   }
}
