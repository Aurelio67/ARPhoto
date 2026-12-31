namespace ARPhoto.Modello;

/// <summary>Un'immagine ridotta, nei colori larghi di <see cref="ProgrammaLuce"/> e in luce, non in toni. Serve a chi guarda l'immagine intera o i punti intorno a ognuno</summary>
/// <param name="Peso">Quanto c'è di ogni punto: zero dove l'immagine è trasparente</param>
/// <param name="Canali">Rosso, verde e blu di ogni punto</param>
internal sealed record CopiaPiccola(int Larghezza, int Altezza, double[] Peso, double[][] Canali)
{
   public int Lato => Math.Max(Larghezza, Altezza);

   /// <summary>La somma dei numeri intorno a ogni punto, senza uscire dall'immagine</summary>
   /// <param name="mezza">Quanti punti per parte, oltre a quello di mezzo</param>
   public static double[] Somme(double[] di, int w, int h, int mezza)
   {
      double[] tutte = new double[(w + 1) * (h + 1)], somme = new double[w * h];
      for (int y = 0; y < h; y++)
      {
         double riga = 0;
         for (int x = 0; x < w; x++)
         {
            riga += di[(y * w) + x];
            tutte[((y + 1) * (w + 1)) + x + 1] = tutte[(y * (w + 1)) + x + 1] + riga;
         }
      }

      for (int y = 0; y < h; y++)
      {
         int su = Math.Max(0, y - mezza) * (w + 1), giu = Math.Min(h, y + mezza + 1) * (w + 1);
         for (int x = 0; x < w; x++)
         {
            int da = Math.Max(0, x - mezza), a = Math.Min(w, x + mezza + 1);
            somme[(y * w) + x] = Math.Max(0, tutte[giu + a] - tutte[su + a] - tutte[giu + da] + tutte[su + da]);
         }
      }

      return somme;
   }
}
