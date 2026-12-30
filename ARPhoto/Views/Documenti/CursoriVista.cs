using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Material.Icons;

namespace ARPhoto.Views.Documenti;

/// <summary>
/// Cursori della mano e dello zoom, disegnati dalle icone: nero con il bordo bianco, si vedono su ogni immagine.
/// Si creano una volta sola, alla prima richiesta.
/// </summary>
public static class CursoriVista
{
   private static Cursor? _mano, _manoChiusa, _ingrandisci, _riduci;

   /// <summary>Mano vuota: si può trascinare la vista</summary>
   public static Cursor Mano => _mano ??= Crea(MaterialIconKind.HandBackRightOutline, centro: true);

   /// <summary>Mano piena: la vista si sta spostando</summary>
   public static Cursor ManoChiusa => _manoChiusa ??= Crea(MaterialIconKind.HandBackRight, centro: true);

   public static Cursor Ingrandisci => _ingrandisci ??= Crea(MaterialIconKind.MagnifyPlus, centro: false);

   public static Cursor Riduci => _riduci ??= Crea(MaterialIconKind.MagnifyMinus, centro: false);

   /// <summary>Un puntatore del sistema</summary>
   public static Cursor Di(StandardCursorType tipo) => _sistema.TryGetValue(tipo, out Cursor? pronto) ? pronto : _sistema[tipo] = new Cursor(tipo);

   private static readonly Dictionary<StandardCursorType, Cursor> _sistema = [];

   //32×32 pixel; la lente ha il punto caldo al centro del vetro, la mano al centro
   private static Cursor Crea(MaterialIconKind icona, bool centro)
   {
      try
      {
         const int lato = 32;
         Geometry forma = Geometry.Parse(MaterialIconDataProvider.GetData(icona));
         using RenderTargetBitmap immagine = new(new PixelSize(lato, lato), new Vector(96, 96));
         using (DrawingContext dc = immagine.CreateDrawingContext())
         {
            //Le icone sono disegnate in un quadrato 24×24: si portano a 28 lasciando spazio al bordo
            using (dc.PushTransform(Matrix.CreateScale(28.0 / 24, 28.0 / 24) * Matrix.CreateTranslation(2, 2)))
            {
               dc.DrawGeometry(Brushes.Black, new Pen(Brushes.White, 2.2, lineJoin: PenLineJoin.Round), forma);
               dc.DrawGeometry(Brushes.Black, null, forma);
            }
         }

         //La lente (cerchio in alto a sinistra nell'icona) ha il vetro attorno a (9,9) su 24
         PixelPoint caldo = centro ? new PixelPoint(lato / 2, lato / 2) : new PixelPoint(12, 12);
         return new Cursor(immagine, caldo);
      }
      catch (Exception ex)
      {
         Log.Warning(ex, "Cursore {Icona} non creato", icona);
         return new Cursor(centro ? StandardCursorType.Hand : StandardCursorType.Cross);
      }
   }
}
