using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Il velo che la foschia mette su un'immagine: ogni punto è un po' il suo colore e un po' quello dell'aria, e quanto velo c'è si capisce dal canale più scuro dei punti intorno, che senza foschia sarebbe quasi nero.
/// Si misura sulla copia piccola, e un filtro che segue i bordi lo porta sull'immagine intera
/// </summary>
internal sealed class VeloFoschia
{
   //Le finestre, come parte del lato lungo: dove si cerca il canale più scuro e fin dove il velo si stende. La seconda coppia è per aggiungere foschia
   private const double ScuroTogli = 5 / 240.0, StesoTogli = 35 / 240.0, ScuroAggiungi = 3 / 240.0, StesoAggiungi = 21 / 240.0;

   //Una differenza più grande di così in quello spazio è un bordo
   private const double BordoTogli = 0.03, BordoAggiungi = 0.02;

   //L'aria ha il colore di questa parte dei punti, quelli più chiari anche nel canale più scuro
   private const double ParteAria = 0.003, AriaMinima = 0.05;

   //Quanto velo per ogni canale scuro, da 0 al colore dell'aria, per 0, 25, 50, 75 e 100 di foschia da togliere: la parte del colore che è aria
   private static readonly double[][] _togli =
   [
      [0, 0, 0, 0, 0, 0, 0, 0, 0],
      [0, 0.024, 0.05, 0.072, 0.108, 0.166, 0.222, 0.337, 0.63],
      [0, 0.05, 0.098, 0.15, 0.218, 0.303, 0.398, 0.552, 0.85],
      [0, 0.075, 0.15, 0.22, 0.3, 0.41, 0.525, 0.685, 0.87],
      [0, 0.099, 0.195, 0.293, 0.4, 0.517, 0.64, 0.8, 0.92]
   ];

   //Lo stesso per aggiungerne: quanto è spesso il velo
   private static readonly double[][] _aggiungi =
   [
      [0, 0, 0, 0, 0, 0, 0, 0, 0],
      [0, 0.06, 0.117, 0.165, 0.235, 0.275, 0.31, 0.345, 0.39],
      [0, 0.145, 0.27, 0.4, 0.55, 0.638, 0.72, 0.82, 0.95],
      [0, 0.28, 0.5, 0.77, 0.98, 1.2, 1.42, 1.8, 2.2],
      [0, 0.44, 0.78, 1.22, 1.62, 2, 2.85, 4.1, 4.6]
   ];

   //La chiarezza rende più forte il velo che si aggiunge: per ogni valore di foschia, da quella tutta giù a quella tutta su
   private static readonly double[][] _conChiarezza = [[1, 1, 1, 1, 1], [0.72, 0.85, 1, 1.2, 1.4], [0.5, 0.7, 1, 1.45, 2], [0.36, 0.6, 1, 1.8, 2.6], [0.25, 0.52, 1, 2.1, 3.2]];

   //E anche quello che si toglie: con la chiarezza in su dappertutto, in giù solo dove l'immagine è chiara
   private const double PiuTolto = 1.5, MenoTolto = 0.85;

   /// <summary>Quanto conta il tono nel togliere di meno</summary>
   public const double PotenzaTono = 1.6;

   /// <summary>Quanto pesa ogni canale nella luce di un punto</summary>
   public static readonly double[] Pesi = [0.3, 0.6, 0.1];

   private readonly double[] _volte, _piu;

   public VeloFoschia(CopiaPiccola copia, int foschia, int chiarezza)
   {
      bool togli = foschia > 0;
      int w = copia.Larghezza, h = copia.Altezza;
      double[][] toni = [.. copia.Canali.Select(c => c.Select(ContoLuce.InTono).ToArray())];
      int scuro = Mezza(togli ? ScuroTogli : ScuroAggiungi), steso = Mezza(togli ? StesoTogli : StesoAggiungi);
      Togli = togli;
      Aria = ColoreAria(copia, toni, scuro);

      double[] riga = Fra(togli ? _togli : _aggiungi, Math.Abs(foschia) / 25.0), conta = [.. copia.Peso.Select(p => p > 0 ? 1.0 : 0)];
      double[] scuri = Scuri(copia, i => Math.Min(toni[0][i] / Aria[0], Math.Min(toni[1][i] / Aria[1], toni[2][i] / Aria[2])), scuro);
      double[] guida = new double[w * h], velo = new double[w * h];
      for (int i = 0; i < guida.Length; i++)
      {
         if (conta[i] > 0)
         {
            guida[i] = (Pesi[0] * toni[0][i] / Aria[0]) + (Pesi[1] * toni[1][i] / Aria[1]) + (Pesi[2] * toni[2][i] / Aria[2]);
            velo[i] = In(riga, scuri[i]);
         }
      }

      (_volte, _piu) = Stendi(guida, velo, conta, w, h, steso, togli ? BordoTogli : BordoAggiungi);
      double t = chiarezza / (double)ChiarezzaFoschia.Massimo;
      if (!togli)
      {
         Forza = In(Fra(_conChiarezza, -foschia / 25.0), (t + 1) / 2);
      }
      else if (t >= 0)
      {
         Forza = 1 + (PiuTolto * t);
      }
      else
      {
         (Forza, MenoSuiChiari) = (1, MenoTolto * ((-1.2 * t) - (0.2 * t * t)));
      }

      int Mezza(double parte) => Math.Max(1, (int)Math.Round(copia.Lato * parte) | 1) / 2;
   }

   public bool Togli { get; }

   /// <summary>Il colore dell'aria, nei toni larghi</summary>
   public double[] Aria { get; }

   /// <summary>Quante volte vale il velo, per via della chiarezza</summary>
   public double Forza { get; }

   /// <summary>Quanto vale di meno sui punti chiari</summary>
   public double MenoSuiChiari { get; }

   /// <summary>Per ogni zona i due numeri che da un punto danno il suo velo: rosso per la luce del punto, più verde</summary>
   public SKImage Mappa(CopiaPiccola copia)
   {
      float[] numeri = new float[_volte.Length * 4];
      for (int i = 0; i < _volte.Length; i++)
      {
         (numeri[i * 4], numeri[(i * 4) + 1], numeri[(i * 4) + 3]) = ((float)_volte[i], (float)_piu[i], 1);
      }

      return ProgrammaLuce.Numeri(numeri, copia.Larghezza, copia.Altezza);
   }

   /// <summary>La copia piccola come diventa. Sono gli stessi conti del programma, che li fa sull'immagine intera</summary>
   public CopiaPiccola Su(CopiaPiccola copia)
   {
      double[][] nuovi = [.. copia.Canali.Select(c => new double[c.Length])];
      Span<double> x = stackalloc double[3];
      for (int i = 0; i < copia.Peso.Length; i++)
      {
         double luce = 0, chiaro = 0;
         for (int c = 0; c < 3; c++)
         {
            x[c] = ContoLuce.InTono(copia.Canali[c][i]);
            luce += Pesi[c] * x[c] / Aria[c];
            chiaro = Math.Max(chiaro, x[c] / Aria[c]);
         }

         double velo = Math.Max((_volte[i] * luce) + _piu[i], 0), forza = Forza - (MenoSuiChiari * Math.Pow(Math.Min(chiaro, 1), PotenzaTono));
         for (int c = 0; c < 3; c++)
         {
            double v = x[c];
            if (v <= Aria[c])
            {
               v = Togli ? v * Math.Pow(Math.Clamp((Aria[c] - ((Aria[c] - v) / (1 - Math.Min(velo, 0.95)))) / Math.Max(v, 1e-5), 1e-6, 1), forza) : Aria[c] - ((Aria[c] - v) * Math.Exp(-velo * forza));
            }

            nuovi[c][i] = ContoLuce.InLuce(Math.Clamp(v, 0, 1));
         }
      }

      return copia with { Canali = nuovi };
   }

   private static double[] ColoreAria(CopiaPiccola copia, double[][] toni, int mezza)
   {
      double[] scuri = Scuri(copia, i => Math.Min(toni[0][i], Math.Min(toni[1][i], toni[2][i])), mezza);
      double[] ordinati = [.. scuri.Where((_, i) => copia.Peso[i] > 0).OrderDescending()];
      double soglia = ordinati[Math.Max(0, (int)(ordinati.Length * ParteAria) - 1)];
      int[] quali = [.. Enumerable.Range(0, scuri.Length).Where(i => copia.Peso[i] > 0 && scuri[i] >= soglia)];
      return [.. toni.Select(t => Math.Max(quali.Average(i => t[i]), AriaMinima))];
   }

   //Il numero più basso intorno a ogni punto, fra 0 e 1. Quello che non c'è non conta
   private static double[] Scuri(CopiaPiccola copia, Func<int, double> che, int mezza)
   {
      int w = copia.Larghezza, h = copia.Altezza;
      double[] righe = new double[w * h], tutti = new double[w * h], qui = [.. Enumerable.Range(0, w * h).Select(i => copia.Peso[i] > 0 ? Math.Clamp(che(i), 0, 1) : 1)];
      for (int i = 0; i < righe.Length; i++)
      {
         int y = i / w * w, x = i - y;
         double minimo = 1;
         for (int k = Math.Max(0, x - mezza); k <= Math.Min(w - 1, x + mezza); k++)
         {
            minimo = Math.Min(minimo, qui[y + k]);
         }

         righe[i] = minimo;
      }

      for (int i = 0; i < righe.Length; i++)
      {
         int y = i / w, x = i % w;
         double minimo = 1;
         for (int k = Math.Max(0, y - mezza); k <= Math.Min(h - 1, y + mezza); k++)
         {
            minimo = Math.Min(minimo, righe[(k * w) + x]);
         }

         tutti[i] = minimo;
      }

      return tutti;
   }

   //In ogni finestra il velo diventa una retta sulla luce dei punti: dove la luce ha un bordo ce l'ha anche il velo, altrove resta liscio
   private static (double[] Volte, double[] Piu) Stendi(double[] guida, double[] velo, double[] conta, int w, int h, int mezza, double bordo)
   {
      double[] n = Somme(conta), g = Somme(guida), v = Somme(velo), gg = Somme([.. guida.Select(x => x * x)]), gv = Somme([.. guida.Zip(velo, (x, y) => x * y)]), volte = new double[w * h], piu = new double[w * h];
      for (int i = 0; i < volte.Length; i++)
      {
         if (n[i] > 0)
         {
            double mg = g[i] / n[i], mv = v[i] / n[i], a = ((gv[i] / n[i]) - (mg * mv)) / (Math.Max((gg[i] / n[i]) - (mg * mg), 0) + bordo);
            (volte[i], piu[i]) = (a * n[i], (mv - (a * mg)) * n[i]);
         }
      }

      //Le rette possono scendere: la somma non si ferma a zero come quella dei pesi
      double[] pieni = Somme(n), su = SommeConSegno(volte), giu = SommeConSegno(piu);
      return ([.. su.Zip(pieni, (a, p) => p > 0 ? a / p : 0)], [.. giu.Zip(pieni, (b, p) => p > 0 ? b / p : 0)]);

      double[] Somme(double[] di) => CopiaPiccola.Somme(di, w, h, mezza);

      double[] SommeConSegno(double[] di) => [.. Somme([.. di.Select(x => Math.Max(x, 0))]).Zip(Somme([.. di.Select(x => Math.Max(-x, 0))]), (a, b) => a - b)];
   }

   //La riga di una tabella fra due righe
   private static double[] Fra(double[][] tabella, double posto)
   {
      int i = Math.Min((int)posto, tabella.Length - 2);
      return [.. tabella[i].Zip(tabella[i + 1], (a, b) => a + ((b - a) * (posto - i)))];
   }

   //Il numero di una riga, con il posto da 0 a 1
   private static double In(double[] riga, double posto)
   {
      double t = Math.Clamp(posto, 0, 1) * (riga.Length - 1);
      int i = Math.Min((int)t, riga.Length - 2);
      return riga[i] + ((riga[i + 1] - riga[i]) * (t - i));
   }
}
