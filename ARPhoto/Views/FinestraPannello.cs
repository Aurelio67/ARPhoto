using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Dock.Avalonia.Controls;

namespace ARPhoto.Views;

/// <summary>
/// Finestra di un pannello staccato: appartiene sempre alla finestra principale, così le resta davanti
/// (la libreria Dock con Avalonia 12 non trova il proprietario e la finestra spariva dietro al primo clic sul piano)
/// </summary>
public sealed class FinestraPannello : HostWindow
{
   protected override void OnOpened(EventArgs e)
   {
      base.OnOpened(e);
      if (Owner is null && Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: Window principale } && principale != this)
      {
         Owner = principale;
      }
   }
}
