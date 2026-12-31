using System.Buffers.Binary;
using ARPhoto.Modello;

namespace ARPhoto.Servizi;

/// <summary>
/// I file con i valori di Colore selettivo (<c>.asv</c>), e lo stesso blocco nei PSD: la versione, il metodo (0 relativo, 1 assoluto) e dieci righe di quattro numeri a 16 bit (ciano, magenta, giallo e nero).
/// La prima riga non serve e resta a zero; le altre sono i nove gruppi di colori
/// </summary>
public static class FileSelettivo
{
   public const string Estensione = "asv";

   private const int Versione = 1, Intestazione = 4, Righe = 10, Colonne = 4;

   private const int Grandezza = Intestazione + (Righe * Colonne * sizeof(short));

   /// <summary>I valori di un file. Se non è uno di questi file, o è rovinato: <see cref="InvalidDataException"/></summary>
   public static ColoreSelettivo Leggi(string percorso) => new FileInfo(percorso).Length == Grandezza ? DaByte(File.ReadAllBytes(percorso)) : throw new InvalidDataException(percorso);

   public static void Scrivi(string percorso, ColoreSelettivo valori) => File.WriteAllBytes(percorso, InByte(valori));

   internal static ColoreSelettivo DaByte(byte[] letto)
   {
      if (letto.Length != Grandezza || Numero(0) != Versione || Numero(2) is not (0 or 1))
      {
         throw new InvalidDataException("Non è un file di Colore selettivo di questa versione");
      }

      InchiostriColore[] gruppi = [.. Enumerable.Range(1, Righe - 1).Select(r => new InchiostriColore(Valore(r, 0), Valore(r, 1), Valore(r, 2), Valore(r, 3)))];
      //Fuori dai limiti non sono inchiostri: il file è di un altro tipo, grande uguale
      return gruppi.All(g => g == g.NeiLimiti()) ? ColoreSelettivo.Da(gruppi, Numero(2) == 1) : throw new InvalidDataException("I valori di Colore selettivo sono fuori dai limiti");

      int Valore(int r, int c) => Numero(Intestazione + (((r * Colonne) + c) * sizeof(short)));

      int Numero(int posto) => BinaryPrimitives.ReadInt16BigEndian(letto.AsSpan(posto));
   }

   /// <summary>I byte di un file e del blocco di un PSD</summary>
   internal static byte[] InByte(ColoreSelettivo valori)
   {
      byte[] dati = new byte[Grandezza];
      int posto = 0;
      InchiostriColore[] righe = [default, .. valori.NeiLimiti().Gruppi];
      foreach (int numero in new[] { Versione, valori.Assoluto ? 1 : 0 }.Concat(righe.SelectMany(g => new[] { g.Ciano, g.Magenta, g.Giallo, g.Nero })))
      {
         BinaryPrimitives.WriteInt16BigEndian(dati.AsSpan(posto), (short)numero);
         posto += sizeof(short);
      }

      return dati;
   }
}
