using Avalonia.Controls;

namespace ARPhoto.Views.Pannelli;

/// <summary>Bianco e nero nel pannello Proprietà: valori pronti, un campo con il cursore per ognuno dei sei colori, e la tinta dei grigi</summary>
public partial class BiancoENeroRegolazioneView : UserControl
{
   public BiancoENeroRegolazioneView()
   {
      InitializeComponent();
      Comuni.Pronti += pulsante => Pronti?.Invoke(pulsante);
      foreach (CampoNumericoView campo in new[] { Rossi, Gialli, Verdi, Cianici, Blu, Magenta, Tonalita, Saturazione })
      {
         campo.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      }
   }

   /// <summary>Finito di scrivere in un campo: il fuoco va reso al pannello</summary>
   public event EventHandler? Finito;

   /// <summary>Si è premuto l'elenco dei valori pronti: il menu lo apre il pannello</summary>
   public event Action<Control>? Pronti;
}
