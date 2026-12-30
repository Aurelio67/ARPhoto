using Avalonia.Controls;

namespace ARPhoto.Views.Pannelli;

/// <summary>Le curve nel pannello Proprietà: valori pronti, canali e contagocce (<see cref="CanaliRegolazioneView"/>), gli strumenti, il grafico (<see cref="GraficoCurve"/>) e i valori del punto scelto</summary>
public partial class CurveRegolazioneView : UserControl
{
   public CurveRegolazioneView()
   {
      InitializeComponent();
      Canali.Pronti += pulsante => Pronti?.Invoke(pulsante);
      //Scritto un valore si torna al grafico: le frecce e gli altri tasti valgono per il punto
      Ingresso.Finito += (_, _) => _ = Grafico.Focus();
      Uscita.Finito += (_, _) => _ = Grafico.Focus();
   }

   /// <summary>Si è premuto l'elenco dei valori pronti: il menu lo apre il pannello</summary>
   public event Action<Control>? Pronti;
}
