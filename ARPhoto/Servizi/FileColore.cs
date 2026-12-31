using System.Text.Json;
using ARPhoto.Modello;

namespace ARPhoto.Servizi;

/// <summary>I file con i valori di Colore e vividezza (<c>.arcv</c>), che si leggono e si scrivono anche con un editor di testo</summary>
public static class FileColore
{
   public const string Estensione = "arcv";

   private const int Versione = 1, GrandezzaMassima = 1 << 16;

   private static readonly JsonSerializerOptions _opzioni = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

   private sealed record Contenuto(int ColoreVividezza, int? Temperatura, int? Tinta, int? Vividezza, int? Saturazione, bool ModoPrecedente = false);

   /// <summary>I valori di un file. Se non è uno di questi file, o è rovinato: <see cref="InvalidDataException"/></summary>
   public static ColoreVividezza Leggi(string percorso)
   {
      if (new FileInfo(percorso).Length > GrandezzaMassima)
      {
         throw new InvalidDataException(percorso);
      }

      try
      {
         return JsonSerializer.Deserialize<Contenuto>(File.ReadAllText(percorso), _opzioni) is { ColoreVividezza: Versione, Temperatura: int temperatura, Tinta: int tinta, Vividezza: int vividezza, Saturazione: int saturazione } letto
            ? new ColoreVividezza(temperatura, tinta, vividezza, saturazione, letto.ModoPrecedente).NeiLimiti()
            : throw new InvalidDataException("Non è un file di Colore e vividezza di questa versione");
      }
      catch (JsonException ex)
      {
         throw new InvalidDataException(percorso, ex);
      }
   }

   public static void Scrivi(string percorso, ColoreVividezza valori) =>
      File.WriteAllText(percorso, JsonSerializer.Serialize(new Contenuto(Versione, valori.Temperatura, valori.Tinta, valori.Vividezza, valori.Saturazione, valori.ModoPrecedente), _opzioni));
}
