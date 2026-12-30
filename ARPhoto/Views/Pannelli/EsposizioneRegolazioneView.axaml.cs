using Avalonia.Controls;

namespace ARPhoto.Views.Pannelli;

/// <summary>L'esposizione nel pannello Proprietà: valori pronti e contagocce (<see cref="CanaliRegolazioneView"/>) e i tre campi con il cursore</summary>
public partial class EsposizioneRegolazioneView : UserControl
{
   public EsposizioneRegolazioneView()
   {
      InitializeComponent();
      Comuni.Pronti += pulsante => Pronti?.Invoke(pulsante);
      foreach (CampoNumericoView campo in new[] { Esposizione, Spostamento, Gamma })
      {
         campo.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      }
   }

   /// <summary>Finito di scrivere in un campo: il fuoco va reso al pannello</summary>
   public event EventHandler? Finito;

   /// <summary>Si è premuto l'elenco dei valori pronti: il menu lo apre il pannello</summary>
   public event Action<Control>? Pronti;
}
