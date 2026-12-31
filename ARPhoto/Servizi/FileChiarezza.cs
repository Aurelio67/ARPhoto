using System.Text.Json;
using ARPhoto.Modello;

namespace ARPhoto.Servizi;

/// <summary>I file con i valori di Chiarezza e rimozione foschia (<c>.arcf</c>), che si leggono e si scrivono anche con un editor di testo</summary>
public static class FileChiarezza
{
   public const string Estensione = "arcf";

   private const int Versione = 1, GrandezzaMassima = 1 << 16;

   private static readonly JsonSerializerOptions _opzioni = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

   private sealed record Contenuto(int ChiarezzaFoschia, int? Chiarezza, int? Foschia);

   /// <summary>I valori di un file. Se non è uno di questi file, o è rovinato: <see cref="InvalidDataException"/></summary>
   public static ChiarezzaFoschia Leggi(string percorso)
   {
      if (new FileInfo(percorso).Length > GrandezzaMassima)
      {
         throw new InvalidDataException(percorso);
      }

      try
      {
         return JsonSerializer.Deserialize<Contenuto>(File.ReadAllText(percorso), _opzioni) is { ChiarezzaFoschia: Versione, Chiarezza: int chiarezza, Foschia: int foschia }
            ? new ChiarezzaFoschia(chiarezza, foschia).NeiLimiti()
            : throw new InvalidDataException("Non è un file di Chiarezza e rimozione foschia di questa versione");
      }
      catch (JsonException ex)
      {
         throw new InvalidDataException(percorso, ex);
      }
   }

   public static void Scrivi(string percorso, ChiarezzaFoschia valori) => File.WriteAllText(percorso, JsonSerializer.Serialize(new Contenuto(Versione, valori.Chiarezza, valori.Foschia), _opzioni));
}
