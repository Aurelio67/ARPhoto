using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace ARPhoto.Views.Pannelli;

/// <summary>
/// I puntatori di Alt sul bordo fra due righe del pannello Livelli: la freccia che scende sul livello sotto, per ritagliare,
/// e la stessa freccia sbarrata, per rilasciare. Si disegnano alla scala dello schermo, perché quelli fatti con un'immagine non si ingrandiscono da soli
/// </summary>
internal static class CursoreRitaglio
{
   private const double Lato = 24;

   private static readonly Dictionary<(bool Crea, double Scala), Cursor> _fatti = [];

   public static Cursor Di(bool crea, double scala)
   {
      if (!_fatti.TryGetValue((crea, scala), out Cursor? cursore))
      {
         _fatti[(crea, scala)] = cursore = Disegna(crea, scala);
      }

      return cursore;
   }

   private static Cursor Disegna(bool crea, double scala)
   {
      int pixel = (int)Math.Ceiling(Lato * scala);
      using RenderTargetBitmap immagine = new(new PixelSize(pixel, pixel), new Vector(96 * scala, 96 * scala));
      using (DrawingContext tela = immagine.CreateDrawingContext())
      {
         //Bordo chiaro intorno al segno scuro: si legge su ogni tema e sulle miniature
         foreach ((IBrush colore, double spessore) in new (IBrush, double)[] { (Brushes.White, 4.5), (Brushes.Black, 1.8) })
         {
            Pen penna = new(colore, spessore, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
            tela.DrawGeometry(null, penna, Geometry.Parse("M4,5 H11 V15 M7.5,11.5 L11,15 L14.5,11.5"));
            tela.DrawRectangle(null, penna, new Rect(5, 18.5, 12, 2));
         }

         if (!crea)
         {
            tela.DrawLine(new Pen(Brushes.White, 4.5, lineCap: PenLineCap.Round), new Point(4, 17), new Point(19, 4));
            tela.DrawLine(new Pen(new SolidColorBrush(Color.Parse("#E5384D")), 2.2, lineCap: PenLineCap.Round), new Point(4, 17), new Point(19, 4));
         }
      }

      //Il punto attivo è la punta della freccia
      return new Cursor(immagine, new PixelPoint((int)(11 * scala), (int)(15 * scala)));
   }
}
