using Avalonia.Controls;
using ARPhoto.ViewModels;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Views.Pannelli;

/// <summary>Mappa sfumatura nel pannello Proprietà: i toni di quello che c'è sotto, i colori che prendono, l'elenco delle sfumature e come si passa da un colore all'altro</summary>
public partial class MappaRegolazioneView : UserControl
{
   public MappaRegolazioneView()
   {
      InitializeComponent();
      Elenco.Scelta += () => Apri.Flyout?.Hide();
      Elenco.Finito += () => Apri.Flyout?.ShowAt(Apri);
   }

   private void Elenco_Opening(object? sender, EventArgs e)
   {
      if (DataContext is MappaRegolazioneViewModel vm && vm.Elenco?.Invoke() is ElencoSfumatureViewModel elenco)
      {
         elenco.Scelta += vm.UsaGradiente;
         Elenco.DataContext = elenco;
      }
   }

   private void Elenco_Opened(object? sender, EventArgs e)
   {
      if (DataContext is MappaRegolazioneViewModel vm && Elenco.DataContext is ElencoSfumatureViewModel elenco)
      {
         Elenco.Proprietaria = TopLevel.GetTopLevel(this) as Window;
         Elenco.Attuale = () => vm.Gradiente;
         elenco.Evidenzia(vm.Gradiente);
         Elenco.VaiAllaScelta();
      }
   }
}
