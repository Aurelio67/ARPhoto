namespace ARPhoto.Modello.Ocio;

/// <summary>
/// La trasformazione d'uscita di ACES 2: porta la luce della scena in quella che uno schermo sa mostrare. Un colore diventa luminosità, croma e tinta (un modello di come vede l'occhio), la luminosità passa per una curva,
/// la croma si riduce insieme a lei e quello che resta fuori dai colori dello schermo rientra verso il grigio. I conti e i numeri sono quelli pubblicati con la norma
/// </summary>
public sealed class UscitaAces : OperazioneColore
{
   private const double Giro = 360, Riferimento = 100;

   private readonly Tabelle _t;
   private readonly bool _contraria;

   private UscitaAces(Tabelle tabelle, bool contraria) => (_t, _contraria) = (tabelle, contraria);

   /// <param name="numeri">La luce massima dello schermo in nit, poi i posti (x e y) di rosso, verde, blu e bianco</param>
   public UscitaAces(double[] numeri) : this(numeri.Length == 9 && numeri[0] is >= 1 and <= 10000 ? new(numeri) : throw new InvalidDataException("L'uscita ACES non ha i numeri che dovrebbe"), contraria: false)
   {
   }

   public override OperazioneColore Inversa() => new UscitaAces(_t, !_contraria);

   public override Colore Applica(Colore c) => _contraria ? Indietro(c) : Avanti(c);

   private Colore Avanti(Colore c)
   {
      Tabelle t = _t;
      Colore a = t.Entrata.InAab(c);
      (double J, double M, double h) = Occhio.DaAabInJMh(a);
      double portata = t.Portata(h), coseno = Math.Cos(h * Math.PI / 180), seno = Math.Sin(h * Math.PI / 180), norma = t.Norma(coseno, seno);
      double tono = Math.CopySign(t.Entrata.DaLuce(t.Curva(t.Entrata.LuceDiA(a.R))), a.R);
      (J, M) = t.Rientrato(tono, t.Smorzata(J, M, tono, norma, portata), h, portata, contraria: false);
      return t.Uscita.DaAab(new(t.Uscita.InA(J), M * coseno, M * seno));
   }

   private Colore Indietro(Colore c)
   {
      Tabelle t = _t;
      (double J, double M, double h) = t.Uscita.InJMh(c);
      double portata = t.Portata(h), coseno = Math.Cos(h * Math.PI / 180), seno = Math.Sin(h * Math.PI / 180), norma = t.Norma(coseno, seno);
      (double tono, M) = t.Rientrato(J, M, h, portata, contraria: true);
      J = Math.CopySign(t.Entrata.DaLuce(t.CurvaIndietro(t.Entrata.LuceDiA(t.Entrata.InA(Math.Abs(tono))))), tono);
      M = t.Riaccesa(J, M, tono, norma, portata);
      return t.Entrata.DaAab(new(t.Entrata.InA(J), M * coseno, M * seno));
   }

   /// <summary>I colori di uno spazio come li vede l'occhio: luminosità J, croma M e tinta h in gradi</summary>
   private sealed class Occhio
   {
      private const double Compenso = 27.13, Scala = 400, PotenzaCono = 0.42, Penombra = 0.59, Attorno = 0.9;

      private readonly double[] _inConi, _daConi, _inAab, _daAab;
      private readonly double _luce, _pieno;

      public static double Gamma { get; } = Penombra * (1.48 + Math.Sqrt(20 / Riferimento));

      public Occhio(double[] primari)
      {
         double[] coni = OperazioneMatrice.Inversa(InXyz([0.8336, 0.1735, 2.3854, -1.4659, 0.087, -0.125, 0.333, 0.333])), xyz = InXyz(primari);
         Colore bianco = new OperazioneMatrice(xyz).Applica(new(Riferimento, Riferimento, Riferimento)), conoBianco = new OperazioneMatrice(coni).Applica(bianco);
         const double K = 1.0 / ((5 * 100) + 1), K4 = K * K * K * K;
         double adattata = (0.2 * K4 * 500) + (0.1 * Math.Pow(1 - K4, 2) * Math.Pow(500, 1 / 3.0));
         _luce = adattata / Riferimento;
         double[] peso = [_luce * bianco.G / conoBianco.R, _luce * bianco.G / conoBianco.G, _luce * bianco.G / conoBianco.B];
         Colore pieno = new(Cono(peso[0] * conoBianco.R), Cono(peso[1] * conoBianco.G), Cono(peso[2] * conoBianco.B));
         double[] aab = [.. new[] { 2, 1, 1 / 20.0, 1, -12 / 11.0, 1 / 11.0, 1 / 9.0, 1 / 9.0, -2 / 9.0 }.Select(v => v * Scala)];
         double tutto = (aab[0] * pieno.R) + (aab[1] * pieno.G) + (aab[2] * pieno.B);
         _pieno = Cono(adattata);
         double[] verso = OperazioneMatrice.Prodotto(coni, xyz);
         _inConi = [.. verso.Select((v, i) => v * Riferimento * peso[i / 3])];
         _daConi = OperazioneMatrice.Inversa(_inConi);
         _inAab = [.. aab.Select((v, i) => i < 3 ? v / tutto : v * 43 * Attorno)];
         _daAab = OperazioneMatrice.Inversa(_inAab);
      }

      private static double[] InXyz(double[] p)
      {
         double[] m = [p[0] / p[1], p[2] / p[3], p[4] / p[5], 1, 1, 1, (1 - p[0] - p[1]) / p[1], (1 - p[2] - p[3]) / p[3], (1 - p[4] - p[5]) / p[5]];
         Colore quanto = new OperazioneMatrice(OperazioneMatrice.Inversa(m)).Applica(new(p[6] / p[7], 1, (1 - p[6] - p[7]) / p[7]));
         return [m[0] * quanto.R, m[1] * quanto.G, m[2] * quanto.B, m[3] * quanto.R, m[4] * quanto.G, m[5] * quanto.B, m[6] * quanto.R, m[7] * quanto.G, m[8] * quanto.B];
      }

      private static double Cono(double v)
      {
         double f = Math.Pow(Math.Abs(v), PotenzaCono);
         return Math.CopySign(f / (Compenso + f), v);
      }

      private static double DaCono(double v)
      {
         double a = Math.Min(Math.Abs(v), 0.99);
         return Math.CopySign(Math.Pow(Compenso * a / (1 - a), 1 / PotenzaCono), v);
      }

      private static Colore Per(double[] m, Colore c) => new((m[0] * c.R) + (m[1] * c.G) + (m[2] * c.B), (m[3] * c.R) + (m[4] * c.G) + (m[5] * c.B), (m[6] * c.R) + (m[7] * c.G) + (m[8] * c.B));

      public Colore InAab(Colore c)
      {
         c = Per(_inConi, c);
         return Per(_inAab, new(Cono(c.R), Cono(c.G), Cono(c.B)));
      }

      public Colore DaAab(Colore c)
      {
         c = Per(_daAab, c);
         return Per(_daConi, new(DaCono(c.R), DaCono(c.G), DaCono(c.B)));
      }

      public static (double J, double M, double H) DaAabInJMh(Colore aab)
      {
         if (!(aab.R > 0))
         {
            return default;
         }

         double h = Math.Atan2(aab.B, aab.G) * 180 / Math.PI;
         return (100 * Math.Pow(aab.R, Gamma), Math.Sqrt((aab.G * aab.G) + (aab.B * aab.B)), h < 0 ? h + Giro : h);
      }

      public (double J, double M, double H) InJMh(Colore rgb) => DaAabInJMh(InAab(rgb));

      public Colore DaJMh(double j, double m, double h) => DaAab(new(InA(j), m * Math.Cos(h * Math.PI / 180), m * Math.Sin(h * Math.PI / 180)));

      public double InA(double j) => Math.Pow(j / 100, 1 / Gamma);

      public double LuceDiA(double a) => DaCono(_pieno * a) / _luce;

      public double DaLuce(double y) => 100 * Math.Pow(Cono(y * _luce) / _pieno, Gamma);
   }

   /// <summary>Tutto quello che dipende solo dallo schermo, e si prepara una volta</summary>
   private sealed class Tabelle
   {
      private const int Passi = 360, Prima = 1, Ultima = Passi, Tutti = Passi + 3, Angoli = 6;
      private const double Morbidi = 0.12, MorbidaCroma = 0.27, FondiCuspide = 1.3, FondiFuoco = 0.3, SogliaRientro = 0.75;

      private readonly double _massima, _gammaInversa, _t1 = 0.04, _g = 1.15, _s2, _m2, _limiteIndietro;
      private readonly double _saturazione, _sogliaSaturazione, _compressione, _scalaCroma;
      private readonly double _mezza, _fuoco, _gammaSotto;
      private readonly double[] _portata = new double[Tutti], _tinte = new double[Tutti], _cuspideJ = new double[Tutti], _cuspideM = new double[Tutti], _gammaSopra = new double[Tutti];
      private readonly int _cercaDa, _cercaA = 1;

      public Occhio Entrata { get; } = new([0.7347, 0.2653, 0, 1, 0.0001, -0.077, 0.32168, 0.33767]);

      public Occhio Uscita { get; }

      public Tabelle(double[] numeri)
      {
         double nit = numeri[0], logaritmo = Math.Log10(nit / Riferimento);
         Uscita = new(numeri[1..]);
         Occhio limite = new([0.713, 0.293, 0.165, 0.83, 0.128, 0.044, 0.32168, 0.33767]);

         //La curva dei toni
         double tetto = 128 + ((896 - 128) * (Math.Log(nit / 100) / Math.Log(100))), m0 = nit / 100, m1 = 0.5 * (m0 + Math.Sqrt(m0 * (m0 + (4 * _t1))));
         double u = Math.Pow(tetto / m1 / ((tetto / m1) + 1), _g), m = m1 / u, ct = 10.013 / 100 * (1 + (Math.Log2(nit / 100) * 0.14));
         double grigio = 0.5 * (ct + Math.Sqrt(ct * (ct + (4 * _t1)))), potenza = Math.Pow(grigio / m, 1 / _g), w2 = 0.18 / -(m1 * potenza / (potenza - 1));
         _s2 = w2 * m1 * Riferimento;
         double u2 = Math.Pow(tetto / m1 / ((tetto / m1) + w2), _g);
         _m2 = m1 / u2;
         _limiteIndietro = nit / (u2 * 100);

         _massima = Entrata.DaLuce(nit);
         _gammaInversa = 1 / Occhio.Gamma;
         _compressione = 2.4 + (2.4 * 3.3 * logaritmo);
         _saturazione = Math.Max(0.2, 1.3 - (1.3 * 0.69 * logaritmo));
         _sogliaSaturazione = 0.5 / nit;
         _scalaCroma = Math.Pow(0.03379 * nit, 0.30596) - 0.45135;
         _mezza = Entrata.DaLuce(ct * Riferimento);
         _fuoco = 1.35 + (1.35 * 1.75 * logaritmo);
         _gammaSotto = 1 / (1.14 + (0.07 * logaritmo));

         PreparaPortata(limite);
         PreparaCuspidi(limite, nit, 8 * tetto);
         for (int i = Prima; i <= Ultima; i++)
         {
            int scarto = i - (Prima + (int)_tinte[i]);
            (_cercaDa, _cercaA) = (Math.Min(_cercaDa, scarto), Math.Max(_cercaA, scarto + 1));
         }

         _ = Parallel.For(Prima, Ultima + 1, i => _gammaSopra[i] = 1 / GammaSopra(i, nit / Riferimento));
         Richiudi(_gammaSopra, 0);
      }

      //I posti prima del primo e dopo l'ultimo ripetono l'altro capo del giro
      private static void Richiudi(double[] v, double giro) => (v[0], v[Ultima + 1], v[Ultima + 2]) = (v[Ultima] - giro, v[Prima] + giro, v[Prima + 1] + giro);

      #region Preparazione

      //La croma più alta che lo spazio di lavoro arriva a dare alla luminosità massima, per ogni grado di tinta
      private void PreparaPortata(Occhio limite)
      {
         const double Passo = 50, Tetto = 1300;
         _ = Parallel.For(0, Passi, i =>
         {
            double basso = 0, alto = Passo;
            while (alto < Tetto && !Fuori(alto))
            {
               (basso, alto) = (alto, alto + Passo);
            }

            while (alto - basso > 1e-2)
            {
               double mezzo = (alto + basso) / 2;
               (basso, alto) = Fuori(mezzo) ? (basso, mezzo) : (mezzo, alto);
            }

            _portata[Prima + i] = alto;

            bool Fuori(double croma) => limite.DaJMh(_massima, croma, i).Basso < 0;
         });
         Richiudi(_portata, 0);
      }

      private static Colore Angolo(int i) => new((i + 1) % Angoli < 3 ? 1 : 0, (i + 5) % Angoli < 3 ? 1 : 0, (i + 3) % Angoli < 3 ? 1 : 0);

      private void PreparaCuspidi(Occhio limite, double nit, double massimo)
      {
         double a = limite.InA(_massima);
         double[] lontane = [.. Enumerable.Range(0, Angoli).Select(i =>
         {
            double basso = 0, alto = massimo;
            while (alto - basso > 1e-3)
            {
               double mezzo = (basso + alto) / 2;
               (basso, alto) = limite.InAab(Angolo(i).Per(mezzo)).R < a ? (mezzo, alto) : (basso, mezzo);
            }

            return limite.InJMh(Angolo(i).Per(alto)).H;
         })];

         //Gli angoli dello schermo in ordine di tinta, con il primo ripetuto in fondo e l'ultimo davanti
         (Colore Rgb, double J, double M, double H)[] angoli = [.. Enumerable.Range(0, Angoli).Select(i =>
         {
            Colore c = Angolo(i).Per(nit / Riferimento);
            (double j, double m, double h) = Uscita.InJMh(c);
            return (c, j, m, h);
         })];
         int primo = Array.FindIndex(angoli, x => x.H == angoli.Min(y => y.H));
         angoli = [.. Enumerable.Range(-1, Angoli + 2).Select(i => angoli[(i + primo + Angoli) % Angoli])];
         angoli[0].H -= Giro;
         angoli[^1].H += Giro;

         PreparaTinte([.. lontane.Concat(angoli[1..^1].Select(x => x.H)).Distinct().Order()]);
         for (int i = Prima; i <= Ultima; i++)
         {
            (_cuspideJ[i], double croma) = Cuspide(_tinte[i], angoli);
            _cuspideM[i] = croma * (1 + (MorbidaCroma * Morbidi));
         }

         Richiudi(_cuspideJ, 0);
         Richiudi(_cuspideM, 0);
      }

      //360 tinte a passi quasi uguali, che passano di preciso per gli angoli
      private void PreparaTinte(double[] angoli)
      {
         int[] fino = new int[angoli.Length];
         int minimo = angoli[0] == 0 ? 0 : 1, ultimo = -1;
         for (int i = 0; i < angoli.Length; i++)
         {
            int posto = Math.Min(Math.Max((int)Math.Round(angoli[i], MidpointRounding.AwayFromZero), minimo), Passi - 1);
            if (posto == ultimo)
            {
               if (i > 1 && fino[i - 2] != fino[i - 1] - 1)
               {
                  fino[i - 1]--;
               }
               else
               {
                  posto++;
               }
            }

            fino[i] = Math.Min(posto, Passi - 1);
            ultimo = minimo = posto;
         }

         int fatti = 0;
         for (int i = 0; i <= angoli.Length; i++)
         {
            double da = i == 0 ? 0 : angoli[i - 1], a = i < angoli.Length ? angoli[i] : Giro;
            int quanti = (i < angoli.Length ? fino[i] : Passi) - fatti;
            for (int k = 0; k < quanti; k++)
            {
               _tinte[Prima + fatti + k] = da + (k * ((a - da) / quanti));
            }

            fatti += quanti;
         }

         Richiudi(_tinte, Giro);
      }

      //Il colore più acceso dello schermo con quella tinta: sta su uno spigolo del cubo
      private (double J, double M) Cuspide(double tinta, (Colore Rgb, double J, double M, double H)[] angoli)
      {
         int sopra = Math.Max(1, Array.FindIndex(angoli, 1, x => x.H > tinta));
         (Colore Rgb, double J, double M, double H) da = angoli[sopra - 1], a = angoli[sopra];
         if (da.H == tinta)
         {
            return (da.J, da.M);
         }

         double basso = 0, alto = 1;
         while (alto - basso > 1e-7)
         {
            double mezzo = (basso + alto) / 2, h = Su(mezzo).H;
            bool oltre = h < da.H || (h < a.H && h > tinta);
            (basso, alto) = oltre ? (basso, mezzo) : (mezzo, alto);
         }

         (double j, double m, _) = Su((basso + alto) / 2);
         return (j, m);

         (double J, double M, double H) Su(double t) => Uscita.InJMh(new(Fra(da.Rgb.R, a.Rgb.R, t), Fra(da.Rgb.G, a.Rgb.G, t), Fra(da.Rgb.B, a.Rgb.B, t)));
      }

      //Quanto è curvo il bordo dei colori dello schermo sopra la cuspide: il valore più basso che lo tiene fuori in cinque punti
      private double GammaSopra(int i, double limite)
      {
         double j = _cuspideJ[i], m = _cuspideM[i], h = _tinte[i], soglia = Fra(j, _massima, FondiFuoco), fuoco = Fuoco(j);
         (double Da, double Pendenza, double Cuspide)[] prove = [.. new[] { 0.01, 0.1, 0.5, 0.8, 0.99 }.Select(t =>
         {
            double prova = Fra(j, _massima, t), guadagno = Guadagno(prova, soglia), da = Asse(prova, m, fuoco, guadagno);
            return (da, Pendenza(da, fuoco, guadagno), Asse(j, m, fuoco, guadagno));
         })];

         double basso = 0, alto = 0.4;
         bool trovato = false;
         while (!trovato && alto < 5)
         {
            trovato = Basta(alto);
            (basso, alto) = trovato ? (basso, alto) : (alto, alto + 0.4);
         }

         while (alto - basso > 1e-5)
         {
            double mezzo = (alto + basso) / 2;
            (basso, alto) = Basta(mezzo) ? (basso, mezzo) : (mezzo, alto);
         }

         return alto;

         bool Basta(double gamma) => prove.All(p =>
         {
            double croma = Bordo(j, m, 1 / gamma, p.Da, p.Pendenza, p.Cuspide);
            return Uscita.DaJMh(p.Da + (p.Pendenza * croma), croma, h).Alto > limite;
         });
      }

      #endregion

      private static double Fra(double da, double a, double t) => da + ((a - da) * t);

      #region Toni e croma

      public double Curva(double y)
      {
         double f = _m2 * Math.Pow(y / (y + _s2), _g);
         return Math.Max(0, f * f / (f + _t1)) * 100;
      }

      public double CurvaIndietro(double y)
      {
         double z = Math.Clamp(y / Riferimento, 0, _limiteIndietro), f = (z + Math.Sqrt(z * ((4 * _t1) + z))) / 2;
         return _s2 / (Math.Pow(_m2 / f, 1 / _g) - 1);
      }

      public double Portata(double tinta)
      {
         int i = Math.Clamp((int)tinta, 0, Passi - 1);
         return Fra(_portata[Prima + i], _portata[Prima + i + 1], tinta - i);
      }

      public double Norma(double c, double s) => ((11.34072 * c) + (16.46899 * ((2 * c * c) - 1)) + (7.8838 * ((4 * c * c * c) - (3 * c)))
         + (14.66441 * s) - (6.37224 * 2 * c * s) + (9.19364 * ((3 * s) - (4 * s * s * s))) + 77.12896) * _scalaCroma;

      private static double Piede(double x, double limite, double k1, double k2, bool contraria)
      {
         if (x > limite)
         {
            return x;
         }

         k2 = Math.Max(k2, 0.001);
         k1 = Math.Sqrt((k1 * k1) + (k2 * k2));
         double k3 = (limite + k1) / (limite + k2), b = (k3 * x) - k1;
         return contraria ? ((x * x) + (k1 * x)) / (k3 * (x + k2)) : 0.5 * (b + Math.Sqrt((b * b) + (4 * k2 * k3 * x)));
      }

      //La croma scende insieme alla luminosità, più nei toni scuri e meno vicino al bordo dello spazio di lavoro
      public double Smorzata(double j, double m, double tono, double norma, double portata)
      {
         if (m == 0)
         {
            return 0;
         }

         double n = tono / _massima, s = Math.Max(0, 1 - n), limite = Math.Pow(n, _gammaInversa) * portata / norma;
         m = m * Math.Pow(tono / j, _gammaInversa) / norma;
         m = limite - Piede(limite - m, limite - 0.001, s * _saturazione, Math.Sqrt((n * n) + _sogliaSaturazione), contraria: false);
         return Piede(m, limite, n * _compressione, s, contraria: false) * norma;
      }

      public double Riaccesa(double j, double m, double tono, double norma, double portata)
      {
         if (m == 0)
         {
            return 0;
         }

         double n = tono / _massima, s = Math.Max(0, 1 - n), limite = Math.Pow(n, _gammaInversa) * portata / norma;
         m = Piede(m / norma, limite, n * _compressione, s, contraria: true);
         m = limite - Piede(limite - m, limite - 0.001, s * _saturazione, Math.Sqrt((n * n) + _sogliaSaturazione), contraria: true);
         return m * norma * Math.Pow(tono / j, -_gammaInversa);
      }

      #endregion

      #region Rientro nei colori dello schermo

      private double Fuoco(double cuspide) => Fra(cuspide, _mezza, Math.Min(1, FondiCuspide - (cuspide / _massima)));

      private double Guadagno(double j, double soglia)
      {
         double g = _massima * _fuoco;
         if (j > soglia)
         {
            double piu = Math.Log10((_massima - soglia) / Math.Max(0.0001, _massima - j));
            g *= (piu * piu) + 1;
         }

         return g;
      }

      //Dove la retta che passa per il colore e va verso il punto di fuoco incontra l'asse dei grigi
      private double Asse(double j, double m, double fuoco, double guadagno)
      {
         double s = m / guadagno, a = s / fuoco;
         if (j < fuoco)
         {
            double b = 1 - s;
            return 2 * j / (b + Math.Sqrt((b * b) + (4 * a * j)));
         }

         double d = -(1 + s + (_massima * a)), c = (_massima * s) + j;
         return -2 * c / (d - Math.Sqrt((d * d) - (4 * a * c)));
      }

      private double Pendenza(double asse, double fuoco, double guadagno) => (asse < fuoco ? asse : _massima - asse) * (asse - fuoco) / (fuoco * guadagno);

      private static double Incontro(double asse, double pendenza, double gammaInversa, double j, double m, double riferimento) => riferimento * Math.Pow(asse / riferimento, gammaInversa) * m / (j - (pendenza * m));

      //La croma del bordo lungo quella retta: il più vicino fra il bordo sotto la cuspide e quello sopra, raccordati
      private double Bordo(double j, double m, double gammaSopra, double asse, double pendenza, double asseCuspide)
      {
         double sotto = Incontro(asse, pendenza, _gammaSotto, j, m, asseCuspide), sopra = Incontro(_massima - asse, -pendenza, gammaSopra, _massima - j, m, _massima - asseCuspide);
         double s = Morbidi * m, h = Math.Max(s - Math.Abs(sotto - sopra), 0) / s;
         return Math.Min(sotto, sopra) - (h * h * h * s / 6);
      }

      public (double J, double M) Rientrato(double j, double m, double h, double portata, bool contraria)
      {
         if (!(j > 0))
         {
            return (0, 0);
         }

         //I grigi non rientrano; al massimo della luce i conti non avrebbero più senso
         if (!(m > 1e-7) || j >= _massima - 1e-9)
         {
            return (j, 0);
         }

         int i = Prima + Math.Clamp((int)h, 0, Passi - 1), basso = Math.Max(0, i + _cercaDa), alto = Math.Min(Ultima + 1, i + _cercaA);
         while (basso + 1 < alto)
         {
            (basso, alto) = h > _tinte[i] ? (i, alto) : (basso, i);
            i = (basso + alto) / 2;
         }

         alto = Math.Max(1, alto);
         double t = (h - _tinte[alto - 1]) / (_tinte[alto] - _tinte[alto - 1]);
         double cj = Fra(_cuspideJ[alto - 1], _cuspideJ[alto], t), cm = Fra(_cuspideM[alto - 1], _cuspideM[alto], t), gamma = Fra(_gammaSopra[alto - 1], _gammaSopra[alto], t);
         double fuoco = Fuoco(cj), soglia = Fra(cj, _massima, FondiFuoco), vera = j;
         if (contraria && j > soglia)
         {
            vera = Uno(j).J;
         }

         return Uno(vera);

         (double J, double M) Uno(double riferita)
         {
            double guadagno = Guadagno(riferita, soglia), asse = Asse(j, m, fuoco, guadagno), pendenza = Pendenza(asse, fuoco, guadagno), bordo = Bordo(cj, cm, gamma, asse, pendenza, Asse(cj, cm, fuoco, guadagno));
            if (bordo <= 0)
            {
               return (j, 0);
            }

            double lontano = Incontro(asse, pendenza, _gammaInversa, _massima, portata, _massima), nuova = Verso(m, bordo, lontano, contraria);
            return (asse + (nuova * pendenza), nuova);
         }
      }

      private static double Verso(double m, double bordo, double lontano, bool contraria)
      {
         double parte = Math.Max(bordo / lontano, SogliaRientro), soglia = parte * bordo;
         if (m <= soglia || parte >= 1)
         {
            return m;
         }

         double tutto = lontano - soglia, scala = tutto / ((tutto / (bordo - soglia)) - 1), n = (m - soglia) / scala;
         return soglia + (!contraria ? scala * n / (1 + n) : n >= 1 ? scala : scala * -(n / (n - 1)));
      }

      #endregion
   }
}
