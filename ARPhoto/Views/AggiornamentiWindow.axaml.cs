using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>Aiuto › Aggiornamenti: versione nuova, novità, scaricamento e installazione. Chiuderla non ferma lo scaricamento</summary>
public partial class AggiornamentiWindow : Window
{
   public AggiornamentiWindow()
   {
      InitializeComponent();
   }

   public static async Task Mostra(Window proprietaria, AggiornamentiViewModel vm)
   {
      AggiornamentiWindow finestra = new() { DataContext = vm };

      //Riavvia chiude ARPhoto e può fare domande: prima questa finestra lascia il posto
      void chiudi() => finestra.Close();
      vm.RichiestaRiavvio += chiudi;
      await finestra.ShowDialog(proprietaria);
      vm.RichiestaRiavvio -= chiudi;
   }

   private void AllaChiusura_Click(object? sender, RoutedEventArgs e)
   {
      (DataContext as AggiornamentiViewModel)?.InstallaAllaChiusuraCommand.Execute(null);
      Close();
   }

   private void Salta_Click(object? sender, RoutedEventArgs e)
   {
      (DataContext as AggiornamentiViewModel)?.SaltaCommand.Execute(null);
      Close();
   }

   private async void Pagina_Click(object? sender, RoutedEventArgs e)
   {
      if (DataContext is AggiornamentiViewModel vm)
      {
         _ = await Launcher.LaunchUriAsync(vm.Pagina);
      }
   }

   private void Chiudi_Click(object? sender, RoutedEventArgs e) => Close();
}
