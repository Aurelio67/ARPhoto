using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>
/// Stile livello, con la pagina Opzioni di fusione (metodo, opacità, riempimento, canali, foratura e soglie di Fondi se) e una pagina per ogni effetto. Le scelte si vedono subito sul quadro.
/// Con Alt, Annulla diventa Ripristina: la finestra resta aperta e tutto torna com'era
/// </summary>
public partial class StileLivelloWindow : Window
{
   private bool _aggiorna;
   private bool _conAlt;
   private bool _confermata;

   public StileLivelloWindow()
   {
      InitializeComponent();
      AddHandler(PointerPressedEvent, (_, e) => _conAlt = e.KeyModifiers.HasFlag(KeyModifiers.Alt), RoutingStrategies.Tunnel, handledEventsToo: true);
      CampoAngolo.ValueChanged += Angolo_ValueChanged;
      CampoAngoloFinitura.ValueChanged += Angolo_ValueChanged;
      CampoAngoloSmusso.ValueChanged += Angolo_ValueChanged;
      AddHandler(KeyDownEvent, Campo_KeyDown, RoutingStrategies.Tunnel);
      AddHandler(KeyDownEvent, (_, _) => _conAlt = false, RoutingStrategies.Tunnel, handledEventsToo: true);
   }

   private StileLivelloViewModel? ViewModel => DataContext as StileLivelloViewModel;

   public StileLivelloWindow(StileLivelloViewModel vm) : this()
   {
      Riempi(Metodo, vm.Metodi, vm.PerGruppo);
      Riempi(MetodoColore, vm.MetodiEffetto, gruppo: false);
      Riempi(MetodoSfumatura, vm.MetodiEffetto, gruppo: false);
      Riempi(MetodoPattern, vm.MetodiEffetto, gruppo: false);
      Riempi(MetodoTraccia, vm.MetodiEffetto, gruppo: false);
      Riempi(MetodoOmbra, vm.MetodiEffetto, gruppo: false);
      Riempi(MetodoBagliore, vm.MetodiEffetto, gruppo: false);
      Riempi(MetodoFinitura, vm.MetodiEffetto, gruppo: false);
      Riempi(MetodoLuci, vm.MetodiEffetto, gruppo: false);
      Riempi(MetodoOmbre, vm.MetodiEffetto, gruppo: false);

      DataContext = vm;
      vm.PropertyChanged += ViewModel_PropertyChanged;
      Canale.SelectionChanged += (_, _) =>
      {
         if (!_aggiorna)
         {
            vm.CanaleScelto = Canale.SelectedIndex;
         }
      };
      Aggiorna(vm);
      //Come aprendo il pannello per scriverla: l'opacità è già scelta; per la traccia la dimensione, per lo smusso la profondità
      Opened += (_, _) => VaiAlCampo(vm.PaginaTraccia ? CampoDimensione : vm.PaginaColore ? CampoOpacitaColore : vm.PaginaSfumatura ? CampoOpacitaSfumatura : vm.PaginaPattern ? CampoOpacitaPattern : vm.PaginaOmbra ? CampoOpacitaOmbra : vm.PaginaBagliore ? CampoOpacitaBagliore : vm.PaginaFinitura ? CampoOpacitaFinitura : vm.PaginaSmusso ? CampoProfondita : vm.PaginaProfilo ? CampoIntervallo : vm.PaginaTrama ? CampoTrama : CampoOpacita);
   }

   /// <summary>
   /// Vero se si preme OK: le scelte sono nel ViewModel. Non blocca da sola la finestra che la apre: lo fa <see cref="SoloQuadro"/>, che lascia lavorare sul quadro
   /// </summary>
   public Task<bool> Mostra(Window proprietaria)
   {
      TaskCompletionSource<bool> esito = new();
      Closed += (_, _) => esito.TrySetResult(_confermata);
      Show(proprietaria);
      return esito.Task;
   }

   private static void Riempi(ComboBox elenco, IReadOnlyList<MetodoFusione> metodi, bool gruppo)
   {
      foreach (MetodoFusione metodo in metodi)
      {
         ComboBoxItem voce = new() { Content = NomiLivelli.Metodo(metodo), Tag = metodo, MinHeight = 0, Padding = new Thickness(12, 3) };
         voce.Classes.Set("inizioGruppo", NomiLivelli.Separato(metodo, gruppo));
         _ = elenco.Items.Add(voce);
      }
   }

   private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
   {
      if (ViewModel is StileLivelloViewModel vm)
      {
         Aggiorna(vm);
      }
   }

   //I due elenchi con le voci che cambiano: il metodo (anche da Ripristina) e i canali, con il punto accanto a quelli con delle soglie
   private void Aggiorna(StileLivelloViewModel vm)
   {
      _aggiorna = true;
      Metodo.SelectedIndex = vm.Metodi.ToList().IndexOf(vm.Metodo);
      MetodoColore.SelectedIndex = vm.MetodiEffetto.ToList().IndexOf(vm.MetodoColore);
      MetodoSfumatura.SelectedIndex = vm.MetodiEffetto.ToList().IndexOf(vm.MetodoSovrapposta);
      MetodoPattern.SelectedIndex = vm.MetodiEffetto.ToList().IndexOf(vm.MetodoRipetuta);
      MetodoTraccia.SelectedIndex = vm.MetodiEffetto.ToList().IndexOf(vm.MetodoTraccia);
      MetodoOmbra.SelectedIndex = vm.MetodiEffetto.ToList().IndexOf(vm.MetodoOmbra);
      MetodoBagliore.SelectedIndex = vm.MetodiEffetto.ToList().IndexOf(vm.MetodoBagliore);
      MetodoFinitura.SelectedIndex = vm.MetodiEffetto.ToList().IndexOf(vm.MetodoFinitura);
      MetodoLuci.SelectedIndex = vm.MetodiEffetto.ToList().IndexOf(vm.MetodoLuci);
      MetodoOmbre.SelectedIndex = vm.MetodiEffetto.ToList().IndexOf(vm.MetodoOmbre);
      if (Canale.ItemsSource is not IReadOnlyList<string> prima || !prima.SequenceEqual(vm.CanaliSoglie))
      {
         Canale.ItemsSource = vm.CanaliSoglie;
      }

      Canale.SelectedIndex = vm.CanaleScelto;
      _aggiorna = false;
   }

   private void Metodo_SelectionChanged(object? sender, SelectionChangedEventArgs e)
   {
      if (!_aggiorna && ViewModel is StileLivelloViewModel vm && (Metodo.SelectedItem as ComboBoxItem)?.Tag is MetodoFusione metodo)
      {
         vm.Metodo = metodo;
      }
   }

   private void MetodoColore_SelectionChanged(object? sender, SelectionChangedEventArgs e)
   {
      if (!_aggiorna && ViewModel is StileLivelloViewModel vm && (MetodoColore.SelectedItem as ComboBoxItem)?.Tag is MetodoFusione metodo)
      {
         vm.MetodoColore = metodo;
      }
   }

   private void MetodoSfumatura_SelectionChanged(object? sender, SelectionChangedEventArgs e)
   {
      if (!_aggiorna && ViewModel is StileLivelloViewModel vm && (MetodoSfumatura.SelectedItem as ComboBoxItem)?.Tag is MetodoFusione metodo)
      {
         vm.MetodoSovrapposta = metodo;
      }
   }

   private void MetodoPattern_SelectionChanged(object? sender, SelectionChangedEventArgs e)
   {
      if (!_aggiorna && ViewModel is StileLivelloViewModel vm && (MetodoPattern.SelectedItem as ComboBoxItem)?.Tag is MetodoFusione metodo)
      {
         vm.MetodoRipetuta = metodo;
      }
   }

   private void MetodoTraccia_SelectionChanged(object? sender, SelectionChangedEventArgs e)
   {
      if (!_aggiorna && ViewModel is StileLivelloViewModel vm && (MetodoTraccia.SelectedItem as ComboBoxItem)?.Tag is MetodoFusione metodo)
      {
         vm.MetodoTraccia = metodo;
      }
   }

   private void MetodoOmbra_SelectionChanged(object? sender, SelectionChangedEventArgs e)
   {
      if (!_aggiorna && ViewModel is StileLivelloViewModel vm && (MetodoOmbra.SelectedItem as ComboBoxItem)?.Tag is MetodoFusione metodo)
      {
         vm.MetodoOmbra = metodo;
      }
   }

   private void MetodoBagliore_SelectionChanged(object? sender, SelectionChangedEventArgs e)
   {
      if (!_aggiorna && ViewModel is StileLivelloViewModel vm && (MetodoBagliore.SelectedItem as ComboBoxItem)?.Tag is MetodoFusione metodo)
      {
         vm.MetodoBagliore = metodo;
      }
   }

   private void MetodoFinitura_SelectionChanged(object? sender, SelectionChangedEventArgs e)
   {
      if (!_aggiorna && ViewModel is StileLivelloViewModel vm && (MetodoFinitura.SelectedItem as ComboBoxItem)?.Tag is MetodoFusione metodo)
      {
         vm.MetodoFinitura = metodo;
      }
   }

   private void MetodoLuci_SelectionChanged(object? sender, SelectionChangedEventArgs e)
   {
      if (!_aggiorna && ViewModel is StileLivelloViewModel vm && (MetodoLuci.SelectedItem as ComboBoxItem)?.Tag is MetodoFusione metodo)
      {
         vm.MetodoLuci = metodo;
      }
   }

   private void MetodoOmbre_SelectionChanged(object? sender, SelectionChangedEventArgs e)
   {
      if (!_aggiorna && ViewModel is StileLivelloViewModel vm && (MetodoOmbre.SelectedItem as ComboBoxItem)?.Tag is MetodoFusione metodo)
      {
         vm.MetodoOmbre = metodo;
      }
   }

   //Che cosa si può mettere nell'elenco e togliere: le voci spente dicono che cosa c'è già
   private void MenuEffetti_Click(object? sender, RoutedEventArgs e)
   {
      if (ViewModel is not StileLivelloViewModel vm || sender is not Control pulsante)
      {
         return;
      }

      MenuComparsa menu = new() { Placement = PlacementMode.TopEdgeAlignedLeft };
      Voce(Lingua.Istanza.T("stileLivello.elenco.tutti", "Mostra tutti gli effetti"), vm.PuoMostrareTutti, vm.MostraTutti);
      menu.Items.Add(new Separator());
      foreach (TipoEffetto tipo in Enum.GetValues<TipoEffetto>())
      {
         Voce(VoceStile.Nome(tipo), vm.PuoAggiungere(tipo), () => vm.Aggiungi(tipo));
      }

      menu.Items.Add(new Separator());
      Voce(Lingua.Istanza.T("stileLivello.elenco.togliSpenti", "Elimina effetti spenti"), vm.PuoTogliereSpenti, vm.TogliSpenti);
      menu.Items.Add(new Separator());
      Voce(Lingua.Istanza.T("stileLivello.elenco.ripristina", "Ripristina elenco predefinito"), true, vm.RipristinaElenco);
      menu.ShowAt(pulsante);

      void Voce(string testo, bool possibile, Action azione)
      {
         MenuItem voce = new() { Header = testo, IsEnabled = possibile };
         voce.Click += (_, _) => azione();
         menu.Items.Add(voce);
      }
   }

   private void TintaLuci_Click(object? sender, RoutedEventArgs e) => ScegliTinta(ombre: false, Lingua.Istanza.T("effetti.smusso.tintaLuci", "Colore delle luci"));

   private void TintaOmbre_Click(object? sender, RoutedEventArgs e) => ScegliTinta(ombre: true, Lingua.Istanza.T("effetti.smusso.tintaOmbre", "Colore delle ombre"));

   //Il colore si prova mentre lo si sceglie; annullando torna quello di prima
   private async void ScegliTinta(bool ombre, string titolo)
   {
      if (ViewModel is not StileLivelloViewModel vm)
      {
         return;
      }

      Color prima = vm.ColoreSmusso(ombre);
      Color? scelto = await SceltaColoreWindow.Scegli(this, prima, colore => vm.CambiaColoreSmusso(ombre, colore), titolo);
      vm.CambiaColoreSmusso(ombre, scelto ?? prima);
      if (scelto is Color nuovo)
      {
         vm.Ricorda(nuovo);
      }
   }

   private void RipristinaPredefinito_Click(object? sender, RoutedEventArgs e) => ViewModel?.RipristinaPredefinito(originali: _conAlt);

   //Nei campi una freccia cambia di uno, con Shift di dieci (da solo il campo ignora la prima freccia dopo l'apertura)
   internal static void Campo_KeyDown(object? sender, KeyEventArgs e)
   {
      if (e is { Key: Key.Up or Key.Down, KeyModifiers: KeyModifiers.None or KeyModifiers.Shift } && (e.Source as Visual)?.FindAncestorOfType<NumericUpDown>(includeSelf: true) is NumericUpDown campo)
      {
         int passo = e.KeyModifiers == KeyModifiers.Shift ? 10 : 1;
         campo.Value = Math.Clamp((campo.Value ?? campo.Minimum) + (e.Key == Key.Up ? passo : -passo), campo.Minimum, campo.Maximum);
         e.Handled = true;
      }
   }

   //360 e 0 sono lo stesso angolo: finito di scrivere, il campo mostra quello fra -179 e 180
   internal static void Angolo_ValueChanged(object? sender, NumericUpDownValueChangedEventArgs e)
   {
      if (sender is NumericUpDown campo && e.NewValue is decimal valore && LuceGlobale.Giro((int)valore) is int angolo && angolo != valore)
      {
         Avalonia.Threading.Dispatcher.UIThread.Post(() => campo.SetCurrentValue(NumericUpDown.ValueProperty, angolo));
      }
   }

   internal static void VaiAlCampo(NumericUpDown campo)
   {
      if (campo.GetVisualDescendants().OfType<TextBox>().FirstOrDefault() is TextBox testo)
      {
         _ = testo.Focus();
         testo.SelectAll();
      }
   }

   //Le scelte di adesso diventano uno stile dell'elenco, anche se poi si annulla
   private async void NuovoStile_Click(object? sender, RoutedEventArgs e)
   {
      if (ViewModel?.Stili is ElencoStiliViewModel stili && await NuovoStileWindow.Chiedi(this, stili) is StilePronto stile)
      {
         _ = stili.Aggiungi(stile);
         Stili.VaiAllaScelta();
      }
   }

   private void Ok_Click(object? sender, RoutedEventArgs e)
   {
      _confermata = true;
      Close();
   }

   private void Annulla_Click(object? sender, RoutedEventArgs e)
   {
      if (_conAlt)
      {
         ViewModel?.RipristinaCommand.Execute(null);
      }
      else
      {
         Close();
      }
   }
}
