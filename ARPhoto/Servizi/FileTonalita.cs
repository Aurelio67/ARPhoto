using System.Buffers.Binary;
using ARPhoto.Modello;

namespace ARPhoto.Servizi;

/// <summary>
/// I file con i valori di Tonalità/saturazione (<c>.ahu</c>): la versione, se colora, e numeri interi di due byte per la tinta unica, per tutte le tinte e per ognuna delle sei fasce, con i suoi limiti.
/// Nei PSD c'è lo stesso blocco, con in fondo il colore da cui è partita ogni fascia
/// </summary>
public static class FileTonalita
{
   public const string Estensione = "ahu";

   private const int Versione = 2, Inizio = 4, NumeriPrima = 6, NumeriBanda = 7, NumeriColore = 3, GrandezzaMassima = 1 << 16;
   private const int Grandezza = Inizio + (2 * (NumeriPrima + (NumeriBanda * TonalitaColori.QuanteBande)));
   private const int GrandezzaConColori = Grandezza + (2 * NumeriColore * TonalitaColori.QuanteBande);

   /// <summary>I valori di un file. Se non è uno di questi file, o è rovinato: <see cref="InvalidDataException"/></summary>
   public static TonalitaColori Leggi(string percorso)
   {
      if (new FileInfo(percorso).Length > GrandezzaMassima)
      {
         throw new InvalidDataException(percorso);
      }

      return DaByte(File.ReadAllBytes(percorso));
   }

   public static void Scrivi(string percorso, TonalitaColori valori) => File.WriteAllBytes(percorso, InByte(valori, conColori: false));

   internal static TonalitaColori DaByte(byte[] letto)
   {
      if (letto.Length < Grandezza || BinaryPrimitives.ReadUInt16BigEndian(letto) != Versione || letto[2] > 1)
      {
         throw new InvalidDataException("Non è un file di Tonalità/saturazione di questa versione");
      }

      int posto = Inizio;
      ValoriTinta unica = Tre(), tutte = Tre();
      List<(IntervalloTinte Tinte, ValoriTinta Valori)> fasce = [];
      for (int i = 0; i < TonalitaColori.QuanteBande; i++)
      {
         IntervalloTinte tinte = new(Numero(), Numero(), Numero(), Numero());
         fasce.Add((tinte.NelGiro(), Tre()));
      }

      bool conColori = letto.Length >= GrandezzaConColori;
      return new TonalitaColori
      {
         Colora = letto[2] == 1,
         //La tinta unica è scritta da -180 a 180
         Unica = unica with { Tonalita = IntervalloTinte.Gradi(unica.Tonalita) },
         Tutte = tutte,
         Bande = [.. fasce.Select(f => new BandaTinte(f.Tinte, f.Valori, conColori ? new TintaHsl(Numero(), Numero(), Numero()) : BandaTinte.Intorno((int)f.Tinte.Centro).Prima))]
      }.NeiLimiti();

      ValoriTinta Tre() => new(Numero(), Numero(), Numero());

      int Numero()
      {
         int numero = BinaryPrimitives.ReadInt16BigEndian(letto.AsSpan(posto));
         posto += 2;
         return numero;
      }
   }

   /// <param name="conColori">In fondo c'è il colore da cui è partita ogni fascia, come nei PSD</param>
   internal static byte[] InByte(TonalitaColori valori, bool conColori)
   {
      byte[] dati = new byte[conColori ? GrandezzaConColori : Grandezza];
      BinaryPrimitives.WriteUInt16BigEndian(dati, Versione);
      dati[2] = (byte)(valori.Colora ? 1 : 0);
      int posto = Inizio;
      ValoriTinta unica = valori.Unica;
      Numeri(unica.Tonalita > ValoriTinta.TonalitaMassima ? unica.Tonalita - ValoriTinta.Giro : unica.Tonalita, unica.Saturazione, unica.Luminosita);
      Numeri(valori.Tutte.Tonalita, valori.Tutte.Saturazione, valori.Tutte.Luminosita);
      foreach (BandaTinte banda in valori.Bande)
      {
         Numeri(banda.Tinte.Inizio, banda.Tinte.Pieno, banda.Tinte.FinePieno, banda.Tinte.Fine, banda.Valori.Tonalita, banda.Valori.Saturazione, banda.Valori.Luminosita);
      }

      if (conColori)
      {
         foreach (BandaTinte banda in valori.Bande)
         {
            Numeri(banda.Prima.Tinta, banda.Prima.Saturazione, banda.Prima.Luminosita);
         }
      }

      return dati;

      void Numeri(params int[] numeri)
      {
         foreach (int numero in numeri)
         {
            BinaryPrimitives.WriteInt16BigEndian(dati.AsSpan(posto), (short)numero);
            posto += 2;
         }
      }
   }
}
