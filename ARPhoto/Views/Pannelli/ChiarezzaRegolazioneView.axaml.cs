using Avalonia.Controls;

namespace ARPhoto.Views.Pannelli;

/// <summary>Chiarezza e rimozione foschia nel pannello Proprietà: i valori pronti e i due cursori</summary>
public partial class ChiarezzaRegolazioneView : UserControl
{
   public ChiarezzaRegolazioneView()
   {
      InitializeComponent();
      Comuni.Pronti += pulsante => Pronti?.Invoke(pulsante);
      Chiarezza.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      Foschia.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
   }

   /// <summary>Finito di scrivere in un campo: il fuoco va reso al pannello</summary>
   public event EventHandler? Finito;

   /// <summary>Si è premuto l'elenco dei valori pronti: il menu lo apre il pannello</summary>
   public event Action<Control>? Pronti;
}
