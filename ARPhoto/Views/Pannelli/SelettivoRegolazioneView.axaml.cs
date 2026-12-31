using Avalonia.Controls;

namespace ARPhoto.Views.Pannelli;

/// <summary>Colore selettivo nel pannello Proprietà: valori pronti, un cerchio per ogni gruppo di colori, i quattro inchiostri e il metodo</summary>
public partial class SelettivoRegolazioneView : UserControl
{
   public SelettivoRegolazioneView()
   {
      InitializeComponent();
      Comuni.Pronti += pulsante => Pronti?.Invoke(pulsante);
      foreach (CampoNumericoView campo in new[] { Ciano, Magenta, Giallo, Nero })
      {
         campo.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      }
   }

   /// <summary>Finito di scrivere in un campo: il fuoco va reso al pannello</summary>
   public event EventHandler? Finito;

   /// <summary>Si è premuto l'elenco dei valori pronti: il menu lo apre il pannello</summary>
   public event Action<Control>? Pronti;
}
