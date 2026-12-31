using Avalonia.Controls;

namespace ARPhoto.Views.Pannelli;

/// <summary>Grana nel pannello Proprietà: i valori pronti, i tre cursori e il disegno dei punti</summary>
public partial class GranaRegolazioneView : UserControl
{
   public GranaRegolazioneView()
   {
      InitializeComponent();
      Comuni.Pronti += pulsante => Pronti?.Invoke(pulsante);
      foreach (CampoNumericoView campo in new[] { Quantita, Dimensione, Ruvidita, Disegno })
      {
         campo.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      }
   }

   /// <summary>Finito di scrivere in un campo: il fuoco va reso al pannello</summary>
   public event EventHandler? Finito;

   /// <summary>Si è premuto l'elenco dei valori pronti: il menu lo apre il pannello</summary>
   public event Action<Control>? Pronti;
}
