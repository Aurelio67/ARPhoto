using Avalonia.Controls;
using ARPhoto.ViewModels;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Views.Pannelli;

/// <summary>Il pattern di un livello di riempimento nel pannello Proprietà: il disegno, come si stende e da dove comincia</summary>
public partial class ProprietaPatternView : UserControl
{
   public ProprietaPatternView()
   {
      InitializeComponent();
      Angolo.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      Scala.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      Elenco.Scelta += () => Apri.Flyout?.Hide();
      Elenco.Finito += () => Apri.Flyout?.ShowAt(Apri);
   }

   /// <summary>Finito di scrivere in un campo: il fuoco va reso al pannello</summary>
   public event EventHandler? Finito;

   private void Elenco_Opening(object? sender, EventArgs e)
   {
      if (DataContext is ProprietaPatternViewModel vm && vm.Elenco?.Invoke() is ElencoPatternViewModel elenco)
      {
         elenco.Scelta += vm.UsaPattern;
         Elenco.DataContext = elenco;
      }
   }

   private void Elenco_Opened(object? sender, EventArgs e)
   {
      if (DataContext is ProprietaPatternViewModel vm && Elenco.DataContext is ElencoPatternViewModel elenco)
      {
         Elenco.Proprietaria = TopLevel.GetTopLevel(this) as Window;
         Elenco.Attuale = () => vm.Pattern;
         elenco.Evidenzia(vm.Pattern);
         Elenco.VaiAllaScelta();
      }
   }
}
