using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels;
using SkiaSharp;

namespace ARPhoto.Views;

/// <summary>Una riga dell'elenco dei colori</summary>
public sealed record VoceColoreLivello(ColoreLivello Colore, string Nome, IBrush? Tinta);

/// <summary>
/// Nuovo livello: nome, colore dell'etichetta, maschera di ritaglio, metodo di fusione, opacità,
/// riempimento con il colore neutro del metodo e posizione rispetto al livello attivo.
/// Serve anche per Livello da sfondo (lì il livello ha già i suoi pixel e il suo posto, e non c'è su cosa ritagliarlo), Nuovo gruppo e Gruppo da livelli.
/// </summary>
public partial class NuovoLivelloWindow : Window
{
   private StatoDocumento? _stato;

   //Quello che si è chiesto: la casella si spegne con un metodo senza colore neutro, o quando il ritaglio è già deciso dal posto,
   //e torna com'era quando si può di nuovo scegliere
   private bool _riempi;
   private bool _ritaglia;
   private bool _aggiornando;

   //Livello da sfondo
   private bool _daSfondo;

   //Nuovo gruppo, o Gruppo da livelli
   private bool _gruppo;

   public NuovoLivelloWindow()
   {
      InitializeComponent();
   }

   private MetodoFusione MetodoScelto => (Metodo.SelectedItem as ComboBoxItem)?.Tag is MetodoFusione metodo ? metodo : MetodoFusione.Normale;

   public static Task<OpzioniNuovoLivello?> Chiedi(Window proprietaria, StatoDocumento stato, string nomeProposto, bool sotto)
   {
      NuovoLivelloWindow finestra = new();
      finestra.Prepara(stato, nomeProposto, sotto);
      return finestra.Mostra(proprietaria, nomeProposto);
   }

   /// <summary>Le scelte per un livello di riempimento o di regolazione: come per uno nuovo, senza il colore neutro</summary>
   public static Task<OpzioniNuovoLivello?> ChiediRiempimento(Window proprietaria, StatoDocumento stato, string nomeProposto, bool regolazione)
   {
      NuovoLivelloWindow finestra = new();
      finestra.Prepara(stato, nomeProposto, sotto: false);
      finestra.Title = regolazione ? Lingua.Istanza.T("nuovoLivello.titoloRegolazione", "Nuovo livello di regolazione")
         : Lingua.Istanza.T("nuovoLivello.titoloRiempimento", "Nuovo livello di riempimento");
      finestra.RigaNeutro.IsVisible = false;
      finestra.Griglia.RowDefinitions.RemoveAt(3);
      return finestra.Mostra(proprietaria, nomeProposto);
   }

   /// <summary>Le scelte per lo Sfondo che diventa un livello: nome, colore, metodo e opacità</summary>
   public static Task<OpzioniNuovoLivello?> ChiediDaSfondo(Window proprietaria, StatoDocumento stato, string nomeProposto)
   {
      NuovoLivelloWindow finestra = new() { _daSfondo = true };
      finestra.Prepara(stato, nomeProposto, sotto: false);
      finestra.Title = Lingua.Istanza.T("livelloDaSfondo.titolo", "Livello da sfondo");
      finestra.RigaNeutro.IsVisible = false;
      finestra.TestoPosizione.IsVisible = false;
      finestra.RigaPosizione.IsVisible = false;
      //Anche le due righe della griglia, o resterebbe il loro spazio in fondo
      finestra.Griglia.RowDefinitions.RemoveRange(3, 2);
      return finestra.Mostra(proprietaria, nomeProposto);
   }

   /// <summary>Le scelte per un gruppo vuoto o, con <paramref name="daLivelli"/>, per quello in cui vanno i livelli selezionati: nome, colore, metodo e opacità</summary>
   public static Task<OpzioniNuovoLivello?> ChiediGruppo(Window proprietaria, StatoDocumento stato, string nomeProposto, bool daLivelli)
   {
      NuovoLivelloWindow finestra = new() { _gruppo = true };
      finestra.Prepara(stato, nomeProposto, sotto: false);
      finestra.Title = daLivelli ? Lingua.Istanza.T("nuovoGruppo.daLivelli", "Gruppo da livelli") : Lingua.Istanza.T("nuovoGruppo.titolo", "Nuovo gruppo");
      finestra.Ritaglio.IsVisible = false;
      finestra.RigaNeutro.IsVisible = false;
      finestra.TestoPosizione.IsVisible = false;
      finestra.RigaPosizione.IsVisible = false;
      //Restano due righe: nome e colore, metodo e opacità
      finestra.Griglia.RowDefinitions.RemoveRange(2, 3);
      return finestra.Mostra(proprietaria, nomeProposto);
   }

   private async Task<OpzioniNuovoLivello?> Mostra(Window proprietaria, string nomeProposto)
   {
      Opened += (_, _) =>
      {
         _ = Nome.Focus();
         Nome.SelectAll();
      };

      return await ShowDialog<bool>(proprietaria) ? Scelte(nomeProposto) : null;
   }

   private void Prepara(StatoDocumento stato, string nomeProposto, bool sotto)
   {
      Nome.Text = nomeProposto;
      Colore.ItemsSource = Enum.GetValues<ColoreLivello>().Select(c => new VoceColoreLivello(c, NomiLivelli.Colore(c), NomiLivelli.Pennello(c))).ToList();
      //Accanto a livelli di un gruppo colorato si propone il suo colore
      Colore.SelectedIndex = _daSfondo ? 0 : (int)GruppiLivelli.ColoreDelGruppo(stato, _gruppo, sotto);
      foreach (MetodoFusione metodo in _gruppo ? AspettoLivelli.MetodiGruppo : AspettoLivelli.Metodi)
      {
         ComboBoxItem voce = new() { Content = NomiLivelli.Metodo(metodo), Tag = metodo, MinHeight = 0, Padding = new Thickness(12, 3) };
         voce.Classes.Set("inizioGruppo", NomiLivelli.Separato(metodo, _gruppo));
         _ = Metodo.Items.Add(voce);
      }

      _stato = stato;
      bool puoSotto = NuovoLivello.PuoStareSotto(stato);
      Sotto.IsEnabled = puoSotto;
      if (!puoSotto)
      {
         ToolTip.SetTip(Sotto, stato.Selezionati.Count == 0
            ? Lingua.Istanza.T("nuovoLivello.senzaSelezione", "Nessun livello è selezionato: il nuovo va in cima")
            : Lingua.Istanza.T("nuovoLivello.sottoSfondo", "Sotto lo Sfondo non ci può essere niente"));
      }

      (sotto && puoSotto ? Sotto : Sopra).IsChecked = true;
      Metodo.SelectedIndex = 0;
      AggiornaRitaglio();
   }

   private OpzioniNuovoLivello Scelte(string nomeProposto) => new(string.IsNullOrWhiteSpace(Nome.Text) ? nomeProposto : Nome.Text.Trim())
   {
      Colore = (Colore.SelectedItem as VoceColoreLivello)?.Colore ?? ColoreLivello.Nessuno,
      Ritaglio = Ritaglio.IsChecked == true,
      Metodo = MetodoScelto,
      Opacita = Cursore.Value / 100,
      RiempiNeutro = Neutro.IsChecked == true,
      Sotto = Sotto.IsChecked == true
   };

   private void Metodo_SelectionChanged(object? sender, SelectionChangedEventArgs e)
   {
      SKColor? neutro = Fusione.ColoreNeutro(MetodoScelto);
      _aggiornando = true;
      Neutro.IsEnabled = neutro is not null;
      Neutro.IsChecked = neutro is not null && _riempi;
      _aggiornando = false;
      TintaNeutra.IsVisible = neutro is not null;
      TintaNeutra.Background = neutro is SKColor c ? new SolidColorBrush(Color.FromRgb(c.Red, c.Green, c.Blue)) : null;
      TestoNeutro.Text = neutro is not SKColor colore ? Lingua.Istanza.F("nuovoLivello.senzaNeutro", NomiLivelli.Metodo(MetodoScelto))
         : colore == SKColors.White ? Lingua.Istanza.T("nuovoLivello.bianco", "bianco")
         : colore == SKColors.Black ? Lingua.Istanza.T("nuovoLivello.nero", "nero")
         : Lingua.Istanza.T("nuovoLivello.grigio", "grigio 50%");
   }

   private void Neutro_IsCheckedChanged(object? sender, RoutedEventArgs e) => _riempi = _aggiornando ? _riempi : Neutro.IsChecked == true;

   private void Posizione_IsCheckedChanged(object? sender, RoutedEventArgs e) => AggiornaRitaglio();

   //Fra un fondo e i suoi ritagliati il livello nuovo è ritagliato per forza; sotto a tutti non c'è su cosa ritagliarlo
   private void AggiornaRitaglio()
   {
      if (_stato is null)
      {
         return;
      }

      if (Ritaglio.IsEnabled)
      {
         _ritaglia = Ritaglio.IsChecked == true;
      }

      bool sotto = Sotto.IsChecked == true;
      bool dentro = !_daSfondo && NuovoLivello.DentroRitaglio(_stato, sotto);
      bool possibile = !_daSfondo && NuovoLivello.PuoRitagliare(_stato, sotto);
      Ritaglio.IsEnabled = possibile && !dentro;
      Ritaglio.IsChecked = dentro || (possibile && _ritaglia);
      ToolTip.SetTip(Ritaglio, dentro ? Lingua.Istanza.T("nuovoLivello.dentroRitaglio", "In questa posizione è fra livelli già ritagliati: lo sarà anche lui")
         : possibile ? null : Lingua.Istanza.T("nuovoLivello.senzaFondo", "Sotto non c'è un livello su cui ritagliarlo"));
   }

   private void Ok_Click(object? sender, RoutedEventArgs e) => Close(true);

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close(false);
}
