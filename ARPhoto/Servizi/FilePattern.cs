using System.Text;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi.Salvataggio;

namespace ARPhoto.Servizi;

/// <summary>
/// I file con un elenco di pattern (<c>.pat</c>): firma, versione, un pattern dopo l'altro e, in fondo, un descrittore con i gruppi. Gli stessi blocchi stanno
/// nei PSD, per gli effetti che usano un pattern. Si leggono in RGB, a tavolozza, in grigi, in quadricromia e in Lab, a 8 o 16 bit
/// </summary>
public static class FilePattern
{
   public const string Estensione = "pat";

   private const int Versione = 1;
   private const int VersionePixel = 3;
   private const int Canali = 24;
   //L'opacità sta dopo i canali del colore e quello della maschera
   private const int PostoOpacita = Canali + 1;
   private const int PatternMassimi = 10000;
   private const int LatoMassimo = 30000;
   private const long GrandezzaMassima = 1L << 30;

   private const int Grigi = 1, Tavolozza = 2, Rgb = 3, Quadricromia = 4, Multicanale = 7, Lab = 9;

   private static ReadOnlySpan<byte> Firma => "8BPT"u8;

   private static ReadOnlySpan<byte> Gruppi => "8BIMphry"u8;

   /// <summary>I pattern di un file, nei loro gruppi: quello senza nome ha i pattern fuori da ogni gruppo. Se non è uno di questi file, o è rovinato: <see cref="InvalidDataException"/></summary>
   public static IReadOnlyList<GruppoPattern> Leggi(string percorso)
   {
      if (new FileInfo(percorso).Length > GrandezzaMassima)
      {
         throw new InvalidDataException(percorso);
      }

      return DaByte(File.ReadAllBytes(percorso));
   }

   internal static IReadOnlyList<GruppoPattern> DaByte(ReadOnlySpan<byte> letto)
   {
      LettoreVoci r = new(letto);
      if (!r.Prendi(4).SequenceEqual(Firma) || r.U16() != Versione)
      {
         throw new InvalidDataException("Non è un file di pattern di questa versione");
      }

      int quanti = r.U32();
      if (quanti is < 0 or > PatternMassimi)
      {
         throw new InvalidDataException("Troppi pattern");
      }

      //Uno che non si sa leggere lascia il suo posto vuoto: i gruppi contano anche lui
      Pattern?[] pattern = new Pattern?[quanti];
      for (int i = 0; i < quanti; i++)
      {
         pattern[i] = Uno(ref r, out _);
      }

      List<GruppoPattern> gruppi = [];
      List<Pattern> sciolti = [];
      int posto = 0;
      if (r.Restano > Gruppi.Length + 8 && r.Prendi(Gruppi.Length).SequenceEqual(Gruppi))
      {
         _ = r.U32();
         List<object?> voci = r.U32() == LettoreVoci.Versione ? r.Oggetto(0).GetValueOrDefault("hierarchy") as List<object?> ?? [] : [];
         Stack<List<Pattern>> aperti = new();
         foreach (Dictionary<string, object?> voce in voci.OfType<Dictionary<string, object?>>())
         {
            switch (voce[LettoreVoci.Classe])
            {
               case "Grup":
                  aperti.Push([]);
                  gruppi.Add(new(Nome(voce.GetValueOrDefault("Nm  ") as string ?? string.Empty), aperti.Peek()));
                  break;
               case "groupEnd":
                  _ = aperti.TryPop(out _);
                  break;
               case "preset" when posto < quanti:
                  if (pattern[posto++] is Pattern suo)
                  {
                     (aperti.TryPeek(out List<Pattern>? gruppo) ? gruppo : sciolti).Add(suo);
                  }

                  break;
            }
         }
      }

      sciolti.AddRange(pattern.Skip(posto).OfType<Pattern>());
      return [.. gruppi.Prepend(new(string.Empty, sciolti)).Where(g => g.Pattern.Count > 0)];
   }

   public static void Scrivi(string percorso, IReadOnlyList<GruppoPattern> gruppi) => File.WriteAllBytes(percorso, InByte(gruppi));

   /// <param name="gruppi">Quelli senza nome restano fuori da ogni gruppo</param>
   internal static byte[] InByte(IReadOnlyList<GruppoPattern> gruppi)
   {
      using MemoryStream uscita = new();
      ScrittoreVoci s = new(uscita);
      uscita.Write(Firma);
      s.U16(Versione);
      s.U32(gruppi.Sum(g => g.Pattern.Count));
      foreach (Pattern pattern in gruppi.SelectMany(g => g.Pattern))
      {
         //I nomi inclusi si scrivono come si leggono: chi apre il file non ha le loro chiavi
         Scrivi(uscita, pattern, Scritto(pattern.Nome));
      }

      if (gruppi.Any(g => g.Nome.Length > 0))
      {
         using MemoryStream albero = new();
         ScrittoreVoci a = new(albero);
         a.U32(LettoreVoci.Versione);
         a.Inizio("null", 1);
         a.Elenco("hierarchy", gruppi.Sum(g => g.Pattern.Count + (g.Nome.Length > 0 ? 2 : 0)));
         foreach (GruppoPattern gruppo in gruppi)
         {
            if (gruppo.Nome.Length > 0)
            {
               a.Voce("Grup", 1);
               a.Testo("Nm  ", Scritto(gruppo.Nome));
            }

            for (int i = 0; i < gruppo.Pattern.Count; i++)
            {
               a.Voce("preset", 0);
            }

            if (gruppo.Nome.Length > 0)
            {
               a.Voce("groupEnd", 0);
            }
         }

         uscita.Write(Gruppi);
         s.U32((int)albero.Length);
         albero.WriteTo(uscita);
      }

      return uscita.ToArray();
   }

   /// <summary>Un pattern come sta nei file: intestazione, nome, identità e un canale dopo l'altro</summary>
   internal static void Scrivi(MemoryStream uscita, Pattern pattern, string nome)
   {
      Mattonella disegno = pattern.Disegno;
      ScrittoreVoci s = new(uscita);
      s.U32(Versione);
      s.U32(Rgb);
      s.U16(disegno.Altezza);
      s.U16(disegno.Larghezza);
      s.Unicode(nome);
      uscita.WriteByte((byte)pattern.Id.Length);
      uscita.Write(Encoding.ASCII.GetBytes(pattern.Id));

      using MemoryStream canali = new();
      ScrittoreVoci c = new(canali);
      Riquadro(c);
      c.U32(Canali);
      for (int posto = 0; posto < Canali + 2; posto++)
      {
         int bit = posto switch { 0 => 16, 1 => 8, 2 => 0, PostoOpacita when disegno.ConTrasparenza => 24, _ => -1 };
         if (bit < 0)
         {
            c.U32(0);
            continue;
         }

         byte[] pixel = Canale(disegno, bit, out bool compressi);
         c.U32(1);
         c.U32(pixel.Length + 23);
         c.U32(8);
         Riquadro(c);
         c.U16(8);
         canali.WriteByte(compressi ? (byte)1 : (byte)0);
         canali.Write(pixel);
      }

      s.U32(VersionePixel);
      s.U32((int)canali.Length);
      canali.WriteTo(uscita);

      void Riquadro(ScrittoreVoci dove)
      {
         dove.U32(0);
         dove.U32(0);
         dove.U32(disegno.Altezza);
         dove.U32(disegno.Larghezza);
      }
   }

   //Un nome per un file: di uno incluso quello che si legge, di uno senza nome quello del programma
   internal static string Scritto(string nome) => PatternInclusi.Testo(nome) is (string chiave, string italiano) ? Lingua.Istanza.T(chiave, italiano) : nome.Length == 0 ? "ARPhoto" : nome;

   //Le righe di un canale; compresse solo se occupano meno
   private static byte[] Canale(Mattonella disegno, int bit, out bool compressi)
   {
      int larghezza = disegno.Larghezza, altezza = disegno.Altezza;
      byte[] interi = new byte[larghezza * altezza];
      for (int i = 0; i < interi.Length; i++)
      {
         interi[i] = (byte)(disegno.Colori[i] >> bit);
      }

      byte[][] righe = new byte[altezza][];
      _ = Parallel.For(0, altezza, y => righe[y] = FormatoPsd.PackBits(interi.AsSpan(y * larghezza, larghezza).ToArray()));
      compressi = righe.Sum(r => (long)r.Length + 2) < interi.Length;
      if (!compressi)
      {
         return interi;
      }

      using MemoryStream dati = new();
      ScrittoreVoci s = new(dati);
      Array.ForEach(righe, r => s.U16(r.Length));
      Array.ForEach(righe, r => dati.Write(r));
      return dati.ToArray();
   }

   /// <summary>Il contrario di <see cref="Scrivi(MemoryStream, Pattern, string)"/>; null se il disegno non si sa leggere</summary>
   /// <param name="id">L'identità che ha nel file: con quella lo chiamano gli effetti</param>
   internal static Pattern? Uno(ref LettoreVoci r, out string id)
   {
      int versione = r.U32(), modo = r.U32(), altezza = r.U16(), larghezza = r.U16();
      if (versione != Versione)
      {
         throw new InvalidDataException("Versione di pattern sconosciuta");
      }

      string nome = Nome(r.Unicode());
      id = Encoding.ASCII.GetString(r.Prendi(r.U8()));
      //Tre byte per ognuno dei 256 colori, poi quanti sono e quale è trasparente
      ReadOnlySpan<byte> tavolozza = modo == Tavolozza ? r.Prendi(772) : [];
      _ = r.U32();
      LettoreVoci pixel = new(r.Prendi(r.U32()));
      if (larghezza is < 1 or > LatoMassimo || altezza is < 1 or > LatoMassimo || (long)larghezza * altezza > Pattern.PixelMassimi || modo is not (Grigi or Tavolozza or Rgb or Quadricromia or Multicanale or Lab))
      {
         return null;
      }

      _ = pixel.Prendi(16);
      int canali = pixel.U32();
      byte[]?[] letti = new byte[]?[4];
      byte[]? opacita = null;
      for (int posto = 0; posto < canali + 2 && pixel.Restano >= 4; posto++)
      {
         if (pixel.U32() == 0)
         {
            continue;
         }

         int lunghi = pixel.U32();
         if (lunghi == 0)
         {
            continue;
         }

         LettoreVoci canale = new(pixel.Prendi(lunghi));
         if (posto < letti.Length)
         {
            letti[posto] = Canale(ref canale, larghezza, altezza);
         }
         else if (posto == canali + 1)
         {
            opacita = Canale(ref canale, larghezza, altezza);
         }
      }

      uint[] colori = new uint[larghezza * altezza];
      for (int i = 0; i < colori.Length; i++)
      {
         int a = letti[0]?[i] ?? 0, b = letti[1]?[i] ?? 0, c = letti[2]?[i] ?? 0, k = letti[3]?[i] ?? 255;
         (int rosso, int verde, int blu) = modo switch
         {
            Rgb => (a, b, c),
            Tavolozza => (tavolozza[a * 3], tavolozza[(a * 3) + 1], tavolozza[(a * 3) + 2]),
            //Gli inchiostri sono al rovescio: 255 è niente
            Quadricromia => (a * k / 255, b * k / 255, c * k / 255),
            Lab => InRgb(a, b, c),
            //Di più canali senza un colore si vede il primo, in grigio
            _ => (a, a, a)
         };
         colori[i] = ((uint)(opacita?[i] ?? 255) << 24) | ((uint)rosso << 16) | ((uint)verde << 8) | (uint)blu;
      }

      return new(nome, larghezza, altezza, colori);

      static (int, int, int) InRgb(int l, int a, int b)
      {
         double[] rgb = RampaSfumatura.DaLab(l / 2.55, a - 128, b - 128);
         return (Uno(rgb[0]), Uno(rgb[1]), Uno(rgb[2]));

         static int Uno(double valore) => (int)Math.Round(Math.Clamp(valore, 0, 1) * 255);
      }
   }

   //Un canale può coprire solo una parte del disegno; di uno a 16 bit conta il byte alto
   private static byte[]? Canale(ref LettoreVoci r, int larghezza, int altezza)
   {
      int bit = r.U32(), sopra = r.U32(), sinistra = r.U32(), sotto = r.U32(), destra = r.U32();
      _ = r.U16();
      bool compressi = r.U8() == 1;
      if (bit is not (8 or 16) || sopra < 0 || sinistra < 0 || sotto > altezza || destra > larghezza || sotto <= sopra || destra <= sinistra)
      {
         return null;
      }

      int passo = bit / 8, lunga = (destra - sinistra) * passo;
      int[] lunghe = new int[sotto - sopra];
      for (int y = 0; y < lunghe.Length; y++)
      {
         lunghe[y] = compressi ? r.U16() : lunga;
      }

      byte[] valori = new byte[larghezza * altezza], riga = new byte[lunga];
      for (int y = 0; y < lunghe.Length; y++)
      {
         ReadOnlySpan<byte> dati = r.Prendi(lunghe[y]);
         if (compressi)
         {
            Espandi(dati, riga);
         }
         else
         {
            dati.CopyTo(riga);
         }

         for (int x = 0; x < destra - sinistra; x++)
         {
            valori[((sopra + y) * larghezza) + sinistra + x] = riga[x * passo];
         }
      }

      return valori;
   }

   private static void Espandi(ReadOnlySpan<byte> dati, Span<byte> riga)
   {
      for (int i = 0, x = 0; i < dati.Length && x < riga.Length;)
      {
         int segno = (sbyte)dati[i++];
         if (segno == -128)
         {
            continue;
         }

         int quanti = Math.Min(segno >= 0 ? segno + 1 : 1 - segno, riga.Length - x), letti = segno >= 0 ? segno + 1 : 1;
         if (i + letti > dati.Length)
         {
            throw new InvalidDataException("Riga di pixel rovinata");
         }

         if (segno >= 0)
         {
            dati.Slice(i, quanti).CopyTo(riga[x..]);
         }
         else
         {
            riga.Slice(x, quanti).Fill(dati[i]);
         }

         i += letti;
         x += quanti;
      }
   }

   //Un nome può avere davanti la chiave con cui si traduce: "$$$/chiave=Nome"
   internal static string Nome(string letto) =>
      (letto.StartsWith("$$$", StringComparison.Ordinal) ? letto[(letto.LastIndexOf('=') + 1)..] : letto).Trim().TrimStart(PatternInclusi.Segno);
}
