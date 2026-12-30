using Avalonia.Controls;

namespace ARPhoto.Views.Pannelli;

/// <summary>Bilanciamento colore nel pannello Proprietà: valori pronti e contagocce (<see cref="CanaliRegolazioneView"/>), le tre fasce di toni, i tre campi con il cursore e la casella della luminosità</summary>
public partial class BilanciamentoRegolazioneView : UserControl
{
   public BilanciamentoRegolazioneView()
   {
      InitializeComponent();
      Comuni.Pronti += pulsante => Pronti?.Invoke(pulsante);
      foreach (CampoNumericoView campo in new[] { Rosso, Verde, Blu })
      {
         campo.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      }
   }

   /// <summary>Finito di scrivere in un campo: il fuoco va reso al pannello</summary>
   public event EventHandler? Finito;

   /// <summary>Si è premuto l'elenco dei valori pronti: il menu lo apre il pannello</summary>
   public event Action<Control>? Pronti;
}
