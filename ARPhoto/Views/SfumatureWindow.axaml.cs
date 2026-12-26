using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>L'elenco delle sfumature in una finestra sua: la aprono i comandi Nuovo, Modifica, Importa e Ripristina, che poi cominciano da soli</summary>
public partial class SfumatureWindow : Window
{
   public SfumatureWindow() => InitializeComponent();

   public static Task Mostra(Window proprietaria, ElencoSfumatureViewModel elenco, string comando)
   {
      SfumatureWindow finestra = new() { DataContext = elenco };
      finestra.Elenco.Proprietaria = finestra;
      finestra.Opened += (_, _) => _ = comando switch
      {
         "gradient.presets.new" => finestra.Elenco.Nuova(),
         "gradient.presets.importGrd" => finestra.Elenco.Carica(),
         "gradient.presets.reset" => finestra.Elenco.Ripristina(),
         _ => Task.CompletedTask
      };
      return finestra.ShowDialog(proprietaria);
   }

   private void Chiudi_Click(object? sender, RoutedEventArgs e) => Close();
}
