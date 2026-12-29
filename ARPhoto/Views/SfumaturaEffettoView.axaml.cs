using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.Modello;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>
/// La sfumatura di un effetto nella finestra Stile livello, uguale in ogni pagina che ne ha una, e quella di un livello di riempimento (<see cref="ISceltaSfumatura"/>): un clic sul disegno la modifica, la freccia apre l'elenco;
/// sotto, come si passa da un colore all'altro e come si stende
/// </summary>
public partial class SfumaturaEffettoView : UserControl
{
   public SfumaturaEffettoView()
   {
      InitializeComponent();
      CampoAngolo.ValueChanged += StileLivelloWindow.Angolo_ValueChanged;
      Elenco.Scelta += () => Apri.Flyout?.Hide();
      Elenco.Finito += () => Apri.Flyout?.ShowAt(Apri);
   }

   private void Elenco_Opened(object? sender, EventArgs e)
   {
      if (DataContext is ISceltaSfumatura vm)
      {
         Elenco.Proprietaria = TopLevel.GetTopLevel(this) as Window;
         Elenco.Attuale = () => vm.GradienteEffetto;
         vm.Sfumature.Ricerca = string.Empty;
         vm.Sfumature.Evidenzia(vm.GradienteEffetto);
         Elenco.VaiAllaScelta();
      }
   }

   //La sfumatura si prova mentre la si modifica; annullando torna quella di prima
   private async void Modifica_Click(object? sender, RoutedEventArgs e)
   {
      if (DataContext is ISceltaSfumatura vm && TopLevel.GetTopLevel(this) is Window finestra)
      {
         Gradiente prima = vm.GradienteEffetto;
         vm.GradienteEffetto = await ModificaSfumaturaWindow.Mostra(finestra, prima, vm.MetodoColori, vm.Sfumature, gradiente => vm.GradienteEffetto = gradiente) ?? prima;
      }
   }
}
