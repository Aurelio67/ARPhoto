using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.Modello;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>Pulizia livelli: che cosa fare, su quali livelli, e l'elenco di quello che cambierà, da correggere prima di applicare</summary>
public partial class PuliziaLivelliWindow : Window
{
   public PuliziaLivelliWindow()
   {
      InitializeComponent();
   }

   /// <summary>Le voci da applicare e le scelte da ricordare, o null se si annulla</summary>
   public static async Task<(IReadOnlyList<VocePulizia> Voci, OpzioniPulizia Opzioni)?> Chiedi(Window proprietaria, StatoDocumento stato, OpzioniPulizia opzioni)
   {
      PuliziaLivelliViewModel vm = new(stato, opzioni);
      PuliziaLivelliWindow finestra = new() { DataContext = vm };
      finestra.Opened += (_, _) => finestra.Vuoti.Focus();
      return await finestra.ShowDialog<bool>(proprietaria) ? (vm.Voci, vm.Opzioni) : null;
   }

   private void Applica_Click(object? sender, RoutedEventArgs e) => Close(true);

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close(false);
}
