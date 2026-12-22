using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>
/// Opzioni cronologia: lavora su una copia delle opzioni, restituita solo con OK.
/// </summary>
public partial class OpzioniCronologiaWindow : Window
{
   public OpzioniCronologiaWindow()
   {
      InitializeComponent();
   }

   public static async Task<OpzioniCronologia?> Mostra(Window proprietaria, OpzioniCronologia copia)
   {
      OpzioniCronologiaWindow finestra = new() { DataContext = copia };
      finestra.SpiegaMemoria.Text = Lingua.Istanza.F("cronologia.opzioni.memoria.spiegazione", MainWindowViewModel.FormattaMemoria(OpzioniCronologia.MemoriaAutomatica));
      return await finestra.ShowDialog<bool>(proprietaria) ? copia : null;
   }

   private void Ok_Click(object? sender, RoutedEventArgs e) => Close(true);

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close(false);
}
