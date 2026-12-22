using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>Nuova istantanea: nome proposto già selezionato e origine (Documento intero, Livelli uniti, Livello attivo)</summary>
public partial class NuovaIstantaneaWindow : Window
{
   public NuovaIstantaneaWindow()
   {
      InitializeComponent();
   }

   public static async Task<SceltaIstantanea?> Chiedi(Window proprietaria, string nomeProposto)
   {
      NuovaIstantaneaWindow finestra = new();
      finestra.Nome.Text = nomeProposto;
      finestra.Origine.ItemsSource = new[]
      {
         Lingua.Istanza.T("cronologia.istantanea.documentoIntero", "Documento intero"),
         Lingua.Istanza.T("cronologia.istantanea.livelliUniti", "Livelli uniti"),
         Lingua.Istanza.T("cronologia.istantanea.livelloAttivo", "Livello attivo")
      };
      finestra.Origine.SelectedIndex = 0;
      finestra.Opened += (_, _) =>
      {
         _ = finestra.Nome.Focus();
         finestra.Nome.SelectAll();
      };

      return await finestra.ShowDialog<bool>(proprietaria)
         ? new SceltaIstantanea(finestra.Nome.Text ?? string.Empty, (OrigineIstantanea)Math.Max(0, finestra.Origine.SelectedIndex))
         : null;
   }

   private void Ok_Click(object? sender, RoutedEventArgs e) => Close(true);

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close(false);
}
