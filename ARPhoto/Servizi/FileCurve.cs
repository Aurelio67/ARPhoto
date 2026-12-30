using System.Buffers.Binary;
using ARPhoto.Modello;

namespace ARPhoto.Servizi;

/// <summary>
/// I file con le curve. Quelle a punti stanno nei <c>.acv</c>: la versione, quante curve ci sono e, di ognuna, quanti punti e per ogni punto uscita e ingresso. Se una è disegnata a mano, i 256 valori di
/// ogni canale vanno in un <c>.amp</c>, che non ha altro. Il blocco dei PSD ha gli stessi numeri con un'altra intestazione
/// </summary>
public static class FileCurve
{
   public const string Estensione = "acv", EstensioneAMano = "amp";

   private const int Versione = 4, VersionePrecedente = 1;
   private const int CurveInTutto = 5, PuntiPossibili = 19;
   private const int GrandezzaMassima = 1 << 16;

   /// <summary>L'estensione del file che tiene tutto di queste curve</summary>
   public static string EstensioneDi(CurveTonali curve) => curve.Canali.Any(c => c.AMano) ? EstensioneAMano : Estensione;

   /// <summary>Le curve di un file, dell'uno o dell'altro tipo. Se non è uno di questi, o è rovinato: <see cref="InvalidDataException"/></summary>
   public static CurveTonali Leggi(string percorso)
   {
      if (new FileInfo(percorso).Length > GrandezzaMassima)
      {
         throw new InvalidDataException(percorso);
      }

      byte[] letto = File.ReadAllBytes(percorso);
      return Path.GetExtension(percorso).Equals("." + EstensioneAMano, StringComparison.OrdinalIgnoreCase) ? DaMappe(letto) : DaPunti(letto);
   }

   /// <summary>Con l'estensione dei punti, una curva disegnata a mano diventa quella a punti più vicina</summary>
   public static void Scrivi(string percorso, CurveTonali curve) =>
      File.WriteAllBytes(percorso, Path.GetExtension(percorso).Equals("." + EstensioneAMano, StringComparison.OrdinalIgnoreCase)
         ? [.. curve.Canali.SelectMany(c => c.Tabella())] : InPunti(curve));

   private static CurveTonali DaPunti(ReadOnlySpan<byte> letto)
   {
      int posto = 0;
      if (Numero(letto) is not (Versione or VersionePrecedente))
      {
         throw new InvalidDataException("Non è un file di curve di questa versione");
      }

      int quante = Numero(letto);
      CurvaCanale[] canali = [.. CurveTonali.Neutre.Canali];
      if (quante == 0)
      {
         throw new InvalidDataException("Non ci sono curve");
      }

      for (int c = 0; c < Math.Min(quante, canali.Length); c++)
      {
         int punti = Numero(letto);
         if (punti is < CurvaCanale.PuntiMinimi or > PuntiPossibili)
         {
            throw new InvalidDataException("Una curva ha troppi punti, o troppo pochi");
         }

         PuntoCurva[] letti = new PuntoCurva[punti];
         for (int i = 0; i < punti; i++)
         {
            int uscita = Numero(letto);
            letti[i] = new(Numero(letto), uscita);
         }

         canali[c] = new CurvaCanale(letti);
      }

      return CurveTonali.DaCanali(canali);

      int Numero(ReadOnlySpan<byte> da)
      {
         if (posto + 2 > da.Length)
         {
            throw new InvalidDataException("Il file delle curve finisce prima del dovuto");
         }

         posto += 2;
         return BinaryPrimitives.ReadUInt16BigEndian(da[(posto - 2)..]);
      }
   }

   private static byte[] InPunti(CurveTonali curve)
   {
      using MemoryStream uscita = new();
      ScrittoreVoci s = new(uscita);
      s.U16(Versione);
      s.U16(CurveInTutto);
      for (int i = 0; i < CurveInTutto; i++)
      {
         Punti(s, i < curve.Canali.Count ? curve.Canali[i].InPunti() : CurvaCanale.Neutra);
      }

      return uscita.ToArray();
   }

   //Una mappa sola vale per tutti i canali insieme, tre sono il rosso, il verde e il blu; da quattro in su la prima è quella di tutti
   private static CurveTonali DaMappe(byte[] letto)
   {
      const int Toni = ToniCanale.Toni;
      if (letto.Length < Toni || letto.Length % Toni != 0)
      {
         throw new InvalidDataException("Non è un file di curve disegnate a mano");
      }

      CurvaCanale[] mappe = [.. letto.Chunk(Toni).Select(m => new CurvaCanale(null, [.. m.Select(v => (int)v)]))];
      CurvaCanale neutra = CurvaCanale.Neutra;
      return mappe.Length switch
      {
         1 => CurveTonali.Neutre with { Rgb = mappe[0] },
         2 => CurveTonali.DaCanali([mappe[0], mappe[1], neutra, neutra]),
         3 => CurveTonali.DaCanali([neutra, .. mappe]),
         _ => CurveTonali.DaCanali(mappe)
      };
   }

   /// <summary>Il blocco di un livello di regolazione dei PSD: solo i canali cambiati, e in fondo ancora loro con il numero del canale. Se uno è disegnato a mano lo diventano tutti</summary>
   internal static byte[] Blocco(CurveTonali curve)
   {
      const int VersioneBlocco = 1, SeguitoPunti = 4, SeguitoMappe = 3;
      (CurvaCanale Curva, int Canale)[] cambiate = [.. curve.Canali.Select((c, i) => (c, i)).Where(v => !v.c.Equals(CurvaCanale.Neutra))];
      bool aMano = cambiate.Any(c => c.Curva.AMano);
      using MemoryStream uscita = new();
      ScrittoreVoci s = new(uscita);
      uscita.WriteByte((byte)(aMano ? 1 : 0));
      s.U16(VersioneBlocco);
      s.U32(cambiate.Sum(c => 1 << c.Canale));
      foreach ((CurvaCanale curva, _) in cambiate)
      {
         Una(curva);
      }

      uscita.Write("Crv "u8);
      s.U16(aMano ? SeguitoMappe : SeguitoPunti);
      s.U32(cambiate.Length);
      foreach ((CurvaCanale curva, int canale) in cambiate)
      {
         s.U16(canale);
         Una(curva);
      }

      return uscita.ToArray();

      void Una(CurvaCanale curva)
      {
         if (aMano)
         {
            uscita.Write(curva.Tabella());
         }
         else
         {
            Punti(s, curva);
         }
      }
   }

   private static void Punti(ScrittoreVoci s, CurvaCanale curva)
   {
      s.U16(curva.Punti.Count);
      foreach (PuntoCurva punto in curva.Punti)
      {
         s.U16(punto.Uscita);
         s.U16(punto.Ingresso);
      }
   }
}
