using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;

namespace ARPhoto.Views;

/// <summary>
/// Chiede se salvare le modifiche di un documento prima di chiuderlo. Con altri documenti modificati ancora da chiudere
/// c'è anche "Non salvare nessuno"; chiudere la finestra vale Annulla.
/// </summary>
public partial class DomandaChiusuraWindow : Window
{
   public DomandaChiusuraWindow()
   {
      InitializeComponent();
   }

   /// <summary>Apre la domanda sopra <paramref name="proprietaria"/> per il documento <paramref name="nome"/></summary>
   public static async Task<RispostaChiusura> Chiedi(Window proprietaria, string nome, bool altri)
   {
      DomandaChiusuraWindow finestra = new();
      finestra.Domanda.Text = Lingua.Istanza.F("chiusura.domanda", nome);
      finestra.NonSalvareNessuno.IsVisible = altri;
      return await finestra.ShowDialog<RispostaChiusura?>(proprietaria) ?? RispostaChiusura.Annulla;
   }

   private void Salva_Click(object? sender, RoutedEventArgs e) => Close((RispostaChiusura?)RispostaChiusura.Salva);

   private void NonSalvare_Click(object? sender, RoutedEventArgs e) => Close((RispostaChiusura?)RispostaChiusura.NonSalvare);

   private void NonSalvareNessuno_Click(object? sender, RoutedEventArgs e) => Close((RispostaChiusura?)RispostaChiusura.NonSalvareNessuno);

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close((RispostaChiusura?)RispostaChiusura.Annulla);
}
