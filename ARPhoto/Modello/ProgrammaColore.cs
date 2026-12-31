using System.Collections.Concurrent;
using System.Globalization;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// I conti di <see cref="ColoreVividezza"/>. I colori passano in uno spazio più largo e tornano alla luce della scena, cioè com'erano prima che l'immagine fosse resa per lo schermo: una curva alza le luci e
/// abbassa i mezzi toni (<see cref="Scala"/>), sul canale più alto e su quello più basso, e quello in mezzo resta in proporzione. Lì si cambia il bianco, poi la saturazione e la vividezza, e si torna indietro.
/// Un colore non dipende dai vicini né dal resto dell'immagine
/// </summary>
internal static class ProgrammaColore
{
   private const int Largo = 4096;

   //Sotto questo tono la luce della scena è quella dell'immagine
   private const double Buio = 0.045;

   //Di quanti stop la luce della scena è lontana da quella dell'immagine, per ogni tono
   private static readonly double[] _toni = [Buio, 0.06, 0.075, 0.09, 0.11, 0.13, 0.16, 0.2, 0.25, 0.3, 0.36, 0.42, 0.5, 0.58, 0.66, 0.72, 0.78, 0.84, 0.89, 0.93, 0.96, 1];

   private static readonly double[] _stop =
      [0, 0.27803, 0.2035, 0.20714, 0.05523, -0.07707, -0.24162, -0.48305, -0.69809, -0.86449, -1.02691, -1.15337, -1.2955, -1.38553, -1.4122, -1.38795, -1.32018, -1.18629, -1.00758, -0.77392, -0.58104, 0.2084];

   //La saturazione si misura da un grigio che sta fra la luce della scena e quella resa: quanto conta la seconda
   private const double Resa = 0.556;

   //Che bianco dà ogni valore: la temperatura in mired, la tinta come distanza dalla linea dei bianchi
   private static readonly double[] _valori = [-100, -80, -60, -40, -20, 0, 20, 40, 60, 80, 100];
   private static readonly double[] _mired = [485.09, 423.4, 360.78, 300.71, 248.91, 200, 154.93, 114.73, 79.18, 48.51, 22.82];
   private static readonly double[] _distanze = [-147.02, -100.81, -63.306, -32.221, -7.934, 9.617, 26.773, 49.449, 78.098, 110.36, 147.19];

   //Quanto conta ogni canale largo nella luminosità
   private static readonly double[] _pesi = [0.2880402, 0.7118741, 0.0000857];

   //La luce D50, e come l'occhio si adatta a un bianco (Bradford)
   private static readonly double[] _d50 = [0.9642, 1, 0.8249];
   private static readonly double[] _occhio = [0.8951, 0.2664, -0.1614, -0.7502, 1.7135, 0.0367, 0.0389, -0.0685, 1.0296];

   //Dalla luce ai colori larghi; ogni riga di quelle sotto somma a 1, così un grigio resta un grigio
   private static readonly double[] _daXyz = [1.3459433, -0.2556075, -0.0511118, -0.5445989, 1.5081673, 0.0205351, 0, 0, 1.2118128];

   //I tre canali su cui si cambia il bianco, e quelli da cui si vede quanta luce resta: il più basso dei tre non cambia
   private static readonly double[] _bianco = [0.809002, 0.310217, -0.119219, -0.105318, 1.110515, -0.005197, 0.022331, -0.069773, 1.047442];
   private static readonly double[] _resta = [0.758514, 0.358766, -0.117280, -0.010388, 1.022918, -0.01253, 0.008521, -0.035998, 1.027477];

   private static readonly double[] _larghi = ProgrammaLuce.Larghi;
   private static readonly double[] _stretti = ProgrammaLuce.Inversa(_larghi), _dalBianco = ProgrammaLuce.Inversa(_bianco);

   //I bianchi di un corpo caldo, ogni 10 mired fino a 100 e poi ogni 25: due coordinate e la pendenza della linea che ha lo stesso colore (tabella di Robertson)
   private static readonly (double Mired, double U, double V, double Pendenza)[] _corpoCaldo =
   [
      (0, 0.18006, 0.26352, -0.24341), (10, 0.18066, 0.26589, -0.25479), (20, 0.18133, 0.26846, -0.26876), (30, 0.18208, 0.27119, -0.28539), (40, 0.18293, 0.27407, -0.3047),
      (50, 0.18388, 0.27709, -0.32675), (60, 0.18494, 0.28021, -0.35156), (70, 0.18611, 0.28342, -0.37915), (80, 0.1874, 0.28668, -0.40955), (90, 0.1888, 0.28997, -0.44278),
      (100, 0.19032, 0.29326, -0.47888), (125, 0.19462, 0.30141, -0.58204), (150, 0.19962, 0.30921, -0.70471), (175, 0.20525, 0.31647, -0.84901), (200, 0.21142, 0.32312, -1.0182),
      (225, 0.21807, 0.32909, -1.2168), (250, 0.22511, 0.33439, -1.4512), (275, 0.23247, 0.33904, -1.7298), (300, 0.2401, 0.34308, -2.0637), (325, 0.24702, 0.34655, -2.4681),
      (350, 0.25591, 0.34951, -2.9641), (375, 0.264, 0.352, -3.5814), (400, 0.27218, 0.35407, -4.3633), (425, 0.28039, 0.35577, -5.3762), (450, 0.28863, 0.35714, -6.7262),
      (475, 0.29685, 0.35823, -8.5955), (500, 0.30505, 0.35907, -11.324), (525, 0.3132, 0.35968, -15.628), (550, 0.32129, 0.36011, -23.325), (575, 0.32931, 0.36038, -40.77), (600, 0.33724, 0.36051, -116.45)
   ];

   private const double PassoTinta = 3000;

   private const string Conto = """
      uniform shader scale;
      uniform float3 guadagno;
      uniform float s;

      float inScena(float tono) {
         float t = clamp(tono, 0.0, 1.0) * ULTIMO, i = floor(t);
         float r = mix(float(scale.eval(float2(i + 0.5, 0.5)).r), float(scale.eval(float2(min(i + 1.5, FINETABELLA), 0.5)).r), t - i);
         return r * r * r;
      }

      float inResa(float luce) {
         float t = clamp(pow(max(luce, 0.0), 1.0 / 3.0) / CIMA, 0.0, 1.0) * ULTIMO, i = floor(t);
         return mix(float(scale.eval(float2(i + 0.5, 0.5)).g), float(scale.eval(float2(min(i + 1.5, FINETABELLA), 0.5)).g), t - i);
      }

      float3 inLuce(float3 x) { return mix(x / 12.92, pow((x + 0.055) / 1.055, float3(2.4)), step(0.04045, x)); }
      float3 inTono(float3 x) { return mix(x * 12.92, 1.055 * pow(x, float3(1.0 / 2.4)) - 0.055, step(0.0031308, x)); }

      //I tre canali fra i due estremi nuovi, con le stesse proporzioni di prima
      float3 fra(float3 p, float2 prima, float2 dopo) { return dopo.y + (p - prima.y) * (dopo.x - dopo.y) / max(prima.x - prima.y, 1e-9); }
      float2 estremi(float3 p) { return float2(max(p.r, max(p.g, p.b)), min(p.r, min(p.g, p.b))); }

      float3 allaScena(float3 p) {
         float2 e = estremi(p), t = inTono(e.xyy).xy;
         return fra(p, e, float2(inScena(t.x), inScena(t.y)));
      }

      float3 dallaScena(float3 z) {
         z = max(z, 0.0);
         float2 e = estremi(z);
         return fra(z, e, inLuce(float2(inResa(e.x), inResa(e.y)).xyy).xy);
      }

      half4 main(half4 c) {
         float3 x = inLuce(clamp(float3(c.rgb) / max(float(c.a), 0.001), 0.0, 1.0));
         float3 z = allaScena(max(float3(dot(x, float3(LARGHI0)), dot(x, float3(LARGHI1)), dot(x, float3(LARGHI2))), 0.0));
         if (BIANCO) {
            float3 b = float3(dot(z, float3(BIANCO0)), dot(z, float3(BIANCO1)), dot(z, float3(BIANCO2))) * guadagno;
            z = float3(dot(b, float3(DALBIANCO0)), dot(b, float3(DALBIANCO1)), dot(b, float3(DALBIANCO2)));
         }
         if (SATURA) {
            float reso = inTono(max(dot(dallaScena(z), float3(PESI)), 0.0).xxx).x;
            float grigio = mix(dot(z, float3(PESI)), inScena(reso), RESA);
            z = grigio + (z - grigio) * (1.0 + s);
         }
         if (VIVE) {
            z = vivi(max(z, 0.0));
         }
         z = dallaScena(z);
         x = clamp(float3(dot(z, float3(STRETTI0)), dot(z, float3(STRETTI1)), dot(z, float3(STRETTI2))), 0.0, 1.0);
         return half4(half3(inTono(x)), 1.0);
      }
      """;

   private static readonly ConcurrentDictionary<(bool, bool, bool), SKRuntimeEffect> _programmi = new();

   //La luce della scena per ogni tono, in stop, e la radice cubica della più alta: con la radice le ombre hanno abbastanza posto nella tabella
   private static readonly double[] _scena = Scala();
   private static readonly double _cima = Math.Cbrt(Math.Pow(2, _scena[^1]));
   private static readonly Lazy<SKImage> _tabella = new(Tabella);

   public static SKColorFilter Filtro(ColoreVividezza valori)
   {
      bool bianco = valori.Temperatura != 0 || valori.Tinta != 0, satura = valori.Saturazione != 0, vive = valori.Vividezza != 0;
      SKRuntimeEffect programma = Programma(bianco, satura, vive);
      double[] guadagni = bianco ? Guadagni(valori.Temperatura, valori.Tinta) : [1, 1, 1];
      using SKRuntimeEffectUniforms numeri = new(programma)
      {
         ["guadagno"] = new[] { (float)guadagni[0], (float)guadagni[1], (float)guadagni[2] },
         ["s"] = valori.Saturazione / (float)ColoreVividezza.Massimo,
         ["v"] = valori.Vividezza / (float)ColoreVividezza.Massimo
      };
      using SKShader scale = _tabella.Value.ToRawShader();
      using SKRuntimeEffectChildren figli = new(programma) { ["scale"] = scale };
      return programma.ToColorFilter(numeri, figli);
   }

   #region La scena

   //Per ogni tono, da 0 a 1, gli stop della luce della scena; non scendono mai
   private static double[] Scala()
   {
      double[] fermi = [.. _toni.Select((t, i) => Math.Log2(InLuce(t)) + _stop[i])], scena = new double[Largo];
      Curva curva = new(_toni, fermi);
      double prima = double.NegativeInfinity;
      for (int i = 0; i < Largo; i++)
      {
         double tono = i / (Largo - 1.0);
         scena[i] = prima = Math.Max(prima, tono < Buio ? Math.Log2(Math.Max(InLuce(tono), 1e-9)) : curva.In(tono));
      }

      return scena;
   }

   private static SKImage Tabella()
   {
      float[] numeri = new float[Largo * 4];
      double[] radici = [.. _scena.Select((s, i) => i == 0 ? 0 : Math.Cbrt(Math.Pow(2, s)))];
      int posto = 0;
      for (int i = 0; i < Largo; i++)
      {
         double cerca = _cima * i / (Largo - 1);
         while (posto < Largo - 2 && radici[posto + 1] < cerca)
         {
            posto++;
         }

         double largo = radici[posto + 1] - radici[posto];
         numeri[i * 4] = (float)radici[i];
         numeri[(i * 4) + 1] = (float)((posto + (largo <= 0 ? 0 : Math.Clamp((cerca - radici[posto]) / largo, 0, 1))) / (Largo - 1));
         numeri[(i * 4) + 3] = 1;
      }

      return ProgrammaLuce.Numeri(numeri, Largo, 1);
   }

   private static double InLuce(double t) => t <= 0.04045 ? t / 12.92 : Math.Pow((t + 0.055) / 1.055, 2.4);

   private static double InTono(double x) => x <= 0.0031308 ? x * 12.92 : (1.055 * Math.Pow(x, 1 / 2.4)) - 0.055;

   private static double InScena(double luce)
   {
      double t = Math.Clamp(InTono(luce), 0, 1) * (Largo - 1);
      int i = Math.Min((int)t, Largo - 2);
      return t < 1 ? luce : Math.Pow(2, _scena[i] + ((_scena[i + 1] - _scena[i]) * (t - i)));
   }

   #endregion

   #region Il bianco

   private static readonly Curva _aMired = new(_valori, _mired), _aDistanza = new(_valori, _distanze);

   /// <summary>Per quanto si moltiplica ognuno dei tre canali del bianco. Il più basso dei tre colori di un grigio non cambia, così i chiari non si perdono</summary>
   private static double[] Guadagni(int temperatura, int tinta)
   {
      double[] d50 = Per(_occhio, _d50), altro = Per(_occhio, Bianco(_aMired.In(temperatura), _aDistanza.In(tinta)));
      double[] grigio = Per(_daXyz, Per(ProgrammaLuce.Inversa(_occhio), [d50[0] * d50[0] / altro[0], d50[1] * d50[1] / altro[1], d50[2] * d50[2] / altro[2]]));
      double resta = Per(_resta, grigio).Min();
      return [.. Per(_bianco, grigio).Select(g => g / resta)];
   }

   /// <summary>Temperatura e tinta con cui quel colore diventa grigio, anche oltre i limiti del pannello</summary>
   public static (double Temperatura, double Tinta) PerGrigio(SKColor colore)
   {
      double[] p = Per(_larghi, [InLuce(colore.Red / 255.0), InLuce(colore.Green / 255.0), InLuce(colore.Blue / 255.0)]);
      double alto = p.Max(), basso = p.Min(), su = InScena(alto), giu = InScena(basso);
      double[] z = [.. p.Select(v => alto - basso < 1e-9 ? su : giu + ((v - basso) * (su - giu) / (alto - basso)))];
      double[] grigio = Per(_dalBianco, [.. Per(_bianco, z).Select(v => 1 / Math.Max(v, 1e-6))]);
      double[] d50 = Per(_occhio, _d50), arriva = Per(_occhio, Per(ProgrammaLuce.Inversa(_daXyz), grigio));
      double[] xyz = Per(ProgrammaLuce.Inversa(_occhio), [d50[0] * d50[0] / arriva[0], d50[1] * d50[1] / arriva[1], d50[2] * d50[2] / arriva[2]]);
      (double mired, double distanza) = MiredDi(xyz);
      return (_aMired.Contrario(mired), _aDistanza.Contrario(distanza));
   }

   //La luce di un corpo a quella temperatura, spostata verso il verde o il magenta
   private static double[] Bianco(double mired, double distanza)
   {
      int i = 1;
      while (i < _corpoCaldo.Length - 1 && _corpoCaldo[i].Mired < mired)
      {
         i++;
      }

      (double Mired, double U, double V, double Pendenza) prima = _corpoCaldo[i - 1], dopo = _corpoCaldo[i];
      double f = (mired - prima.Mired) / (dopo.Mired - prima.Mired);
      (double Du, double Dv) uno = Verso(prima.Pendenza), due = Verso(dopo.Pendenza);
      double du = uno.Du + ((due.Du - uno.Du) * f), dv = uno.Dv + ((due.Dv - uno.Dv) * f), lungo = Math.Sqrt((du * du) + (dv * dv));
      double u = prima.U + ((dopo.U - prima.U) * f) - (du / lungo * distanza / PassoTinta), v = prima.V + ((dopo.V - prima.V) * f) - (dv / lungo * distanza / PassoTinta);
      double x = 1.5 * u, y = v, tutto = u - (4 * v) + 2;
      return [x / y, 1, (tutto - x - y) / y];
   }

   //Il contrario: di che temperatura è una luce, e quanto è lontana dalla linea dei bianchi
   private static (double Mired, double Distanza) MiredDi(double[] luce)
   {
      double sotto = luce[0] + (15 * luce[1]) + (3 * luce[2]), u = 4 * luce[0] / sotto, v = 6 * luce[1] / sotto, primaLontano = 0;
      for (int i = 0; i < _corpoCaldo.Length; i++)
      {
         (double mired, double cu, double cv, double pendenza) = _corpoCaldo[i];
         (double du, double dv) = Verso(pendenza);
         //Da che parte della linea di quella temperatura sta il colore
         double lontano = ((v - cv) * du) - ((u - cu) * dv);
         if (i > 0 && (lontano <= 0 || i == _corpoCaldo.Length - 1))
         {
            double f = Math.Clamp(primaLontano <= 0 ? 0 : primaLontano / (primaLontano - lontano), 0, 1);
            (double Mired, double U, double V, double Pendenza) prima = _corpoCaldo[i - 1];
            (double Du, double Dv) uno = Verso(prima.Pendenza);
            double mu = uno.Du + ((du - uno.Du) * f), mv = uno.Dv + ((dv - uno.Dv) * f), lungo = Math.Sqrt((mu * mu) + (mv * mv));
            double pu = prima.U + ((cu - prima.U) * f), pv = prima.V + ((cv - prima.V) * f);
            return (prima.Mired + ((mired - prima.Mired) * f), -(((u - pu) * mu) + ((v - pv) * mv)) / lungo * PassoTinta);
         }

         primaLontano = lontano;
      }

      return (0, 0);
   }

   private static (double Du, double Dv) Verso(double pendenza)
   {
      double lungo = Math.Sqrt(1 + (pendenza * pendenza));
      return (1 / lungo, pendenza / lungo);
   }

   private static double[] Per(double[] m, double[] v) =>
      [(m[0] * v[0]) + (m[1] * v[1]) + (m[2] * v[2]), (m[3] * v[0]) + (m[4] * v[1]) + (m[5] * v[2]), (m[6] * v[0]) + (m[7] * v[1]) + (m[8] * v[2])];

   #endregion

   private static SKRuntimeEffect Programma(bool bianco, bool satura, bool vive) => _programmi.GetOrAdd((bianco, satura, vive), p =>
   {
      string testo = VividezzaColori.Vivi + "\n" + Conto.Replace("DALBIANCO0", Tre(_dalBianco, 0)).Replace("DALBIANCO1", Tre(_dalBianco, 1)).Replace("DALBIANCO2", Tre(_dalBianco, 2))
         .Replace("BIANCO0", Tre(_bianco, 0)).Replace("BIANCO1", Tre(_bianco, 1)).Replace("BIANCO2", Tre(_bianco, 2))
         .Replace("LARGHI0", Tre(_larghi, 0)).Replace("LARGHI1", Tre(_larghi, 1)).Replace("LARGHI2", Tre(_larghi, 2))
         .Replace("STRETTI0", Tre(_stretti, 0)).Replace("STRETTI1", Tre(_stretti, 1)).Replace("STRETTI2", Tre(_stretti, 2))
         .Replace("BIANCO", Vero(p.Item1)).Replace("SATURA", Vero(p.Item2)).Replace("VIVE", Vero(p.Item3))
         .Replace("PESI", Tre(_pesi, 0)).Replace("RESA", Numero(Resa)).Replace("CIMA", Numero(_cima)).Replace("FINETABELLA", Numero(Largo - 0.5)).Replace("ULTIMO", Numero(Largo - 1));
      return SKRuntimeEffect.CreateColorFilter(testo, out string errori) ?? throw new InvalidOperationException(errori);

      static string Vero(bool si) => si ? "true" : "false";

      static string Numero(double v) => v.ToString("F8", CultureInfo.InvariantCulture);

      static string Tre(double[] v, int riga) => string.Join(", ", v.Skip(riga * 3).Take(3).Select(Numero));
   });

   //Una curva che passa dai punti senza salire o scendere più di loro (Hermite con le pendenze di Fritsch e Carlson)
   private sealed class Curva
   {
      private readonly double[] _x, _y, _pendenze;

      public Curva(double[] x, double[] y)
      {
         (_x, _y) = (x, y);
         int n = x.Length;
         double[] h = [.. Enumerable.Range(0, n - 1).Select(i => x[i + 1] - x[i])], d = [.. h.Select((l, i) => (y[i + 1] - y[i]) / l)];
         _pendenze = new double[n];
         for (int i = 1; i < n - 1; i++)
         {
            double a = (2 * h[i]) + h[i - 1], b = h[i] + (2 * h[i - 1]);
            _pendenze[i] = d[i - 1] * d[i] <= 0 ? 0 : (a + b) / ((a / d[i - 1]) + (b / d[i]));
         }

         _pendenze[0] = Estrema(h[0], h[1], d[0], d[1]);
         _pendenze[^1] = Estrema(h[^1], h[^2], d[^1], d[^2]);

         static double Estrema(double h0, double h1, double d0, double d1)
         {
            double m = ((((2 * h0) + h1) * d0) - (h0 * d1)) / (h0 + h1);
            return m * d0 <= 0 ? 0 : d0 * d1 <= 0 && Math.Abs(m) > 3 * Math.Abs(d0) ? 3 * d0 : m;
         }
      }

      public double In(double x)
      {
         int i = 0;
         while (i < _x.Length - 2 && _x[i + 1] < x)
         {
            i++;
         }

         double h = _x[i + 1] - _x[i], t = Math.Clamp((x - _x[i]) / h, 0, 1), t2 = t * t, t3 = t2 * t;
         return (((2 * t3) - (3 * t2) + 1) * _y[i]) + ((t3 - (2 * t2) + t) * h * _pendenze[i]) + (((3 * t2) - (2 * t3)) * _y[i + 1]) + ((t3 - t2) * h * _pendenze[i + 1]);
      }

      /// <summary>Per una curva che sale o scende sempre: dove vale "y". Oltre i punti, il primo o l'ultimo</summary>
      public double Contrario(double y)
      {
         const int Passi = 40;
         bool sale = _y[^1] > _y[0];
         double da = _x[0], a = _x[^1];
         for (int i = 0; i < Passi; i++)
         {
            double mezzo = (da + a) / 2;
            if (In(mezzo) < y == sale)
            {
               da = mezzo;
            }
            else
            {
               a = mezzo;
            }
         }

         return (da + a) / 2;
      }
   }
}
