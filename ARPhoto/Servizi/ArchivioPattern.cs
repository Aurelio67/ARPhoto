using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using ARPhoto.Modello;
using Serilog;
using SkiaSharp;

namespace ARPhoto.Servizi;

/// <summary>
/// I pattern nelle impostazioni: di uno incluso si scrive solo il nome, degli altri anche l'identità, e il disegno sta in un PNG con quel nome nella cartella <c>Pattern</c>
/// accanto alle impostazioni. Si legge solo quando serve
/// </summary>
public sealed class ArchivioPattern : JsonConverter<Pattern>
{
   private static readonly string _cartella = Path.Combine(Sistema.CartellaUtente(Environment.SpecialFolder.ApplicationData), "Pattern");

   /// <summary>Quello che si scrive nelle impostazioni</summary>
   private sealed record Riferimento(string? Nome, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Id = null);

   /// <summary>Null se il suo disegno non c'è più</summary>
   public override Pattern? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
   {
      Riferimento? letto = JsonSerializer.Deserialize<Riferimento>(ref reader, options);
      string nome = letto?.Nome ?? string.Empty;
      if (PatternInclusi.Trova(nome) is Pattern incluso)
      {
         return incluso;
      }

      //Un'identità è sempre un Guid: niente percorsi scritti a mano
      return Guid.TryParse(letto?.Id, out Guid id) && File.Exists(Percorso(id.ToString())) ? new Pattern(nome.TrimStart(PatternInclusi.Segno), () => Disegno(id.ToString()), id.ToString()) : null;
   }

   public override void Write(Utf8JsonWriter writer, Pattern value, JsonSerializerOptions options)
   {
      bool incluso = PatternInclusi.Trova(value.Nome) is not null;
      if (!incluso)
      {
         Salva(value);
      }

      JsonSerializer.Serialize(writer, new Riferimento(value.Nome, incluso ? null : value.Id), options);
   }

   /// <summary>Un pattern che non serve più alle impostazioni: il suo disegno si cancella. Chi lo sta usando lo ha già letto</summary>
   public static void Togli(Pattern pattern)
   {
      try
      {
         _ = pattern.Disegno;
         File.Delete(Percorso(pattern.Id));
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         Log.Warning(ex, "Pattern non cancellato: {Id}", pattern.Id);
      }
   }

   private static string Percorso(string id) => Path.Combine(_cartella, id + ".png");

   private static void Salva(Pattern pattern)
   {
      string percorso = Percorso(pattern.Id), provvisorio = percorso + ".tmp";
      if (File.Exists(percorso))
      {
         return;
      }

      try
      {
         _ = Directory.CreateDirectory(_cartella);
         Mattonella disegno = pattern.Disegno;
         using SKBitmap immagine = new(new SKImageInfo(disegno.Larghezza, disegno.Altezza, SKColorType.Bgra8888, SKAlphaType.Unpremul));
         MemoryMarshal.AsBytes(disegno.Colori.AsSpan()).CopyTo(immagine.GetPixelSpan());
         //Prima un file provvisorio: se il programma si chiude a metà non resta un disegno rovinato
         using (FileStream file = File.Create(provvisorio))
         {
            _ = immagine.Encode(file, SKEncodedImageFormat.Png, 100);
         }

         File.Move(provvisorio, percorso, overwrite: true);
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         Log.Warning(ex, "Pattern non salvato in {File}", percorso);
      }
   }

   //Un file rovinato non ferma il programma: diventa un punto trasparente
   private static Mattonella Disegno(string id)
   {
      using SKCodec? codec = SKCodec.Create(Percorso(id));
      if (codec is not null && (long)codec.Info.Width * codec.Info.Height <= Pattern.PixelMassimi)
      {
         SKImageInfo misure = new(codec.Info.Width, codec.Info.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
         using SKBitmap immagine = new(misure);
         if (codec.GetPixels(misure, immagine.GetPixels()) == SKCodecResult.Success)
         {
            return new(misure.Width, misure.Height, MemoryMarshal.Cast<byte, uint>(immagine.GetPixelSpan()).ToArray());
         }
      }

      Log.Warning("Pattern non leggibile: {Id}", id);
      return new(1, 1, [0]);
   }
}
