namespace ARPhoto.Modello.Ocio;

/// <summary>
/// Una curva fatta di archi di parabola che passa per dei punti con la pendenza voluta: è quella delle curve di tono ACES e delle curve di una configurazione
/// </summary>
public sealed class CurvaParabole
{
   private const double Quasi = 1e-6, Piatta = 1e-5;

   private readonly double[] _nodi, _a, _b, _c;

   /// <param name="punti">Ingresso e uscita di ogni punto, con gli ingressi che salgono</param>
   /// <param name="pendenze">La pendenza a ogni punto; se manca si ricava dai punti</param>
   public CurvaParabole(IReadOnlyList<(double X, double Y)> punti, IReadOnlyList<double>? pendenze = null)
   {
      if (punti.Count < 2 || punti.Zip(punti.Skip(1)).Any(p => !(p.Second.X > p.First.X)))
      {
         throw new InvalidDataException("I punti di una curva non salgono");
      }

      double[] s = pendenze is { Count: > 0 } && pendenze.Count == punti.Count && pendenze.Any(p => p != 0) ? [.. pendenze] : Stima(punti);
      (_nodi, _a, _b, _c) = Archi(punti, s);
      if (Addolcisci(punti, s, _nodi))
      {
         (_nodi, _a, _b, _c) = Archi(punti, s);
      }
   }

   private static double[] Stima(IReadOnlyList<(double X, double Y)> p)
   {
      int n = p.Count;
      double[] secante = new double[n - 1], lunga = new double[n - 1];
      for (int i = 0; i < n - 1; i++)
      {
         double dx = p[i + 1].X - p[i].X, dy = p[i + 1].Y - p[i].Y;
         (secante[i], lunga[i]) = (dy / dx, Math.Sqrt((dx * dx) + (dy * dy)));
      }

      if (n == 2)
      {
         return [secante[0], secante[0]];
      }

      //Pezzi di seguito con la stessa pendenza contano come uno solo
      for (int i = 0; ;)
      {
         int j = i;
         double tutta = lunga[i];
         while (j < n - 2 && Math.Abs(secante[j + 1] - secante[j]) < Quasi)
         {
            tutta += lunga[++j];
         }

         Array.Fill(lunga, tutta, i, j - i + 1);
         if (j >= n - 3)
         {
            break;
         }

         i = j + 1;
      }

      double[] s = new double[n];
      for (int k = 1; k < n - 1; k++)
      {
         s[k] = ((lunga[k] * secante[k]) + (lunga[k - 1] * secante[k - 1])) / (lunga[k] + lunga[k - 1]);
      }

      s[^1] = Math.Max(0.01, 0.5 * ((3 * secante[^1]) - s[^2]));
      s[0] = Math.Max(0.01, 0.5 * ((3 * secante[0]) - s[1]));
      return s;
   }

   private static (double[], double[], double[], double[]) Archi(IReadOnlyList<(double X, double Y)> p, double[] s)
   {
      List<double> nodi = [p[0].X], a = [], b = [], c = [];
      for (int i = 0; i < p.Count - 1; i++)
      {
         double x = p[i].X, y = p[i].Y, dx = p[i + 1].X - x, secante = (p[i + 1].Y - y) / dx;
         c.Add(y);
         b.Add(s[i]);
         if (Math.Abs(s[i] + s[i + 1] - (2 * secante)) < Quasi)
         {
            a.Add(0.5 * (s[i + 1] - s[i]) / dx);
         }
         else
         {
            //Un arco solo non basta: se ne fanno due, che si incontrano in mezzo
            double prima = s[i] - secante, dopo = s[i + 1] - secante;
            double mezzo = prima * dopo >= 0 ? x + (dx * 0.5) : Math.Abs(prima) > Math.Abs(dopo) ? x + dx + (prima * dx / (s[i + 1] - s[i])) : x + (dopo * dx / (s[i + 1] - s[i]));
            double lungo = mezzo - x, pendenza = (2 * secante) - s[i + 1] + ((s[i + 1] - s[i]) * lungo / dx), piega = (pendenza - s[i]) / lungo;
            a.Add(0.5 * piega);
            c.Add(y + (s[i] * lungo) + (0.5 * piega * lungo * lungo));
            b.Add(pendenza);
            a.Add(0.5 * (s[i + 1] - pendenza) / (x + dx - mezzo));
            nodi.Add(mezzo);
         }

         nodi.Add(x + dx);
      }

      return ([.. nodi], [.. a], [.. b], [.. c]);
   }

   //Dove la curva tornerebbe indietro, le pendenze si abbassano
   private static bool Addolcisci(IReadOnlyList<(double X, double Y)> p, double[] s, double[] nodi)
   {
      bool cambiato = false;
      for (int i = 0, j = 0; j < nodi.Length && i < p.Count - 1; j++)
      {
         if (p[i].X == nodi[j])
         {
            continue;
         }

         double x = p[i].X, dx = p[i + 1].X - x, secante = (p[i + 1].Y - p[i].Y) / dx, prima = nodi[j] - x, dopo = p[i + 1].X - nodi[j];
         double media = ((prima * s[i]) + (dopo * s[i + 1])) / dx;
         if ((2 * secante) - media < 0)
         {
            cambiato = true;
            double giusta = Math.Min(secante, 0.01 * 0.5 * (s[i] + s[i + 1])), quanto = ((2 * secante) - giusta) / media;
            (s[i], s[i + 1]) = (s[i] * quanto, s[i + 1] * quanto);
         }

         i++;
      }

      return cambiato;
   }

   private (double Y, double Pendenza) Ultimo()
   {
      double t = _nodi[^1] - _nodi[^2];
      return ((((_a[^1] * t) + _b[^1]) * t) + _c[^1], (2 * _a[^1] * t) + _b[^1]);
   }

   public double Avanti(double x)
   {
      if (x <= _nodi[0])
      {
         return ((x - _nodi[0]) * _b[0]) + _c[0];
      }

      if (x >= _nodi[^1])
      {
         (double y, double pendenza) = Ultimo();
         return ((x - _nodi[^1]) * pendenza) + y;
      }

      int i = 0;
      while (i < _a.Length - 1 && x >= _nodi[i + 1])
      {
         i++;
      }

      double t = x - _nodi[i];
      return (((_a[i] * t) + _b[i]) * t) + _c[i];
   }

   public double Indietro(double y)
   {
      if (y <= _c[0])
      {
         return Math.Abs(_b[0]) < Piatta ? _nodi[0] : ((y - _c[0]) / _b[0]) + _nodi[0];
      }

      (double alto, double pendenza) = Ultimo();
      if (y >= alto)
      {
         return Math.Abs(pendenza) < Piatta ? _nodi[^1] : ((y - alto) / pendenza) + _nodi[^1];
      }

      int i = 0;
      while (i < _a.Length - 1 && y >= _c[i + 1])
      {
         i++;
      }

      double manca = _c[i] - y, sotto = Math.Sqrt(Math.Max(0, (_b[i] * _b[i]) - (4 * _a[i] * manca))) + _b[i];
      return Math.Abs(sotto) < Piatta ? Math.Abs(_b[i]) < Piatta ? _nodi[i] : _nodi[i] - (manca / _b[i]) : _nodi[i] - (2 * manca / sotto);
   }
}

/// <summary>Una <see cref="CurvaParabole"/> per ogni canale (null = nessuna), e una in comune che viene dopo</summary>
public sealed class OperazioneCurve(CurvaParabole?[] canali, CurvaParabole? tutti, bool contraria = false) : OperazioneColore
{
   public override bool PerCanale => true;

   public override Colore Applica(Colore c) => new(Uno(0, c.R), Uno(1, c.G), Uno(2, c.B));

   private double Uno(int i, double v) => contraria ? Dietro(canali[i], Dietro(tutti, v)) : Avanti(tutti, Avanti(canali[i], v));

   private static double Avanti(CurvaParabole? curva, double v) => curva?.Avanti(v) ?? v;

   private static double Dietro(CurvaParabole? curva, double v) => curva?.Indietro(v) ?? v;

   public override OperazioneColore Inversa() => new OperazioneCurve(canali, tutti, !contraria);
}

/// <summary>
/// Una curva scritta per punti: fra due punti c'è una retta. I punti sono a passi uguali fra due limiti oppure sono i 65536 numeri a 16 bit in virgola mobile, che stanno fitti vicino allo zero.
/// Il contrario si trova cercando fra le uscite
/// </summary>
public sealed class CurvaPunti
{
   private const int Mezzi = 32768, UltimoMezzo = 31743;

   private readonly float[] _valori;
   private readonly Lazy<float[]> _ordinati;
   private readonly double _da, _a;
   private readonly bool _mezzi;

   /// <summary>A passi uguali fra due limiti</summary>
   public CurvaPunti(float[] valori, double da = 0, double a = 1)
   {
      if (valori.Length < 2 || !(a > da))
      {
         throw new InvalidDataException("La curva non ha i punti che dovrebbe");
      }

      (_valori, _da, _a, _ordinati) = (valori, da, a, new(Ordinati));
   }

   private CurvaPunti(bool mezzi, float[] valori) => (_valori, _mezzi, _ordinati) = (valori, mezzi, new(Ordinati));

   /// <summary>Quanti punti: i numeri a 16 bit</summary>
   public static CurvaPunti Fitta(Func<double, double> curva)
   {
      float[] valori = new float[65536];
      _ = Parallel.For(0, valori.Length, i =>
      {
         double x = (double)BitConverter.UInt16BitsToHalf((ushort)i);
         valori[i] = double.IsNaN(x) ? 0 : (float)curva(double.IsInfinity(x) ? Math.CopySign(65504, x) : x);
      });
      return new(mezzi: true, valori);
   }

   public static CurvaPunti Uniforme(int punti, Func<double, double> curva) => new([.. Enumerable.Range(0, punti).Select(i => (float)curva(i / (punti - 1.0)))]);

   public double Avanti(double x)
   {
      x = double.IsNaN(x) ? 0 : x;
      if (_mezzi)
      {
         double alto = Math.Min(Math.Abs(x), 65504);
         int segno = x < 0 ? Mezzi : 0, i = Math.Min(Sotto(alto), UltimoMezzo - 1);
         double da = Vale(i), a = Vale(i + 1);
         return Fra(_valori[segno + i], _valori[segno + i + 1], (alto - da) / (a - da));
      }

      double t = Math.Clamp((x - _da) / (_a - _da), 0, 1) * (_valori.Length - 1);
      int k = Math.Min((int)t, _valori.Length - 2);
      return Fra(_valori[k], _valori[k + 1], t - k);
   }

   public double Indietro(double y)
   {
      float[] valori = _ordinati.Value;
      if (!_mezzi)
      {
         return _da + (Cerca(valori, 0, valori.Length - 1, y, valori[^1] >= valori[0]) / (valori.Length - 1) * (_a - _da));
      }

      bool sale = valori[UltimoMezzo] >= valori[0], sotto = sale ? y < valori[0] : y > valori[0];
      double t = sotto ? Cerca(valori, Mezzi, Mezzi + UltimoMezzo, y, !sale) : Cerca(valori, 0, UltimoMezzo, y, sale);
      int i = Math.Min((int)t, UltimoMezzo - 1);
      double v = Fra(Vale(i), Vale(i + 1), t - i);
      return sotto ? -v : v;
   }

   //Il contrario vuole valori che vanno in un verso solo: dove la curva torna indietro la si tiene ferma
   private float[] Ordinati()
   {
      float[] valori = [.. _valori];
      if (_mezzi)
      {
         const int Uno = 15360;
         bool sale = valori[0] < valori[Uno];
         Stendi(0, UltimoMezzo, valori[0], sale);
         Stendi(Mezzi, Mezzi + UltimoMezzo, valori[0], !sale);
      }
      else
      {
         Stendi(0, valori.Length - 1, valori[0], valori[0] < valori[^1]);
      }

      return valori;

      void Stendi(int da, int a, float prima, bool sale)
      {
         for (int i = da; i <= a; i++)
         {
            if (sale ? valori[i] > prima : valori[i] < prima)
            {
               prima = valori[i];
            }

            valori[i] = prima;
         }
      }
   }

   //Il posto fra due punti che dà quell'uscita; i tratti piatti ai due capi non contano
   private static double Cerca(float[] valori, int da, int a, double y, bool sale)
   {
      int primo = da, ultimo = a;
      while (ultimo > primo && valori[ultimo - 1] == valori[a])
      {
         ultimo--;
      }

      while (primo < ultimo && valori[primo + 1] == valori[da])
      {
         primo++;
      }

      if (sale ? !(y > valori[primo]) : !(y < valori[primo]))
      {
         return primo - da;
      }

      if (sale ? y >= valori[ultimo] : y <= valori[ultimo])
      {
         return ultimo - da;
      }

      int basso = primo, alto = ultimo;
      while (alto - basso > 1)
      {
         int mezzo = (basso + alto) / 2;
         if (sale ? valori[mezzo] < y : valori[mezzo] > y)
         {
            basso = mezzo;
         }
         else
         {
            alto = mezzo;
         }
      }

      double largo = valori[alto] - (double)valori[basso];
      return basso - da + (largo == 0 ? 0 : (y - valori[basso]) / largo);
   }

   private static double Fra(double da, double a, double t) => da + ((a - da) * t);

   private static double Vale(int i) => (double)BitConverter.UInt16BitsToHalf((ushort)i);

   //Il numero a 16 bit più grande che non supera quello
   private static int Sotto(double v)
   {
      int i = BitConverter.HalfToUInt16Bits((Half)v);
      return i > 0 && Vale(i) > v ? i - 1 : i;
   }
}

/// <summary>Una <see cref="CurvaPunti"/> per canale</summary>
public sealed class OperazionePunti(CurvaPunti[] canali, bool contraria = false) : OperazioneColore
{
   public override bool PerCanale => true;

   public override Colore Applica(Colore c) => new(Uno(0, c.R), Uno(1, c.G), Uno(2, c.B));

   private double Uno(int i, double v) => contraria ? canali[i].Indietro(v) : canali[i].Avanti(v);

   public override OperazioneColore Inversa() => new OperazionePunti(canali, !contraria);
}

/// <summary>Una griglia di colori</summary>
/// <param name="tetraedri">Fra i nodi si sta nel tetraedro che contiene il colore; altrimenti contano tutti gli otto intorno</param>
public sealed class OperazioneGriglia(int lato, float[] nodi, bool tetraedri, bool contraria = false) : OperazioneColore
{
   private const int Giri = 60;

   private readonly ContenutoTabella _tabella = new(lato, nodi, null);

   //Da dove parte la ricerca del contrario
   private readonly Lazy<Partenze> _partenze = new(() => new(lato, nodi));

   public override Colore Applica(Colore c) => contraria ? Cerca(c) : tetraedri ? Tetraedro(_tabella, c) : Otto(c);

   private static Colore Tetraedro(ContenutoTabella tabella, Colore c)
   {
      (double r, double g, double b) = tabella.Nodo(c.R, c.G, c.B);
      return new(r, g, b);
   }

   private Colore Otto(Colore c)
   {
      Span<double> t = [Posto(c.R), Posto(c.G), Posto(c.B)];
      Span<int> i = stackalloc int[3];
      for (int k = 0; k < 3; k++)
      {
         i[k] = Math.Min((int)t[k], lato - 2);
         t[k] -= i[k];
      }

      double r = 0, g = 0, b = 0;
      for (int k = 0; k < 8; k++)
      {
         int dr = k >> 2, dg = (k >> 1) & 1, db = k & 1, posto = ((((((i[0] + dr) * lato) + i[1] + dg) * lato) + i[2]) + db) * 3;
         double peso = (dr == 1 ? t[0] : 1 - t[0]) * (dg == 1 ? t[1] : 1 - t[1]) * (db == 1 ? t[2] : 1 - t[2]);
         r += peso * nodi[posto];
         g += peso * nodi[posto + 1];
         b += peso * nodi[posto + 2];
      }

      return new(r, g, b);
   }

   private double Posto(double v) => (v > 0 ? Math.Min(v, 1) : 0) * (lato - 1);

   //Il colore che la griglia porta su quello: dal nodo più vicino ci si avvicina a passi, ognuno con la pendenza della griglia in quel punto. Se nessuno ci arriva resta il più vicino
   private Colore Cerca(Colore voluto)
   {
      Colore qui = _partenze.Value.Vicina(voluto);
      double errore = Lontano(Diritta(qui), voluto);
      double passo = 0.5 / (lato - 1), freno = 1e-6;
      for (int giro = 0; giro < Giri && errore > 1e-14; giro++)
      {
         Colore c = Diritta(qui), r = Pendenza(new(1, 0, 0)), g = Pendenza(new(0, 1, 0)), b = Pendenza(new(0, 0, 1)), manca = new(voluto.R - c.R, voluto.G - c.G, voluto.B - c.B);
         Colore verso = Risolto(Per(r, r) + freno, Per(g, g) + freno, Per(b, b) + freno, Per(r, g), Per(r, b), Per(g, b), new(Per(r, manca), Per(g, manca), Per(b, manca)));
         Colore prova = new(Math.Clamp(qui.R + verso.R, 0, 1), Math.Clamp(qui.G + verso.G, 0, 1), Math.Clamp(qui.B + verso.B, 0, 1));
         double nuovo = Lontano(Diritta(prova), voluto);
         if (nuovo < errore)
         {
            //Fuori dalla griglia non ci si arriva: quando non ci si avvicina più, basta
            giro = errore - nuovo < errore * 1e-6 ? Giri : giro;
            (qui, errore, freno) = (prova, nuovo, Math.Max(freno / 4, 1e-9));
         }
         else if ((freno *= 8) > 1e6)
         {
            break;
         }

         Colore Pendenza(Colore dove)
         {
            Colore da = Diritta(new(qui.R - (dove.R * passo), qui.G - (dove.G * passo), qui.B - (dove.B * passo))), a = Diritta(new(qui.R + (dove.R * passo), qui.G + (dove.G * passo), qui.B + (dove.B * passo)));
            return new((a.R - da.R) / (2 * passo), (a.G - da.G) / (2 * passo), (a.B - da.B) / (2 * passo));
         }
      }

      return qui;

      static double Per(Colore a, Colore b) => (a.R * b.R) + (a.G * b.G) + (a.B * b.B);

      //Tre equazioni con una matrice simmetrica
      static Colore Risolto(double rr, double gg, double bb, double rg, double rb, double gb, Colore t)
      {
         double a = (gg * bb) - (gb * gb), b = (rb * gb) - (rg * bb), c = (rg * gb) - (rb * gg), d = (rr * bb) - (rb * rb), e = (rg * rb) - (rr * gb), f = (rr * gg) - (rg * rg), tutto = (rr * a) + (rg * b) + (rb * c);
         return new(((a * t.R) + (b * t.G) + (c * t.B)) / tutto, ((b * t.R) + (d * t.G) + (e * t.B)) / tutto, ((c * t.R) + (e * t.G) + (f * t.B)) / tutto);
      }
   }

   private Colore Diritta(Colore c) => tetraedri ? Tetraedro(_tabella, c) : Otto(c);

   public override OperazioneColore Inversa() => new OperazioneGriglia(lato, nodi, tetraedri, !contraria);

   private static double Lontano(Colore a, Colore b) => ((a.R - b.R) * (a.R - b.R)) + ((a.G - b.G) * (a.G - b.G)) + ((a.B - b.B) * (a.B - b.B));

   //Per ogni posto fra le uscite della griglia, l'ingresso che dà quella più vicina: guardarle tutte ogni volta sarebbe troppo lento
   private sealed class Partenze
   {
      private const int Radi = 17, Posti = 32;

      private readonly Colore[] _vicine = new Colore[Posti * Posti * Posti];
      private readonly Colore _basso, _largo;

      public Partenze(int lato, float[] nodi)
      {
         ContenutoTabella tabella = new(lato, nodi, null);
         (Colore Ingresso, Colore Uscita)[] radi = [.. Enumerable.Range(0, Radi * Radi * Radi).Select(i => new Colore(i / (Radi * Radi) / (Radi - 1.0), i / Radi % Radi / (Radi - 1.0), i % Radi / (Radi - 1.0))).Select(c => (c, Tetraedro(tabella, c)))];
         _basso = new(radi.Min(r => r.Uscita.R), radi.Min(r => r.Uscita.G), radi.Min(r => r.Uscita.B));
         _largo = new(Math.Max(1e-9, radi.Max(r => r.Uscita.R) - _basso.R), Math.Max(1e-9, radi.Max(r => r.Uscita.G) - _basso.G), Math.Max(1e-9, radi.Max(r => r.Uscita.B) - _basso.B));
         _ = Parallel.For(0, _vicine.Length, i =>
         {
            Colore voluto = new(_basso.R + (_largo.R * Mezzo(i / (Posti * Posti))), _basso.G + (_largo.G * Mezzo(i / Posti % Posti)), _basso.B + (_largo.B * Mezzo(i % Posti)));
            double errore = double.MaxValue;
            foreach ((Colore ingresso, Colore uscita) in radi)
            {
               if (Lontano(uscita, voluto) is double d && d < errore)
               {
                  (_vicine[i], errore) = (ingresso, d);
               }
            }
         });

         static double Mezzo(int posto) => (posto + 0.5) / Posti;
      }

      public Colore Vicina(Colore c)
      {
         return _vicine[(((Posto(c.R, _basso.R, _largo.R) * Posti) + Posto(c.G, _basso.G, _largo.G)) * Posti) + Posto(c.B, _basso.B, _largo.B)];

         static int Posto(double v, double basso, double largo) => (int)Math.Clamp((v - basso) / largo * Posti, 0, Posti - 1);
      }
   }
}
