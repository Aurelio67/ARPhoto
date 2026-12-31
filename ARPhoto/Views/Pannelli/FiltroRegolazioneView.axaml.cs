using Avalonia.Controls;

namespace ARPhoto.Views.Pannelli;

/// <summary>Il filtro fotografico nel pannello Proprietà: i filtri pronti, il contagocce che toglie una dominante, il colore, la densità e se la luminosità resta</summary>
public partial class FiltroRegolazioneView : UserControl
{
   public FiltroRegolazioneView()
   {
      InitializeComponent();
      Comuni.Pronti += pulsante => Pronti?.Invoke(pulsante);
      Densita.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
   }

   /// <summary>Finito di scrivere in un campo: il fuoco va reso al pannello</summary>
   public event EventHandler? Finito;

   /// <summary>Si è premuto l'elenco dei filtri pronti: il menu lo apre il pannello</summary>
   public event Action<Control>? Pronti;
}
