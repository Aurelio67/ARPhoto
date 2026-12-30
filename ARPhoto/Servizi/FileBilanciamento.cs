using System.Buffers.Binary;
using System.Text.Json;
using ARPhoto.Modello;

namespace ARPhoto.Servizi;

/// <summary>I file con i valori di Bilanciamento colore (<c>.arbc</c>), che si leggono e si scrivono anche con un editor di testo, e il blocco degli stessi valori nei PSD</summary>
public static class FileBilanciamento
{
   public const string Estensione = "arbc";

   private const int Versione = 1, GrandezzaMassima = 1 << 16;

   //Nove valori, se la luminosità resta e un byte per arrivare a un numero pari
   private const int GrandezzaBlocco = 20;

   private static readonly JsonSerializerOptions _opzioni = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

   private sealed record Contenuto(int BilanciamentoColore, Terna? Ombre, Terna? Mezzitoni, Terna? Luci, bool MantieniLuminosita = true);

   private sealed record Terna(int Rosso, int Verde, int Blu)
   {
      public static Terna Di(SpostamentoColori v) => new(v.Rosso, v.Verde, v.Blu);

      public SpostamentoColori Valori() => new(Rosso, Verde, Blu);
   }

   /// <summary>I valori di un file. Se non è uno di questi file, o è rovinato: <see cref="InvalidDataException"/></summary>
   public static BilanciamentoColore Leggi(string percorso)
   {
      if (new FileInfo(percorso).Length > GrandezzaMassima)
      {
         throw new InvalidDataException(percorso);
      }

      try
      {
         return JsonSerializer.Deserialize<Contenuto>(File.ReadAllText(percorso), _opzioni) is { BilanciamentoColore: Versione, Ombre: Terna ombre, Mezzitoni: Terna mezzi, Luci: Terna luci } letto
            ? new BilanciamentoColore(ombre.Valori(), mezzi.Valori(), luci.Valori(), letto.MantieniLuminosita).NeiLimiti()
            : throw new InvalidDataException("Non è un file di Bilanciamento colore di questa versione");
      }
      catch (JsonException ex)
      {
         throw new InvalidDataException(percorso, ex);
      }
   }

   public static void Scrivi(string percorso, BilanciamentoColore valori) =>
      File.WriteAllText(percorso, JsonSerializer.Serialize(new Contenuto(Versione, Terna.Di(valori.Ombre), Terna.Di(valori.Mezzitoni), Terna.Di(valori.Luci), valori.MantieniLuminosita), _opzioni));

   /// <summary>Il blocco di un PSD: ombre, mezzi toni e luci, ognuno con rosso, verde e blu, e se la luminosità resta</summary>
   internal static byte[] Blocco(BilanciamentoColore valori)
   {
      byte[] dati = new byte[GrandezzaBlocco];
      int posto = 0;
      foreach (SpostamentoColori fascia in new[] { valori.Ombre, valori.Mezzitoni, valori.Luci })
      {
         for (int c = 0; c < 3; c++)
         {
            BinaryPrimitives.WriteInt16BigEndian(dati.AsSpan(posto), (short)fascia[c]);
            posto += 2;
         }
      }

      dati[posto] = valori.MantieniLuminosita ? (byte)1 : (byte)0;
      return dati;
   }
}
