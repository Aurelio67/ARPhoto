using Avalonia.Controls;

namespace ARPhoto.Views.Pannelli;

/// <summary>Colore e vividezza nel pannello Proprietà: i valori pronti, temperatura e tinta con il contagocce del bianco, vividezza, saturazione e il modo precedente</summary>
public partial class ColoreRegolazioneView : UserControl
{
   public ColoreRegolazioneView()
   {
      InitializeComponent();
      Comuni.Pronti += pulsante => Pronti?.Invoke(pulsante);
      foreach (CampoNumericoView campo in new[] { Temperatura, Tinta, Vividezza, Saturazione })
      {
         campo.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      }
   }

   /// <summary>Finito di scrivere in un campo: il fuoco va reso al pannello</summary>
   public event EventHandler? Finito;

   /// <summary>Si è premuto l'elenco dei valori pronti: il menu lo apre il pannello</summary>
   public event Action<Control>? Pronti;
}
