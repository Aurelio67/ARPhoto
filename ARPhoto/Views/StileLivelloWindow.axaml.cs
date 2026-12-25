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

   public StileLivelloWindow()
   {
      InitializeComponent();
      AddHandler(PointerPressedEvent, (_, e) => _conAlt = e.KeyModifiers.HasFlag(KeyModifiers.Alt), RoutingStrategies.Tunnel, handledEventsToo: true);
      AddHandler(KeyDownEvent, Campo_KeyDown, RoutingStrategies.Tunnel);
      AddHandler(KeyDownEvent, (_, _) => _conAlt = false, RoutingStrategies.Tunnel, handledEventsToo: true);
   }

   private StileLivelloViewModel? ViewModel => DataContext as StileLivelloViewModel;

   /// <summary>Vero se si preme OK: le scelte sono in <paramref name="stile"/></summary>
   public static Task<bool> Mostra(Window proprietaria, StileLivelloViewModel stile)
   {
      StileLivelloWindow finestra = new();
      finestra.Prepara(stile);
      return finestra.ShowDialog<bool>(proprietaria);
   }

   private void Prepara(StileLivelloViewModel vm)
   {
      Riempi(Metodo, vm.Metodi, vm.PerGruppo);
      Riempi(MetodoColore, vm.MetodiEffetto, gruppo: false);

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
      //Come aprendo il pannello per scriverla: l'opacità è già scelta
      Opened += (_, _) => VaiAlCampo(vm.PaginaColore ? CampoOpacitaColore : CampoOpacita);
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

   //Il colore si prova mentre lo si sceglie; annullando torna quello di prima
   private async void Tinta_Click(object? sender, RoutedEventArgs e)
   {
      if (ViewModel is not StileLivelloViewModel vm)
      {
         return;
      }

      Color prima = vm.TintaScelta;
      if (await SceltaColoreWindow.Scegli(this, prima, colore => vm.TintaScelta = colore, Lingua.Istanza.T("effetti.tinta.titolo", "Colore della sovrapposizione")) is Color scelto)
      {
         vm.TintaScelta = scelto;
         vm.Ricorda(scelto);
      }
      else
      {
         vm.TintaScelta = prima;
      }
   }

   private void RipristinaPredefinito_Click(object? sender, RoutedEventArgs e) => ViewModel?.RipristinaPredefinito(originali: _conAlt);

   //Nei campi una freccia cambia di uno, con Shift di dieci (da solo il campo ignora la prima freccia dopo l'apertura)
   private void Campo_KeyDown(object? sender, KeyEventArgs e)
   {
      if (e is { Key: Key.Up or Key.Down, KeyModifiers: KeyModifiers.None or KeyModifiers.Shift } && (e.Source as Visual)?.FindAncestorOfType<NumericUpDown>(includeSelf: true) is NumericUpDown campo)
      {
         int passo = e.KeyModifiers == KeyModifiers.Shift ? 10 : 1;
         campo.Value = Math.Clamp((campo.Value ?? campo.Minimum) + (e.Key == Key.Up ? passo : -passo), campo.Minimum, campo.Maximum);
         e.Handled = true;
      }
   }

   private static void VaiAlCampo(NumericUpDown campo)
   {
      if (campo.GetVisualDescendants().OfType<TextBox>().FirstOrDefault() is TextBox testo)
      {
         _ = testo.Focus();
         testo.SelectAll();
      }
   }

   private void Ok_Click(object? sender, RoutedEventArgs e) => Close(true);

   private void Annulla_Click(object? sender, RoutedEventArgs e)
   {
      if (_conAlt)
      {
         ViewModel?.RipristinaCommand.Execute(null);
      }
      else
      {
         Close(false);
      }
   }
}
