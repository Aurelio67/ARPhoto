using System.Runtime.InteropServices;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>La miniatura di un livello per il pannello Livelli: il quadro intero o solo la parte che contiene qualcosa</summary>
public static class MiniaturaLivello
{
   /// <summary>Miniatura con il lato lungo di <paramref name="lato"/> pixel, sfondo trasparente</summary>
   public static SKBitmap Crea(Livello livello, int lato, bool soloContenuto)
   {
      SKBitmap pixel = livello.Pixel;
      SKRectI parte = new(0, 0, pixel.Width, pixel.Height);
      if (soloContenuto && Contenuto(pixel) is { IsEmpty: false } contenuto)
      {
         parte = contenuto;
      }

      double scala = Math.Min(1, (double)lato / Math.Max(parte.Width, parte.Height));
      int w = Math.Max(1, (int)Math.Round(parte.Width * scala));
      int h = Math.Max(1, (int)Math.Round(parte.Height * scala));
      SKBitmap miniatura = StatoDocumento.NuovaBitmap(w, h);
      using SKCanvas tela = new(miniatura);
      tela.Clear(SKColors.Transparent);

      //L'immagine legge direttamente i pixel del livello, senza copiarli
      using SKPixmap mappa = pixel.PeekPixels();
      using SKImage immagine = SKImage.FromPixels(mappa);
      tela.DrawImage(immagine, SKRect.Create(parte.Left, parte.Top, parte.Width, parte.Height), SKRect.Create(w, h),
         new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
      return miniatura;
   }

   /// <summary>Miniatura della maschera, in grigio come si vede, sempre del quadro intero</summary>
   public static SKBitmap Crea(MascheraLivello maschera, int lato)
   {
      SKBitmap pixel = maschera.Visti;
      double scala = Math.Min(1, (double)lato / Math.Max(pixel.Width, pixel.Height));
      int w = Math.Max(1, (int)Math.Round(pixel.Width * scala));
      int h = Math.Max(1, (int)Math.Round(pixel.Height * scala));
      SKBitmap miniatura = StatoDocumento.NuovaBitmap(w, h);
      using SKCanvas tela = new(miniatura);
      //Il bianco copre quanto dice la maschera: sotto c'è il grigio che la densità dà al nero
      byte nero = maschera.Densi?[0] ?? 0;
      tela.Clear(new SKColor(nero, nero, nero));
      using SKPixmap mappa = pixel.PeekPixels();
      using SKImage immagine = SKImage.FromPixels(mappa);
      //Di una bitmap di soli alfa si disegna il colore del pennello
      using SKPaint bianco = new() { Color = SKColors.White };
      tela.DrawImage(immagine, SKRect.Create(pixel.Width, pixel.Height), SKRect.Create(w, h), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear), bianco);
      return miniatura;
   }

   /// <summary>Non c'è nemmeno un pixel: appena se ne trova uno si smette di cercare</summary>
   public static bool Vuota(SKBitmap pixel)
   {
      ReadOnlySpan<uint> tutti = MemoryMarshal.Cast<byte, uint>(pixel.GetPixelSpan());
      for (int y = 0; y < pixel.Height; y++)
      {
         if (tutti.Slice(y * (pixel.RowBytes / 4), pixel.Width).ContainsAnyExcept(0u))
         {
            return false;
         }
      }

      return true;
   }

   /// <summary>Il rettangolo più piccolo che contiene tutti i pixel non trasparenti (vuoto se il livello è vuoto)</summary>
   public static SKRectI Contenuto(SKBitmap pixel)
   {
      ReadOnlySpan<uint> tutti = MemoryMarshal.Cast<byte, uint>(pixel.GetPixelSpan());
      int passo = pixel.RowBytes / 4, larghezza = pixel.Width;
      int sinistra = larghezza, destra = -1, alto = -1, basso = -1;
      for (int y = 0; y < pixel.Height; y++)
      {
         //Con l'alfa premoltiplicato un pixel trasparente vale 0
         ReadOnlySpan<uint> riga = tutti.Slice(y * passo, larghezza);
         int primo = riga.IndexOfAnyExcept(0u);
         if (primo < 0)
         {
            continue;
         }

         alto = alto < 0 ? y : alto;
         basso = y;
         sinistra = Math.Min(sinistra, primo);
         destra = Math.Max(destra, riga.LastIndexOfAnyExcept(0u));
      }

      return alto < 0 ? SKRectI.Empty : new SKRectI(sinistra, alto, destra + 1, basso + 1);
   }
}
