using System.Text.Json;
using System.Text.Json.Serialization;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>Un colore nelle impostazioni: #RRGGBB. Uno scritto male diventa nero</summary>
public sealed class ColoreJson : JsonConverter<SKColor>
{
   public override SKColor Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
      SKColor.TryParse(reader.GetString(), out SKColor colore) ? colore.WithAlpha(255) : SKColors.Black;

   public override void Write(Utf8JsonWriter writer, SKColor value, JsonSerializerOptions options) => writer.WriteStringValue($"#{value.Red:X2}{value.Green:X2}{value.Blue:X2}");
}
