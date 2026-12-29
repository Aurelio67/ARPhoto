using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels;
using Material.Icons.Avalonia;

namespace ARPhoto.Views;

/// <summary>
/// Blocca livelli: una casella per blocco, con il trattino se i livelli selezionati sono diversi.
/// Immagine comprende la trasparenza e Tutto comprende gli altri: le caselle comprese si vedono accese e spente, e tengono il loro valore
/// </summary>
public partial class BloccaLivelliWindow : Window
{
   private readonly Dictionary<BlocchiLivello, CheckBox> _caselle = [];

   //Il valore scelto per ogni blocco (null = ognuno resta com'è), anche quando la casella mostra quello di un blocco più ampio
   private readonly Dictionary<BlocchiLivello, bool?> _valori = [];
   private bool _aggiorna;

   public BloccaLivelliWindow()
   {
      InitializeComponent();
   }

   /// <summary>I blocchi da mettere e da togliere ai livelli selezionati, o null se si annulla</summary>
   public static async Task<(BlocchiLivello Metti, BlocchiLivello Togli)?> Chiedi(Window proprietaria, StatoDocumento stato)
   {
      BloccaLivelliWindow finestra = new();
      finestra.Prepara(stato);
      return await finestra.ShowDialog<bool>(proprietaria)
         ? (finestra.Con(true), finestra.Con(false))
         : null;
   }

   private void Prepara(StatoDocumento stato)
   {
      IReadOnlyList<int> indici = BlocchiLivelli.Modificabili(stato);
      Quali.Text = indici.Count == 1 ? Lingua.Istanza.F(stato.Livelli[indici[0]].Gruppo ? "bloccaLivelli.gruppo" : "bloccaLivelli.livello", stato.Livelli[indici[0]].Nome) : Lingua.Istanza.F("bloccaLivelli.livelli", indici.Count);
      foreach (BlocchiLivello blocco in BlocchiLivelli.Tutti.Where(b => BlocchiLivelli.Possibile(stato, b)))
      {
         _valori[blocco] = BlocchiLivelli.ComuneProprio(stato, blocco);
         //Un gruppo ha solo Annidamento e Tutto, un riempimento anche Posizione
         StackPanel contenuto = new() { Orientation = Orientation.Horizontal, Spacing = 8 };
         contenuto.Children.Add(new MaterialIcon { Kind = NomiLivelli.Icona(blocco), Width = 16, Height = 16 });
         contenuto.Children.Add(new TextBlock { Text = NomiLivelli.Blocco(blocco), VerticalAlignment = VerticalAlignment.Center });
         CheckBox casella = new()
         {
            Content = contenuto,
            //Con livelli diversi si può anche tornare al trattino
            IsThreeState = _valori[blocco] is null,
            Margin = blocco == BlocchiLivello.Tutto ? new Thickness(0, 8, 0, 0) : default
         };
         ToolTip.SetTip(casella, NomiLivelli.SpiegaBlocco(blocco));
         ToolTip.SetShowOnDisabled(casella, true);
         casella.IsCheckedChanged += (_, _) =>
         {
            if (!_aggiorna)
            {
               _valori[blocco] = casella.IsChecked;
               Mostra();
            }
         };
         _caselle[blocco] = casella;
         Caselle.Children.Add(casella);
      }

      List<string> note = [];
      if (_valori.Values.Any(v => v is null))
      {
         note.Add(Lingua.Istanza.T("bloccaLivelli.misto"));
      }

      if (indici.Count < stato.Selezionati.Count)
      {
         note.Add(Lingua.Istanza.T("bloccaLivelli.sfondo"));
      }

      if (_valori.Count > 2 && stato.HaSelezionato(l => l.Gruppo))
      {
         note.Add(Lingua.Istanza.T("bloccaLivelli.conGruppi", "Trasparenza, immagine e posizione non valgono per i gruppi selezionati"));
      }

      if (_valori.ContainsKey(BlocchiLivello.Immagine) && stato.HaSelezionato(l => l.Contenuto is not null))
      {
         note.Add(Lingua.Istanza.T("bloccaLivelli.conRiempimenti", "Trasparenza e immagine non valgono per i livelli di riempimento o di regolazione selezionati"));
      }

      Note.Text = string.Join(Environment.NewLine, note);
      Note.IsVisible = note.Count > 0;
      Mostra();
   }

   private void Mostra()
   {
      _aggiorna = true;
      foreach ((BlocchiLivello blocco, CheckBox casella) in _caselle)
      {
         bool compreso = blocco != BlocchiLivello.Tutto
            && (_valori[BlocchiLivello.Tutto] == true || (blocco == BlocchiLivello.Trasparenza && _valori[BlocchiLivello.Immagine] == true));
         casella.IsEnabled = !compreso;
         casella.IsChecked = compreso ? true : _valori[blocco];
      }

      _aggiorna = false;
   }

   private BlocchiLivello Con(bool valore) =>
      _valori.Where(v => v.Value == valore).Aggregate(BlocchiLivello.Nessuno, (insieme, v) => insieme | v.Key);

   private void Ok_Click(object? sender, RoutedEventArgs e) => Close(true);

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close(false);
}
