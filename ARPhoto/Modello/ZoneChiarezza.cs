using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Che cosa fa la chiarezza in ogni zona dell'immagine. Un tono si allontana da quelli che ha intorno, vicini e lontani, o sotto zero ci si avvicina: quanto, dipende dal tono e dalla zona, quindi è una pila di
/// immagini piccole, una per tono (<see cref="Toni"/>). Alla fine una curva rimette i toni al loro posto, secondo com'è l'immagine intera
/// </summary>
internal sealed class ZoneChiarezza
{
   /// <summary>Di quanti toni si conosce lo spostamento; fra uno e l'altro si va in linea retta</summary>
   public const int Toni = 16;

   /// <summary>Quante immagini piccole stanno una sotto l'altra: ognuna ha quattro toni, e l'ultimo è anche il primo di quella dopo</summary>
   public const int Pile = (Toni - 1) / 3;

   /// <summary>La luce che si somma a tutte prima di contarla in stop: così il nero ha un posto</summary>
   public const double Fondo = 1.0 / 1024;

   /// <summary>Da questa luce in su la chiarezza conta sempre meno: il bianco resta bianco</summary>
   public const double QuasiBianco = 0.96;

   //Una differenza di tanti stop è un bordo, e conta poco
   private const double Bordo = 3;

   //Quanto contano i punti intorno, secondo quanto sono lontani: i raggi sono per un lato lungo di 480 punti
   private const double LatoRaggi = 480, RaggioRidotto = 15;
   private static readonly (double Raggio, double Peso)[] _su = [(2, 0.5), (5, 0.11), (10, 0.19), (20, 0.17), (40, 0.1), (80, 0.1), (160, 0.22), (400, 0.83)], _giu = [(7, -0.52)];

   //I posti della curva: quanta parte dei punti è più scura
   private static readonly double[] _posti = [0.02, 0.15, 0.35, 0.6, 0.85, 0.98];

   //Come si trovano i suoi valori da com'è l'immagine: una riga per ogni misura, una colonna per ogni posto. Vengono da un centinaio di fotografie
   private static readonly double[] _parti = [0.02, 0.1, 0.25, 0.5, 0.75, 0.9, 0.98];

   private static readonly double[][] _misure =
   [
      [0.0561, 0.0383, -0.0186, -0.0493, -0.0082, 0.0072],
      [-0.132, 0.0566, 0.0113, 0.0015, 0.079, 0.0402],
      [-0.0389, -0.1209, -0.0294, -0.0362, -0.0075, -0.0003],
      [-0.0663, 0.0036, 0.0012, 0.0219, 0.0023, -0.0115],
      [0.0814, 0.0601, 0.0872, 0.0047, -0.1332, -0.0669],
      [0.0405, 0.0628, 0.0254, 0.0548, -0.0591, -0.0311],
      [-0.01, -0.0004, 0.004, 0.0431, 0.0757, 0.0231],
      [0.1899, 0.0705, 0.0234, 0.0156, -0.0074, -0.0007],
      [-0.0226, 0.0397, 0.0321, 0.0539, 0.0319, 0.0096],
      [-0.0271, 0.0113, 0.0306, 0.0316, -0.0748, -0.0437],
      [-0.1985, -0.0419, 0.2449, 0.3413, -0.012, -0.1233],
      [-0.0136, -0.0407, -0.0145, -0.0016, -0.0214, -0.0295],
      [-0.0107, -0.0092, -0.0165, 0.0109, 0.0097, 0.0179],
      [-0.018, -0.0208, -0.0099, 0.0157, 0.0601, 0.0396],
      [-0.0173, 0.0331, 0.0365, 0.075, -0.0329, -0.0189],
      [0.0209, 0.0582, 0.0107, 0.117, 0.0433, -0.0077],
      [0.1667, 0.3639, 0.3877, 0.3392, 0.1743, 0.1],
      [0, -0.1364, -0.2454, -0.781, -0.6379, -0.1699]
   ];

   private static readonly double[] _sempre = [-0.2801, 0.0752, 0.028, -0.0408, -0.0661, -0.0302];

   //Un nero e un bianco pieni non dicono com'è l'immagine; e servono abbastanza punti per saperlo
   private const double Nero = 0.0004, Bianco = 0.99;
   private const int PuntiMinimi = 200;

   private ZoneChiarezza(double primo, double passo, SKImage immagine) => (Primo, Passo, Immagine) = (primo, passo, immagine);

   /// <summary>Il primo dei toni, in stop, e quanti stop ci sono fra uno e l'altro</summary>
   public double Primo { get; }

   public double Passo { get; }

   /// <summary>Di quanti stop si sposta ogni tono in ogni zona</summary>
   public SKImage Immagine { get; }

   /// <summary>I posti della curva finale, in stop, e che cosa diventano. Sotto zero non c'è: gli stop restano quelli</summary>
   public (double[] Da, double[] A)? Curva { get; private init; }

   /// <param name="copia">L'immagine già senza la foschia tolta, o con quella aggiunta</param>
   /// <param name="su">La chiarezza è sopra zero</param>
   public static ZoneChiarezza Di(CopiaPiccola copia, bool su)
   {
      int w = copia.Larghezza, h = copia.Altezza, tutti = w * h;
      double[] luci = new double[tutti];
      float[] stop = new float[tutti], conta = new float[tutti];
      float primo = float.MaxValue, ultimo = float.MinValue;
      for (int i = 0; i < tutti; i++)
      {
         luci[i] = (VeloFoschia.Pesi[0] * copia.Canali[0][i]) + (VeloFoschia.Pesi[1] * copia.Canali[1][i]) + (VeloFoschia.Pesi[2] * copia.Canali[2][i]);
         stop[i] = (float)Math.Log2(luci[i] + Fondo);
         if (copia.Peso[i] > 0)
         {
            conta[i] = 1;
            (primo, ultimo) = (Math.Min(primo, stop[i]), Math.Max(ultimo, stop[i]));
         }
      }

      float passo = Math.Max(ultimo - primo, 0.001f) / (Toni - 1);
      float[][] sposta = new float[Toni][];
      Sfoca sfoca = new(conta, w, h, [.. (su ? _su : _giu).Select(r => (r.Raggio * copia.Lato / LatoRaggi, r.Peso, r.Raggio >= RaggioRidotto))]);
      Parallel.For(0, Toni, t =>
      {
         float tono = primo + (t * passo);
         float[] distanza = new float[tutti];
         for (int i = 0; i < tutti; i++)
         {
            float d = tono - stop[i];
            distanza[i] = conta[i] * d * MathF.Exp(-d * d / (float)(2 * Bordo * Bordo));
         }

         sposta[t] = sfoca.Su(distanza);
      });

      float[] numeri = new float[tutti * Pile * 4];
      for (int p = 0; p < Pile; p++)
      {
         for (int i = 0; i < tutti; i++)
         {
            for (int c = 0; c < 4; c++)
            {
               numeri[(((p * tutti) + i) * 4) + c] = sposta[(p * 3) + c][i];
            }
         }
      }

      return new(primo, passo, ProgrammaLuce.Numeri(numeri, w, h * Pile)) { Curva = su ? TrovaCurva() : null };

      (double[] Da, double[] A) TrovaCurva()
      {
         int[] ci = [.. Enumerable.Range(0, tutti).Where(i => conta[i] > 0)], buoni = [.. ci.Where(i => luci[i] is > Nero and < Bianco)];
         buoni = buoni.Length < PuntiMinimi ? ci : buoni;
         double[] prima = [.. buoni.Select(i => (double)stop[i]).Order()], dopo = [.. buoni.Select(i => stop[i] + Letto(i)).Order()];
         double centro = Posto(prima, 0.5), neri = buoni == ci ? 0 : ci.Count(i => luci[i] <= Nero) / (double)ci.Length, bianchi = buoni == ci ? 0 : ci.Count(i => luci[i] >= Bianco) / (double)ci.Length;
         double[] com = [.. _parti.Select(q => q == 0.5 ? centro : Posto(prima, q) - centro), .. _parti.Select(q => Posto(dopo, q) - centro), prima.Average() - centro,
            Math.Log2(buoni.Average(i => luci[i]) + Fondo) - centro, neri * 3, bianchi * 3];
         double[] da = [.. _posti.Select(q => Posto(dopo, q))], a = [.. _posti.Select(q => Posto(prima, q))];
         //Un'immagine quasi di un tono solo quasi non cambia
         double forza = Math.Min(1, (a[^1] - a[0]) / 0.5);
         for (int k = 0; k < da.Length; k++)
         {
            a[k] += Math.Clamp(_sempre[k] + com.Select((v, m) => v * _misure[m][k]).Sum(), -2.5, 2.5) * forza;
            if (k > 0)
            {
               da[k] = Math.Max(da[k], da[k - 1] + 0.05);
               a[k] = Math.Clamp(a[k], a[k - 1], a[k - 1] + (2 * (da[k] - da[k - 1])));
            }
         }

         return (da, a);
      }

      double Letto(int i)
      {
         float t = Math.Clamp((stop[i] - primo) / passo, 0, Toni - 1.001f);
         int k = (int)t;
         return sposta[k][i] + ((sposta[k + 1][i] - sposta[k][i]) * (t - k));
      }

      static double Posto(double[] ordinati, double parte)
      {
         double t = parte * (ordinati.Length - 1);
         int i = Math.Min((int)t, Math.Max(ordinati.Length - 2, 0));
         return ordinati[i] + ((ordinati[Math.Min(i + 1, ordinati.Length - 1)] - ordinati[i]) * (t - i));
      }
   }

   //Più sfocature insieme, sommate con il loro peso. Quelle larghe si fanno su un quarto dell'immagine; quello che non c'è, o è fuori, non conta
   private sealed class Sfoca
   {
      private const int Quarto = 4;

      private readonly int _w, _h, _wq, _hq;
      private readonly List<(float[] Campana, float[] Conta, float Peso)> _strette = [], _larghe = [];

      public Sfoca(float[] conta, int w, int h, IReadOnlyList<(double Raggio, double Peso, bool Larga)> raggi)
      {
         (_w, _h, _wq, _hq) = (w, h, (w + Quarto - 1) / Quarto, (h + Quarto - 1) / Quarto);
         float[] ridotta = Riduci(conta);
         foreach ((double raggio, double peso, bool larga) in raggi)
         {
            float[] campana = Campana(larga ? raggio / Quarto : raggio);
            (larga ? _larghe : _strette).Add((campana, larga ? Passa(ridotta, campana, _wq, _hq) : Passa(conta, campana, _w, _h), (float)peso));
         }
      }

      public float[] Su(float[] di)
      {
         float[] somma = new float[_w * _h];
         Aggiungi(_strette, di, _w, _h, somma);
         if (_larghe.Count > 0)
         {
            float[] ridotta = new float[_wq * _hq];
            Aggiungi(_larghe, Riduci(di), _wq, _hq, ridotta);
            for (int y = 0; y < _h; y++)
            {
               (int y0, int y1, float fy) = Fra(y, _hq);
               for (int x = 0; x < _w; x++)
               {
                  (int x0, int x1, float fx) = Fra(x, _wq);
                  float alto = ridotta[(y0 * _wq) + x0] + ((ridotta[(y0 * _wq) + x1] - ridotta[(y0 * _wq) + x0]) * fx), basso = ridotta[(y1 * _wq) + x0] + ((ridotta[(y1 * _wq) + x1] - ridotta[(y1 * _wq) + x0]) * fx);
                  somma[(y * _w) + x] += alto + ((basso - alto) * fy);
               }
            }
         }

         return somma;

         static (int, int, float) Fra(int dove, int quanti)
         {
            float t = Math.Clamp(((dove + 0.5f) / Quarto) - 0.5f, 0, quanti - 1);
            int i = (int)t;
            return (i, Math.Min(i + 1, quanti - 1), t - i);
         }
      }

      private static void Aggiungi(List<(float[] Campana, float[] Conta, float Peso)> quali, float[] di, int w, int h, float[] somma)
      {
         foreach ((float[] campana, float[] conta, float peso) in quali)
         {
            float[] sfocata = Passa(di, campana, w, h);
            for (int i = 0; i < somma.Length; i++)
            {
               somma[i] += conta[i] > 1e-6f ? peso * sfocata[i] / conta[i] : 0;
            }
         }
      }

      private float[] Riduci(float[] di)
      {
         float[] ridotta = new float[_wq * _hq];
         for (int i = 0; i < di.Length; i++)
         {
            ridotta[(i / _w / Quarto * _wq) + (i % _w / Quarto)] += di[i];
         }

         return ridotta;
      }

      private static float[] Campana(double raggio)
      {
         int mezza = Math.Max(1, (int)Math.Ceiling(raggio * 3));
         return [.. Enumerable.Range(0, mezza + 1).Select(k => (float)Math.Exp(-k * k / (2 * Math.Max(raggio * raggio, 1e-3))))];
      }

      private static float[] Passa(float[] di, float[] campana, int w, int h)
      {
         float[] righe = new float[di.Length], tutto = new float[di.Length];
         for (int y = 0; y < h; y++)
         {
            Span<float> qui = righe.AsSpan(y * w, w);
            ReadOnlySpan<float> da = di.AsSpan(y * w, w);
            for (int x = 0; x < w; x++)
            {
               float s = da[x] * campana[0];
               int fin = Math.Min(campana.Length - 1, Math.Max(x, w - 1 - x));
               for (int k = 1; k <= fin; k++)
               {
                  s += campana[k] * ((x >= k ? da[x - k] : 0) + (x + k < w ? da[x + k] : 0));
               }

               qui[x] = s;
            }
         }

         //Per colonne si sommano righe intere: sono di seguito in memoria
         for (int y = 0; y < h; y++)
         {
            Span<float> qui = tutto.AsSpan(y * w, w);
            for (int r = Math.Max(0, y - campana.Length + 1); r < Math.Min(h, y + campana.Length); r++)
            {
               ReadOnlySpan<float> da = righe.AsSpan(r * w, w);
               float peso = campana[Math.Abs(r - y)];
               for (int x = 0; x < w; x++)
               {
                  qui[x] += peso * da[x];
               }
            }
         }

         return tutto;
      }
   }
}
