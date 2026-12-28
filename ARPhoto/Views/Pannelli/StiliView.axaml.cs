using Avalonia.Controls;
using Avalonia.Interactivity;

namespace ARPhoto.Views.Pannelli;

/// <summary>Pannello Stili: <see cref="ElencoStiliView"/> largo quanto il pannello, con i pulsanti Nuovo stile ed Elimina</summary>
public partial class StiliView : UserControl
{
   public StiliView() => InitializeComponent();

   private void Nuovo_Click(object? sender, RoutedEventArgs e) => _ = Elenco.Nuova();

   private void Elimina_Click(object? sender, RoutedEventArgs e) => _ = Elenco.EliminaSelezionate();
}
