using System.Buffers.Binary;
using System.Text.Json;
using ARPhoto.Modello;

namespace ARPhoto.Servizi;

/// <summary>I file con un filtro fotografico (<c>.arph</c>), che si leggono e si scrivono anche con un editor di testo, e il blocco degli stessi valori nei PSD</summary>
public static class FileFiltro
{
   public const string Estensione = "arph";

   private const int Versione = 1, GrandezzaMassima = 1 << 16;

   //La versione del blocco, che il colore è in Lab e in quante parti si divide ogni suo valore
   private const int VersioneBlocco = 2, Lab = 7, Centesimi = 100;

   private const int GrandezzaBlocco = 20;

   private static readonly JsonSerializerOptions _opzioni = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

   private sealed record Contenuto(int FiltroFotografico, double? Chiarezza, double? A, double? B, int? Densita, bool MantieniLuminosita = true);

   /// <summary>I valori di un file. Se non è uno di questi file, o è rovinato: <see cref="InvalidDataException"/></summary>
   public static FiltroFotografico Leggi(string percorso)
   {
      if (new FileInfo(percorso).Length > GrandezzaMassima)
      {
         throw new InvalidDataException(percorso);
      }

      try
      {
         return JsonSerializer.Deserialize<Contenuto>(File.ReadAllText(percorso), _opzioni) is { FiltroFotografico: Versione, Chiarezza: double chiarezza, A: double a, B: double b, Densita: int densita } letto
            ? new FiltroFotografico(chiarezza, a, b, densita, letto.MantieniLuminosita).NeiLimiti()
            : throw new InvalidDataException("Non è un file di un filtro fotografico di questa versione");
      }
      catch (JsonException ex)
      {
         throw new InvalidDataException(percorso, ex);
      }
   }

   public static void Scrivi(string percorso, FiltroFotografico valori) =>
      File.WriteAllText(percorso, JsonSerializer.Serialize(new Contenuto(Versione, valori.Chiarezza, valori.A, valori.B, valori.Densita, valori.MantieniLuminosita), _opzioni));

   /// <summary>Il blocco di un PSD: il colore in Lab, la densità e se la luminosità resta</summary>
   internal static byte[] Blocco(FiltroFotografico valori)
   {
      byte[] dati = new byte[GrandezzaBlocco];
      BinaryPrimitives.WriteUInt16BigEndian(dati, VersioneBlocco);
      BinaryPrimitives.WriteUInt16BigEndian(dati.AsSpan(2), Lab);
      BinaryPrimitives.WriteUInt16BigEndian(dati.AsSpan(4), (ushort)Parti(valori.Chiarezza));
      BinaryPrimitives.WriteInt16BigEndian(dati.AsSpan(6), (short)Parti(valori.A));
      BinaryPrimitives.WriteInt16BigEndian(dati.AsSpan(8), (short)Parti(valori.B));
      //Un quarto valore del colore, che in Lab non c'è
      BinaryPrimitives.WriteInt32BigEndian(dati.AsSpan(12), valori.Densita);
      dati[16] = valori.MantieniLuminosita ? (byte)1 : (byte)0;
      return dati;

      static int Parti(double valore) => (int)Math.Round(valore * Centesimi, MidpointRounding.AwayFromZero);
   }
}
