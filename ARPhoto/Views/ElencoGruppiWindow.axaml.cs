using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>L'elenco delle sfumature o quello dei pattern in una finestra sua: la aprono i loro comandi, che poi cominciano da soli</summary>
public partial class ElencoGruppiWindow : Window
{
   public ElencoGruppiWindow() => InitializeComponent();

   public static Task Mostra(Window proprietaria, ElencoGruppiViewModel elenco, string comando)
   {
      ElencoGruppiView vista = elenco is ElencoPatternViewModel ? new ElencoPatternView() : new ElencoSfumatureView();
      ElencoGruppiWindow finestra = new() { DataContext = elenco, Title = elenco.Testo("elenco") };
      finestra.Posto.Content = vista;
      vista.Proprietaria = finestra;
      finestra.Opened += (_, _) => _ = comando switch
      {
         "gradient.presets.new" or "pattern.presets.new" => vista.Nuova(),
         "gradient.presets.importGrd" or "pattern.import" => vista.Carica(),
         "pattern.export" => vista.SalvaTutto(),
         "gradient.presets.reset" => vista.Ripristina(),
         _ => Task.CompletedTask
      };
      return finestra.ShowDialog(proprietaria);
   }

   private void Chiudi_Click(object? sender, RoutedEventArgs e) => Close();
}
