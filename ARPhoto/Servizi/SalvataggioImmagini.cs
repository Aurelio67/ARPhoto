using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Servizi.Salvataggio;
using ImageMagick;

namespace ARPhoto.Servizi;

/// <summary>Il file non si può salvare: il messaggio dice perché, già tradotto</summary>
public sealed class ImmagineNonSalvataException(string messaggio, Exception? causa = null) : Exception(messaggio, causa);

/// <summary>Un formato di Salva con nome: nome, estensioni (la prima si aggiunge ai nomi senza), opzioni e scrittura</summary>
public sealed class FormatoFile
{
   public required FormatoSalvataggio Formato { get; init; }

   /// <summary>Chiave del nome nei file di lingua ("salva.formato.&lt;chiave&gt;")</summary>
   public required string Chiave { get; init; }

   public required string NomeBase { get; init; }

   public required IReadOnlyList<string> Estensioni { get; init; }

   /// <summary>Le opzioni della finestra per questa immagine e questo file (null: il formato non ne ha)</summary>
   public Func<ImmagineDaSalvare, string, OpzioniFormato>? Opzioni { get; init; }

   /// <summary>Il file come sarà scritto, in memoria</summary>
   public required Func<ImmagineDaSalvare, OpzioniFormato?, string, byte[]> Scrivi { get; init; }

   /// <summary>Nome nella finestra Salva con nome, tradotto</summary>
   public string Nome => Lingua.Istanza.T("salva.formato." + Chiave, NomeBase);
}

/// <summary>
/// Salva un Documento in uno dei formati di Salva con nome (File › Salva, Salva con nome): i livelli visibili si uniscono
/// in un'immagine sola, tranne nei formati a livelli (PSD, PSB). Si passa da un file temporaneo, così un errore a metà
/// non rovina il file che c'era. I formati stanno in <c>Servizi/Salvataggio</c>.
/// </summary>
public static class SalvataggioImmagini
{
   /// <summary>Qualità del JPG quando non è mai stata scelta</summary>
   public const int QualitaPredefinita = 90;

   /// <summary>Tutti i formati, nell'ordine della finestra Salva con nome</summary>
   public static IReadOnlyList<FormatoFile> Formati { get; } =
   [
      new() { Formato = FormatoSalvataggio.Psd, Chiave = "psd", NomeBase = "PSD a livelli", Estensioni = ["psd", "pdd", "psdt"],
         Opzioni = (i, p) => FormatoPsd.Opzioni(i, p, false), Scrivi = (i, o, _) => FormatoPsd.Scrivi(i, o, false) },
      new() { Formato = FormatoSalvataggio.Psb, Chiave = "psb", NomeBase = "PSB, documento grande a livelli", Estensioni = ["psb"],
         Opzioni = (i, p) => FormatoPsd.Opzioni(i, p, true), Scrivi = (i, o, _) => FormatoPsd.Scrivi(i, o, true) },
      new() { Formato = FormatoSalvataggio.Avif, Chiave = "avif", NomeBase = "AVIF", Estensioni = ["avif"],
         Opzioni = FormatiMagick.OpzioniAvif, Scrivi = FormatiMagick.ScriviAvif },
      new() { Formato = FormatoSalvataggio.Bmp, Chiave = "bmp", NomeBase = "BMP", Estensioni = ["bmp", "rle", "dib"],
         Opzioni = FormatiSemplici.OpzioniBmp, Scrivi = FormatiSemplici.ScriviBmp },
      new() { Formato = FormatoSalvataggio.Eps, Chiave = "eps", NomeBase = "EPS", Estensioni = ["eps"],
         Opzioni = FormatoEps.Opzioni, Scrivi = FormatoEps.Scrivi },
      new() { Formato = FormatoSalvataggio.Gif, Chiave = "gif", NomeBase = "GIF", Estensioni = ["gif"],
         Opzioni = FormatoGif.Opzioni, Scrivi = FormatoGif.Scrivi },
      new() { Formato = FormatoSalvataggio.Iff, Chiave = "iff", NomeBase = "IFF", Estensioni = ["iff", "tdi"],
         Opzioni = FormatiSemplici.OpzioniIff, Scrivi = FormatiSemplici.ScriviIff },
      new() { Formato = FormatoSalvataggio.Jpeg, Chiave = "jpeg", NomeBase = "JPEG", Estensioni = ["jpg", "jpeg", "jpe", "jfif"],
         Opzioni = (i, p) => FormatiMagick.OpzioniJpeg(i, p, "JPEG"), Scrivi = FormatiMagick.ScriviJpeg },
      new() { Formato = FormatoSalvataggio.Jpeg2000, Chiave = "jpeg2000", NomeBase = "JPEG 2000", Estensioni = ["jpf", "jpx", "jp2", "j2c", "j2k", "jpc"],
         Opzioni = FormatiMagick.OpzioniJpeg2000, Scrivi = FormatiMagick.ScriviJpeg2000 },
      new() { Formato = FormatoSalvataggio.JpegStereo, Chiave = "jps", NomeBase = "JPEG stereo", Estensioni = ["jps"],
         Opzioni = (i, p) => FormatiMagick.OpzioniJpeg(i, p, "JPEG stereo", stereo: true), Scrivi = FormatiMagick.ScriviJps },
      new() { Formato = FormatoSalvataggio.JpegXl, Chiave = "jxl", NomeBase = "JPEG XL", Estensioni = ["jxl"],
         Opzioni = FormatiMagick.OpzioniJpegXl, Scrivi = FormatiMagick.ScriviJpegXl },
      new() { Formato = FormatoSalvataggio.Mpo, Chiave = "mpo", NomeBase = "Immagini multiple (MPO)", Estensioni = ["mpo"],
         Opzioni = (i, p) => FormatiMagick.OpzioniJpeg(i, p, "MPO"), Scrivi = FormatiMagick.ScriviMpo },
      new() { Formato = FormatoSalvataggio.Pcx, Chiave = "pcx", NomeBase = "PCX", Estensioni = ["pcx"], Scrivi = FormatiSemplici.ScriviPcx },
      new() { Formato = FormatoSalvataggio.Pdf, Chiave = "pdf", NomeBase = "PDF", Estensioni = ["pdf", "pdp"],
         Opzioni = FormatoPdf.Opzioni, Scrivi = FormatoPdf.Scrivi },
      new() { Formato = FormatoSalvataggio.Pixar, Chiave = "pixar", NomeBase = "Pixar", Estensioni = ["pxr"], Scrivi = FormatiSemplici.ScriviPixar },
      new() { Formato = FormatoSalvataggio.Png, Chiave = "png", NomeBase = "PNG", Estensioni = ["png"],
         Opzioni = FormatoPng.Opzioni, Scrivi = FormatoPng.Scrivi },
      new() { Formato = FormatoSalvataggio.Pnm, Chiave = "pnm", NomeBase = "Portable Bit Map", Estensioni = ["pbm", "pgm", "ppm", "pnm", "pfm", "pam"],
         Opzioni = FormatiSemplici.OpzioniPnm, Scrivi = FormatiSemplici.ScriviPnm },
      new() { Formato = FormatoSalvataggio.Scitex, Chiave = "scitex", NomeBase = "Scitex CT", Estensioni = ["sct"], Scrivi = FormatiSemplici.ScriviScitex },
      new() { Formato = FormatoSalvataggio.Targa, Chiave = "targa", NomeBase = "Targa", Estensioni = ["tga", "vda", "icb", "vst"],
         Opzioni = FormatiSemplici.OpzioniTarga, Scrivi = FormatiSemplici.ScriviTarga },
      new() { Formato = FormatoSalvataggio.Tiff, Chiave = "tiff", NomeBase = "TIFF", Estensioni = ["tif", "tiff"],
         Opzioni = FormatiMagick.OpzioniTiff, Scrivi = FormatiMagick.ScriviTiff },
      new() { Formato = FormatoSalvataggio.WebP, Chiave = "webp", NomeBase = "WebP", Estensioni = ["webp"],
         Opzioni = FormatiMagick.OpzioniWebP, Scrivi = FormatiMagick.ScriviWebP }
   ];

   /// <summary>Il formato descritto</summary>
   public static FormatoFile Di(FormatoSalvataggio formato) => Formati.First(f => f.Formato == formato);

   /// <summary>Estensioni di ogni formato; la prima è quella che si aggiunge a un nome che non ne ha</summary>
   public static IReadOnlyList<string> Estensioni(FormatoSalvataggio formato) => Di(formato).Estensioni;

   /// <summary>Nome del formato nella finestra Salva con nome</summary>
   public static string Nome(FormatoSalvataggio formato) => Di(formato).Nome;

   /// <summary>Formato che corrisponde all'estensione del file, o null se non è un formato in cui si salva</summary>
   public static FormatoSalvataggio? FormatoDa(string? percorso)
   {
      string estensione = Path.GetExtension(percorso ?? string.Empty).TrimStart('.');
      return Formati.FirstOrDefault(f => f.Estensioni.Contains(estensione, StringComparer.OrdinalIgnoreCase))?.Formato;
   }

   /// <summary>
   /// Scrive l'immagine nel file. Lavoro lungo: va chiamato fuori dal thread dell'interfaccia.
   /// </summary>
   /// <exception cref="ImmagineNonSalvataException">Cartella mancante, accesso negato, disco pieno, memoria insufficiente, formato che non accetta l'immagine</exception>
   public static void Salva(ImmagineDaSalvare immagine, string percorso, FormatoSalvataggio formato, OpzioniFormato? opzioni)
   {
      string temporaneo = percorso + ".arphoto-tmp";
      try
      {
         byte[] dati = Codifica(immagine, formato, opzioni, percorso);
         File.WriteAllBytes(temporaneo, dati);
         File.Move(temporaneo, percorso, overwrite: true);
      }
      catch (UnauthorizedAccessException ex)
      {
         throw new ImmagineNonSalvataException(Lingua.Istanza.T("salva.accessoNegato", "accesso negato (file di sola lettura o cartella protetta)"), ex);
      }
      catch (DirectoryNotFoundException ex)
      {
         throw new ImmagineNonSalvataException(Lingua.Istanza.T("salva.cartellaMancante", "la cartella non esiste"), ex);
      }
      catch (IOException ex)
      {
         throw new ImmagineNonSalvataException(Lingua.Istanza.F("salva.erroreDisco", ex.Message), ex);
      }
      finally
      {
         try
         {
            File.Delete(temporaneo);
         }
         catch (IOException)
         {
            //Il temporaneo resta: si sovrascrive al prossimo salvataggio
         }
         catch (UnauthorizedAccessException)
         {
         }
      }
   }

   /// <summary>Il file come sarebbe salvato, in memoria (anche per stimarne il peso mentre si scelgono le opzioni)</summary>
   /// <exception cref="ImmagineNonSalvataException">Memoria insufficiente o formato che non accetta l'immagine</exception>
   public static byte[] Codifica(ImmagineDaSalvare immagine, FormatoSalvataggio formato, OpzioniFormato? opzioni, string percorso)
   {
      try
      {
         return Di(formato).Scrivi(immagine, opzioni, percorso);
      }
      catch (OutOfMemoryException ex)
      {
         throw new ImmagineNonSalvataException(Lingua.Istanza.T("apri.memoria", "memoria insufficiente per un'immagine così grande"), ex);
      }
      catch (MagickException ex)
      {
         throw new ImmagineNonSalvataException(Lingua.Istanza.F("salva.codificaDettaglio", ex.Message.Split('\n')[0]), ex);
      }
   }
}
