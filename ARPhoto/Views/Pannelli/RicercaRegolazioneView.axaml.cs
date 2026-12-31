using Avalonia.Controls;

namespace ARPhoto.Views.Pannelli;

/// <summary>Ricerca colore nel pannello Proprietà: la tabella, da dove si prende, il dithering e l'ordine dei colori</summary>
public partial class RicercaRegolazioneView : UserControl
{
   public RicercaRegolazioneView()
   {
      InitializeComponent();
      Comuni.Pronti += pulsante => Pronti?.Invoke(pulsante);
   }

   /// <summary>Si è premuto l'elenco delle tabelle: il menu lo apre il pannello</summary>
   public event Action<Control>? Pronti;
}
