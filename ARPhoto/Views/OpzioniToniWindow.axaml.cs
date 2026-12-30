using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>Come si scelgono i valori automatici dei livelli tonali: ogni scelta si vede subito sul quadro</summary>
public partial class OpzioniToniWindow : Window
{
   public OpzioniToniWindow() => InitializeComponent();

   /// <summary>Vero se si preme OK: le scelte sono in <paramref name="opzioni"/></summary>
   public static Task<bool> Mostra(Window proprietaria, OpzioniToniViewModel opzioni) => new OpzioniToniWindow { DataContext = opzioni }.ShowDialog<bool>(proprietaria);

   private void Ombre_Click(object? sender, RoutedEventArgs e) => _ = Colore(PuntoToni.Nero, Lingua.Istanza.T("opzioniToni.colore.ombre", "Colore delle ombre"));

   private void MezziToni_Click(object? sender, RoutedEventArgs e) => _ = Colore(PuntoToni.Grigio, Lingua.Istanza.T("opzioniToni.colore.mezziToni", "Colore dei mezzi toni"));

   private void Luci_Click(object? sender, RoutedEventArgs e) => _ = Colore(PuntoToni.Bianco, Lingua.Istanza.T("opzioniToni.colore.luci", "Colore delle luci"));

   private async Task Colore(PuntoToni punto, string titolo)
   {
      if (DataContext is OpzioniToniViewModel vm)
      {
         Color prima = vm.Colore(punto);
         vm.CambiaColore(punto, await SceltaColoreWindow.Scegli(this, prima, colore => vm.CambiaColore(punto, colore), titolo) ?? prima);
      }
   }

   private void Ripristina_Click(object? sender, RoutedEventArgs e) => (DataContext as OpzioniToniViewModel)?.Ripristina();

   private void Ok_Click(object? sender, RoutedEventArgs e) => Close(true);

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close(false);
}
