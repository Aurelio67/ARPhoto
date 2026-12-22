using System.Runtime.InteropServices;
using ARPhoto.Modello;
using ImageMagick;
using SkiaSharp;

namespace ARPhoto.Servizi.Salvataggio;

/// <summary>
/// Il documento composto una volta sola per un salvataggio: pixel RGBA non premoltiplicati (come li vogliono i formati),
/// risoluzione e se ci sono parti trasparenti. Le opzioni, il peso stimato e la scrittura lavorano tutti su questa copia.
/// </summary>
public sealed class ImmagineDaSalvare
{
   private ImmagineDaSalvare(Documento documento, byte[] rgba, bool trasparente)
   {
      Documento = documento;
      Larghezza = documento.Larghezza;
      Altezza = documento.Altezza;
      Ppi = documento.Risoluzione > 0 ? documento.Risoluzione : 72;
      Rgba = rgba;
      Trasparente = trasparente;
   }

   /// <summary>Il documento da cui viene (i formati a livelli leggono i livelli)</summary>
   public Documento Documento { get; }

   public int Larghezza { get; }

   public int Altezza { get; }

   /// <summary>Pixel per pollice</summary>
   public double Ppi { get; }

   /// <summary>4 byte per pixel, R G B A, alfa non premoltiplicato, righe dall'alto</summary>
   public byte[] Rgba { get; }

   /// <summary>Almeno un pixel non è del tutto coprente</summary>
   public bool Trasparente { get; }

   public int Pixel => Larghezza * Altezza;

   /// <summary>Unisce i livelli visibili. Lavoro lungo: fuori dal thread dell'interfaccia.</summary>
   public static ImmagineDaSalvare Da(Documento documento)
   {
      SKImageInfo info = new(documento.Larghezza, documento.Altezza, SKColorType.Rgba8888, SKAlphaType.Unpremul);
      using SKBitmap composta = new(new SKImageInfo(documento.Larghezza, documento.Altezza, SKColorType.Bgra8888, SKAlphaType.Premul));
      documento.ComponiSu(composta);
      using SKBitmap diritta = new(info);
      using (SKPixmap origine = composta.PeekPixels())
      using (SKPixmap destinazione = diritta.PeekPixels())
      {
         if (!origine.ReadPixels(destinazione))
         {
            throw new InvalidOperationException("ReadPixels");
         }
      }

      byte[] rgba = new byte[info.BytesSize];
      Marshal.Copy(diritta.GetPixels(), rgba, 0, rgba.Length);

      bool trasparente = false;
      for (int i = 3; i < rgba.Length; i += 4)
      {
         if (rgba[i] != 255)
         {
            trasparente = true;
            break;
         }
      }

      return new ImmagineDaSalvare(documento, rgba, trasparente);
   }

   /// <summary>RGB (3 byte per pixel) con le parti trasparenti fuse sul colore di fondo</summary>
   public byte[] Rgb(SKColor fondo)
   {
      byte[] rgb = new byte[Pixel * 3];
      for (int i = 0, j = 0; i < Rgba.Length; i += 4, j += 3)
      {
         int a = Rgba[i + 3];
         if (a == 255)
         {
            rgb[j] = Rgba[i];
            rgb[j + 1] = Rgba[i + 1];
            rgb[j + 2] = Rgba[i + 2];
         }
         else
         {
            rgb[j] = Fondi(Rgba[i], fondo.Red, a);
            rgb[j + 1] = Fondi(Rgba[i + 1], fondo.Green, a);
            rgb[j + 2] = Fondi(Rgba[i + 2], fondo.Blue, a);
         }
      }

      return rgb;
   }

   /// <summary>RGBA con alfa, oppure, se non si tiene la trasparenza, del tutto coprente sul colore di fondo</summary>
   public byte[] Rgba4(bool tieniAlfa, SKColor fondo)
   {
      if (tieniAlfa)
      {
         return Rgba;
      }

      byte[] rgb = Rgb(fondo);
      byte[] rgba = new byte[Pixel * 4];
      for (int i = 0, j = 0; j < rgb.Length; i += 4, j += 3)
      {
         rgba[i] = rgb[j];
         rgba[i + 1] = rgb[j + 1];
         rgba[i + 2] = rgb[j + 2];
         rgba[i + 3] = 255;
      }

      return rgba;
   }

   /// <summary>L'immagine per Magick.NET, con la risoluzione; senza alfa le parti trasparenti vanno sul fondo</summary>
   public MagickImage Magick(bool alfa, SKColor fondo)
   {
      MagickImage immagine = new();
      if (alfa)
      {
         immagine.ReadPixels(Rgba, new PixelReadSettings((uint)Larghezza, (uint)Altezza, StorageType.Char, PixelMapping.RGBA));
      }
      else
      {
         immagine.ReadPixels(Rgb(fondo), new PixelReadSettings((uint)Larghezza, (uint)Altezza, StorageType.Char, PixelMapping.RGB));
         immagine.Alpha(AlphaAction.Off);
      }

      immagine.Density = new Density(Ppi, Ppi, DensityUnit.PixelsPerInch);
      return immagine;
   }

   /// <summary>Un'immagine a scala ridotta (anteprime, miniature): lato lungo al più <paramref name="lato"/> pixel</summary>
   public (int Larghezza, int Altezza, byte[] Rgb) Ridotta(int lato, SKColor fondo)
   {
      double scala = Math.Min(1, lato / (double)Math.Max(Larghezza, Altezza));
      int l = Math.Max(1, (int)Math.Round(Larghezza * scala));
      int a = Math.Max(1, (int)Math.Round(Altezza * scala));
      return (l, a, Riduci(Rgb(fondo), Larghezza, Altezza, l, a));
   }

   /// <summary>Ridimensiona pixel RGB (media dei pixel che cadono in ogni pixel nuovo quando si riduce)</summary>
   public static byte[] Riduci(byte[] rgb, int larghezza, int altezza, int nuovaLarghezza, int nuovaAltezza)
   {
      if (nuovaLarghezza == larghezza && nuovaAltezza == altezza)
      {
         return rgb;
      }

      byte[] rgba = new byte[larghezza * altezza * 4];
      for (int i = 0, j = 0; j < rgb.Length; i += 4, j += 3)
      {
         rgba[i] = rgb[j];
         rgba[i + 1] = rgb[j + 1];
         rgba[i + 2] = rgb[j + 2];
         rgba[i + 3] = 255;
      }

      SKImageInfo origine = new(larghezza, altezza, SKColorType.Rgba8888, SKAlphaType.Opaque);
      SKImageInfo destinazione = new(nuovaLarghezza, nuovaAltezza, SKColorType.Rgba8888, SKAlphaType.Opaque);
      using SKBitmap da = new(origine);
      using SKBitmap a = new(destinazione);
      Marshal.Copy(rgba, 0, da.GetPixels(), rgba.Length);
      using (SKPixmap sorgente = da.PeekPixels())
      using (SKPixmap dest = a.PeekPixels())
      {
         _ = sorgente.ScalePixels(dest, new SKSamplingOptions(SKCubicResampler.Mitchell));
      }

      byte[] risultato = new byte[nuovaLarghezza * nuovaAltezza * 3];
      byte[] pixel = new byte[nuovaLarghezza * nuovaAltezza * 4];
      Marshal.Copy(a.GetPixels(), pixel, 0, pixel.Length);
      for (int i = 0, j = 0; j < risultato.Length; i += 4, j += 3)
      {
         risultato[j] = pixel[i];
         risultato[j + 1] = pixel[i + 1];
         risultato[j + 2] = pixel[i + 2];
      }

      return risultato;
   }

   private static byte Fondi(byte colore, byte fondo, int alfa) => (byte)((colore * alfa + fondo * (255 - alfa) + 127) / 255);
}
