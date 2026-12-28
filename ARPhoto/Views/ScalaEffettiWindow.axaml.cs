using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>Scala effetti: la percentuale per le misure degli effetti, vista subito sul quadro</summary>
public partial class ScalaEffettiWindow : Window
{
   public ScalaEffettiWindow()
   {
      InitializeComponent();
      AddHandler(KeyDownEvent, StileLivelloWindow.Campo_KeyDown, RoutingStrategies.Tunnel);
      Opened += (_, _) => StileLivelloWindow.VaiAlCampo(CampoScala);
   }

   /// <summary>Vero se si preme OK: la percentuale scelta è in <paramref name="scala"/></summary>
   public static Task<bool> Mostra(Window proprietaria, ScalaEffettiViewModel scala) => new ScalaEffettiWindow { DataContext = scala }.ShowDialog<bool>(proprietaria);

   private void Ok_Click(object? sender, RoutedEventArgs e) => Close(true);

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close(false);
}
