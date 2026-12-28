using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using ARPhoto.Modello;
using SkiaSharp;

namespace ARPhoto.Views;

/// <summary>
/// Uno stile su una forma di esempio, disegnato dallo stesso motore del quadro. Le miniature si preparano una per volta fuori dal thread dell'interfaccia, e ognuna una volta sola:
/// un elenco lungo compare subito e si riempie
/// </summary>
public sealed class MiniaturaStile : Control
{
   public static readonly StyledProperty<StilePronto?> StileProperty = AvaloniaProperty.Register<MiniaturaStile, StilePronto?>(nameof(Stile));

   public static readonly StyledProperty<IBrush?> BordoProperty = AvaloniaProperty.Register<MiniaturaStile, IBrush?>(nameof(Bordo));

   //Il lato del disegno e quello della forma, in pixel: più grande di come si vede, così le ombre e i rilievi restano in proporzione
   private const int Lato = 128;
   private const int LatoForma = 80;

   private static readonly ConditionalWeakTable<StilePronto, Bitmap> _pronte = [];
   private static readonly ConcurrentQueue<(StilePronto Stile, WeakReference<MiniaturaStile> Chi)> _daFare = [];
   private static int _alLavoro;

   static MiniaturaStile() => AffectsRender<MiniaturaStile>(StileProperty, BordoProperty);

   private StilePronto? _chiesta;

   public StilePronto? Stile
   {
      get => GetValue(StileProperty);
      set => SetValue(StileProperty, value);
   }

   public IBrush? Bordo
   {
      get => GetValue(BordoProperty);
      set => SetValue(BordoProperty, value);
   }

   public override void Render(DrawingContext context)
   {
      Rect tutto = new(Bounds.Size), dentro = tutto.Deflate(1);
      if (Stile is StilePronto stile && dentro.Width > 1 && dentro.Height > 1)
      {
         if (_pronte.TryGetValue(stile, out Bitmap? pronta))
         {
            using (context.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.HighQuality }))
            {
               context.DrawImage(pronta, new Rect(pronta.Size), dentro);
            }
         }
         else if (_chiesta != stile)
         {
            _chiesta = stile;
            _daFare.Enqueue((stile, new(this)));
            if (Interlocked.Exchange(ref _alLavoro, 1) == 0)
            {
               _ = Task.Run(Prepara);
            }
         }
      }

      context.DrawRectangle(null, new Pen(Bordo), tutto.Deflate(0.5));
   }

   private static void Prepara()
   {
      do
      {
         while (_daFare.TryDequeue(out (StilePronto Stile, WeakReference<MiniaturaStile> Chi) una))
         {
            if (!una.Chi.TryGetTarget(out MiniaturaStile? chi))
            {
               continue;
            }

            _ = _pronte.GetValue(una.Stile, Disegna);
            Dispatcher.UIThread.Post(chi.InvalidateVisual, DispatcherPriority.Background);
         }

         _ = Interlocked.Exchange(ref _alLavoro, 0);
         //Una arrivata proprio adesso non deve restare in attesa
      }
      while (!_daFare.IsEmpty && Interlocked.Exchange(ref _alLavoro, 1) == 0);
   }

   private static Bitmap Disegna(StilePronto stile)
   {
      using SKBitmap sfondo = StatoDocumento.NuovaBitmap(Lato, Lato), forma = StatoDocumento.NuovaBitmap(Lato, Lato), risultato = StatoDocumento.NuovaBitmap(Lato, Lato);
      Riempi(sfondo, tela => tela.DrawPaint, new(150, 158, 168), new(104, 112, 124));
      SKRect posto = SKRect.Create((Lato - LatoForma) / 2f, (Lato - LatoForma) / 2f, LatoForma, LatoForma);
      Riempi(forma, tela => pennello => tela.DrawRoundRect(posto, 12, 12, pennello), new(214, 218, 224), new(168, 174, 184));
      Livello livello = stile.Su(new Livello("e", forma, Sfondo: false), StilePronto.RisoluzioneBase, unisci: false);
      Fusione.Componi([new Livello("s", sfondo, Sfondo: true), livello], risultato);
      if (stile.Vuoto)
      {
         //Lo stile vuoto toglie: una riga lo distingue da uno che lascia la forma com'è
         using SKCanvas tela = new(risultato);
         using SKPaint pennello = new() { Color = new SKColor(214, 48, 49), StrokeWidth = 6, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round };
         tela.DrawLine(posto.Left, posto.Bottom, posto.Right, posto.Top, pennello);
      }

      return new Bitmap(PixelFormat.Bgra8888, AlphaFormat.Premul, risultato.GetPixels(), new PixelSize(Lato, Lato), new Vector(96, 96), risultato.RowBytes);
   }

   private static void Riempi(SKBitmap immagine, Func<SKCanvas, Action<SKPaint>> disegna, SKColor sopra, SKColor sotto)
   {
      using SKCanvas tela = new(immagine);
      using SKShader sfumatura = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(0, Lato), [sopra, sotto], SKShaderTileMode.Clamp);
      using SKPaint pennello = new() { Shader = sfumatura, IsAntialias = true };
      disegna(tela)(pennello);
   }
}
