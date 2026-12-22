using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using Avalonia.Platform;

namespace ARPhoto.Localizzazione;

/// <summary>Una lingua che si può scegliere</summary>
public sealed record LinguaDisponibile(string Codice, string Nome);

/// <summary>
/// Testi dell'interfaccia nella lingua scelta, cambiabile mentre il programma è aperto.
/// I testi stanno in file JSON piatti (chiave → testo): quelli inclusi nel programma (Lingue/it.json, Lingue/en.json)
/// e quelli nella cartella "Lingue" accanto all'eseguibile, che hanno la precedenza: per aggiungere una lingua
/// o correggere una traduzione basta copiare lì un file (es. de.json con la chiave "_nome": "Deutsch"), senza ricompilare.
/// Una chiave che manca nella lingua scelta usa l'italiano, poi il testo predefinito scritto nel codice.
/// </summary>
public sealed class Lingua : INotifyPropertyChanged
{
   public const string Italiano = "it";

   public static Lingua Istanza { get; } = new();

   private Dictionary<string, string> _testi = [];
   private Dictionary<string, string> _italiano = [];

   public event PropertyChangedEventHandler? PropertyChanged;

   /// <summary>Dopo il cambio di lingua: chi ha testi calcolati (menu, catalogo, pannelli) li aggiorna</summary>
   public event Action? Cambiata;

   /// <summary>Codice della lingua in uso (es. "it", "en")</summary>
   public string Codice { get; private set; } = Italiano;

   /// <summary>Testo della chiave nella lingua in uso: usato dai binding dell'interfaccia ({loc:T chiave})</summary>
   public string this[string chiave] => T(chiave);

   private Lingua()
   {
      _italiano = Carica(Italiano);
      _testi = _italiano;
   }

   /// <summary>Testi italiani dei file inclusi (base delle traduzioni)</summary>
   public IReadOnlyDictionary<string, string> TestiItaliani => _italiano;

   /// <summary>La lingua in uso ha la traduzione di questa chiave</summary>
   public bool HaTraduzione(string chiave) => _testi.ContainsKey(chiave);

   public string T(string chiave, string? predefinito = null) =>
      _testi.TryGetValue(chiave, out string? testo) ? testo
      : _italiano.TryGetValue(chiave, out string? italiano) ? italiano
      : predefinito ?? chiave;

   /// <summary>Testo con segnaposto {0}, {1}... riempiti con i valori</summary>
   public string F(string chiave, params object?[] valori) => string.Format(CultureInfo.CurrentCulture, T(chiave), valori);

   /// <summary>Lingue incluse e quelle aggiunte nella cartella Lingue</summary>
   public IReadOnlyList<LinguaDisponibile> Disponibili()
   {
      SortedDictionary<string, string> lingue = new(StringComparer.OrdinalIgnoreCase)
      {
         [Italiano] = "Italiano",
         ["en"] = "English"
      };

      string cartella = CartellaEsterna();
      if (Directory.Exists(cartella))
      {
         foreach (string file in Directory.EnumerateFiles(cartella, "*.json"))
         {
            string codice = Path.GetFileNameWithoutExtension(file);
            lingue[codice] = LeggiFile(file).GetValueOrDefault("_nome") ?? codice;
         }
      }

      return [.. lingue.Select(l => new LinguaDisponibile(l.Key, l.Value))];
   }

   /// <summary>Lingua di Windows, se disponibile, altrimenti italiano</summary>
   public string LinguaDelSistema()
   {
      string sistema = CultureInfo.InstalledUICulture.TwoLetterISOLanguageName;
      return Disponibili().Any(l => string.Equals(l.Codice, sistema, StringComparison.OrdinalIgnoreCase)) ? sistema : Italiano;
   }

   public void Imposta(string codice)
   {
      if (string.IsNullOrWhiteSpace(codice))
      {
         codice = Italiano;
      }

      _testi = string.Equals(codice, Italiano, StringComparison.OrdinalIgnoreCase) ? _italiano : Carica(codice);
      Codice = codice;

      //Numeri e date nel formato della lingua
      try
      {
         CultureInfo cultura = CultureInfo.GetCultureInfo(codice);
         CultureInfo.CurrentUICulture = cultura;
         CultureInfo.DefaultThreadCurrentUICulture = cultura;
      }
      catch (CultureNotFoundException)
      {
         //Codice non riconosciuto da .NET: i testi cambiano lo stesso
      }

      PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
      PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Codice)));
      Cambiata?.Invoke();
      Log.Information("Lingua dell'interfaccia: {Lingua}", codice);
   }

   private static string CartellaEsterna() => Path.Combine(Servizi.Sistema.CartellaDati, "Lingue");

   /// <summary>Testi inclusi nel programma, completati e corretti da quelli della cartella esterna</summary>
   private static Dictionary<string, string> Carica(string codice)
   {
      Dictionary<string, string> testi = [];
      Uri incluso = new($"avares://ARPhoto/Lingue/{codice}.json");
      if (AssetLoader.Exists(incluso))
      {
         using Stream flusso = AssetLoader.Open(incluso);
         Unisci(testi, Leggi(flusso));
      }

      string esterno = Path.Combine(CartellaEsterna(), codice + ".json");
      if (File.Exists(esterno))
      {
         Unisci(testi, LeggiFile(esterno));
      }

      return testi;
   }

   private static void Unisci(Dictionary<string, string> destinazione, Dictionary<string, string> origine)
   {
      foreach ((string chiave, string testo) in origine)
      {
         destinazione[chiave] = testo;
      }
   }

   private static Dictionary<string, string> LeggiFile(string percorso)
   {
      try
      {
         using FileStream flusso = File.OpenRead(percorso);
         return Leggi(flusso);
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         Log.Warning(ex, "File di lingua non leggibile: {File}", percorso);
         return [];
      }
   }

   private static Dictionary<string, string> Leggi(Stream flusso)
   {
      try
      {
         return JsonSerializer.Deserialize<Dictionary<string, string>>(flusso, new JsonSerializerOptions
         {
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
         }) ?? [];
      }
      catch (JsonException ex)
      {
         Log.Warning(ex, "File di lingua non valido");
         return [];
      }
   }
}
