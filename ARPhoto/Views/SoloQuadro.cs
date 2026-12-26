using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using ARPhoto.ViewModels;
using ARPhoto.ViewModels.Documenti;
using ARPhoto.Views.Documenti;

namespace ARPhoto.Views;

/// <summary>
/// Mentre la finestra Stile livello è aperta il resto del programma non risponde, come con ogni altra finestra di scelte, tranne il quadro: lì si trascinano l'ombra, la sfumatura e il pattern,
/// e rotellina e tasto centrale spostano la vista. Un velo trasparente sopra ogni finestra riceve il mouse al posto dei controlli; un clic altrove riporta davanti la finestra dello stile
/// </summary>
internal sealed class SoloQuadro : IDisposable
{
   private readonly StileLivelloWindow _stile;
   private readonly StileLivelloViewModel _scelte;
   private readonly DocumentoViewModel _documento;
   private readonly List<(Window Finestra, OverlayLayer Piano, Border Velo)> _veli = [];
   private DocumentoView? _vista;
   private bool _effetto;
   private Point _da;

   public SoloQuadro(Window principale, StileLivelloWindow stile, StileLivelloViewModel scelte, DocumentoViewModel documento)
   {
      _stile = stile;
      _scelte = scelte;
      _documento = documento;
      foreach (Window finestra in principale.OwnedWindows.Where(f => f != stile).Prepend(principale))
      {
         if (OverlayLayer.GetOverlayLayer(finestra) is OverlayLayer piano)
         {
            Border velo = new() { Background = Brushes.Transparent, Width = piano.Bounds.Width, Height = piano.Bounds.Height };
            piano.Children.Add(velo);
            piano.SizeChanged += Piano_SizeChanged;
            velo.PointerPressed += Velo_PointerPressed;
            velo.PointerMoved += Velo_PointerMoved;
            velo.PointerReleased += Velo_PointerReleased;
            velo.PointerCaptureLost += (_, _) => _vista = null;
            velo.PointerWheelChanged += (_, e) => Vista(e)?.Rotellina(e);
            _veli.Add((finestra, piano, velo));
         }
      }
   }

   /// <summary>Davanti torna la finestra dello stile, o quella che ha aperto lei</summary>
   public void TornaAlloStile() => (_stile.OwnedWindows.LastOrDefault() ?? _stile).Activate();

   public void Dispose()
   {
      foreach ((_, OverlayLayer piano, Border velo) in _veli)
      {
         piano.SizeChanged -= Piano_SizeChanged;
         _ = piano.Children.Remove(velo);
      }
   }

   private void Piano_SizeChanged(object? sender, SizeChangedEventArgs e)
   {
      if (_veli.Find(v => v.Piano == sender) is { Velo: Border velo })
      {
         (velo.Width, velo.Height) = (e.NewSize.Width, e.NewSize.Height);
      }
   }

   //Il quadro sotto il puntatore: lo stesso documento può stare in due viste, vale quella che si vede sopra
   private DocumentoView? Vista(PointerEventArgs e) => _stile.OwnedWindows.Count == 0 && TopLevel.GetTopLevel(e.Source as Visual) is Visual radice
      ? radice.GetVisualDescendants().OfType<DocumentoView>()
         .LastOrDefault(v => v.DataContext == _documento && v.IsEffectivelyVisible && new Rect(v.Tavolo.Bounds.Size).Contains(e.GetPosition(v.Tavolo)))
      : null;

   private void Velo_PointerPressed(object? sender, PointerPressedEventArgs e)
   {
      e.Handled = true;
      PointerPointProperties tasti = e.GetCurrentPoint(null).Properties;
      if (Vista(e) is not DocumentoView vista || !(tasti.IsMiddleButtonPressed || (tasti.IsLeftButtonPressed && _scelte.InizioTrascinamento())))
      {
         TornaAlloStile();
         return;
      }

      _vista = vista;
      _effetto = !tasti.IsMiddleButtonPressed;
      _da = e.GetPosition(vista.Tavolo);
      e.Pointer.Capture(sender as Border);
   }

   private void Velo_PointerMoved(object? sender, PointerEventArgs e)
   {
      if (_vista is null)
      {
         ((Border)sender!).Cursor = _scelte.Trascinabile && Vista(e) is not null ? new Cursor(StandardCursorType.SizeAll) : Cursor.Default;
         return;
      }

      Point punto = e.GetPosition(_vista.Tavolo);
      if (_effetto)
      {
         _scelte.Trascina((punto.X - _da.X) / _documento.Fattore, (punto.Y - _da.Y) / _documento.Fattore);
         return;
      }

      _documento.SpostaVista(punto.X - _da.X, punto.Y - _da.Y);
      _da = punto;
   }

   private void Velo_PointerReleased(object? sender, PointerReleasedEventArgs e)
   {
      e.Pointer.Capture(null);
      _vista = null;
      TornaAlloStile();
   }
}
