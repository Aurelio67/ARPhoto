using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using ARPhoto.Modello;

namespace ARPhoto.Views;

/// <summary>Il disegno piccolo di un pattern, sopra gli scacchi della trasparenza: uno piccolo si vede ripetuto, com'è; uno grande si riduce per vederne di più</summary>
public sealed class MiniaturaPattern : Control
{
   public static readonly StyledProperty<Pattern?> PatternProperty = AvaloniaProperty.Register<MiniaturaPattern, Pattern?>(nameof(Pattern));

   public static readonly StyledProperty<IBrush?> BordoProperty = AvaloniaProperty.Register<MiniaturaPattern, IBrush?>(nameof(Bordo));

   //Le miniature di ogni pattern, una per misura
   private static readonly ConditionalWeakTable<Mattonella, Dictionary<PixelSize, Bitmap>> _disegnate = [];

   static MiniaturaPattern() => AffectsRender<MiniaturaPattern>(PatternProperty, BordoProperty);

   public Pattern? Pattern
   {
      get => GetValue(PatternProperty);
      set => SetValue(PatternProperty, value);
   }

   public IBrush? Bordo
   {
      get => GetValue(BordoProperty);
      set => SetValue(BordoProperty, value);
   }

   public override void Render(DrawingContext context)
   {
      Rect tutto = new(Bounds.Size), dentro = tutto.Deflate(1);
      if (Pattern is Pattern pattern && dentro.Width > 1 && dentro.Height > 1)
      {
         if (pattern.ConTrasparenza)
         {
            MiniaturaSfumatura.Scacchi(context, dentro, pattern.Disegno.Chiara);
         }

         double scala = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
         PixelSize misura = new((int)Math.Ceiling(dentro.Width * scala), (int)Math.Ceiling(dentro.Height * scala));
         Dictionary<PixelSize, Bitmap> pronte = _disegnate.GetOrCreateValue(pattern.Disegno);
         if (!pronte.TryGetValue(misura, out Bitmap? immagine))
         {
            pronte[misura] = immagine = Disegna(pattern, misura);
         }

         context.DrawImage(immagine, new Rect(immagine.Size), dentro);
      }

      context.DrawRectangle(null, new Pen(Bordo), tutto.Deflate(0.5));
   }

   private static Bitmap Disegna(Pattern pattern, PixelSize misura)
   {
      //Un disegno grande ci sta quasi tutto, ma non si riduce oltre un quarto: diventerebbe una macchia
      double scala = Math.Clamp(1.25 * Math.Max(misura.Width, misura.Height) / Math.Max(pattern.Larghezza, pattern.Altezza), 0.25, 1);
      StesaPattern stesa = new(new StesuraPattern { Pattern = pattern }, scala);
      uint[] colori = new uint[misura.Width * misura.Height];
      for (int y = 0; y < misura.Height; y++)
      {
         stesa.Riga(0, y, colori.AsSpan(y * misura.Width, misura.Width));
      }

      GCHandle fermi = GCHandle.Alloc(colori, GCHandleType.Pinned);
      try
      {
         return new Bitmap(PixelFormat.Bgra8888, AlphaFormat.Premul, fermi.AddrOfPinnedObject(), misura, new Vector(96, 96), misura.Width * 4);
      }
      finally
      {
         fermi.Free();
      }
   }
}
