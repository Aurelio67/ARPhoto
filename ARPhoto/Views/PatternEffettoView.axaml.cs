using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>Il pattern di un effetto nella finestra Stile livello, uguale in ogni pagina che ne ha uno, e quello di un livello di riempimento (<see cref="ISceltaPattern"/>): quale, con che angolo e scala, e da dove comincia</summary>
public partial class PatternEffettoView : UserControl
{
   public PatternEffettoView()
   {
      InitializeComponent();
      CampoAngolo.ValueChanged += StileLivelloWindow.Angolo_ValueChanged;
      Elenco.Scelta += () => Apri.Flyout?.Hide();
      Elenco.Finito += () => Apri.Flyout?.ShowAt(Apri);
   }

   private void Elenco_Opened(object? sender, EventArgs e)
   {
      if (Prepara() is ISceltaPattern vm)
      {
         vm.Patterns.Ricerca = string.Empty;
         vm.Patterns.Evidenzia(vm.PatternEffetto);
         Elenco.VaiAllaScelta();
      }
   }

   //Il pattern che si sta usando entra nell'elenco con un nome suo, che poi si vede
   private void Nuovo_Click(object? sender, RoutedEventArgs e)
   {
      if (Prepara() is not null)
      {
         _ = Elenco.Nuova();
      }
   }

   private ISceltaPattern? Prepara()
   {
      if (DataContext is not ISceltaPattern vm)
      {
         return null;
      }

      Elenco.DataContext = vm.Patterns;
      Elenco.Proprietaria = TopLevel.GetTopLevel(this) as Window;
      Elenco.Attuale = () => vm.PatternEffetto;
      return vm;
   }
}
