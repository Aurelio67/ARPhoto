using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using ARPhoto.Enums;
using ARPhoto.Modello;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>Modifica una sfumatura: si parte da una dell'elenco, si spostano e si colorano i punti, e l'effetto si vede cambiare sul quadro</summary>
public partial class ModificaSfumaturaWindow : Window
{
   public ModificaSfumaturaWindow()
   {
      InitializeComponent();
      AddHandler(KeyDownEvent, StileLivelloWindow.Campo_KeyDown, RoutingStrategies.Tunnel);
      Barra.RichiestaColore += () => _ = ScegliColore();
      Elenco.Proprietaria = this;
      Opened += (_, _) => Barra.Focus();
   }

   private ModificaSfumaturaViewModel? ViewModel => DataContext as ModificaSfumaturaViewModel;

   /// <summary>La sfumatura confermata, o null se si annulla: allora chi ha chiesto di provarla rimette quella di prima</summary>
   public static async Task<Gradiente?> Mostra(Window proprietaria, Gradiente iniziale, MetodoSfumatura metodo, ElencoSfumatureViewModel elenco, Action<Gradiente>? prova = null)
   {
      ModificaSfumaturaViewModel vm = new(iniziale, metodo, elenco, prova);
      ModificaSfumaturaWindow finestra = new() { DataContext = vm };
      finestra.Elenco.Attuale = () => vm.Gradiente;
      bool confermata = await finestra.ShowDialog<bool>(proprietaria);
      vm.Chiudi();
      return confermata ? vm.Gradiente : null;
   }

   private void Colore_Click(object? sender, RoutedEventArgs e) => _ = ScegliColore();

   //Il colore si prova mentre lo si sceglie; annullando torna quello di prima
   private async Task ScegliColore()
   {
      if (ViewModel is { HaColore: true } vm)
      {
         Color prima = vm.Colore;
         vm.Colore = await SceltaColoreWindow.Scegli(this, prima, colore => vm.Colore = colore, Localizzazione.Lingua.Istanza.T("sfumature.colore.titolo", "Colore del punto")) ?? prima;
      }
   }

   private async void Carica_Click(object? sender, RoutedEventArgs e)
   {
      if (await ElencoSfumatureView.Leggi(this) is ({ } lette, string nome) && ViewModel is ModificaSfumaturaViewModel vm)
      {
         vm.Elenco.AggiungiGruppo(lette, nome);
         vm.Usa(ElencoSfumatureViewModel.ConAttuali(lette[0]));
         Elenco.VaiAllaScelta();
      }
   }

   private async void Salva_Click(object? sender, RoutedEventArgs e)
   {
      if (ViewModel is ModificaSfumaturaViewModel vm)
      {
         string nome = string.IsNullOrWhiteSpace(vm.Nome) ? VoceSfumatura.NomeDi(vm.Gradiente) : vm.Nome.Trim();
         await ElencoSfumatureView.Scrivi(this, [vm.Gradiente.Con(nome)], nome);
      }
   }

   private void Ok_Click(object? sender, RoutedEventArgs e) => Close(true);

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close(false);
}
