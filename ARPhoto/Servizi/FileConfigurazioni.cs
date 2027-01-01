using System.Collections.Concurrent;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using ARPhoto.Modello.Ocio;
using Serilog;

namespace ARPhoto.Servizi;

/// <summary>
/// Le configurazioni OpenColorIO: quelle incluse e i file dell'utente, <c>.ocio</c> o <c>.ocioz</c> (la stessa cosa in un archivio, con le sue tabelle). Una configurazione si ricorda con il nome, se è inclusa, o con il percorso del file
/// </summary>
public static class FileConfigurazioni
{
   private const int TestoMassimo = 1 << 25, FileMassimi = 5000;
   private const long ArchivioMassimo = 1L << 30;

   private static readonly ConcurrentDictionary<string, (DateTime Data, ConfigurazioneColore? Letta)> _lette = new();

   public static IReadOnlyList<string> Estensioni { get; } = ["ocio", "ocioz"];

   /// <summary>Come si ritrova quella configurazione</summary>
   public static string Riferimento(ConfigurazioneColore configurazione) => configurazione.Percorso ?? configurazione.Id;

   /// <summary>La configurazione di un riferimento; null se il file non c'è più o non si legge</summary>
   public static ConfigurazioneColore? Trova(string? riferimento)
   {
      if (string.IsNullOrEmpty(riferimento))
      {
         return null;
      }

      if (ConfigurazioniIncluse.Trova(riferimento) is ConfigurazioneColore inclusa)
      {
         return inclusa;
      }

      try
      {
         //Un file che non c'è ha una data anche lui: si riprova quando arriva
         DateTime data = File.GetLastWriteTimeUtc(riferimento);
         if (_lette.TryGetValue(riferimento, out (DateTime Data, ConfigurazioneColore? Letta) prima) && prima.Data == data)
         {
            return prima.Letta;
         }

         ConfigurazioneColore? letta = null;
         if (File.Exists(riferimento))
         {
            try
            {
               letta = Leggi(riferimento);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ErroreConfigurazione)
            {
               Log.Warning(ex, "Configurazione non letta: {File}", riferimento);
            }
         }

         _lette[riferimento] = (data, letta);
         return letta;
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
      {
         return null;
      }
   }

   /// <summary>Una configurazione da un file. Se non è scritta bene: <see cref="ErroreConfigurazione"/> o <see cref="InvalidDataException"/></summary>
   public static ConfigurazioneColore Leggi(string percorso)
   {
      percorso = Path.GetFullPath(percorso);
      string vero = Path.GetExtension(percorso).Equals(".ocioz", StringComparison.OrdinalIgnoreCase) ? Aperto(percorso) : percorso;
      if (new FileInfo(vero).Length > TestoMassimo)
      {
         throw new InvalidDataException(percorso);
      }

      byte[] file = File.ReadAllBytes(vero);
      string impronta = Convert.ToHexStringLower(SHA256.HashData([.. Encoding.UTF8.GetBytes(percorso + "\n" + File.GetLastWriteTimeUtc(percorso).Ticks + "\n"), .. file]));
      ConfigurazioneColore letta = ConfigurazioneColore.Leggi(Encoding.UTF8.GetString(file), impronta, percorso, Path.GetDirectoryName(vero)!);
      _lette[percorso] = (File.GetLastWriteTimeUtc(percorso), letta);
      return letta;
   }

   //Le tabelle di un archivio servono come file: si apre una volta sola in una cartella sua
   private static string Aperto(string percorso)
   {
      const string Testo = "config.ocio";
      FileInfo archivio = new(percorso);
      string cartella = Path.Combine(Sistema.CartellaUtente(Environment.SpecialFolder.LocalApplicationData), "Configurazioni",
         Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(percorso + "\n" + archivio.LastWriteTimeUtc.Ticks + "\n" + archivio.Length)))[..32]);
      string dentro = Path.Combine(cartella, Testo);
      if (File.Exists(dentro))
      {
         return dentro;
      }

      string provvisoria = cartella + ".tmp";
      using (ZipArchive zip = ZipFile.OpenRead(percorso))
      {
         if (zip.GetEntry(Testo) is null || zip.Entries.Count > FileMassimi || zip.Entries.Sum(e => e.Length) > ArchivioMassimo)
         {
            throw new InvalidDataException("Non è un archivio di una configurazione");
         }

         if (Directory.Exists(provvisoria))
         {
            Directory.Delete(provvisoria, recursive: true);
         }

         //Si ferma da solo davanti a un nome che esce dalla cartella
         zip.ExtractToDirectory(provvisoria);
      }

      if (Directory.Exists(cartella))
      {
         Directory.Delete(cartella, recursive: true);
      }

      Directory.Move(provvisoria, cartella);
      return dentro;
   }
}
