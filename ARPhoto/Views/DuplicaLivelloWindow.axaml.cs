using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.Localizzazione;
using ARPhoto.ViewModels;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.Views;

/// <summary>
/// Duplica livello e Copia livelli nel documento: nome della copia, documento di destinazione (uno aperto o uno nuovo, con il suo nome),
/// tavola da disegno (spenta finché non ci sono), posizione nei documenti di altre dimensioni e se passare alla destinazione.
/// Con più livelli il nome non si sceglie: ogni copia prende quello del suo originale.
/// </summary>
public partial class DuplicaLivelloWindow : Window
{
   private RichiestaDuplica? _richiesta;

   //Nome messo dalla finestra: finché non lo si cambia segue la destinazione
   private string _proposto = string.Empty;

   //Quello che si è chiesto: con un documento nuovo la casella è accesa per forza, poi torna com'era
   private bool _passa;

   public DuplicaLivelloWindow()
   {
      InitializeComponent();
   }

   private DocumentoViewModel? Destinazione => (Documento.SelectedItem as ComboBoxItem)?.Tag as DocumentoViewModel;

   public static async Task<SceltaDuplica?> Chiedi(Window proprietaria, RichiestaDuplica richiesta)
   {
      DuplicaLivelloWindow finestra = new() { Title = richiesta.Titolo };
      finestra.Prepara(richiesta);
      finestra.Opened += (_, _) =>
      {
         //Senza un nome da scrivere il fuoco va su OK: dall'elenco dei documenti Invio lo aprirebbe
         _ = finestra.Nome.IsEnabled ? finestra.Nome.Focus() : finestra.Ok.Focus();
         finestra.Nome.SelectAll();
      };

      return await finestra.ShowDialog<bool>(proprietaria) ? finestra.Scelte() : null;
   }

   private void Prepara(RichiestaDuplica richiesta)
   {
      //Dall'alto, come nel pannello
      string nomi = string.Join(", ", richiesta.Livelli.Reverse().Select(l => l.Nome));
      bool piu = richiesta.Livelli.Count > 1;
      Originale.Text = piu ? Lingua.Istanza.F("duplica.quanti", richiesta.Livelli.Count, nomi) : nomi;
      ToolTip.SetTip(Originale, piu ? string.Join(Environment.NewLine, richiesta.Livelli.Reverse().Select(l => l.Nome)) : null);
      Nome.IsEnabled = !piu;
      Nome.PlaceholderText = piu ? Lingua.Istanza.T("duplica.nomiPropri", "Ogni copia prende il nome del suo livello") : null;
      ToolTip.SetTip(Tavola, OpzioneElenco.NonRealizzata("layer.new.artboard"));
      foreach (DocumentoViewModel documento in richiesta.Documenti)
      {
         _ = Documento.Items.Add(new ComboBoxItem { Content = Lingua.Istanza.F("duplica.voceDocumento", documento.Nome, documento.Larghezza, documento.Altezza), Tag = documento });
      }

      ComboBoxItem nuovo = new() { Content = Lingua.Istanza.T("duplica.nuovo", "Nuovo documento") };
      nuovo.Classes.Set("inizioGruppo", richiesta.Documenti.Count > 0);
      _ = Documento.Items.Add(nuovo);

      _richiesta = richiesta;
      int iniziale = richiesta.Iniziale is null ? -1 : richiesta.Documenti.ToList().IndexOf(richiesta.Iniziale);
      Documento.SelectedIndex = iniziale >= 0 ? iniziale : richiesta.Documenti.Count;
   }

   private SceltaDuplica Scelte() => new(string.IsNullOrWhiteSpace(Nome.Text) ? _proposto : Nome.Text.Trim())
   {
      Destinazione = Destinazione,
      NomeDocumento = NomeDocumento.Text,
      AlCentro = Posizione.IsEnabled && AlCentro.IsChecked == true,
      Passa = Passa.IsChecked == true
   };

   private void Documento_SelectionChanged(object? sender, SelectionChangedEventArgs e)
   {
      if (_richiesta is not RichiestaDuplica richiesta || Documento.SelectedIndex < 0)
      {
         return;
      }

      DocumentoViewModel? destinazione = Destinazione;
      string proposto = richiesta.NomeProposto(destinazione);
      if (Nome.IsEnabled && (string.IsNullOrWhiteSpace(Nome.Text) || Nome.Text == _proposto))
      {
         Nome.Text = proposto;
      }

      _proposto = proposto;
      bool nuovo = destinazione is null, stesso = destinazione == richiesta.Origine;
      NomeDocumento.IsEnabled = nuovo;
      NomeDocumento.PlaceholderText = nuovo ? richiesta.NomeDocumento : null;
      if (nuovo && IsVisible)
      {
         _ = NomeDocumento.Focus();
      }

      if (Passa.IsEnabled)
      {
         _passa = Passa.IsChecked == true;
      }

      Passa.IsEnabled = !nuovo && !stesso;
      Passa.IsChecked = nuovo || (!stesso && _passa);

      bool altreMisure = destinazione is not null
         && (destinazione.Larghezza != richiesta.Origine.Larghezza || destinazione.Altezza != richiesta.Origine.Altezza);
      Posizione.IsEnabled = altreMisure;
      ToolTip.SetTip(Posizione, altreMisure ? null : Lingua.Istanza.T("duplica.stesseMisure", "Serve solo con un documento di altre dimensioni"));
      Avviso.Text = destinazione is not null && (destinazione.Larghezza < richiesta.Origine.Larghezza || destinazione.Altezza < richiesta.Origine.Altezza)
         ? Lingua.Istanza.T("duplica.piuPiccolo", "Il documento di destinazione è più piccolo: quello che esce dai suoi bordi viene tagliato.")
         : string.Empty;
   }

   private void Ok_Click(object? sender, RoutedEventArgs e) => Close(true);

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close(false);
}
