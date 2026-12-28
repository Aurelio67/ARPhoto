using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using ARPhoto.Modello;
using Serilog;

namespace ARPhoto.Servizi;

/// <summary>
/// Gli stili nelle impostazioni: di uno incluso si scrive solo il nome, degli altri tutto, su una riga. I pattern che usano stanno dove quelli dell'elenco (<see cref="ArchivioPattern"/>).
/// Quello che si calcola, o che dipende dal documento, non si scrive
/// </summary>
public sealed class ArchivioStili : JsonConverter<StilePronto>
{
   private static readonly JsonSerializerOptions _opzioni = new()
   {
      Converters = { new JsonStringEnumConverter(), new ArchivioPattern(), new ColoreJson() }, TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { Scegli } }
   };

   private static readonly HashSet<Type> _soloScritti = [typeof(StilePronto), typeof(EffettiLivello), typeof(FusioneAvanzata), typeof(StesuraPattern), typeof(StesuraSfumatura)];
   private static readonly HashSet<string> _delDocumento = [nameof(Ombra.AngoloGlobale), nameof(SmussoRilievo.Globale), nameof(EffettiLivello.NascostiOvunque), nameof(EffettiLivello.Visibili)];

   /// <summary>Null se non si riesce a leggerlo: gli altri restano</summary>
   public override StilePronto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
   {
      using JsonDocument letto = JsonDocument.ParseValue(ref reader);
      if (letto.RootElement.ValueKind == JsonValueKind.String)
      {
         return StiliInclusi.Trova(letto.RootElement.GetString()!);
      }

      try
      {
         return letto.RootElement.Deserialize<StilePronto>(_opzioni)?.Sano();
      }
      catch (Exception ex) when (ex is JsonException or NotSupportedException or ArgumentException)
      {
         Log.Warning(ex, "Stile non leggibile nelle impostazioni");
         return null;
      }
   }

   public override void Write(Utf8JsonWriter writer, StilePronto value, JsonSerializerOptions options)
   {
      if (StiliInclusi.Trova(value.Nome) is not null)
      {
         writer.WriteStringValue(value.Nome);
         return;
      }

      writer.WriteRawValue(JsonSerializer.Serialize(value, _opzioni));
   }

   /// <summary>Tutti i pattern che si scrivono con uno stile, anche quelli che i suoi effetti tengono da parte</summary>
   public static IEnumerable<Pattern?> Pattern(StilePronto stile) => (stile.Effetti?.Elenco ?? []).Select(e => e switch
   {
      SovrapposizionePattern p => p.Stesura.Pattern,
      Traccia t => t.Disegno.Pattern,
      SmussoRilievo s => s.Trama.Stesura.Pattern,
      _ => null
   });

   private static void Scegli(JsonTypeInfo tipo)
   {
      if (tipo.Type == typeof(EffettoLivello))
      {
         tipo.PolymorphismOptions = new() { TypeDiscriminatorPropertyName = "effetto" };
         foreach (Type derivato in new[]
         {
            typeof(SmussoRilievo), typeof(Traccia), typeof(OmbraInterna), typeof(BaglioreInterno), typeof(Finitura), typeof(SovrapposizioneColore), typeof(SovrapposizioneSfumatura),
            typeof(SovrapposizionePattern), typeof(BaglioreEsterno), typeof(OmbraEsterna)
         })
         {
            tipo.PolymorphismOptions.DerivedTypes.Add(new(derivato, derivato.Name));
         }
      }

      if (tipo.Kind != JsonTypeInfoKind.Object || !(_soloScritti.Contains(tipo.Type) || typeof(EffettoLivello).IsAssignableFrom(tipo.Type)))
      {
         return;
      }

      for (int i = tipo.Properties.Count - 1; i >= 0; i--)
      {
         JsonPropertyInfo voce = tipo.Properties[i];
         if (voce.Set is null || _delDocumento.Contains(voce.Name))
         {
            tipo.Properties.RemoveAt(i);
         }
      }
   }
}
