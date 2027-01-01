using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.ViewModels;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Views.Pannelli;

/// <summary>Trasformazione OpenColorIO nel pannello Proprietà: la configurazione, il tipo e le sue scelte, con i cursori della correzione CDL</summary>
public partial class OcioRegolazioneView : UserControl
{
   public OcioRegolazioneView()
   {
      InitializeComponent();
      Comuni.Pronti += pulsante => Pronti?.Invoke(pulsante);
      foreach (CampoNumericoView campo in new[] { Pendenza, Somma, Potenza, Saturazione })
      {
         campo.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      }
   }

   /// <summary>Finito di scrivere in un campo: il fuoco va reso al pannello</summary>
   public event EventHandler? Finito;

   /// <summary>Si è premuto l'elenco delle trasformazioni pronte: il menu lo apre il pannello</summary>
   public event Action<Control>? Pronti;

   /// <summary>Si è premuta una scelta: il suo menu lo apre il pannello</summary>
   public event Action<Control, IReadOnlyList<VoceMenu>>? Scelta;

   private void Scelta_Click(object? sender, RoutedEventArgs e)
   {
      if (sender is Control { DataContext: SceltaOcio scelta } pulsante)
      {
         Scelta?.Invoke(pulsante, scelta.Voci);
      }
   }
}
