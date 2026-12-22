using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using ImageMagick;
using SkiaSharp;
using static ARPhoto.Servizi.Salvataggio.Opz;

namespace ARPhoto.Servizi.Salvataggio;

/// <summary>
/// EPS (PostScript incapsulato, livello 2): l'immagine RGB con la sua misura in punti, codificata in esadecimale, ASCII85,
/// binario o JPEG, e se si vuole un'anteprima TIFF per i programmi che impaginano
/// </summary>
internal static class FormatoEps
{
   public static OpzioniFormato Opzioni(ImmagineDaSalvare immagine, string percorso) => new("EPS",
   [
      new(T("eps.opzioni", "Opzioni"),
         Elenco("anteprima", T("eps.anteprima", "Anteprima"), "tiff8",
            V("nessuna", "eps.anteprima.nessuna", "Nessuna"),
            V("tiff1", "eps.anteprima.tiff1", "TIFF (1 bit/pixel)"),
            V("tiff8", "eps.anteprima.tiff8", "TIFF (8 bit/pixel)")),
         Elenco("codifica", T("eps.codifica", "Codifica"), "ascii85",
            V("ascii", "eps.ascii", "ASCII (esadecimale)"),
            V("ascii85", "eps.ascii85", "ASCII85"),
            V("binaria", "eps.binaria", "Binaria"),
            V("jpegBassa", "eps.jpegBassa", "JPEG (qualità bassa)"),
            V("jpegMedia", "eps.jpegMedia", "JPEG (qualità media)"),
            V("jpegAlta", "eps.jpegAlta", "JPEG (qualità alta)"),
            V("jpegMassima", "eps.jpegMassima", "JPEG (qualità massima)"))),
      new(T("eps.includi", "Includi"),
         new OpzioneCasella("retino", T("eps.retino", "Includi retino mezzetinte"), false) { Funzione = "file.print" },
         new OpzioneCasella("trasferimento", T("eps.trasferimento", "Includi funzione di trasferimento"), false) { Funzione = "file.print" },
         new OpzioneCasella("gestioneColore", T("eps.gestioneColore", "Gestione del colore PostScript"), false) { Funzione = "edit.colorSettings" },
         new OpzioneCasella("vettori", T("eps.vettori", "Includi dati vettoriali"), false) { Funzione = "tool.pen" },
         Casella("interpolazione", T("eps.interpolazione", "Interpolazione dell'immagine (più morbida se ingrandita)"), false))
   ])
   {
      Avviso = AvvisoTrasparenza(immagine, "EPS")
   };

   public static byte[] Scrivi(ImmagineDaSalvare immagine, OpzioniFormato? opzioni, string percorso)
   {
      int l = immagine.Larghezza;
      int a = immagine.Altezza;
      double larghezzaPt = l * 72.0 / immagine.Ppi;
      double altezzaPt = a * 72.0 / immagine.Ppi;
      string codifica = opzioni?.Scelta("codifica") is { Length: > 0 } c ? c : "ascii85";
      bool interpolazione = opzioni?.Casella("interpolazione") == true;
      byte[] rgb = immagine.Rgb(SKColors.White);
      bool binario = codifica is not ("ascii" or "ascii85");
      CultureInfo inv = CultureInfo.InvariantCulture;

      StringBuilder testa = new();
      _ = testa.Append("%!PS-Adobe-3.0 EPSF-3.0\n")
         .Append("%%Creator: ARPhoto\n")
         .Append("%%Title: (").Append(Path.GetFileName(percorso).Replace("(", "\\(").Replace(")", "\\)")).Append(")\n")
         .Append("%%CreationDate: ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm", inv)).Append('\n')
         .Append("%%BoundingBox: 0 0 ").Append(Math.Ceiling(larghezzaPt).ToString(inv)).Append(' ').Append(Math.Ceiling(altezzaPt).ToString(inv)).Append('\n')
         .Append("%%HiResBoundingBox: 0 0 ").Append(larghezzaPt.ToString("0.####", inv)).Append(' ').Append(altezzaPt.ToString("0.####", inv)).Append('\n')
         .Append("%%LanguageLevel: 2\n")
         .Append("%%DocumentData: ").Append(binario ? "Binary" : "Clean7Bit").Append('\n')
         .Append("%%Pages: 1\n%%EndComments\n%%BeginProlog\n%%EndProlog\n%%Page: 1 1\n")
         .Append("gsave\n/DeviceRGB setcolorspace\n")
         .Append(larghezzaPt.ToString("0.####", inv)).Append(' ').Append(altezzaPt.ToString("0.####", inv)).Append(" scale\n")
         .Append("<< /ImageType 1 /Width ").Append(l).Append(" /Height ").Append(a)
         .Append(" /BitsPerComponent 8 /Decode [0 1 0 1 0 1] /ImageMatrix [").Append(l).Append(" 0 0 -").Append(a).Append(" 0 ").Append(a).Append("]\n")
         .Append(" /Interpolate ").Append(interpolazione ? "true" : "false")
         .Append(" /DataSource currentfile").Append(codifica switch
         {
            "ascii" => " /ASCIIHexDecode filter",
            "ascii85" => " /ASCII85Decode filter",
            "binaria" => string.Empty,
            _ => " /DCTDecode filter"
         }).Append(" >> image\n");

      using MemoryStream ps = new();
      ps.Write(Encoding.ASCII.GetBytes(testa.ToString()));
      switch (codifica)
      {
         case "ascii":
            Esadecimale(ps, rgb);
            break;
         case "ascii85":
            Ascii85(ps, rgb);
            break;
         case "binaria":
            ps.Write(rgb);
            break;
         default:
         {
            int qualita = codifica switch
            {
               "jpegBassa" => 30,
               "jpegMedia" => 55,
               "jpegAlta" => 80,
               _ => 95
            };
            using MagickImage jpeg = immagine.Magick(false, SKColors.White);
            jpeg.Format = MagickFormat.Jpeg;
            jpeg.Quality = (uint)qualita;
            jpeg.Strip();
            ps.Write(jpeg.ToByteArray());
            break;
         }
      }

      ps.Write("\ngrestore\nshowpage\n%%Trailer\n%%EOF\n"u8);
      byte[] postscript = ps.ToArray();

      string anteprima = opzioni?.Scelta("anteprima") ?? "tiff8";
      if (anteprima == "nessuna")
      {
         return postscript;
      }

      //EPS binario per DOS/Windows: intestazione di 30 byte con le posizioni del PostScript e dell'anteprima TIFF
      byte[] tiff = AnteprimaTiff(immagine, anteprima == "tiff1");
      byte[] file = new byte[30 + postscript.Length + tiff.Length];
      BinaryPrimitives.WriteUInt32LittleEndian(file, 0xC6D3D0C5);
      BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(4), 30);
      BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(8), (uint)postscript.Length);
      BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(20), (uint)(30 + postscript.Length));
      BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(24), (uint)tiff.Length);
      BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(28), 0xFFFF);
      postscript.CopyTo(file, 30);
      tiff.CopyTo(file, 30 + postscript.Length);
      return file;
   }

   //Anteprima a 72 punti per pollice (al più 1024 pixel per lato): bianco e nero retinato o 256 colori
   private static byte[] AnteprimaTiff(ImmagineDaSalvare immagine, bool unBit)
   {
      int lato = (int)Math.Min(1024, Math.Max(immagine.Larghezza, immagine.Altezza) * 72 / immagine.Ppi);
      (int l, int a, byte[] rgb) = immagine.Ridotta(Math.Max(16, lato), SKColors.White);
      using MagickImage tiff = new();
      tiff.ReadPixels(rgb, new PixelReadSettings((uint)l, (uint)a, StorageType.Char, PixelMapping.RGB));
      tiff.Format = MagickFormat.Tiff;
      tiff.Settings.Compression = CompressionMethod.NoCompression;
      if (unBit)
      {
         tiff.ColorType = ColorType.Bilevel;
      }
      else
      {
         _ = tiff.Quantize(new QuantizeSettings { Colors = 256, DitherMethod = DitherMethod.FloydSteinberg });
         tiff.ColorType = ColorType.Palette;
      }

      return tiff.ToByteArray();
   }

   //Esadecimale, righe di 64 cifre, chiuso da '>'
   private static void Esadecimale(Stream file, byte[] dati)
   {
      const string Cifre = "0123456789abcdef";
      byte[] riga = new byte[65];
      riga[64] = (byte)'\n';
      int k = 0;
      foreach (byte b in dati)
      {
         riga[k++] = (byte)Cifre[b >> 4];
         riga[k++] = (byte)Cifre[b & 15];
         if (k == 64)
         {
            file.Write(riga);
            k = 0;
         }
      }

      file.Write(riga, 0, k);
      file.Write(">"u8);
   }

   /// <summary>ASCII85: 4 byte diventano 5 caratteri da '!' a 'u' ('z' per quattro zeri), righe di 75 caratteri, chiuso da "~&gt;"</summary>
   public static void Ascii85(Stream file, byte[] dati)
   {
      byte[] riga = new byte[76];
      int k = 0;
      Span<byte> gruppo = stackalloc byte[5];
      for (int i = 0; i < dati.Length; i += 4)
      {
         int n = Math.Min(4, dati.Length - i);
         uint valore = 0;
         for (int j = 0; j < 4; j++)
         {
            valore = (valore << 8) | (j < n ? dati[i + j] : (byte)0);
         }

         int caratteri;
         if (valore == 0 && n == 4)
         {
            gruppo[0] = (byte)'z';
            caratteri = 1;
         }
         else
         {
            for (int j = 4; j >= 0; j--)
            {
               gruppo[j] = (byte)('!' + (valore % 85));
               valore /= 85;
            }

            caratteri = n + 1;
         }

         for (int j = 0; j < caratteri; j++)
         {
            riga[k++] = gruppo[j];
            if (k == 75)
            {
               riga[k++] = (byte)'\n';
               file.Write(riga, 0, k);
               k = 0;
            }
         }
      }

      file.Write(riga, 0, k);
      file.Write("~>"u8);
   }
}
