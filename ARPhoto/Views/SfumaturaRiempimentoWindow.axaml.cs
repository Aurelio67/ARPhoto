using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>La sfumatura di un livello di riempimento: quello che si sceglie è nel ViewModel e si vede già sul quadro, qui si dice solo se vale</summary>
public partial class SfumaturaRiempimentoWindow : Window
{
   private bool _confermata;

   public SfumaturaRiempimentoWindow()
   {
      InitializeComponent();
      AddHandler(KeyDownEvent, StileLivelloWindow.Campo_KeyDown, RoutingStrategies.Tunnel);
   }

   public SfumaturaRiempimentoWindow(SceltaSfumaturaViewModel vm) : this() => DataContext = vm;

   /// <summary>Vero se si preme OK. Come <see cref="SceltaColoreWindow.Mostra"/> lascia lavorare sul quadro</summary>
   public Task<bool> Mostra(Window proprietaria)
   {
      TaskCompletionSource<bool> esito = new();
      Closed += (_, _) => esito.TrySetResult(_confermata);
      SceltaColoreWindow.InAltoADestra(this, proprietaria);
      Show(proprietaria);
      return esito.Task;
   }

   private void Conferma_Click(object? sender, RoutedEventArgs e)
   {
      _confermata = true;
      Close();
   }

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close();
}
