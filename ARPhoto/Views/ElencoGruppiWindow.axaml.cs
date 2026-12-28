using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>L'elenco delle sfumature, dei pattern o degli stili in una finestra sua: la aprono i loro comandi, che poi cominciano da soli</summary>
public partial class ElencoGruppiWindow : Window
{
   public ElencoGruppiWindow() => InitializeComponent();

   public static Task Mostra(Window proprietaria, ElencoGruppiViewModel elenco, string comando)
   {
      ElencoGruppiView vista = elenco switch
      {
         ElencoPatternViewModel => new ElencoPatternView(),
         ElencoStiliViewModel => new ElencoStiliView(),
         _ => new ElencoSfumatureView()
      };
      ElencoGruppiWindow finestra = new() { DataContext = elenco, Title = elenco.Testo("elenco") };
      finestra.Posto.Content = vista;
      vista.Proprietaria = finestra;
      finestra.Opened += (_, _) => _ = comando switch
      {
         "gradient.presets.new" or "pattern.presets.new" => vista.Nuova(),
         "gradient.presets.importGrd" or "pattern.import" or "style.presets.importAsl" => vista.Carica(),
         "pattern.export" or "style.presets.exportAsl" => vista.SalvaTutto(),
         "gradient.presets.reset" or "style.presets.reset" => vista.Ripristina(),
         _ => Task.CompletedTask
      };
      return finestra.ShowDialog(proprietaria);
   }

   private void Chiudi_Click(object? sender, RoutedEventArgs e) => Close();
}
