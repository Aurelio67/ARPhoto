using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>Chiede conferma prima di un'operazione (OK / Annulla; chiudere vale Annulla), che cosa eliminare di un gruppo, o una <see cref="Domanda"/></summary>
public partial class ConfermaWindow : Window
{
   public ConfermaWindow()
   {
      InitializeComponent();
   }

   public static async Task<bool> Chiedi(Window proprietaria, string titolo, string testo)
   {
      ConfermaWindow finestra = new() { Title = titolo };
      finestra.Testo.Text = testo;
      return await finestra.ShowDialog<bool>(proprietaria);
   }

   /// <summary>Come <see cref="Chiedi"/>, con la casella "Non chiedere più": conta solo se si conferma</summary>
   public static async Task<RispostaConferma> ChiediSpegnibile(Window proprietaria, string titolo, string testo)
   {
      ConfermaWindow finestra = new() { Title = titolo };
      finestra.Testo.Text = testo;
      finestra.NonChiederePiu.IsVisible = true;
      bool conferma = await finestra.ShowDialog<bool>(proprietaria);
      return new RispostaConferma(conferma, conferma && finestra.NonChiederePiu.IsChecked == true);
   }

   /// <summary>Elimina il gruppo con il suo contenuto, solo il gruppo, o niente; le risposte non possibili si vedono spente</summary>
   public static async Task<RispostaGruppo> ChiediGruppo(Window proprietaria, string titolo, string testo, bool tutto, bool solo)
   {
      ConfermaWindow finestra = new() { Title = titolo };
      finestra.Testo.Text = testo;
      finestra.Ok.Content = Lingua.Istanza.T("livelli.eliminaGruppo.tutto", "Gruppo e contenuto");
      finestra.Ok.IsEnabled = tutto;
      finestra.Altra.Content = Lingua.Istanza.T("livelli.eliminaGruppo.solo", "Solo il gruppo");
      finestra.Altra.IsEnabled = solo;
      finestra.Altra.IsVisible = true;
      bool conferma = await finestra.ShowDialog<bool>(proprietaria);
      return finestra._altra ? RispostaGruppo.SoloGruppo : conferma ? RispostaGruppo.Tutto : RispostaGruppo.Annulla;
   }

   /// <summary>Una domanda con le sue risposte; "Non chiedere più" conta solo se non si annulla</summary>
   public static async Task<RispostaDomanda> Chiedi(Window proprietaria, Domanda domanda)
   {
      ConfermaWindow finestra = new() { Title = domanda.Titolo };
      finestra.Testo.Text = domanda.Testo;
      finestra.Ok.Content = domanda.Prima;
      finestra.Altra.Content = domanda.Seconda;
      finestra.Altra.IsVisible = domanda.Seconda is not null;
      finestra.NonChiederePiu.IsVisible = domanda.Spegnibile;
      bool conferma = await finestra.ShowDialog<bool>(proprietaria);
      return new RispostaDomanda(finestra._altra ? SceltaDomanda.Seconda : conferma ? SceltaDomanda.Prima : SceltaDomanda.Annulla,
         conferma && finestra.NonChiederePiu.IsChecked == true);
   }

   private bool _altra;

   private void Altra_Click(object? sender, RoutedEventArgs e)
   {
      _altra = true;
      Close(true);
   }

   private void Ok_Click(object? sender, RoutedEventArgs e) => Close(true);

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close(false);
}
