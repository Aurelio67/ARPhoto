using System.Buffers.Binary;
using ARPhoto.Modello;

namespace ARPhoto.Servizi;

/// <summary>
/// I file con i valori dei livelli tonali (<c>.alv</c>): la versione, cinque numeri per ogni canale (nero, bianco, uscita del nero e del bianco, gamma per cento), prima tutti insieme e poi uno per uno,
/// e in fondo altri canali che qui non servono. Lo stesso blocco sta nei PSD
/// </summary>
public static class FileToni
{
   public const string Estensione = "alv";

   private const int Versione = 2, VersioneSeguito = 3;
   private const int Record = 29, RecordInTutto = 62, Numeri = 5, NumeroGrande = 2;
   private const int GrandezzaMassima = 1 << 16;

   private static ReadOnlySpan<byte> Seguito => "Lvls"u8;

   /// <summary>I valori di un file. Se non è uno di questi file, o è rovinato: <see cref="InvalidDataException"/></summary>
   public static LivelliTonali Leggi(string percorso)
   {
      if (new FileInfo(percorso).Length > GrandezzaMassima)
      {
         throw new InvalidDataException(percorso);
      }

      return DaByte(File.ReadAllBytes(percorso));
   }

   public static void Scrivi(string percorso, LivelliTonali livelli) => File.WriteAllBytes(percorso, InByte(livelli));

   internal static LivelliTonali DaByte(ReadOnlySpan<byte> letto)
   {
      if (letto.Length < NumeroGrande + (Record * Numeri * NumeroGrande) || BinaryPrimitives.ReadUInt16BigEndian(letto) != Versione)
      {
         throw new InvalidDataException("Non è un file di livelli di questa versione");
      }

      ToniCanale[] canali = new ToniCanale[LivelliTonali.Neutri.Canali.Count];
      for (int c = 0; c < canali.Length; c++)
      {
         int[] numeri = new int[Numeri];
         for (int n = 0; n < Numeri; n++)
         {
            numeri[n] = BinaryPrimitives.ReadUInt16BigEndian(letto[(NumeroGrande * (1 + (c * Numeri) + n))..]);
         }

         canali[c] = new ToniCanale(numeri[0], numeri[4] / 100.0, numeri[1], numeri[2], numeri[3]).NeiLimiti();
      }

      return LivelliTonali.DaCanali(canali);
   }

   internal static byte[] InByte(LivelliTonali livelli)
   {
      using MemoryStream uscita = new();
      ScrittoreVoci s = new(uscita);
      s.U16(Versione);
      for (int i = 0; i < Record; i++)
      {
         Canale(i < livelli.Canali.Count ? livelli.Canali[i] : ToniCanale.Neutro);
      }

      uscita.Write(Seguito);
      s.U16(VersioneSeguito);
      s.U16(RecordInTutto);
      for (int i = Record; i < RecordInTutto; i++)
      {
         Canale(ToniCanale.Neutro);
      }

      return uscita.ToArray();

      void Canale(ToniCanale toni)
      {
         s.U16(toni.Nero);
         s.U16(toni.Bianco);
         s.U16(toni.UscitaNero);
         s.U16(toni.UscitaBianco);
         s.U16((int)Math.Round(toni.Gamma * 100));
      }
   }
}
