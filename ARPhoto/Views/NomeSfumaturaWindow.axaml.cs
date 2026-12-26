using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.Modello;

namespace ARPhoto.Views;

/// <summary>Chiede il nome di una sfumatura o di un gruppo: quello proposto è già selezionato, e senza un nome non si conferma</summary>
public partial class NomeSfumaturaWindow : Window
{
   public NomeSfumaturaWindow() => InitializeComponent();

   /// <summary>Il nome scritto; null se si annulla</summary>
   /// <param name="gradiente">Quello da mostrare; null per un gruppo</param>
   public static async Task<string?> Chiedi(Window proprietaria, string titolo, string proposto, Gradiente? gradiente = null)
   {
      NomeSfumaturaWindow finestra = new() { Title = titolo };
      finestra.Miniatura.Gradiente = gradiente;
      finestra.Miniatura.IsVisible = gradiente is not null;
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
