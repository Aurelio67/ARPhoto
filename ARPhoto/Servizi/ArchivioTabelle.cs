using System.Text.Json;
using System.Text.Json.Serialization;
using ARPhoto.Enums;
using ARPhoto.Modello;
using Serilog;

namespace ARPhoto.Servizi;

/// <summary>
/// Le tabelle di colori nelle impostazioni: di una inclusa si scrive solo il nome, delle altre anche l'impronta e il formato, e il file com'era sta nella cartella <c>Tabelle</c> accanto alle impostazioni.
/// Si legge solo quando serve
/// </summary>
public sealed class ArchivioTabelle : JsonConverter<TabellaColori>
{
   private const int Impronta = 64;

   private static readonly string _cartella = Path.Combine(Sistema.CartellaUtente(Environment.SpecialFolder.ApplicationData), "Tabelle");

   private sealed record Riferimento(string? Nome, FormatoTabella Formato = FormatoTabella.Cube, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Id = null);

   /// <summary>Null se il suo file non c'è più</summary>
   public override TabellaColori? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
   {
      Riferimento? letto = JsonSerializer.Deserialize<Riferimento>(ref reader, options);
      //Un'impronta è fatta solo di cifre esadecimali: niente percorsi scritti a mano
      return letto?.Id is not string id ? TabelleIncluse.Trova(letto?.Nome)
         : id.Length == Impronta && id.All(char.IsAsciiHexDigitLower) && File.Exists(Percorso(id)) ? new(letto.Nome ?? string.Empty, letto.Formato, id, () => Contenuto(id, letto.Formato), () => Byte(id)) : null;
   }

   public override void Write(Utf8JsonWriter writer, TabellaColori value, JsonSerializerOptions options)
   {
      bool inclusa = Inclusa(value);
      if (!inclusa)
      {
         Salva(value);
      }

      JsonSerializer.Serialize(writer, inclusa ? new Riferimento(value.Nome) : new Riferimento(value.Nome, value.Formato, value.Id), options);
   }

   private static bool Inclusa(TabellaColori tabella) => Equals(TabelleIncluse.Trova(tabella.Nome), tabella);

   /// <summary>Cambia le tabelle salvate. I file che dopo nessuno usa più si cancellano</summary>
   public static void Aggiorna(List<PredefinitoRicerca> salvate, Action cambia)
   {
      List<TabellaColori> prima = Usate(salvate);
      cambia();
      HashSet<string> restano = [.. Usate(salvate).Select(t => t.Id)];
      foreach (TabellaColori tolta in prima.Where(t => !restano.Contains(t.Id)))
      {
         //Prima si legge: un livello può usarla ancora
         _ = tolta.Contenuto;
         _ = tolta.File;
         try
         {
            File.Delete(Percorso(tolta.Id));
         }
         catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
         {
            Log.Warning(ex, "Tabella di colori non cancellata: {Id}", tolta.Id);
         }
      }
   }

   private static List<TabellaColori> Usate(List<PredefinitoRicerca> salvate) => [.. salvate.Select(p => p.Tabella).OfType<TabellaColori>().Where(t => !Inclusa(t))];

   private static string Percorso(string id) => Path.Combine(_cartella, id + ".tabella");

   private static void Salva(TabellaColori tabella)
   {
      string percorso = Percorso(tabella.Id), provvisorio = percorso + ".tmp";
      if (File.Exists(percorso))
      {
         return;
      }

      try
      {
         _ = Directory.CreateDirectory(_cartella);
         //Prima un file provvisorio: se il programma si chiude a metà non resta una tabella rovinata
         File.WriteAllBytes(provvisorio, tabella.File);
         File.Move(provvisorio, percorso, overwrite: true);
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         Log.Warning(ex, "Tabella di colori non salvata in {File}", percorso);
      }
   }

   //Un file rovinato o sparito non ferma il programma: la tabella non cambia niente
   private static ContenutoTabella Contenuto(string id, FormatoTabella formato)
   {
      try
      {
         return FileTabelle.Contenuto(File.ReadAllBytes(Percorso(id)), formato switch { FormatoTabella.Curve => ".1dls", FormatoTabella.Testo => ".3dls", _ => string.Empty }).Contenuto;
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
      {
         Log.Warning(ex, "Tabella di colori non leggibile: {Id}", id);
         return ContenutoTabella.Vuoto;
      }
   }

   private static byte[] Byte(string id)
   {
      try
      {
         return File.ReadAllBytes(Percorso(id));
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         Log.Warning(ex, "Tabella di colori non leggibile: {Id}", id);
         return [];
      }
   }
}
