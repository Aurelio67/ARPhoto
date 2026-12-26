using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>Disegna la curva di un contorno: si parte da un modello, si trascinano i punti, e l'effetto si vede cambiare sul quadro</summary>
public partial class ModificaContornoWindow : Window
{
   private bool _aggiorna;

   public ModificaContornoWindow()
   {
      InitializeComponent();
      AddHandler(KeyDownEvent, StileLivelloWindow.Campo_KeyDown, RoutingStrategies.Tunnel);
      Opened += (_, _) => Grafico.Focus();
   }

   private ModificaContornoViewModel? ViewModel => DataContext as ModificaContornoViewModel;

   /// <summary>La curva confermata, o null se si annulla: allora chi ha chiesto di provarla rimette quella di prima</summary>
   public static async Task<Contorno?> Mostra(Window proprietaria, Contorno iniziale, ElencoContorniViewModel elenco, Action<Contorno>? prova = null)
   {
      ModificaContornoViewModel vm = new(iniziale, elenco, prova);
      ModificaContornoWindow finestra = new() { DataContext = vm };
      vm.PropertyChanged += (_, _) => finestra.Aggiorna(vm);
      finestra.Aggiorna(vm);
      return await finestra.ShowDialog<bool>(proprietaria) ? vm.Contorno : null;
   }

   //I nomi cambiano quando si aggiunge un contorno all'elenco
   private void Aggiorna(ModificaContornoViewModel vm)
   {
      _aggiorna = true;
      if (Modello.ItemsSource is not IReadOnlyList<string> prima || !prima.SequenceEqual(vm.Modelli))
      {
         Modello.ItemsSource = vm.Modelli;
      }

      Modello.SelectedIndex = vm.Modello;
      _aggiorna = false;
   }

   private void Modello_SelectionChanged(object? sender, SelectionChangedEventArgs e)
   {
      if (!_aggiorna && Modello.SelectedIndex > 0 && ViewModel is ModificaContornoViewModel vm)
      {
         vm.Usa(vm.Elenco.Voci[Modello.SelectedIndex - 1].Contorno);
      }
   }

   private async void Carica_Click(object? sender, RoutedEventArgs e)
   {
      if (await ElencoContorniView.Leggi(this) is { } letti)
      {
         ViewModel?.Usa(letti[0]);
      }
   }

   private async void Salva_Click(object? sender, RoutedEventArgs e)
   {
      if (ViewModel is ModificaContornoViewModel vm)
      {
         string nome = VoceContorno.NomeDi(vm.Contorno);
         await ElencoContorniView.Scrivi(this, [vm.Contorno.Nome.Length == 0 ? vm.Contorno.Con(nome) : vm.Contorno], nome);
      }
   }

   private async void Nuovo_Click(object? sender, RoutedEventArgs e)
   {
      if (ViewModel is ModificaContornoViewModel vm
         && await NomeContornoWindow.Chiedi(this, Lingua.Istanza.T("contorno.nuovo.titolo", "Nuovo contorno"), vm.Contorno, Lingua.Istanza.T("contorno.nuovo", "Contorno")) is string nome)
      {
         vm.Aggiungi(nome);
      }
   }

   private void Ok_Click(object? sender, RoutedEventArgs e) => Close(true);

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close(false);
}
