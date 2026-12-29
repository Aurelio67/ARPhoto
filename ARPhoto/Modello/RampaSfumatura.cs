using System.Runtime.CompilerServices;
using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>
/// I colori di una sfumatura già calcolati, dal primo all'ultimo posto. I punti si uniscono in spazi diversi secondo il metodo: i valori dei canali, la luce,
/// o i colori come li vede l'occhio (Oklab). Con la morbidezza la curva passa per i punti senza spigoli, e non esce mai dai due colori che unisce
/// </summary>
public sealed class RampaSfumatura
{
   /// <summary>L'indice dell'ultimo colore</summary>
   public const int Ultimo = Gradiente.Lunghezza;

   //Il metodo uniforme passa per i punti e per i loro punti medi con una curva di Catmull-Rom, in cui conta poco quanto sono lontani fra loro
   private const double PesoDistanza = 0.2;
   private const double GammaOpacita = 2.2;
   private const int PuntiRumore = 256;

   private static readonly ConditionalWeakTable<Gradiente, RampaSfumatura?[]> _pronte = [];

   private RampaSfumatura(float[] valori)
   {
      Valori = valori;
      Colori = new uint[Ultimo + 1];
      for (int i = 0; i <= Ultimo; i++)
      {
         Colori[i] = Premoltiplica(Byte(Valori[i * 4]), Byte(Valori[(i * 4) + 1]), Byte(Valori[(i * 4) + 2]), Byte(Valori[(i * 4) + 3]));
         ConTrasparenza |= Colori[i] >> 24 < 255;
      }

      static int Byte(float valore) => (int)((valore * 255) + 0.5f);
   }

   /// <summary>Rosso, verde, blu e opacità da 0 a 1, non premoltiplicati</summary>
   public float[] Valori { get; }

   /// <summary>Gli stessi pronti da disegnare: BGRA premoltiplicati</summary>
   public uint[] Colori { get; }

   public bool ConTrasparenza { get; }

   public static RampaSfumatura Di(Gradiente gradiente, MetodoSfumatura metodo)
   {
      RampaSfumatura?[] metodi = _pronte.GetValue(gradiente, _ => new RampaSfumatura?[Enum.GetValues<MetodoSfumatura>().Length]);
      return metodi[(int)metodo] ??= new RampaSfumatura(gradiente.Rumore is Rumore rumore ? DaRumore(rumore) : DaPunti(gradiente, metodo));
   }

   /// <summary>
   /// I colori di una sfumatura larga pochi pixel: ogni posto è la media di quelli che gli stanno intorno, tanti quanti ne salta un pixel, così i cambi di colore non fanno gradini.
   /// Dove ci sono solo due punti non c'è niente da ammorbidire
   /// </summary>
   /// <param name="livelli">Quanto si guarda da ogni parte, su 255</param>
   /// <param name="diretta">Con <see cref="Diretta"/> l'opacità segue i posti in linea retta</param>
   internal static RampaSfumatura Larga(Gradiente gradiente, MetodoSfumatura metodo, double livelli, bool diretta = false)
   {
      RampaSfumatura intera = Di(gradiente, metodo);
      bool colori = gradiente.Rumore is not null || gradiente.Colori.Count > 2, opacita = gradiente.Rumore is not null || gradiente.Opacita.Count > 2;
      if (!diretta && (livelli <= 0 || !(colori || opacita)))
      {
         return intera;
      }

      float[] valori = [.. intera.Valori];
      double lato = livelli * Ultimo / 255;
      for (int c = 0; c < 4; c++)
      {
         if (c == 3 && diretta)
         {
            for (int i = 0; i <= Ultimo; i++)
            {
               valori[(i * 4) + 3] = 1 - ((float)i / Ultimo);
            }
         }
         else if (livelli > 0 && (c == 3 ? opacita : colori))
         {
            Media(valori, c, lato);
         }
      }

      return new(valori);
   }

   /// <summary>Da piena a trasparente con due soli punti: l'opacità è quella del bagliore, come con un colore solo</summary>
   internal static bool Diretta(Gradiente gradiente) => gradiente.Rumore is null && gradiente.Opacita is [{ Opacita: 100 }, { Opacita: 0 }];

   //Agli estremi si guarda solo la parte che c'è
   private static void Media(float[] valori, int canale, double lato)
   {
      double[] somme = new double[Ultimo + 1];
      for (int i = 1; i <= Ultimo; i++)
      {
         somme[i] = somme[i - 1] + ((valori[((i - 1) * 4) + canale] + valori[(i * 4) + canale]) / 2.0);
      }

      for (int i = 0; i <= Ultimo; i++)
      {
         double prima = Math.Max(0, i - lato), dopo = Math.Min(Ultimo, i + lato);
         valori[(i * 4) + canale] = (float)((Fino(dopo) - Fino(prima)) / (dopo - prima));
      }

      double Fino(double posto)
      {
         int i = Math.Min(Ultimo - 1, (int)posto);
         return somme[i] + ((somme[i + 1] - somme[i]) * (posto - i));
      }
   }

   internal static uint Premoltiplica(int rosso, int verde, int blu, int alfa)
   {
      return ((uint)alfa << 24) | (Per(rosso) << 16) | (Per(verde) << 8) | Per(blu);

      uint Per(int canale) => (uint)(((canale * alfa) + 127) / 255);
   }

   private static float[] DaPunti(Gradiente gradiente, MetodoSfumatura metodo)
   {
      double[][] colori = [.. gradiente.Colori.Select(p => InSpazio(metodo, [p.Colore.Red / 255.0, p.Colore.Green / 255.0, p.Colore.Blue / 255.0]))];
      double[][] opacita = [.. gradiente.Opacita.Select(p => new[] { OpacitaInSpazio(metodo, Math.Round(p.Opacita * 2.55, MidpointRounding.AwayFromZero) / 255) })];
      double[] posti = [.. gradiente.Colori.Select(p => (double)p.Posto / Ultimo)], postiOpacita = [.. gradiente.Opacita.Select(p => (double)p.Posto / Ultimo)];
      int[] medi = [.. gradiente.Colori.Select(p => p.Medio)], mediOpacita = [.. gradiente.Opacita.Select(p => p.Medio)];
      double[][] curva = Curva(metodo, posti, colori, medi, gradiente.Morbidezza / 100.0), curvaOpacita = Curva(metodo, postiOpacita, opacita, mediOpacita, gradiente.Morbidezza / 100.0);
      float[] valori = new float[(Ultimo + 1) * 4];
      for (int i = 0; i <= Ultimo; i++)
      {
         double[] rgb = DaSpazio(metodo, curva[i]);
         for (int c = 0; c < 3; c++)
         {
            valori[(i * 4) + c] = (float)Math.Clamp(rgb[c], 0, 1);
         }

         valori[(i * 4) + 3] = (float)Math.Clamp(OpacitaDaSpazio(metodo, curvaOpacita[i][0]), 0, 1);
      }

      return valori;
   }

   private static double[][] Curva(MetodoSfumatura metodo, double[] posti, double[][] valori, int[] medi, double morbidezza)
   {
      double[][] curva = new double[Ultimo + 1][];
      if (metodo == MetodoSfumatura.Uniforme && posti.Length > 1)
      {
         Uniforme(posti, valori, medi, curva);
         return curva;
      }

      int tratto = 0;
      for (int i = 0; i <= Ultimo; i++)
      {
         double t = (double)i / Ultimo;
         while (tratto < posti.Length && posti[tratto] <= t)
         {
            tratto++;
         }

         //"tratto" è il primo punto dopo t
         curva[i] = tratto == 0 ? valori[0] : tratto == posti.Length || metodo == MetodoSfumatura.Strisce ? valori[tratto - 1] : Fra(tratto, t);
      }

      return curva;

      double[] Fra(int dopo, double t)
      {
         double u = (t - posti[dopo - 1]) / (posti[dopo] - posti[dopo - 1]), medio = medi[dopo] / 100.0;
         u = u < medio ? 0.5 * u / medio : 0.5 + (0.5 * (u - medio) / (1 - medio));
         double[] prima = valori[Math.Max(0, dopo - 2)], a = valori[dopo - 1], b = valori[dopo], poi = valori[Math.Min(valori.Length - 1, dopo + 1)], risultato = new double[a.Length];
         double u2 = u * u, u3 = u2 * u;
         for (int c = 0; c < risultato.Length; c++)
         {
            double morbida = (((2 * u3) - (3 * u2) + 1) * a[c]) + ((u3 - (2 * u2) + u) * (b[c] - prima[c]) / 2) + (((3 * u2) - (2 * u3)) * b[c]) + ((u3 - u2) * (poi[c] - a[c]) / 2);
            double dritta = a[c] + ((b[c] - a[c]) * u);
            risultato[c] = Math.Clamp(dritta + ((morbida - dritta) * morbidezza), Math.Min(a[c], b[c]), Math.Max(a[c], b[c]));
         }

         return risultato;
      }
   }

   private static void Uniforme(double[] posti, double[][] valori, int[] medi, double[][] curva)
   {
      const double Vicini = 1e-7;
      List<double> x = [posti[0]];
      List<double[]> y = [valori[0]];
      for (int i = 1; i < posti.Length; i++)
      {
         x.Add(posti[i - 1] + ((posti[i] - posti[i - 1]) * medi[i] / 100.0));
         y.Add([.. valori[i - 1].Zip(valori[i], (a, b) => (a + b) / 2)]);
         x.Add(posti[i]);
         y.Add(valori[i]);
      }

      //Due punti in più agli estremi, dove il colore resta fermo
      x.Insert(0, -x[1] / 2);
      y.Insert(0, y[0]);
      x.Add(x[^1] + ((x[^1] - x[^2]) / 2));
      y.Add(y[^1]);
      int tratto = 1, canali = valori[0].Length;
      double c1x = 0, c2x = 0;
      double[] c1 = new double[canali], c2 = new double[canali];
      Prepara();
      for (int i = 0; i <= Ultimo; i++)
      {
         double t = (double)i / Ultimo;
         if (t <= posti[0])
         {
            curva[i] = valori[0];
            continue;
         }

         if (t >= posti[^1])
         {
            curva[i] = valori[^1];
            continue;
         }

         while (t > x[tratto + 1])
         {
            tratto++;
            Prepara();
         }

         double basso = 0, alto = 1;
         for (int giro = 0; giro < 30; giro++)
         {
            double mezzo = (basso + alto) / 2;
            if (Bezier(x[tratto], c1x, c2x, x[tratto + 1], mezzo) < t)
            {
               basso = mezzo;
            }
            else
            {
               alto = mezzo;
            }
         }

         curva[i] = new double[canali];
         for (int c = 0; c < canali; c++)
         {
            double a = y[tratto][c], b = y[tratto + 1][c];
            curva[i][c] = Math.Clamp(Bezier(a, c1[c], c2[c], b, alto), Math.Min(a, b), Math.Max(a, b));
         }
      }

      //Le maniglie del tratto fra due punti vicini, dalle pendenze che la curva ha in ognuno
      void Prepara()
      {
         double prima = Distanza(tratto - 1), questa = Distanza(tratto), dopo = Distanza(tratto + 1);
         (c1x, c2x) = Maniglie(x[tratto - 1], x[tratto], x[tratto + 1], x[tratto + 2]);
         for (int c = 0; c < canali; c++)
         {
            (c1[c], c2[c]) = Maniglie(y[tratto - 1][c], y[tratto][c], y[tratto + 1][c], y[tratto + 2][c]);
         }

         (double, double) Maniglie(double p0, double p1, double p2, double p3)
         {
            double t1 = ((p1 - p0) / prima) - ((p2 - p0) / (prima + questa)) + ((p2 - p1) / questa);
            double t2 = ((p2 - p1) / questa) - ((p3 - p1) / (questa + dopo)) + ((p3 - p2) / dopo);
            return (p1 + (t1 * questa / 3), p2 - (t2 * questa / 3));
         }
      }

      double Distanza(int i) => Math.Pow(Math.Max(Vicini, x[i + 1] - x[i]), PesoDistanza);

      static double Bezier(double a, double b, double c, double d, double s)
      {
         double r = 1 - s;
         return (r * r * r * a) + (3 * r * r * s * b) + (3 * r * s * s * c) + (s * s * s * d);
      }
   }

   private static double[] InSpazio(MetodoSfumatura metodo, double[] rgb) => metodo switch
   {
      MetodoSfumatura.Lineare => InXyz([.. rgb.Select(Luce)]),
      MetodoSfumatura.Percettivo or MetodoSfumatura.Uniforme => InOklab([.. rgb.Select(Luce)]),
      _ => rgb
   };

   private static double[] DaSpazio(MetodoSfumatura metodo, double[] valori) => metodo switch
   {
      MetodoSfumatura.Lineare => [.. DaXyz(valori).Select(Canale)],
      MetodoSfumatura.Percettivo or MetodoSfumatura.Uniforme => [.. DaOklab(valori).Select(Canale)],
      _ => valori
   };

   //L'opacità segue la stessa strada di un grigio, ma con una curva più semplice
   private static double OpacitaInSpazio(MetodoSfumatura metodo, double opacita) => metodo switch
   {
      MetodoSfumatura.Lineare => Luce(opacita),
      MetodoSfumatura.Percettivo => Math.Cbrt(Luce(opacita)),
      MetodoSfumatura.Uniforme => Math.Cbrt(Math.Pow(opacita, GammaOpacita)),
      _ => opacita
   };

   private static double OpacitaDaSpazio(MetodoSfumatura metodo, double valore) => metodo switch
   {
      MetodoSfumatura.Lineare => Math.Pow(Math.Max(0, valore), 1 / GammaOpacita),
      MetodoSfumatura.Percettivo or MetodoSfumatura.Uniforme => Math.Pow(Math.Max(0, valore), 3 / GammaOpacita),
      _ => valore
   };

   private static double Luce(double canale) => canale <= 0.04045 ? canale / 12.92 : Math.Pow((canale + 0.055) / 1.055, 2.4);

   private static double Canale(double luce) => luce <= 0.0031308 ? 12.92 * Math.Max(0, luce) : (1.055 * Math.Pow(Math.Min(1, luce), 1 / 2.4)) - 0.055;

   //XYZ con il bianco D50: con la sola luce i due spazi danno la stessa retta, ma una curva che esce dai due colori si ferma in punti diversi
   private static double[] InXyz(double[] c) =>
   [
      (0.4360747 * c[0]) + (0.3850649 * c[1]) + (0.1430804 * c[2]), (0.2225045 * c[0]) + (0.7168786 * c[1]) + (0.0606169 * c[2]), (0.0139322 * c[0]) + (0.0971045 * c[1]) + (0.7141733 * c[2])
   ];

   private static double[] DaXyz(double[] c) =>
   [
      (3.1338561 * c[0]) - (1.6168667 * c[1]) - (0.4906146 * c[2]), (-0.9787684 * c[0]) + (1.9161415 * c[1]) + (0.0334540 * c[2]), (0.0719453 * c[0]) - (0.2289914 * c[1]) + (1.4052427 * c[2])
   ];

   internal static double[] InOklab(double[] c)
   {
      double l = Math.Cbrt((0.4122214708 * c[0]) + (0.5363325363 * c[1]) + (0.0514459929 * c[2])), m = Math.Cbrt((0.2119034982 * c[0]) + (0.6806995451 * c[1]) + (0.1073969566 * c[2])),
         s = Math.Cbrt((0.0883024619 * c[0]) + (0.2817188376 * c[1]) + (0.6299787005 * c[2]));
      return
      [
         (0.2104542553 * l) + (0.7936177850 * m) - (0.0040720468 * s), (1.9779984951 * l) - (2.4285922050 * m) + (0.4505937099 * s), (0.0259040371 * l) + (0.7827717662 * m) - (0.8086757660 * s)
      ];
   }

   internal static double[] DaOklab(double[] c)
   {
      double l = c[0] + (0.3963377774 * c[1]) + (0.2158037573 * c[2]), m = c[0] - (0.1055613458 * c[1]) - (0.0638541728 * c[2]), s = c[0] - (0.0894841775 * c[1]) - (1.2914855480 * c[2]);
      (l, m, s) = (l * l * l, m * m * m, s * s * s);
      return
      [
         (4.0767416621 * l) - (3.3077115913 * m) + (0.2309699292 * s), (-1.2684380046 * l) + (2.6097574011 * m) - (0.3413193965 * s), (-0.0041960863 * l) - (0.7034186147 * m) + (1.7076147010 * s)
      ];
   }

   /// <summary>Una sfumatura a disturbo con i punti di una normale: si vede quasi uguale anche dove il disturbo non c'è</summary>
   public static Gradiente ConPunti(Gradiente gradiente)
   {
      if (gradiente.Rumore is not Rumore rumore)
      {
         return gradiente;
      }

      float[] valori = Di(gradiente, MetodoSfumatura.Classico).Valori;
      int passo = Ultimo / (PuntiRumore / 2);
      List<PuntoColore> colori = [];
      List<PuntoOpacita> opacita = [];
      for (int i = 0; i <= Ultimo; i += passo)
      {
         ReadOnlySpan<float> v = valori.AsSpan(i * 4, 4);
         colori.Add(new(i, new((byte)((v[0] * 255) + 0.5f), (byte)((v[1] * 255) + 0.5f), (byte)((v[2] * 255) + 0.5f))));
         if (rumore.ConTrasparenza)
         {
            opacita.Add(new(i, (int)((v[3] * 100) + 0.5f)));
         }
      }

      return new(gradiente.Nome, colori, opacita, 0);
   }

   /// <summary>
   /// La stessa sfumatura con non più di <paramref name="massimi"/> colori e altrettante opacità, per i file che non ne accettano di più: restano i punti che contano
   /// </summary>
   public static Gradiente ConMenoPunti(Gradiente gradiente, int massimi)
   {
      if (gradiente.Rumore is not null || (gradiente.Colori.Count <= massimi && gradiente.Opacita.Count <= massimi))
      {
         return gradiente;
      }

      return new(gradiente.Nome,
         Contano(gradiente.Colori, massimi, p => p.Posto, p => [p.Colore.Red, p.Colore.Green, p.Colore.Blue]),
         Contano(gradiente.Opacita, massimi, p => p.Posto, p => [p.Opacita * 2.55]), gradiente.Morbidezza);
   }

   //Si parte dai due estremi e si aggiunge ogni volta il punto più lontano da quello che si vedrebbe senza di lui
   private static IReadOnlyList<T> Contano<T>(IReadOnlyList<T> punti, int massimi, Func<T, int> posto, Func<T, double[]> valori)
   {
      if (punti.Count <= massimi)
      {
         return punti;
      }

      double[][] v = [.. punti.Select(valori)];
      SortedSet<int> scelti = [0, punti.Count - 1];
      while (scelti.Count < massimi)
      {
         int prima = 0, peggiore = -1;
         double errore = -1;
         foreach (int dopo in scelti.Skip(1))
         {
            for (int i = prima + 1; i < dopo; i++)
            {
               double t = (posto(punti[i]) - posto(punti[prima])) / (double)Math.Max(1, posto(punti[dopo]) - posto(punti[prima]));
               double scarto = v[i].Select((valore, c) => Math.Abs(valore - (v[prima][c] + ((v[dopo][c] - v[prima][c]) * t)))).Max();
               if (scarto > errore)
               {
                  (errore, peggiore) = (scarto, i);
               }
            }

            prima = dopo;
         }

         scelti.Add(peggiore);
      }

      return [.. scelti.Select(i => punti[i])];
   }

   //Onde sempre più fitte, scelte a caso e sommate: la rugosità dice quanto contano quelle fitte. Ogni canale arriva sempre ai suoi due estremi
   private static float[] DaRumore(Rumore rumore)
   {
      const int Onde = 5, Prima = 8;
      double forza = rumore.Rugosita / 100.0;
      Random caso = new(rumore.Seme);
      double[][] canali = new double[4][];
      int quanti = PuntiRumore / 2;
      for (int c = 0; c < 4; c++)
      {
         double[] valori = new double[quanti + 1];
         for (int onda = 0, punti = Prima; onda < Onde; onda++, punti *= 2)
         {
            double peso = onda == 0 ? 1 : Math.Pow(forza, onda * 0.6);
            double[] scelti = new double[punti + 1];
            for (int i = 0; i <= punti; i++)
            {
               scelti[i] = caso.NextDouble() * peso;
            }

            for (int i = 0; i <= quanti; i++)
            {
               double posto = (double)i * punti / quanti;
               int prima = Math.Min(punti - 1, (int)posto);
               double u = posto - prima;
               u = u * u * (3 - (2 * u));
               valori[i] += scelti[prima] + ((scelti[prima + 1] - scelti[prima]) * u);
            }
         }

         double basso = valori.Min(), alto = valori.Max();
         canali[c] = [.. valori.Select(v => (v - basso) / Math.Max(1e-9, alto - basso))];
      }

      float[] risultato = new float[(Ultimo + 1) * 4], punto = new float[(quanti + 1) * 4];
      for (int i = 0; i <= quanti; i++)
      {
         double[] scelto = new double[3];
         for (int c = 0; c < 3; c++)
         {
            double da = rumore.Minimi[c] / 100.0, a = rumore.Massimi[c] / 100.0;
            scelto[c] = da + ((a - da) * canali[c][i]);
         }

         double[] rgb = InRgb(rumore.Modello, scelto);
         if (rumore.LimitaColori)
         {
            double grigio = (0.3 * rgb[0]) + (0.59 * rgb[1]) + (0.11 * rgb[2]);
            rgb = [.. rgb.Select(v => grigio + ((v - grigio) * 0.55))];
         }

         for (int c = 0; c < 3; c++)
         {
            punto[(i * 4) + c] = (float)rgb[c];
         }

         punto[(i * 4) + 3] = rumore.ConTrasparenza ? (float)canali[3][i] : 1;
      }

      int passo = Ultimo / quanti;
      for (int i = 0; i <= Ultimo; i++)
      {
         int prima = Math.Min(quanti - 1, i / passo);
         float u = (float)(i - (prima * passo)) / passo;
         for (int c = 0; c < 4; c++)
         {
            risultato[(i * 4) + c] = punto[(prima * 4) + c] + ((punto[(prima * 4) + 4 + c] - punto[(prima * 4) + c]) * u);
         }
      }

      return risultato;
   }

   private static double[] InRgb(ModelloColoreRumore modello, double[] v)
   {
      if (modello == ModelloColoreRumore.Hsb)
      {
         SkiaSharp.SKColor colore = SkiaSharp.SKColor.FromHsv((float)(v[0] * 360), (float)(v[1] * 100), (float)(v[2] * 100));
         return [colore.Red / 255.0, colore.Green / 255.0, colore.Blue / 255.0];
      }

      if (modello == ModelloColoreRumore.Rgb)
      {
         return v;
      }

      return DaLab(v[0] * 100, (v[1] * 255) - 128, (v[2] * 255) - 128);
   }

   /// <summary>Un colore Lab, con la luminosità da 0 a 100 e a e b da -128 a 127, in rosso, verde e blu da 0 a 1</summary>
   internal static double[] DaLab(double luminosita, double a, double b)
   {
      double y = (luminosita + 16) / 116, x = y + (a / 500), z = y - (b / 200);
      return [.. DaXyz([0.96422 * Inverso(x), Inverso(y), 0.82521 * Inverso(z)]).Select(Canale)];

      static double Inverso(double f) => f > 6.0 / 29 ? f * f * f : (f - (4.0 / 29)) * 108 / 841;
   }
}
