using Avalonia.Controls;

namespace ARPhoto.Views.Pannelli;

/// <summary>Il Miscelatore canale nel pannello Proprietà: miscele pronte, canali e contagocce (<see cref="CanaliRegolazioneView"/>), la casella del monocromatico, le tre parti con il loro totale e la costante</summary>
public partial class MiscelatoreRegolazioneView : UserControl
{
   public MiscelatoreRegolazioneView()
   {
      InitializeComponent();
      Comuni.Pronti += pulsante => Pronti?.Invoke(pulsante);
      foreach (CampoNumericoView campo in new[] { Rosso, Verde, Blu, Costante })
      {
         campo.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      }
   }

   /// <summary>Finito di scrivere in un campo: il fuoco va reso al pannello</summary>
   public event EventHandler? Finito;

   /// <summary>Si è premuto l'elenco dei valori pronti: il menu lo apre il pannello</summary>
   public event Action<Control>? Pronti;
}
