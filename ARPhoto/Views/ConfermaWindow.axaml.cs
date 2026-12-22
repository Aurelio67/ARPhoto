using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>Chiede conferma prima di un'operazione (OK / Annulla; chiudere vale Annulla)</summary>
public partial class ConfermaWindow : Window
{
   public ConfermaWindow()
   {
      InitializeComponent();
   }

   public static async Task<bool> Chiedi(Window proprietaria, string titolo, string testo)
   {
      ConfermaWindow finestra = new() { Title = titolo };
      finestra.Testo.Text = testo;
      return await finestra.ShowDialog<bool>(proprietaria);
   }

   /// <summary>Come <see cref="Chiedi"/>, con la casella "Non chiedere più": conta solo se si conferma</summary>
   public static async Task<RispostaConferma> ChiediSpegnibile(Window proprietaria, string titolo, string testo)
   {
      ConfermaWindow finestra = new() { Title = titolo };
      finestra.Testo.Text = testo;
      finestra.NonChiederePiu.IsVisible = true;
      bool conferma = await finestra.ShowDialog<bool>(proprietaria);
      return new RispostaConferma(conferma, conferma && finestra.NonChiederePiu.IsChecked == true);
   }

   private void Ok_Click(object? sender, RoutedEventArgs e) => Close(true);

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close(false);
}
