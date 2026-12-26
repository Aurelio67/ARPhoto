using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.Modello;

namespace ARPhoto.Views;

/// <summary>Chiede il nome di un contorno: quello proposto è già selezionato, e senza un nome non si conferma</summary>
public partial class NomeContornoWindow : Window
{
   public NomeContornoWindow() => InitializeComponent();

   /// <summary>Il nome scritto; null se si annulla</summary>
   public static async Task<string?> Chiedi(Window proprietaria, string titolo, Contorno contorno, string proposto)
   {
      NomeContornoWindow finestra = new() { Title = titolo };
      finestra.Miniatura.Contorno = contorno;
      finestra.Nome.Text = proposto;
      finestra.Opened += (_, _) =>
      {
         _ = finestra.Nome.Focus();
         finestra.Nome.SelectAll();
      };
      return await finestra.ShowDialog<bool>(proprietaria) ? finestra.Nome.Text!.Trim() : null;
   }

   private void Ok_Click(object? sender, RoutedEventArgs e)
   {
      if (!string.IsNullOrWhiteSpace(Nome.Text))
      {
         Close(true);
      }
   }

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close(false);
}
