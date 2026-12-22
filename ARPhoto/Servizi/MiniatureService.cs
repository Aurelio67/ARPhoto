using System.Security.Cryptography;
using System.Text;
using SkiaSharp;

namespace ARPhoto.Servizi;

/// <summary>
/// Miniature dei file recenti per la Home. Ogni miniatura si crea una volta sola e resta in
/// %LOCALAPPDATA%\ARPhoto\Miniature come PNG: la Home si apre subito anche con foto molto grandi.
/// Se il file cambia (data o dimensione) la miniatura si rifà.
/// </summary>
public static class MiniatureService
{
   /// <summary>Lato lungo della miniatura, in pixel</summary>
   public const int Lato = 320;

   private static readonly string _cartella = Path.Combine(
      Sistema.CartellaUtente(Environment.SpecialFolder.LocalApplicationData), "Miniature");

   /// <summary>
   /// Percorso del PNG della miniatura, creato se manca; null se il file non esiste o non si legge.
   /// Lavoro lungo la prima volta: va chiamato fuori dal thread dell'interfaccia.
   /// </summary>
   public static string? Miniatura(string percorso)
   {
      try
      {
         FileInfo file = new(percorso);
         if (!file.Exists)
         {
            return null;
         }

         string destinazione = Path.Combine(_cartella, NomeMiniatura(file));
         if (File.Exists(destinazione))
         {
            return destinazione;
         }

         using SKBitmap? piccola = LetturaImmagini.LeggiRimpicciolita(percorso, Lato);
         if (piccola is null)
         {
            return null;
         }

         _ = Directory.CreateDirectory(_cartella);
         using SKImage immagine = SKImage.FromBitmap(piccola);
         using SKData png = immagine.Encode(SKEncodedImageFormat.Png, 100);
         using (FileStream uscita = File.Create(destinazione))
         {
            png.SaveTo(uscita);
         }

         return destinazione;
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or OutOfMemoryException)
      {
         Log.Debug(ex, "Miniatura non creata per {File}", percorso);
         return null;
      }
   }

   /// <summary>Toglie le miniature dei file che non sono più nell'elenco</summary>
   public static void TieniSolo(IEnumerable<string> percorsi)
   {
      try
      {
         if (!Directory.Exists(_cartella))
         {
            return;
         }

         HashSet<string> daTenere = new(percorsi.Select(p => new FileInfo(p)).Where(f => f.Exists).Select(NomeMiniatura), StringComparer.OrdinalIgnoreCase);
         foreach (string file in Directory.EnumerateFiles(_cartella, "*.png"))
         {
            if (!daTenere.Contains(Path.GetFileName(file)))
            {
               File.Delete(file);
            }
         }
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         Log.Debug(ex, "Pulizia delle miniature non riuscita");
      }
   }

   //Percorso, data di modifica e dimensione: se il file cambia, il nome cambia e la miniatura si rifà
   private static string NomeMiniatura(FileInfo file)
   {
      string chiave = $"{(OperatingSystem.IsLinux() ? file.FullName : file.FullName.ToUpperInvariant())}|{file.LastWriteTimeUtc.Ticks}|{file.Length}";
      return Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(chiave))) + ".png";
   }
}
