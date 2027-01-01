namespace ARPhoto.Modello;

/// <summary>
/// I numeri di una tabella di colori: le curve d'ingresso, i nodi e le curve d'uscita, ognuno solo se c'è. Un colore passa per le curve, trova il suo posto fra i nodi e, da lì, passa per le altre curve
/// </summary>
/// <param name="Lato">Quanti nodi per lato; 0 = solo curve</param>
/// <param name="Nodi">Rosso, verde e blu di ogni nodo; il blu è quello che cambia per primo. Possono uscire da 0–1</param>
/// <param name="Ingresso">Le tre curve d'ingresso, a <see cref="Passi"/> passi</param>
/// <param name="Uscita">Le tre curve d'uscita</param>
/// <param name="Punti">Quanti valori aveva ogni curva di una tabella senza nodi</param>
public sealed record ContenutoTabella(int Lato, float[] Nodi, float[][]? Ingresso, float[][]? Uscita = null, int Punti = 0)
{
   /// <summary>I passi di una curva: un multiplo di 255, così ogni valore a 8 bit cade su un punto della curva</summary>
   public const int Passi = 255 * 16;

   public const int Canali = 3;

   public const int LatoMinimo = 2, LatoMassimo = 256;

   /// <summary>Non cambia niente</summary>
   public static ContenutoTabella Vuoto { get; } = new(0, [], null);

   /// <summary>Una curva dai suoi valori</summary>
   /// <param name="curva">Per ogni ingresso da 0 a 1, l'uscita</param>
   public static float[] Curva(Func<double, double> curva) => [.. Enumerable.Range(0, Passi + 1).Select(i => (float)curva(i / (double)Passi))];

   /// <summary>Una tabella dai colori che dà</summary>
   public static ContenutoTabella Di(int lato, Func<double, double, double, (double R, double G, double B)> colore)
   {
      float[] nodi = new float[lato * lato * lato * Canali];
      double ultimo = lato - 1;
      _ = Parallel.For(0, lato, r =>
      {
         int posto = r * lato * lato * Canali;
         for (int g = 0; g < lato; g++)
         {
            for (int b = 0; b < lato; b++)
            {
               (double rosso, double verde, double blu) = colore(r / ultimo, g / ultimo, b / ultimo);
               nodi[posto++] = (float)rosso;
               nodi[posto++] = (float)verde;
               nodi[posto++] = (float)blu;
            }
         }
      });
      return new(lato, nodi, null);
   }

   /// <summary>Che cosa diventa un colore, da 0 a 1. Fra i nodi si sta nel tetraedro che lo contiene: i grigi non prendono i colori dei nodi lontani</summary>
   /// <param name="datiBgr">I colori dei nodi hanno il blu al posto del rosso</param>
   /// <param name="tabellaRgb">I nodi sono scritti nell'altro ordine: il rosso e il blu dell'ingresso si scambiano il posto</param>
   public (double R, double G, double B) Colore(double r, double g, double b, bool datiBgr = false, bool tabellaRgb = false)
   {
      if (Ingresso is not null)
      {
         (r, g, b) = (Leggi(Ingresso[0], r), Leggi(Ingresso[1], g), Leggi(Ingresso[2], b));
      }

      (r, g, b) = (Limita(r), Limita(g), Limita(b));
      if (Lato == 0)
      {
         return (r, g, b);
      }

      (r, g, b) = Fra(tabellaRgb ? b : r, g, tabellaRgb ? r : b);
      if (Uscita is not null)
      {
         (r, g, b) = (Leggi(Uscita[0], r), Leggi(Uscita[1], g), Leggi(Uscita[2], b));
      }

      (r, g, b) = (Limita(r), Limita(g), Limita(b));
      return datiBgr ? (b, g, r) : (r, g, b);
   }

   /// <summary>Il colore fra i nodi, senza le curve e senza tagliare quello che esce da 0–1</summary>
   internal (double R, double G, double B) Nodo(double r, double g, double b) => Fra(Limita(r), Limita(g), Limita(b));

   private static double Limita(double v) => v > 0 ? Math.Min(v, 1) : 0;

   private static double Leggi(float[] curva, double v)
   {
      double t = Limita(v) * Passi;
      int i = Math.Min((int)t, Passi - 1);
      return curva[i] + ((t - i) * (curva[i + 1] - (double)curva[i]));
   }

   //I quattro nodi del tetraedro, dal più vicino al nero al più vicino al bianco
   private (double, double, double) Fra(double r, double g, double b)
   {
      Span<double> t = [r * (Lato - 1), g * (Lato - 1), b * (Lato - 1)];
      Span<int> i = stackalloc int[Canali], passo = [Lato * Lato * Canali, Lato * Canali, Canali], ordine = [0, 1, 2];
      int posto = 0;
      for (int c = 0; c < Canali; c++)
      {
         i[c] = Math.Min((int)t[c], Lato - 2);
         t[c] -= i[c];
         posto += i[c] * passo[c];
      }

      if (t[ordine[0]] < t[ordine[1]])
      {
         (ordine[0], ordine[1]) = (ordine[1], ordine[0]);
      }

      if (t[ordine[1]] < t[ordine[2]])
      {
         (ordine[1], ordine[2]) = (ordine[2], ordine[1]);
      }

      if (t[ordine[0]] < t[ordine[1]])
      {
         (ordine[0], ordine[1]) = (ordine[1], ordine[0]);
      }

      double peso = 1 - t[ordine[0]], rosso = peso * Nodi[posto], verde = peso * Nodi[posto + 1], blu = peso * Nodi[posto + 2];
      for (int k = 0; k < Canali; k++)
      {
         posto += passo[ordine[k]];
         peso = t[ordine[k]] - (k < Canali - 1 ? t[ordine[k + 1]] : 0);
         rosso += peso * Nodi[posto];
         verde += peso * Nodi[posto + 1];
         blu += peso * Nodi[posto + 2];
      }

      return (rosso, verde, blu);
   }
}
