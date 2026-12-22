using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using MetadataExtractor;
using MetadataExtractor.Formats.Bmp;
using MetadataExtractor.Formats.Exif;
using MetadataExtractor.Formats.Jfif;
using MetadataExtractor.Formats.Png;
using SkiaSharp;
using Directory = MetadataExtractor.Directory;

namespace ARPhoto.Servizi;

/// <summary>Un formato di immagine che si sa aprire, con le sue estensioni (per il filtro della finestra Apri)</summary>
public sealed record FormatoImmagine(string Nome, IReadOnlyList<string> Estensioni);

/// <summary>Il file non si può aprire: il messaggio dice perché, già tradotto</summary>
public sealed class ImmagineNonLeggibileException(string messaggio, Exception? causa = null) : Exception(messaggio, causa);

/// <summary>
/// Legge un file immagine e ne fa un Documento (File › Apri…, trascinamento dei file sulla finestra).
/// Decodifica con Skia, raddrizza la foto secondo l'orientamento EXIF e legge la risoluzione dal file.
/// </summary>
public static class LetturaImmagini
{
   /// <summary>Lato massimo di un documento, in pixel</summary>
   public const int LatoMassimo = 300_000;

   /// <summary>Risoluzione quando il file non la indica</summary>
   public const double RisoluzionePredefinita = 72;

   /// <summary>Formati che Skia sa decodificare</summary>
   public static IReadOnlyList<FormatoImmagine> Formati { get; } =
   [
      new("PNG", ["png"]),
      new("JPEG", ["jpg", "jpeg", "jpe", "jfif"]),
      new("BMP", ["bmp", "dib"]),
      new("GIF", ["gif"]),
      new("WebP", ["webp"])
   ];

   /// <summary>
   /// Legge il file. Il livello è lo Sfondo se l'immagine non ha un canale di trasparenza (JPG, PNG senza alfa),
   /// altrimenti un livello normale. Lavoro lungo: va chiamato fuori dal thread dell'interfaccia.
   /// </summary>
   /// <exception cref="ImmagineNonLeggibileException">File mancante, non accessibile, di formato sconosciuto o rovinato, troppo grande</exception>
   public static Documento Leggi(string percorso)
   {
      try
      {
         using SKCodec? codec = SKCodec.Create(percorso, out SKCodecResult esito);
         if (codec is null)
         {
            throw File.Exists(percorso)
               ? new ImmagineNonLeggibileException(Lingua.Istanza.T("apri.formatoSconosciuto", "formato non riconosciuto o file danneggiato"))
               : new FileNotFoundException(null, percorso);
         }

         SKImageInfo origine = codec.Info;
         if (origine.Width > LatoMassimo || origine.Height > LatoMassimo)
         {
            throw new ImmagineNonLeggibileException(Lingua.Istanza.F("apri.troppoGrande", origine.Width, origine.Height, LatoMassimo));
         }

         bool conAlfa = origine.AlphaType != SKAlphaType.Opaque;
         SKImageInfo formato = new(origine.Width, origine.Height, SKColorType.Bgra8888, conAlfa ? SKAlphaType.Premul : SKAlphaType.Opaque);
         SKBitmap pixel = new(formato);
         esito = codec.GetPixels(formato, pixel.GetPixels());
         if (esito is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
         {
            pixel.Dispose();
            throw new ImmagineNonLeggibileException(Lingua.Istanza.T("apri.formatoSconosciuto", "formato non riconosciuto o file danneggiato"));
         }

         //Foto girata dalla fotocamera: si raddrizza, e i pixel cambiano rispetto al file
         bool raddrizzata = codec.EncodedOrigin != SKEncodedOrigin.TopLeft;
         if (raddrizzata)
         {
            SKBitmap dritta = Raddrizza(pixel, codec.EncodedOrigin);
            pixel.Dispose();
            pixel = dritta;
         }

         string nome = conAlfa ? Lingua.Istanza.F("livello.nome", 1) : Lingua.Istanza.T("livello.sfondo", "Sfondo");
         Documento documento = new(pixel.Width, pixel.Height, LeggiRisoluzione(percorso))
         {
            Percorso = Path.GetFullPath(percorso),
            Modificato = raddrizzata
         };
         documento.AggiungiLivello(new Livello(nome, pixel, Sfondo: !conAlfa));
         return documento;
      }
      catch (FileNotFoundException ex)
      {
         throw new ImmagineNonLeggibileException(Lingua.Istanza.T("apri.nonTrovato", "il file non esiste più"), ex);
      }
      catch (DirectoryNotFoundException ex)
      {
         throw new ImmagineNonLeggibileException(Lingua.Istanza.T("apri.nonTrovato", "il file non esiste più"), ex);
      }
      catch (UnauthorizedAccessException ex)
      {
         throw new ImmagineNonLeggibileException(Lingua.Istanza.T("apri.accessoNegato", "accesso negato"), ex);
      }
      catch (IOException ex)
      {
         throw new ImmagineNonLeggibileException(Lingua.Istanza.F("apri.erroreDisco", ex.Message), ex);
      }
      catch (OutOfMemoryException ex)
      {
         throw new ImmagineNonLeggibileException(Lingua.Istanza.T("apri.memoria", "memoria insufficiente per un'immagine così grande"), ex);
      }
   }

   /// <summary>
   /// L'immagine rimpicciolita perché il lato lungo stia in "lato" pixel, dritta secondo l'EXIF (per le miniature);
   /// null se il file non si legge. I JPG si decodificano già ridotti, molto più in fretta delle foto intere.
   /// </summary>
   public static SKBitmap? LeggiRimpicciolita(string percorso, int lato)
   {
      using SKCodec? codec = SKCodec.Create(percorso);
      if (codec is null)
      {
         return null;
      }

      float scala = Math.Min(1f, (float)lato / Math.Max(codec.Info.Width, codec.Info.Height));
      SKSizeI dimensioni = codec.GetScaledDimensions(scala);
      SKImageInfo formato = new(dimensioni.Width, dimensioni.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
      using SKBitmap letta = new(formato);
      if (codec.GetPixels(formato, letta.GetPixels()) is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
      {
         return null;
      }

      using SKBitmap dritta = codec.EncodedOrigin == SKEncodedOrigin.TopLeft ? letta.Copy() : Raddrizza(letta, codec.EncodedOrigin);
      double riduzione = Math.Min(1.0, (double)lato / Math.Max(dritta.Width, dritta.Height));
      SKImageInfo finale = new(Math.Max(1, (int)Math.Round(dritta.Width * riduzione)), Math.Max(1, (int)Math.Round(dritta.Height * riduzione)), SKColorType.Bgra8888, SKAlphaType.Premul);
      return dritta.Resize(finale, new SKSamplingOptions(SKCubicResampler.Mitchell));
   }

   /// <summary>Gira o specchia i pixel come dice l'orientamento EXIF, per vedere la foto dritta</summary>
   private static SKBitmap Raddrizza(SKBitmap sorgente, SKEncodedOrigin orientamento)
   {
      int l = sorgente.Width, a = sorgente.Height;
      bool scambia = orientamento is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;

      //Da (x, y) del file a (x', y') della foto dritta: x' = ScaleX·x + SkewX·y + TransX, y' = SkewY·x + ScaleY·y + TransY
      SKMatrix matrice = orientamento switch
      {
         SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, l, 0, 1, 0, 0, 0, 1),     //Specchiata in orizzontale
         SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, l, 0, -1, a, 0, 0, 1), //Capovolta
         SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, a, 0, 0, 1),   //Specchiata in verticale
         SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),       //Trasposta
         SKEncodedOrigin.RightTop => new SKMatrix(0, -1, a, 1, 0, 0, 0, 0, 1),     //Girata di 90° in senso orario
         SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, a, -1, 0, l, 0, 0, 1), //Trasversa
         SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, l, 0, 0, 1),   //Girata di 90° in senso antiorario
         _ => SKMatrix.Identity
      };

      SKBitmap dritta = new(new SKImageInfo(scambia ? a : l, scambia ? l : a, sorgente.ColorType, sorgente.AlphaType));
      using SKCanvas tela = new(dritta);
      tela.Clear(SKColors.Transparent);
      tela.SetMatrix(matrice);
      tela.DrawBitmap(sorgente, 0, 0);
      return dritta;
   }

   /// <summary>Pixel per pollice scritti nel file (EXIF, JFIF, PNG, BMP); 72 se mancano</summary>
   private static double LeggiRisoluzione(string percorso)
   {
      try
      {
         IReadOnlyList<Directory> dati = ImageMetadataReader.ReadMetadata(percorso);

         //EXIF: unità 2 = pollici, 3 = centimetri
         if (dati.OfType<ExifIfd0Directory>().FirstOrDefault() is { } exif
             && exif.TryGetRational(ExifDirectoryBase.TagXResolution, out Rational x) && x.ToDouble() > 0)
         {
            int unita = exif.TryGetInt32(ExifDirectoryBase.TagResolutionUnit, out int u) ? u : 2;
            return Arrotonda(unita == 3 ? x.ToDouble() * 2.54 : x.ToDouble());
         }

         //JFIF: unità 1 = pollici, 2 = centimetri, 0 = solo proporzioni
         if (dati.OfType<JfifDirectory>().FirstOrDefault() is { } jfif
             && jfif.TryGetInt32(JfifDirectory.TagUnits, out int unitaJfif) && unitaJfif is 1 or 2
             && jfif.TryGetInt32(JfifDirectory.TagResX, out int rx) && rx > 0)
         {
            return Arrotonda(unitaJfif == 2 ? rx * 2.54 : rx);
         }

         //PNG (pHYs): pixel per metro se l'unità è 1
         if (dati.OfType<PngDirectory>().FirstOrDefault(d => d.ContainsTag(PngDirectory.TagPixelsPerUnitX)) is { } png
             && png.TryGetInt32(PngDirectory.TagUnitSpecifier, out int unitaPng) && unitaPng == 1
             && png.TryGetInt64(PngDirectory.TagPixelsPerUnitX, out long ppm) && ppm > 0)
         {
            return Arrotonda(ppm * 0.0254);
         }

         //BMP: pixel per metro
         if (dati.OfType<BmpHeaderDirectory>().FirstOrDefault() is { } bmp
             && bmp.TryGetInt32(BmpHeaderDirectory.TagXPixelsPerMeter, out int ppmBmp) && ppmBmp > 0)
         {
            return Arrotonda(ppmBmp * 0.0254);
         }
      }
      catch (Exception ex) when (ex is ImageProcessingException or IOException or MetadataException)
      {
         Log.Debug(ex, "Risoluzione non letta da {File}", percorso);
      }

      return RisoluzionePredefinita;
   }

   //I pixel per metro non danno valori tondi in pollici (150 ppi = 5906 ppm = 150,01 ppi)
   private static double Arrotonda(double ppi) => Math.Round(ppi, 1);
}
