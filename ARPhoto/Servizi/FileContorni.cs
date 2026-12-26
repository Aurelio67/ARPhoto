using System.Buffers.Binary;
using System.Text;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;

namespace ARPhoto.Servizi;

/// <summary>
/// I file con un elenco di contorni (<c>.shc</c>): firma, versione, quanti sono e, per ognuno, il nome e i punti con l'uscita prima dell'ingresso
/// e poi un byte ciascuno, 1 se la curva lì è morbida e 0 se fa un angolo. I numeri sono scritti dal byte più alto
/// </summary>
public static class FileContorni
{
   public const string Estensione = "shc";

   private const int ContorniMassimi = 10000;
   private const long GrandezzaMassima = 16 << 20;

   private static ReadOnlySpan<byte> Firma => "8BFS"u8;

   /// <summary>I contorni di un file. Se non è uno di questi file, o è rovinato: <see cref="InvalidDataException"/></summary>
   public static IReadOnlyList<Contorno> Leggi(string percorso)
   {
      if (new FileInfo(percorso).Length > GrandezzaMassima)
      {
         throw new InvalidDataException(percorso);
      }

      return DaByte(File.ReadAllBytes(percorso));
   }

   internal static IReadOnlyList<Contorno> DaByte(ReadOnlySpan<byte> letto)
   {
      Lettore r = new(letto);
      if (!r.Prendi(4).SequenceEqual(Firma) || r.U16() != 1)
      {
         throw new InvalidDataException("Firma dei contorni assente");
      }

      uint quanti = r.U32();
      if (quanti > ContorniMassimi)
      {
         throw new InvalidDataException("Troppi contorni");
      }

      List<Contorno> contorni = [];
      for (uint i = 0; i < quanti; i++)
      {
         _ = r.U32();
         uint caratteri = r.U32();
         if (caratteri > 4096)
         {
            throw new InvalidDataException("Nome troppo lungo");
         }

         string nome = Encoding.BigEndianUnicode.GetString(r.Prendi((int)caratteri * 2)).TrimEnd('\0');
         //Un nome può avere davanti la chiave con cui si traduce: "$$$/chiave=Nome"
         if (nome.StartsWith("$$$", StringComparison.Ordinal))
         {
            nome = nome[(nome.LastIndexOf('=') + 1)..];
         }

         _ = r.U16();
         int punti = r.U16();
         ReadOnlySpan<byte> posti = r.Prendi(punti * 4), morbidi = r.Prendi(punti);
         _ = r.Prendi(8);
         PuntoContorno[] curva = new PuntoContorno[punti];
         for (int p = 0; p < punti; p++)
         {
            curva[p] = new(BinaryPrimitives.ReadUInt16BigEndian(posti[((p * 4) + 2)..]), BinaryPrimitives.ReadUInt16BigEndian(posti[(p * 4)..]), morbidi[p] == 0);
         }

         contorni.Add(new Contorno(nome.TrimStart(ContorniInclusi.Segno), curva));
      }

      return contorni;
   }

   public static void Scrivi(string percorso, IReadOnlyList<Contorno> contorni) => File.WriteAllBytes(percorso, InByte(contorni));

   internal static byte[] InByte(IReadOnlyList<Contorno> contorni)
   {
      using MemoryStream uscita = new();
      uscita.Write(Firma);
      U16(1);
      U32(contorni.Count);
      foreach (Contorno contorno in contorni)
      {
         //I nomi inclusi si scrivono come si leggono: chi apre il file non ha le loro chiavi
         string nome = (ContorniInclusi.Testo(contorno.Nome) is (string chiave, string italiano) ? Lingua.Istanza.T(chiave, italiano) : contorno.Nome) + '\0';
         U32(2);
         U32(nome.Length);
         uscita.Write(Encoding.BigEndianUnicode.GetBytes(nome));
         U16(2);
         U16(contorno.Punti.Count);
         foreach (PuntoContorno punto in contorno.Punti)
         {
            U16(punto.Uscita);
            U16(punto.Ingresso);
         }

         foreach (PuntoContorno punto in contorno.Punti)
         {
            uscita.WriteByte(punto.Angolo ? (byte)0 : (byte)1);
         }

         uscita.Write(new byte[8]);
      }

      return uscita.ToArray();

      void U16(int valore) => uscita.Write([(byte)(valore >> 8), (byte)valore]);

      void U32(int valore)
      {
         U16(valore >> 16);
         U16(valore & 0xFFFF);
      }
   }

   private ref struct Lettore(ReadOnlySpan<byte> tutto)
   {
      private ReadOnlySpan<byte> _resto = tutto;

      public ReadOnlySpan<byte> Prendi(int quanti)
      {
         if (quanti > _resto.Length)
         {
            throw new InvalidDataException("Il file finisce prima del previsto");
         }

         ReadOnlySpan<byte> presi = _resto[..quanti];
         _resto = _resto[quanti..];
         return presi;
      }

      public int U16() => BinaryPrimitives.ReadUInt16BigEndian(Prendi(2));

      public uint U32() => BinaryPrimitives.ReadUInt32BigEndian(Prendi(4));
   }
}
