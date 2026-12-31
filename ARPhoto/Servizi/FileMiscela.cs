using System.Buffers.Binary;
using ARPhoto.Modello;

namespace ARPhoto.Servizi;

/// <summary>
/// I file con i valori del Miscelatore canale (<c>.cha</c>), e lo stesso blocco nei PSD: la versione, se è monocromatico e quattro righe di cinque numeri a 16 bit (le parti di quattro canali e la costante).
/// Con tre canali il quarto resta a zero, sia nelle righe sia come riga; in monocromatico conta solo la prima
/// </summary>
public static class FileMiscela
{
   public const string Estensione = "cha";

   private const int Versione = 1, Intestazione = 4, Righe = 4, Colonne = 5, Quarto = 3, Costante = 4;

   private const int Grandezza = Intestazione + (Righe * Colonne * sizeof(short));

   /// <summary>I valori di un file. Se non è uno di questi file, o è rovinato, o è fatto per immagini a quattro canali: <see cref="InvalidDataException"/></summary>
   public static MiscelatoreCanale Leggi(string percorso) => new FileInfo(percorso).Length == Grandezza ? DaByte(File.ReadAllBytes(percorso)) : throw new InvalidDataException(percorso);

   public static void Scrivi(string percorso, MiscelatoreCanale valori) => File.WriteAllBytes(percorso, InByte(valori));

   internal static MiscelatoreCanale DaByte(byte[] letto)
   {
      if (letto.Length != Grandezza || Numero(letto, 0) != Versione || Numero(letto, 2) is not (0 or 1))
      {
         throw new InvalidDataException("Non è un file del Miscelatore canale di questa versione");
      }

      bool grigio = Numero(letto, 2) == 1;
      if (Enumerable.Range(0, Righe).Any(r => Valore(r, Quarto) != 0) || Enumerable.Range(0, Colonne).Any(c => Valore(Quarto, c) != 0))
      {
         throw new InvalidDataException("I valori sono per un'immagine a quattro canali");
      }

      return new MiscelatoreCanale(Riga(0), Riga(1), Riga(2), grigio).NeiLimiti();

      MiscelaCanale Riga(int r) => new(Valore(r, 0), Valore(r, 1), Valore(r, 2), Valore(r, Costante));

      int Valore(int r, int c) => Numero(letto, Intestazione + (((r * Colonne) + c) * sizeof(short)));
   }

   private static int Numero(byte[] letto, int posto) => BinaryPrimitives.ReadInt16BigEndian(letto.AsSpan(posto));

   /// <summary>I byte di un file e del blocco di un PSD</summary>
   internal static byte[] InByte(MiscelatoreCanale valori)
   {
      byte[] dati = new byte[Grandezza];
      Metti(0, Versione);
      Metti(2, valori.Monocromatico ? 1 : 0);
      MiscelaCanale[] righe = valori.Monocromatico ? [valori.Rosso] : [valori.Rosso, valori.Verde, valori.Blu];
      for (int r = 0; r < righe.Length; r++)
      {
         int[] numeri = [righe[r].Rosso, righe[r].Verde, righe[r].Blu, 0, righe[r].Costante];
         for (int c = 0; c < Colonne; c++)
         {
            Metti(Intestazione + (((r * Colonne) + c) * sizeof(short)), numeri[c]);
         }
      }

      return dati;

      void Metti(int posto, int valore) => BinaryPrimitives.WriteInt16BigEndian(dati.AsSpan(posto), (short)valore);
   }
}
