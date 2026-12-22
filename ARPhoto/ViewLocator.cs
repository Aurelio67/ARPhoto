using Avalonia.Controls;
using Avalonia.Controls.Templates;
using ARPhoto.ViewModels.Pannelli;
using ARPhoto.Views.Pannelli;

namespace ARPhoto;

/// <summary>
/// Trova la View di un ViewModel per convenzione: ARPhoto.ViewModels.X.NomeViewModel → ARPhoto.Views.X.NomeView.
/// Vale solo per i ViewModel dell'applicazione: i modelli del Dock (ToolDock, DocumentDock...) hanno i propri template.
/// </summary>
public sealed class ViewLocator : IDataTemplate
{
   private const string _namespaceViewModels = "ARPhoto.ViewModels";

   public Control? Build(object? data)
   {
      if (data is null)
      {
         return null;
      }

      string nomeView = data.GetType().FullName!
         .Replace(".ViewModels.", ".Views.", StringComparison.Ordinal)
         .Replace("ViewModel", "View", StringComparison.Ordinal);

      Type? tipoView = Type.GetType(nomeView);

      //I pannelli senza una View propria usano il segnaposto comune
      if (tipoView is null && data is PannelloViewModel)
      {
         tipoView = typeof(PannelloView);
      }

      return tipoView != null
         ? (Control)Activator.CreateInstance(tipoView)!
         : new TextBlock { Text = $"View non trovata: {nomeView}" };
   }

   public bool Match(object? data) =>
      data is ObservableObject && data.GetType().Namespace?.StartsWith(_namespaceViewModels, StringComparison.Ordinal) == true;
}
