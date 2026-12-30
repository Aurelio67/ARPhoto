using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>Le tinte più presenti in un'immagine: le sei fasce di <see cref="TonalitaColori"/> si possono mettere intorno a loro</summary>
public static class TintePrevalenti
{
   private const int Giro = ValoriTinta.Giro;

   //Due tinte più vicine di così sono la stessa, e una che pesa meno di questa parte della prima non conta
   private const int Distanza = 36, Mezzo = 15, Sfumato = 30, Intorno = 6;
   private const double PesoMinimo = 0.01;

   //Quanti punti bastano per misurare
   private const int Punti = 1_000_000;

   /// <summary>
   /// Le sei fasce intorno alle tinte più presenti, dalla più bassa alla più alta, ferme sui valori che non cambiano niente. Dove due fasce si toccano una sale mentre l'altra scende,
   /// così nessuna tinta è presa due volte. Se le tinte trovate sono meno di sei, le altre fasce coprono i vuoti più grandi. null se l'immagine non ha colori
   /// </summary>
   public static IReadOnlyList<BandaTinte>? Di(SKBitmap immagine)
   {
      double[] pesi = new double[Giro];
      double[,] somme = new double[Giro, 3];
      int passo = Math.Max(1, (int)Math.Sqrt(immagine.Width * (double)immagine.Height / Punti));
      ReadOnlySpan<byte> pixel = immagine.GetPixelSpan();
      for (int y = 0; y < immagine.Height; y += passo)
      {
         for (int x = 0; x < immagine.Width; x += passo)
         {
            ReadOnlySpan<byte> p = pixel.Slice((y * immagine.RowBytes) + (x * 4), 4);
            int largo = Math.Max(p[0], Math.Max(p[1], p[2])) - Math.Min(p[0], Math.Min(p[1], p[2]));
            //I grigi hanno una tinta a caso
            if (p[3] == 0 || largo * 10 < p[3])
            {
               continue;
            }

            SKColor colore = new((byte)(p[2] * 255 / p[3]), (byte)(p[1] * 255 / p[3]), (byte)(p[0] * 255 / p[3]));
            int tinta = TintaHsl.Di(colore).Tinta;
            pesi[tinta] += largo;
            somme[tinta, 0] += largo * (double)colore.Red;
            somme[tinta, 1] += largo * (double)colore.Green;
            somme[tinta, 2] += largo * (double)colore.Blue;
         }
      }

      double[] lisci = [.. Enumerable.Range(0, Giro).Select(t => Enumerable.Range(t - Intorno, (2 * Intorno) + 1).Sum(i => pesi[IntervalloTinte.Gradi(i)]))];
      double massimo = lisci.Max();
      if (massimo <= 0)
      {
         return null;
      }

      List<TintaHsl> trovate = [];
      while (trovate.Count < TonalitaColori.QuanteBande)
      {
         int[] libere = [.. Enumerable.Range(0, Giro).Where(t => trovate.All(p => Lontano(p.Tinta, t) >= Distanza))];
         if (libere.Length == 0 || libere.MaxBy(t => lisci[t]) is int migliore && lisci[migliore] < massimo * PesoMinimo)
         {
            //In mezzo al vuoto più grande
            TintaHsl[] fila = [.. trovate.OrderBy(t => t.Tinta)];
            (int da, int vuoto) = fila.Select((t, i) => (t.Tinta, Vuoto: fila.Length == 1 ? Giro : IntervalloTinte.Gradi(fila[(i + 1) % fila.Length].Tinta - t.Tinta))).MaxBy(v => v.Vuoto);
            trovate.Add(new(IntervalloTinte.Gradi(da + (vuoto / 2)), TintaHsl.Massimo, TintaHsl.Massimo / 2));
         }
         else
         {
            int scelta = libere.MaxBy(t => lisci[t]);
            trovate.Add(Media(scelta));
         }
      }

      TintaHsl[] ordinate = [.. trovate.OrderBy(t => t.Tinta)];
      return [.. ordinate.Select((t, i) => Fascia(ordinate[(i + ordinate.Length - 1) % ordinate.Length], t, ordinate[(i + 1) % ordinate.Length]))];

      //Il colore medio dei punti con quella tinta
      TintaHsl Media(int tinta)
      {
         double peso = lisci[tinta];
         double[] media = [.. Enumerable.Range(0, 3).Select(c => Enumerable.Range(tinta - Intorno, (2 * Intorno) + 1).Sum(i => somme[IntervalloTinte.Gradi(i), c]) / peso)];
         return TintaHsl.Di(new SKColor((byte)media[0], (byte)media[1], (byte)media[2])) with { Tinta = tinta };
      }

      static BandaTinte Fascia(TintaHsl prima, TintaHsl questa, TintaHsl dopo)
      {
         int sale = Sfuma(IntervalloTinte.Gradi(questa.Tinta - prima.Tinta)), scende = Sfuma(IntervalloTinte.Gradi(dopo.Tinta - questa.Tinta));
         return new(new IntervalloTinte(questa.Tinta - Mezzo - sale, questa.Tinta - Mezzo, questa.Tinta + Mezzo, questa.Tinta + Mezzo + scende).NelGiro(), default, questa);
      }

      static int Sfuma(int distanza) => Math.Clamp(distanza - (2 * Mezzo), 0, Sfumato);

      static int Lontano(int uno, int altro)
      {
         int d = IntervalloTinte.Gradi(uno - altro);
         return Math.Min(d, Giro - d);
      }
   }
}
