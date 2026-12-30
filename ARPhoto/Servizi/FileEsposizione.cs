using System.Buffers.Binary;
using ARPhoto.Modello;

namespace ARPhoto.Servizi;

/// <summary>I file con i valori di un'esposizione (<c>.eap</c>): la versione e tre numeri con la virgola, esposizione, spostamento e gamma. Lo stesso blocco sta nei PSD</summary>
public static class FileEsposizione
{
   public const string Estensione = "eap";

   private const int Versione = 1, Grandezza = 14, GrandezzaMassima = 1 << 16;

   /// <summary>I valori di un file. Se non è uno di questi file, o è rovinato: <see cref="InvalidDataException"/></summary>
   public static EsposizioneLuce Leggi(string percorso)
   {
      if (new FileInfo(percorso).Length > GrandezzaMassima)
      {
         throw new InvalidDataException(percorso);
      }

      return DaByte(File.ReadAllBytes(percorso));
   }

   public static void Scrivi(string percorso, EsposizioneLuce valori) => File.WriteAllBytes(percorso, InByte(valori));

   internal static EsposizioneLuce DaByte(ReadOnlySpan<byte> letto)
   {
      if (letto.Length < Grandezza || BinaryPrimitives.ReadUInt16BigEndian(letto) != Versione)
      {
         throw new InvalidDataException("Non è un file di esposizione di questa versione");
      }

      float esposizione = BinaryPrimitives.ReadSingleBigEndian(letto[2..]), spostamento = BinaryPrimitives.ReadSingleBigEndian(letto[6..]), gamma = BinaryPrimitives.ReadSingleBigEndian(letto[10..]);
      return float.IsFinite(esposizione) && float.IsFinite(spostamento) && float.IsFinite(gamma) ? new EsposizioneLuce(esposizione, spostamento, gamma).NeiLimiti()
         : throw new InvalidDataException("Un valore non è un numero");
   }

   internal static byte[] InByte(EsposizioneLuce valori)
   {
      byte[] dati = new byte[Grandezza];
      BinaryPrimitives.WriteUInt16BigEndian(dati, Versione);
      BinaryPrimitives.WriteSingleBigEndian(dati.AsSpan(2), (float)valori.Esposizione);
      BinaryPrimitives.WriteSingleBigEndian(dati.AsSpan(6), (float)valori.Spostamento);
      BinaryPrimitives.WriteSingleBigEndian(dati.AsSpan(10), (float)valori.Gamma);
      return dati;
   }
}
