using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>L'elenco dei contorni in una finestra sua: la aprono i comandi Nuovo, Elimina, Carica e Salva contorni, che poi cominciano da soli</summary>
public partial class ContorniWindow : Window
{
   public ContorniWindow() => InitializeComponent();

   public static Task Mostra(Window proprietaria, ElencoContorniViewModel elenco, string comando)
   {
      ContorniWindow finestra = new() { DataContext = elenco };
      finestra.Elenco.Proprietaria = finestra;
      finestra.Opened += (_, _) => _ = comando switch
      {
         "layer.layerStyle.contours.new" => finestra.Elenco.Nuovo(),
         "layer.layerStyle.contours.load" => finestra.Elenco.Carica(sostituisci: false),
         "layer.layerStyle.contours.save" => finestra.Elenco.Salva(),
         _ => Task.CompletedTask
      };
      return finestra.ShowDialog(proprietaria);
   }

   private void Chiudi_Click(object? sender, RoutedEventArgs e) => Close();
}
