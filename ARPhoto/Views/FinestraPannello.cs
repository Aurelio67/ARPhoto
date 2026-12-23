using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Dock.Avalonia.Controls;

namespace ARPhoto.Views;

/// <summary>
/// Finestra di un pannello staccato: appartiene sempre alla finestra principale, così le resta davanti
/// (la libreria Dock con Avalonia 12 non trova il proprietario e la finestra spariva dietro al primo clic sul piano).
/// I suoi tasti valgono come nella finestra principale: scorciatoie, strumenti, numeri dell'opacità e del riempimento, metodi di fusione
/// </summary>
public sealed class FinestraPannello : HostWindow
{
   private bool _ascoltata;

   protected override void OnOpened(EventArgs e)
   {
      base.OnOpened(e);
      if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: Window principale } && principale != this)
      {
         Owner ??= principale;

         //Il tema di Dock non dà il carattere alle finestre staccate: senza, resterebbe quello del sistema
         FontFamily = principale.FontFamily;
         if (!_ascoltata && principale is MainWindow finestra)
         {
            _ascoltata = true;
            finestra.AscoltaTasti(this);
         }
      }
   }
}
