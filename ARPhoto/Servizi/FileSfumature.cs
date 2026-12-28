using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using SkiaSharp;

namespace ARPhoto.Servizi;

/// <summary>
/// I file con un elenco di sfumature (<c>.grd</c>): firma, versione e un descrittore, cioè voci con una chiave, un tipo e un valore, come gli effetti nel PSD.
/// Si legge anche quello che non serve, per saltarlo; i colori possono essere in RGB, tonalità e saturazione, Lab, quadricromia o grigi
/// </summary>
public static class FileSfumature
{
   public const string Estensione = "grd";

   private const int Versione = 5;
   private const long GrandezzaMassima = 64 << 20;

   private static ReadOnlySpan<byte> Firma => "8BGR"u8;

   /// <summary>Le sfumature di un file. Se non è uno di questi file, o è rovinato: <see cref="InvalidDataException"/></summary>
   public static IReadOnlyList<Gradiente> Leggi(string percorso)
   {
      if (new FileInfo(percorso).Length > GrandezzaMassima)
      {
         throw new InvalidDataException(percorso);
      }

      return DaByte(File.ReadAllBytes(percorso));
   }

   internal static IReadOnlyList<Gradiente> DaByte(ReadOnlySpan<byte> letto)
   {
      LettoreVoci r = new(letto);
      if (!r.Prendi(4).SequenceEqual(Firma) || r.U16() != Versione || r.U32() != LettoreVoci.Versione)
      {
         throw new InvalidDataException("Non è un file di sfumature di questa versione");
      }

      if (r.Oggetto(0).GetValueOrDefault("GrdL") is not List<object?> elenco)
      {
         throw new InvalidDataException("Elenco delle sfumature assente");
      }

      List<Gradiente> sfumature = [];
      foreach (Dictionary<string, object?> voce in elenco.OfType<Dictionary<string, object?>>())
      {
         if (Sfumatura(voce.GetValueOrDefault("Grad") as Dictionary<string, object?> ?? voce) is Gradiente letta)
         {
            sfumature.Add(letta);
         }
      }

      return sfumature;
   }

   public static void Scrivi(string percorso, IReadOnlyList<Gradiente> sfumature) => File.WriteAllBytes(percorso, InByte(sfumature));

   internal static byte[] InByte(IReadOnlyList<Gradiente> sfumature)
   {
      using MemoryStream uscita = new();
      ScrittoreVoci s = new(uscita);
      uscita.Write(Firma);
      s.U16(Versione);
      s.U32(LettoreVoci.Versione);
      s.Inizio("null", 1);
      s.Elenco("GrdL", sfumature.Count);
      foreach (Gradiente sfumatura in sfumature)
      {
         s.Voce("Grdn", 1, "Gradient");
         s.Oggetto("Grad", "Grdn", sfumatura.Rumore is null ? 5 : 9);
         //I nomi inclusi si scrivono come si leggono: chi apre il file non ha le loro chiavi
         s.Testo("Nm  ", GradientiInclusi.Testo(sfumatura.Nome) is (string chiave, string italiano) ? Lingua.Istanza.T(chiave, italiano) : sfumatura.Nome);
         if (sfumatura.Rumore is Rumore rumore)
         {
            s.Scelta("GrdF", "GrdF", "ClNs");
            s.Vero("ShTr", rumore.ConTrasparenza);
            s.Vero("VctC", rumore.LimitaColori);
            s.Scelta("ClrS", "ClrS", rumore.Modello switch { ModelloColoreRumore.Hsb => "HSBl", ModelloColoreRumore.Lab => "LbCl", _ => "RGBC" });
            s.Intero("RndS", rumore.Seme);
            s.Intero("Smth", rumore.Rugosita * Gradiente.Lunghezza / 100);
            s.Interi("Mnm ", [.. rumore.Minimi, 0]);
            s.Interi("Mxm ", [.. rumore.Massimi, 100]);
            continue;
         }

         s.Scelta("GrdF", "GrdF", "CstS");
         s.Virgola("Intr", sfumatura.Morbidezza * Gradiente.Lunghezza / 100.0);
         s.Elenco("Clrs", sfumatura.Colori.Count);
         foreach (PuntoColore punto in sfumatura.Colori)
         {
            bool scelto = punto.Origine == OrigineColore.Scelto;
            s.Voce("Clrt", scelto ? 4 : 3);
            if (scelto)
            {
               s.Oggetto("Clr ", "RGBC", 3);
               s.Virgola("Rd  ", punto.Colore.Red);
               s.Virgola("Grn ", punto.Colore.Green);
               s.Virgola("Bl  ", punto.Colore.Blue);
            }

            s.Scelta("Type", "Clry", punto.Origine switch { OrigineColore.PrimoPiano => "FrgC", OrigineColore.Sfondo => "BckC", _ => "UsrS" });
            s.Intero("Lctn", punto.Posto);
            s.Intero("Mdpn", punto.Medio);
         }

         s.Elenco("Trns", sfumatura.Opacita.Count);
         foreach (PuntoOpacita punto in sfumatura.Opacita)
         {
            s.Voce("TrnS", 3);
            s.Percento("Opct", punto.Opacita);
            s.Intero("Lctn", punto.Posto);
            s.Intero("Mdpn", punto.Medio);
         }
      }

      return uscita.ToArray();
   }

   /// <summary>Una sfumatura descritta in un file; null se non ha colori</summary>
   internal static Gradiente? Sfumatura(Dictionary<string, object?> dati)
   {
      string nome = dati.GetValueOrDefault("Nm  ") as string ?? string.Empty;
      //Un nome può avere davanti la chiave con cui si traduce: "$$$/chiave=Nome"
      if (nome.StartsWith("$$$", StringComparison.Ordinal))
      {
         nome = nome[(nome.LastIndexOf('=') + 1)..];
      }

      nome = nome.TrimStart(GradientiInclusi.Segno);
      if (dati.GetValueOrDefault("GrdF") is "ClNs")
      {
         ModelloColoreRumore modello = dati.GetValueOrDefault("ClrS") switch { "HSBl" => ModelloColoreRumore.Hsb, "LbCl" => ModelloColoreRumore.Lab, _ => ModelloColoreRumore.Rgb };
         Rumore rumore = new((int)Numero(dati, "RndS"), Percento(Numero(dati, "Smth") * 100 / Gradiente.Lunghezza), modello, Tre(dati, "Mnm ", 0), Tre(dati, "Mxm ", 100),
            dati.GetValueOrDefault("VctC") is true, dati.GetValueOrDefault("ShTr") is true);
         return new(nome, null, null, 100, rumore);
      }

      PuntoColore[] colori = [.. Punti(dati, "Clrs").Select(Colore)];
      PuntoOpacita[] opacita = [.. Punti(dati, "Trns").Select(p => new PuntoOpacita(Posto(p), Percento(Numero(p, "Opct")), Medio(p)))];
      return colori.Length == 0 ? null : new(nome, colori, opacita, Percento(Numero(dati, "Intr", Gradiente.Lunghezza) * 100 / Gradiente.Lunghezza));
   }

   private static IEnumerable<Dictionary<string, object?>> Punti(Dictionary<string, object?> dati, string chiave) =>
      (dati.GetValueOrDefault(chiave) as List<object?> ?? []).OfType<Dictionary<string, object?>>();

   private static int[] Tre(Dictionary<string, object?> dati, string chiave, int mancante)
   {
      List<object?> valori = dati.GetValueOrDefault(chiave) as List<object?> ?? [];
      return [.. Enumerable.Range(0, 3).Select(i => i < valori.Count && valori[i] is double v ? Percento(v) : mancante)];
   }

   private static int Posto(Dictionary<string, object?> punto) => (int)Math.Round(Numero(punto, "Lctn"));

   private static int Medio(Dictionary<string, object?> punto) => (int)Math.Round(Numero(punto, "Mdpn", 50));

   private static int Percento(double valore) => (int)Math.Round(Math.Clamp(valore, 0, 100));

   private static double Numero(Dictionary<string, object?> dati, string chiave, double mancante = 0) =>
      dati.GetValueOrDefault(chiave) is double valore && double.IsFinite(valore) ? Math.Clamp(valore, int.MinValue, int.MaxValue) : mancante;

   private static PuntoColore Colore(Dictionary<string, object?> punto)
   {
      OrigineColore origine = punto.GetValueOrDefault("Type") switch { "FrgC" => OrigineColore.PrimoPiano, "BckC" => OrigineColore.Sfondo, _ => OrigineColore.Scelto };
      SKColor colore = origine switch
      {
         OrigineColore.PrimoPiano => SKColors.Black,
         OrigineColore.Sfondo => SKColors.White,
         _ => InRgb(punto.GetValueOrDefault("Clr ") as Dictionary<string, object?> ?? [])
      };
      return new(Posto(punto), colore, Medio(punto), origine);
   }

   /// <summary>Un colore: le voci dicono in che spazio è. Senza voci conosciute diventa nero</summary>
   internal static SKColor InRgb(Dictionary<string, object?> c)
   {
      if (c.ContainsKey("Rd  "))
      {
         return new(Byte(Numero(c, "Rd  ")), Byte(Numero(c, "Grn ")), Byte(Numero(c, "Bl  ")));
      }

      if (c.ContainsKey("Strt"))
      {
         return SKColor.FromHsv((float)(((Numero(c, "H   ") % 360) + 360) % 360), Percento(Numero(c, "Strt")), Percento(Numero(c, "Brgh")));
      }

      if (c.ContainsKey("Cyn "))
      {
         double luce = 2.55 * (1 - (Percento(Numero(c, "Blck")) / 100.0));
         return new(Byte((100 - Percento(Numero(c, "Cyn "))) * luce), Byte((100 - Percento(Numero(c, "Mgnt"))) * luce), Byte((100 - Percento(Numero(c, "Ylw "))) * luce));
      }

      if (c.ContainsKey("Lmnc"))
      {
         double[] rgb = RampaSfumatura.DaLab(Numero(c, "Lmnc"), Numero(c, "A   "), Numero(c, "B   "));
         return new(Byte(rgb[0] * 255), Byte(rgb[1] * 255), Byte(rgb[2] * 255));
      }

      byte grigio = Byte((100 - Numero(c, "Gry ", 100)) * 2.55);
      return new(grigio, grigio, grigio);

      static byte Byte(double valore) => (byte)Math.Round(Math.Clamp(valore, 0, 255));
   }
}
