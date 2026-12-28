using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.Modello;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>Un nuovo stile da quello di un livello: il nome, e se prende gli effetti, le opzioni di fusione o tutti e due. Senza niente da prendere non si conferma</summary>
public partial class NuovoStileWindow : Window
{
   private StileDaSalvare? _daSalvare;

   public NuovoStileWindow() => InitializeComponent();

   /// <summary>Lo stile scelto; null se si annulla o se adesso non ce n'è uno da salvare</summary>
   public static async Task<StilePronto?> Chiedi(Window proprietaria, ElencoStiliViewModel elenco)
   {
      if (elenco.Uso?.DaSalvare() is not StileDaSalvare daSalvare)
      {
         return null;
      }

      (bool effetti, bool opzioni) = elenco.Parti;
      bool conEffetti = !daSalvare.Stile.Effetti.Vuoto;
      NuovoStileWindow finestra = new() { _daSalvare = daSalvare };
      finestra.Nome.Text = elenco.NomeNuovo;
      finestra.ConEffetti.IsEnabled = conEffetti;
      finestra.ConEffetti.IsChecked = conEffetti && effetti;
      //Un livello senza effetti ha solo le opzioni
      finestra.ConOpzioni.IsChecked = opzioni || !conEffetti;
      finestra.Aggiorna();
      finestra.Opened += (_, _) =>
      {
         _ = finestra.Nome.Focus();
         finestra.Nome.SelectAll();
      };
      if (!await finestra.ShowDialog<bool>(proprietaria))
      {
         return null;
      }

      if (conEffetti)
      {
         elenco.Parti = (finestra.ConEffetti.IsChecked == true, finestra.ConOpzioni.IsChecked == true);
      }

      return finestra.Scelto;
   }

   private StilePronto? Scelto => _daSalvare is null || (ConEffetti.IsChecked != true && ConOpzioni.IsChecked != true) ? null
      : StilePronto.Di(Nome.Text?.Trim() ?? string.Empty, _daSalvare.Stile, ConEffetti.IsChecked == true, ConOpzioni.IsChecked == true, _daSalvare.Risoluzione);

   private void Aggiorna()
   {
      StilePronto? scelto = Scelto;
      Miniatura.Stile = scelto;
      Ok.IsEnabled = scelto is { Nome.Length: > 0 };
   }

   private void Parti_IsCheckedChanged(object? sender, RoutedEventArgs e) => Aggiorna();

   private void Nome_TextChanged(object? sender, TextChangedEventArgs e) => Ok.IsEnabled = Scelto is { Nome.Length: > 0 };

   private void Ok_Click(object? sender, RoutedEventArgs e) => Close(true);

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close(false);
}
