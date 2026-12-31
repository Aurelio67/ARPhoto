using System.Text.Json;
using ARPhoto.Modello;

namespace ARPhoto.Servizi;

/// <summary>I file con i valori di Grana (<c>.argn</c>), che si leggono e si scrivono anche con un editor di testo. Il disegno dei punti non c'è: ogni livello tiene il suo</summary>
public static class FileGrana
{
   public const string Estensione = "argn";

   private const int Versione = 1, GrandezzaMassima = 1 << 16;

   private static readonly JsonSerializerOptions _opzioni = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

   private sealed record Contenuto(int Grana, int? Quantita, int? Dimensione, int? Ruvidita);

   /// <summary>I valori di un file. Se non è uno di questi file, o è rovinato: <see cref="InvalidDataException"/></summary>
   public static GranaImmagine Leggi(string percorso)
   {
      if (new FileInfo(percorso).Length > GrandezzaMassima)
      {
         throw new InvalidDataException(percorso);
      }

      try
      {
         return JsonSerializer.Deserialize<Contenuto>(File.ReadAllText(percorso), _opzioni) is { Grana: Versione, Quantita: int quantita, Dimensione: int dimensione, Ruvidita: int ruvidita }
            ? new GranaImmagine(quantita, dimensione, ruvidita).NeiLimiti()
            : throw new InvalidDataException("Non è un file di Grana di questa versione");
      }
      catch (JsonException ex)
      {
         throw new InvalidDataException(percorso, ex);
      }
   }

   public static void Scrivi(string percorso, GranaImmagine valori) => File.WriteAllText(percorso, JsonSerializer.Serialize(new Contenuto(Versione, valori.Quantita, valori.Dimensione, valori.Ruvidita), _opzioni));
}
