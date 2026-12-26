using Avalonia.Controls;
using Avalonia.Interactivity;

namespace ARPhoto.Views;

/// <summary>Chiede il nome di una sfumatura, di un pattern o di un gruppo: quello proposto è già selezionato, e senza un nome non si conferma</summary>
public partial class NomeVoceWindow : Window
{
   public NomeVoceWindow() => InitializeComponent();

   /// <summary>Il nome scritto; null se si annulla</summary>
   /// <param name="miniatura">Il suo disegno; null per un gruppo</param>
   public static async Task<string?> Chiedi(Window proprietaria, string titolo, string proposto, Control? miniatura = null)
   {
      NomeVoceWindow finestra = new() { Title = titolo };
      finestra.Miniatura.Content = miniatura;
      finestra.Miniatura.IsVisible = miniatura is not null;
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
