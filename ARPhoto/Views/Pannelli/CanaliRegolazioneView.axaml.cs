using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Views.Pannelli;

/// <summary>Le righe in comune fra livelli tonali, curve ed esposizione: i valori pronti, i canali, se si scelgono, e i tre contagocce</summary>
public partial class CanaliRegolazioneView : UserControl
{
   public CanaliRegolazioneView() => InitializeComponent();

   /// <summary>Si è premuto l'elenco dei valori pronti: il menu lo apre il pannello</summary>
   public event Action<Control>? Pronti;

   private void Pronti_Click(object? sender, RoutedEventArgs e)
   {
      if (sender is Control pulsante)
      {
         Pronti?.Invoke(pulsante);
      }
   }

   private void Contagocce_DoubleTapped(object? sender, TappedEventArgs e)
   {
      if (DataContext is CanaliRegolazioneViewModel vm && (sender as Control)?.DataContext is VoceContagocce voce)
      {
         vm.CambiaDestinazione?.Invoke(voce.Punto);
         e.Handled = true;
      }
   }
}
