using System.Globalization;
using System.IO.Compression;
using System.Text;
using ImageMagick;
using SkiaSharp;
using static ARPhoto.Servizi.Salvataggio.Opz;

namespace ARPhoto.Servizi.Salvataggio;

/// <summary>
/// PDF di una pagina con l'immagine alla sua misura: compatibilità, compressione (ZIP, JPEG, JPEG 2000) con la qualità,
/// ricampionamento delle immagini a risoluzione troppo alta, trasparenza come maschera morbida, miniatura della pagina,
/// descrizione e apertura del PDF dopo il salvataggio. Combinazioni pronte come punto di partenza.
/// </summary>
internal static class FormatoPdf
{
   public static OpzioniFormato Opzioni(ImmagineDaSalvare immagine, string percorso)
   {
      OpzioneScelta compatibilita = Elenco("compatibilita", T("pdf.compatibilita", "Compatibilità"), "1.4",
         V("1.3", "pdf.13", "PDF 1.3 (senza trasparenza)"),
         V("1.4", "pdf.14", "PDF 1.4"),
         V("1.5", "pdf.15", "PDF 1.5"),
         V("1.6", "pdf.16", "PDF 1.6"),
         V("1.7", "pdf.17", "PDF 1.7"));
      double versione() => double.Parse(compatibilita.Valore, CultureInfo.InvariantCulture);
      OpzioneScelta compressione = Elenco("compressione", T("pdf.compressione", "Compressione"), "jpeg",
         V("nessuna", "pdf.nessuna", "Nessuna"),
         V("zip", "pdf.zip", "ZIP (senza perdita)"),
         V("jpeg", "pdf.jpeg", "JPEG"),
         V("jpeg2000", "pdf.jpeg2000", "JPEG 2000 (da PDF 1.5)", attivaSe: () => versione() >= 1.5));
      OpzioneScelta ricampiona = Elenco("ricampiona", T("pdf.ricampiona", "Ricampionamento"), "bicubica",
         V("nessuno", "pdf.nessunRicampionamento", "Non ricampionare"),
         V("media", "pdf.media", "Media"),
         V("sottocampionamento", "pdf.sottocampionamento", "Sottocampionamento"),
         V("bicubica", "pdf.bicubica", "Bicubica"));
      bool ricampiona_() => ricampiona.Valore != "nessuno";
      OpzioneNumero ppi = new("ppi", T("pdf.ppi", "Fino a (pixel/pollice)"), 9, 2400, 300) { AttivaSe = ricampiona_ };
      OpzioneNumero sopra = new("sopra", T("pdf.sopra", "Per immagini sopra (pixel/pollice)"), 9, 3600, 450) { AttivaSe = ricampiona_ };
      OpzioneScelta qualita = ElencoSe(() => compressione.Valore is "jpeg" or "jpeg2000", "qualita", T("pdf.qualita", "Qualità dell'immagine"), "massima",
         V("minima", "pdf.qualita.minima", "Minima"),
         V("bassa", "pdf.qualita.bassa", "Bassa"),
         V("media", "pdf.qualita.media", "Media"),
         V("alta", "pdf.qualita.alta", "Alta"),
         V("massima", "pdf.qualita.massima", "Massima"));
      OpzioneCasella miniatura = Casella("miniatura", T("pdf.miniatura", "Incorpora la miniatura della pagina"), false);

      //Combinazioni pronte: scegliendone una si impostano le altre opzioni
      OpzioneScelta predefinito = Elenco("predefinito", T("pdf.predefinito", "Impostazioni pronte"), "stampa",
         V("stampa", "pdf.predefinito.stampa", "Stampa di alta qualità"),
         V("tipografia", "pdf.predefinito.tipografia", "Qualità tipografica"),
         V("leggero", "pdf.predefinito.leggero", "File più piccolo (schermo e posta)"),
         V("originale", "pdf.predefinito.originale", "Pixel originali, senza perdita"));
      predefinito.Cambiata += () =>
      {
         (string c, string z, string r, int p, int s, string q) = predefinito.Valore switch
         {
            "tipografia" => ("1.4", "jpeg", "bicubica", 300, 450, "massima"),
            "leggero" => ("1.6", "jpeg", "bicubica", 100, 150, "media"),
            "originale" => ("1.7", "zip", "nessuno", 300, 450, "massima"),
            _ => ("1.4", "jpeg", "bicubica", 300, 450, "massima")
         };
         compatibilita.Valore = c;
         compressione.Valore = z;
         ricampiona.Valore = r;
         ppi.Numero = p;
         sopra.Numero = s;
         qualita.Valore = q;
      };

      return new OpzioniFormato("PDF",
      [
         new(T("pdf.generale", "Generale"), predefinito, compatibilita,
            new OpzioneTesto("descrizione", T("pdf.descrizione", "Descrizione")),
            miniatura,
            Casella("apriDopo", T("pdf.apriDopo", "Apri il PDF dopo il salvataggio"), false),
            new OpzioneCasella("modifica", T("pdf.modifica", "Conserva le possibilità di modifica (livelli)"), false) { Funzione = "file.import.pdf" },
            new OpzioneCasella("web", T("pdf.web", "Ottimizza per la visualizzazione veloce sul Web"), false) { Funzione = "file.format.pdfAdvanced" }),
         new(T("pdf.compressioneGruppo", "Compressione"), ricampiona, ppi, sopra, compressione, qualita),
         new(T("pdf.uscita", "Uscita e protezione"),
            new OpzioneScelta("standard", T("pdf.standard", "Standard di stampa"),
            [
               V("nessuno", "pdf.standard.nessuno", "Nessuno"),
               V("x1a", "pdf.standard.x1a", "PDF/X-1a", "file.format.pdfAdvanced"),
               V("x3", "pdf.standard.x3", "PDF/X-3", "file.format.pdfAdvanced"),
               V("x4", "pdf.standard.x4", "PDF/X-4", "file.format.pdfAdvanced")
            ], "nessuno", comeElenco: true),
            new OpzioneCasella("password", T("pdf.password", "Richiedi una password per aprire o modificare"), false) { Funzione = "file.format.pdfAdvanced" })
      ])
      {
         Avviso = immagine.Trasparente ? T("pdf.trasparenza", "Le parti trasparenti restano trasparenti (da PDF 1.4); in PDF 1.3 diventano bianche.") : null
      };
   }

   public static byte[] Scrivi(ImmagineDaSalvare immagine, OpzioniFormato? opzioni, string percorso)
   {
      CultureInfo inv = CultureInfo.InvariantCulture;
      string versione = opzioni?.Scelta("compatibilita") is { Length: > 0 } v ? v : "1.4";
      bool trasparenza = immagine.Trasparente && versione != "1.3";
      string compressione = opzioni?.Scelta("compressione") is { Length: > 0 } c ? c : "jpeg";
      if (compressione == "jpeg2000" && string.CompareOrdinal(versione, "1.5") < 0)
      {
         compressione = "jpeg";
      }

      double larghezzaPt = immagine.Larghezza * 72.0 / immagine.Ppi;
      double altezzaPt = immagine.Altezza * 72.0 / immagine.Ppi;

      //Ricampionamento: le immagini sopra la soglia scendono alla risoluzione scelta
      using MagickImage pixel = immagine.Magick(trasparenza, SKColors.White);
      string ricampiona = opzioni?.Scelta("ricampiona") ?? "bicubica";
      int ppi = opzioni?.Numero("ppi") ?? 300;
      int sopra = opzioni?.Numero("sopra") ?? 450;
      if (ricampiona != "nessuno" && immagine.Ppi > sopra && ppi < immagine.Ppi)
      {
         double scala = ppi / immagine.Ppi;
         uint l = (uint)Math.Max(1, Math.Round(immagine.Larghezza * scala));
         uint a = (uint)Math.Max(1, Math.Round(immagine.Altezza * scala));
         switch (ricampiona)
         {
            case "media":
               pixel.Scale(new MagickGeometry(l, a) { IgnoreAspectRatio = true });
               break;
            case "sottocampionamento":
               pixel.Sample(new MagickGeometry(l, a) { IgnoreAspectRatio = true });
               break;
            default:
               pixel.FilterType = FilterType.Catrom;
               pixel.Resize(new MagickGeometry(l, a) { IgnoreAspectRatio = true });
               break;
         }
      }

      int larghezza = (int)pixel.Width;
      int altezza = (int)pixel.Height;
      byte[] rgba = pixel.GetPixels().ToByteArray(trasparenza ? PixelMapping.RGBA : PixelMapping.RGB) ?? [];
      byte[] rgb = trasparenza ? Canali(rgba, 4, 0, 3) : rgba;
      int qualita = (opzioni?.Scelta("qualita") ?? "massima") switch
      {
         "minima" => 10,
         "bassa" => 30,
         "media" => 50,
         "alta" => 75,
         _ => 92
      };

      (byte[] datiImmagine, string filtro) = compressione switch
      {
         "nessuna" => (rgb, string.Empty),
         "zip" => (Zlib(rgb), "/FlateDecode"),
         "jpeg2000" => (Codifica(rgb, larghezza, altezza, MagickFormat.Jp2, (int)FormatiMagick.DecibelJpeg2000(qualita)), "/JPXDecode"),
         _ => (Codifica(rgb, larghezza, altezza, MagickFormat.Jpeg, qualita), "/DCTDecode")
      };

      Pdf pdf = new(versione);
      int catalogo = pdf.Riserva();
      int pagine = pdf.Riserva();
      int pagina = pdf.Riserva();
      int contenuto = pdf.Riserva();
      int immagineId = pdf.Riserva();
      int maschera = trasparenza ? pdf.Riserva() : 0;
      int miniatura = opzioni?.Casella("miniatura") == true ? pdf.Riserva() : 0;
      int info = pdf.Riserva();

      pdf.Oggetto(catalogo, "<< /Type /Catalog /Pages " + pagine + " 0 R >>");
      pdf.Oggetto(pagine, "<< /Type /Pages /Kids [" + pagina + " 0 R] /Count 1 >>");
      string w = larghezzaPt.ToString("0.####", inv);
      string h = altezzaPt.ToString("0.####", inv);
      pdf.Oggetto(pagina, "<< /Type /Page /Parent " + pagine + " 0 R /MediaBox [0 0 " + w + " " + h + "] /Resources << /XObject << /Im0 " + immagineId +
         " 0 R >> >> /Contents " + contenuto + " 0 R" + (miniatura > 0 ? " /Thumb " + miniatura + " 0 R" : string.Empty) + " >>");
      pdf.Flusso(contenuto, "<<", Encoding.ASCII.GetBytes("q " + w + " 0 0 " + h + " 0 0 cm /Im0 Do Q"));
      string colore = filtro == "/JPXDecode" ? string.Empty : " /ColorSpace /DeviceRGB /BitsPerComponent 8";
      pdf.Flusso(immagineId, "<< /Type /XObject /Subtype /Image /Width " + larghezza + " /Height " + altezza + colore +
         (filtro.Length > 0 ? " /Filter " + filtro : string.Empty) + (maschera > 0 ? " /SMask " + maschera + " 0 R" : string.Empty), datiImmagine);
      if (maschera > 0)
      {
         pdf.Flusso(maschera, "<< /Type /XObject /Subtype /Image /Width " + larghezza + " /Height " + altezza +
            " /ColorSpace /DeviceGray /BitsPerComponent 8 /Filter /FlateDecode", Zlib(Canali(rgba, 4, 3, 1)));
      }

      if (miniatura > 0)
      {
         (int ml, int ma, byte[] mrgb) = immagine.Ridotta(106, SKColors.White);
         pdf.Flusso(miniatura, "<< /Width " + ml + " /Height " + ma + " /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /FlateDecode", Zlib(mrgb));
      }

      string descrizione = opzioni?.Testo("descrizione") ?? string.Empty;
      pdf.Oggetto(info, "<< /Producer " + Stringa("ARPhoto") + " /Creator " + Stringa("ARPhoto") + " /Title " + Stringa(Path.GetFileNameWithoutExtension(percorso)) +
         (descrizione.Length > 0 ? " /Subject " + Stringa(descrizione) : string.Empty) +
         " /CreationDate (D:" + DateTime.Now.ToString("yyyyMMddHHmmss", inv) + ") >>");
      return pdf.Chiudi(catalogo, info);
   }

   //Un canale (o più) da pixel interfoliati
   private static byte[] Canali(byte[] pixel, int perPixel, int primo, int quanti)
   {
      int n = pixel.Length / perPixel;
      byte[] risultato = new byte[n * quanti];
      for (int i = 0; i < n; i++)
      {
         for (int c = 0; c < quanti; c++)
         {
            risultato[i * quanti + c] = pixel[i * perPixel + primo + c];
         }
      }

      return risultato;
   }

   private static byte[] Zlib(byte[] dati)
   {
      using MemoryStream file = new();
      using (ZLibStream zlib = new(file, CompressionLevel.SmallestSize, leaveOpen: true))
      {
         zlib.Write(dati);
      }

      return file.ToArray();
   }

   private static byte[] Codifica(byte[] rgb, int l, int a, MagickFormat formato, int qualita)
   {
      using MagickImage immagine = new();
      immagine.ReadPixels(rgb, new PixelReadSettings((uint)l, (uint)a, StorageType.Char, PixelMapping.RGB));
      immagine.Format = formato;
      immagine.Quality = (uint)qualita;
      immagine.Strip();
      return immagine.ToByteArray();
   }

   //Stringa PDF: testo semplice tra parentesi, altrimenti UTF-16 con il segno di inizio, in esadecimale
   private static string Stringa(string testo) =>
      testo.All(c => c is >= ' ' and <= '~')
         ? "(" + testo.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)") + ")"
         : "<FEFF" + Convert.ToHexString(Encoding.BigEndianUnicode.GetBytes(testo)) + ">";

   //Oggetti numerati, scritti in ordine, con la tabella xref delle posizioni
   private sealed class Pdf
   {
      private readonly MemoryStream _file = new();
      private readonly Dictionary<int, long> _posizioni = [];
      private int _ultimo;

      public Pdf(string versione)
      {
         Scrivi("%PDF-" + versione + "\n");
         _file.Write([(byte)'%', 0xE2, 0xE3, 0xCF, 0xD3, (byte)'\n']);
      }

      public int Riserva() => ++_ultimo;

      public void Oggetto(int numero, string dizionario)
      {
         _posizioni[numero] = _file.Position;
         Scrivi(numero + " 0 obj\n" + dizionario + "\nendobj\n");
      }

      public void Flusso(int numero, string inizioDizionario, byte[] dati)
      {
         _posizioni[numero] = _file.Position;
         Scrivi(numero + " 0 obj\n" + inizioDizionario + " /Length " + dati.Length + " >>\nstream\n");
         _file.Write(dati);
         Scrivi("\nendstream\nendobj\n");
      }

      public byte[] Chiudi(int radice, int info)
      {
         long xref = _file.Position;
         StringBuilder tabella = new();
         _ = tabella.Append("xref\n0 ").Append(_ultimo + 1).Append('\n').Append("0000000000 65535 f\r\n");
         for (int i = 1; i <= _ultimo; i++)
         {
            _ = tabella.Append(_posizioni[i].ToString("D10", CultureInfo.InvariantCulture)).Append(" 00000 n\r\n");
         }

         _ = tabella.Append("trailer\n<< /Size ").Append(_ultimo + 1).Append(" /Root ").Append(radice).Append(" 0 R /Info ").Append(info).Append(" 0 R >>\n")
            .Append("startxref\n").Append(xref).Append("\n%%EOF\n");
         Scrivi(tabella.ToString());
         return _file.ToArray();
      }

      private void Scrivi(string testo) => _file.Write(Encoding.ASCII.GetBytes(testo));
   }
}
