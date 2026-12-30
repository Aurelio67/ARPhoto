using ARPhoto.Modello;
using SkiaSharp;

namespace ARPhoto.Servizi;

/// <summary>I file con i valori di Bianco e nero (<c>.blw</c>): un descrittore con i sei valori, se i grigi hanno una tinta e il suo colore. Nei PSD c'è lo stesso blocco</summary>
public static class FileBiancoENero
{
   public const string Estensione = "blw";

   private const int GrandezzaMassima = 1 << 16, Voci = 10;

   //Che valori sono: quelli di partenza o altri
   private const int DiPartenza = 1, Personali = 4;

   private static readonly string[] _colori = ["Rd  ", "Yllw", "Grn ", "Cyn ", "Bl  ", "Mgnt"];

   /// <summary>I valori di un file. Se non è uno di questi file, o è rovinato: <see cref="InvalidDataException"/></summary>
   public static BiancoENero Leggi(string percorso)
   {
      if (new FileInfo(percorso).Length > GrandezzaMassima)
      {
         throw new InvalidDataException(percorso);
      }

      return DaByte(File.ReadAllBytes(percorso));
   }

   public static void Scrivi(string percorso, BiancoENero valori) => File.WriteAllBytes(percorso, InByte(valori));

   internal static BiancoENero DaByte(byte[] letto)
   {
      LettoreVoci r = new(letto);
      if (r.U32() != LettoreVoci.Versione)
      {
         throw new InvalidDataException("Non è un file di Bianco e nero di questa versione");
      }

      Dictionary<string, object?> voci = r.Oggetto(0);
      int[] valori = [.. _colori.Select(c => Numero(voci, c))];
      BiancoENero nuovi = new BiancoENero(valori[0], valori[1], valori[2], valori[3], valori[4], valori[5]) { ConTinta = voci.GetValueOrDefault("useTint") is true }.NeiLimiti();
      return voci.GetValueOrDefault("tintColor") is Dictionary<string, object?> colore
         ? nuovi.ConColore(new SKColor(Canale(Numero(colore, "Rd  ")), Canale(Numero(colore, "Grn ")), Canale(Numero(colore, "Bl  ")))) : nuovi;

      static byte Canale(int valore) => (byte)Math.Clamp(valore, 0, byte.MaxValue);
   }

   private static int Numero(Dictionary<string, object?> voci, string chiave) => voci.GetValueOrDefault(chiave) is double valore && double.IsFinite(valore)
      ? (int)Math.Clamp(Math.Round(valore, MidpointRounding.AwayFromZero), short.MinValue, short.MaxValue) : throw new InvalidDataException("Manca un valore: " + chiave.Trim());

   /// <summary>Il descrittore, com'è in un file e nel blocco di un PSD</summary>
   internal static byte[] InByte(BiancoENero valori)
   {
      using MemoryStream uscita = new();
      ScrittoreVoci s = new(uscita);
      s.U32(LettoreVoci.Versione);
      s.Inizio("null", Voci);
      for (int i = 0; i < _colori.Length; i++)
      {
         s.Intero(_colori[i], valori.Valori[i]);
      }

      s.Vero("useTint", valori.ConTinta);
      //Un colore a numeri interi: è quello che si vede
      SKColor colore = valori.Colore;
      s.Oggetto("tintColor", "RGBC", 3);
      s.Virgola("Rd  ", colore.Red);
      s.Virgola("Grn ", colore.Green);
      s.Virgola("Bl  ", colore.Blue);
      s.Intero("bwPresetKind", valori == BiancoENero.Neutri ? DiPartenza : Personali);
      s.Testo("blackAndWhitePresetFileName", string.Empty);
      return uscita.ToArray();
   }
}
