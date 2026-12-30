using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Views.Pannelli;

/// <summary>I livelli tonali nel pannello Proprietà: i valori pronti, i canali, i contagocce, l'istogramma con le maniglie (<see cref="BarraToni"/>) e i campi</summary>
public partial class ToniRegolazioneView : UserControl
{
   public ToniRegolazioneView()
   {
      InitializeComponent();
      foreach (CampoNumericoView campo in new[] { Nero, Gamma, Bianco, UscitaNero, UscitaBianco })
      {
         campo.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      }
   }

   /// <summary>Finito di scrivere in un campo: il fuoco va reso al pannello</summary>
   public event EventHandler? Finito;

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
      if (DataContext is ToniRegolazioneViewModel vm && (sender as Control)?.DataContext is VoceContagocce voce)
      {
         vm.CambiaDestinazione?.Invoke(voce.Punto);
         e.Handled = true;
      }
   }
}
