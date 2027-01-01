using System.Text.Json;
using System.Text.Json.Serialization;
using ARPhoto.Modello;
using ARPhoto.Modello.Ocio;

namespace ARPhoto.Servizi;

/// <summary>
/// I file con le scelte di una trasformazione OpenColorIO (<c>.arox</c>), che si leggono e si scrivono anche con un editor di testo. Una configurazione nella stessa cartella, o sotto, si cerca da lì: così i due file si possono spostare insieme
/// </summary>
public static class FileOcio
{
   public const string Estensione = "arox";

   private const int Versione = 1, GrandezzaMassima = 1 << 18;

   private static readonly JsonSerializerOptions _opzioni = new()
   {
      WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true, Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
   };

   private sealed record Contenuto(int OpenColorIO, PredefinitoOcio? Valori);

   /// <summary>I valori di un file. Se non è uno di questi file, o è rovinato: <see cref="InvalidDataException"/>. Se non si trova la configurazione: <see cref="FileNotFoundException"/></summary>
   public static TrasformazioneOcio Leggi(string percorso)
   {
      if (new FileInfo(percorso).Length > GrandezzaMassima)
      {
         throw new InvalidDataException(percorso);
      }

      PredefinitoOcio letto;
      try
      {
         letto = JsonSerializer.Deserialize<Contenuto>(File.ReadAllText(percorso), _opzioni) is { OpenColorIO: Versione, Valori: { Configurazione: not null } valori } ? valori
            : throw new InvalidDataException("Non è un file di OpenColorIO di questa versione");
      }
      catch (JsonException ex)
      {
         throw new InvalidDataException(percorso, ex);
      }

      return (ConfigurazioniIncluse.Trova(letto.Configurazione) ?? FileConfigurazioni.Trova(Intero(percorso, letto.Configurazione))) is ConfigurazioneColore c ? letto.Valori(c)
         : throw new FileNotFoundException(letto.Configurazione, Path.GetFileName(letto.Configurazione));
   }

   public static void Scrivi(string percorso, TrasformazioneOcio valori)
   {
      PredefinitoOcio scritto = PredefinitoOcio.Di(Path.GetFileNameWithoutExtension(percorso), valori);
      if (valori.Configurazione.Percorso is string file && Path.GetRelativePath(Cartella(percorso), file) is string breve && !Path.IsPathRooted(breve) && !breve.StartsWith("..", StringComparison.Ordinal))
      {
         scritto = scritto with { Configurazione = breve.Replace('\\', '/') };
      }

      File.WriteAllText(percorso, JsonSerializer.Serialize(new Contenuto(Versione, scritto), _opzioni));
   }

   private static string Cartella(string percorso) => Path.GetDirectoryName(Path.GetFullPath(percorso)) ?? string.Empty;

   private static string Intero(string percorso, string configurazione) => Path.GetFullPath(configurazione, Cartella(percorso));
}
