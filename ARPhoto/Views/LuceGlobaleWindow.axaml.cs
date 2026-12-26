using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>Luce globale: angolo e altezza della luce di tutto il documento, visti subito sul quadro</summary>
public partial class LuceGlobaleWindow : Window
{
   public LuceGlobaleWindow()
   {
      InitializeComponent();
      CampoAngolo.ValueChanged += StileLivelloWindow.Angolo_ValueChanged;
      AddHandler(KeyDownEvent, StileLivelloWindow.Campo_KeyDown, RoutingStrategies.Tunnel);
      Opened += (_, _) => StileLivelloWindow.VaiAlCampo(CampoAngolo);
   }

   /// <summary>Vero se si preme OK: la luce scelta è in <paramref name="luce"/></summary>
   public static Task<bool> Mostra(Window proprietaria, LuceGlobaleViewModel luce) => new LuceGlobaleWindow { DataContext = luce }.ShowDialog<bool>(proprietaria);

   private void Ok_Click(object? sender, RoutedEventArgs e) => Close(true);

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close(false);
}
