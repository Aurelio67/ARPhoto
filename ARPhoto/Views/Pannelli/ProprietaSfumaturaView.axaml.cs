using Avalonia.Controls;
using ARPhoto.ViewModels;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Views.Pannelli;

/// <summary>La sfumatura di un livello di riempimento nel pannello Proprietà: i colori, come si stende e i comandi per rimetterla al suo posto</summary>
public partial class ProprietaSfumaturaView : UserControl
{
   public ProprietaSfumaturaView()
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
      if (DataContext is ProprietaSfumaturaViewModel vm && vm.Elenco?.Invoke() is ElencoSfumatureViewModel elenco)
      {
         elenco.Scelta += vm.UsaGradiente;
         Elenco.DataContext = elenco;
      }
   }

   private void Elenco_Opened(object? sender, EventArgs e)
   {
      if (DataContext is ProprietaSfumaturaViewModel vm && Elenco.DataContext is ElencoSfumatureViewModel elenco)
      {
         Elenco.Proprietaria = TopLevel.GetTopLevel(this) as Window;
         Elenco.Attuale = () => vm.Gradiente;
         elenco.Evidenzia(vm.Gradiente);
         Elenco.VaiAllaScelta();
      }
   }
}
