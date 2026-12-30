using Avalonia.Controls;
using Avalonia.Input;
using ARPhoto.Enums;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Views.Pannelli;

/// <summary>
/// Tonalità/saturazione nel pannello Proprietà: valori pronti, fasce di tinte, i tre campi con il cursore, i contagocce e la barra dei limiti (<see cref="BarraTinte"/>).
/// Doppio clic su una fascia: il colore da cui parte; tasto destro: che cosa deve diventare
/// </summary>
public partial class TonalitaRegolazioneView : UserControl
{
   public TonalitaRegolazioneView()
   {
      InitializeComponent();
      Comuni.Pronti += pulsante => Pronti?.Invoke(pulsante);
      foreach (CampoNumericoView campo in new[] { Tonalita, Saturazione, Luminosita })
      {
         campo.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      }
   }

   /// <summary>Finito di scrivere in un campo: il fuoco va reso al pannello</summary>
   public event EventHandler? Finito;

   /// <summary>Si è premuto l'elenco dei valori pronti: il menu lo apre il pannello</summary>
   public event Action<Control>? Pronti;

   private void Fascia_DoubleTapped(object? sender, TappedEventArgs e)
   {
      if (Fascia(sender) is FasciaTinte fascia)
      {
         _ = (DataContext as TonalitaRegolazioneViewModel)?.ScegliPrima(fascia);
         e.Handled = true;
      }
   }

   private void Fascia_PointerReleased(object? sender, PointerReleasedEventArgs e)
   {
      if (e.InitialPressMouseButton == MouseButton.Right && Fascia(sender) is FasciaTinte fascia)
      {
         _ = (DataContext as TonalitaRegolazioneViewModel)?.ScegliDopo(fascia);
         e.Handled = true;
      }
   }

   //Tutte le tinte insieme non hanno un colore da cui partire
   private static FasciaTinte? Fascia(object? pulsante) => (pulsante as Control)?.DataContext is VoceFascia { Fascia: not FasciaTinte.Tutte } voce ? voce.Fascia : null;
}
