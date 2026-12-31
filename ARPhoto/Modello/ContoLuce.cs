namespace ARPhoto.Modello;

/// <summary>
/// I conti di <see cref="LuceImmagine"/> per un tono. La luce, da 0 a 1, si misura in stop con una curva (<see cref="InStop"/>) che vicino al bianco si allunga e nelle ombre si stringe: lì ogni valore è uno
/// spostamento. L'ordine è sempre lo stesso: luci e ombre, bianchi in su, esposizione, bianchi in giù, neri, contrasto. I numeri sono presi da fotografie vere
/// </summary>
internal sealed class ContoLuce(LuceImmagine valori, ScenaLuce scena)
{
   private const int Passi = 4000;
   private const double PrimoTono = 0.003;

   //Quanto la scala degli stop si scosta, da un nodo al successivo, da una scala che raddoppia
   private static readonly double[] _nodi = [0.003, 0.01, 0.02, 0.035, 0.05, 0.07, 0.1, 0.14, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8, 0.9, 1];
   private static readonly double[] _scarti = [-0.1234, -0.0172, 0.039, 0.0224, -0.0087, -0.1216, -0.1968, -0.2827, -0.3343, -0.2203, -0.1694, -0.0991, -0.0026, 0.1204, 0.2536, 0.6716];
   private static readonly double _primaLuce = InLuce(PrimoTono);
   private static readonly double[] _scala = Scala();

   /// <summary>Gli stop del bianco</summary>
   public static double Bianco => _scala[^1];

   /// <summary>Sotto questi stop è nero</summary>
   public const double Nero = -12;

   #region La scala

   /// <summary>Da un tono, com'è scritto nell'immagine, alla sua luce</summary>
   public static double InLuce(double tono) => tono <= 0.04045 ? tono / 12.92 : Math.Pow((tono + 0.055) / 1.055, 2.4);

   /// <summary>Da una luce al tono da scrivere</summary>
   public static double InTono(double luce) => luce <= 0.0031308 ? 12.92 * luce : (1.055 * Math.Pow(luce, 1 / 2.4)) - 0.055;

   /// <summary>Quanti stop è una luce</summary>
   public static double InStop(double luce)
   {
      if (luce < _primaLuce)
      {
         return _scala[0] + Math.Log2(Math.Max(luce, 1e-7) / _primaLuce);
      }

      double posto = Math.Min((InTono(luce) - PrimoTono) / (1 - PrimoTono) * Passi, Passi);
      int i = Math.Clamp((int)posto, 0, Passi - 1);
      return _scala[i] + ((posto - i) * (_scala[i + 1] - _scala[i]));
   }

   /// <summary>La luce di quegli stop, fino al bianco</summary>
   public static double DaStop(double stop)
   {
      if (stop < _scala[0])
      {
         return _primaLuce * Math.Pow(2, stop - _scala[0]);
      }

      if (stop >= Bianco)
      {
         return 1;
      }

      int i = Array.BinarySearch(_scala, stop);
      i = i >= 0 ? Math.Min(i, Passi - 1) : ~i - 1;
      return InLuce(PrimoTono + ((i + ((stop - _scala[i]) / (_scala[i + 1] - _scala[i]))) / Passi * (1 - PrimoTono)));
   }

   //Una curva che passa per i nodi senza mai tornare indietro (Hermite, con le pendenze in media armonica)
   private static double[] Scala()
   {
      int n = _nodi.Length;
      double[] y = new double[n], pendenze = new double[n];
      double somma = 0;
      for (int i = 0; i < n; i++)
      {
         somma += i > 0 ? _scarti[i - 1] : 0;
         y[i] = Math.Log2(InLuce(_nodi[i])) + somma;
      }

      double[] h = [.. _nodi.Skip(1).Zip(_nodi, (a, b) => a - b)], d = [.. h.Select((passo, i) => (y[i + 1] - y[i]) / passo)];
      for (int i = 1; i < n - 1; i++)
      {
         double prima = (2 * h[i]) + h[i - 1], dopo = h[i] + (2 * h[i - 1]);
         pendenze[i] = d[i - 1] * d[i] <= 0 ? 0 : (prima + dopo) / ((prima / d[i - 1]) + (dopo / d[i]));
      }

      pendenze[0] = Estrema(h[0], h[1], d[0], d[1]);
      pendenze[^1] = Estrema(h[^1], h[^2], d[^1], d[^2]);
      double[] scala = new double[Passi + 1];
      for (int k = 0, i = 0; k <= Passi; k++)
      {
         double x = PrimoTono + (k * (1 - PrimoTono) / Passi);
         while (i < n - 2 && x > _nodi[i + 1])
         {
            i++;
         }

         double t = (x - _nodi[i]) / h[i], u = 1 - t;
         scala[k] = (y[i] * u * u * (1 + (2 * t))) + (y[i + 1] * t * t * (3 - (2 * t))) + (h[i] * t * u * ((pendenze[i] * u) - (pendenze[i + 1] * t)));
      }

      return scala;

      static double Estrema(double h0, double h1, double d0, double d1)
      {
         double p = (((2 * h0) + h1) * d0 / (h0 + h1)) - (h0 * d1 / (h0 + h1));
         return p * d0 <= 0 ? 0 : d0 * d1 <= 0 && Math.Abs(p) > 3 * Math.Abs(d0) ? 3 * d0 : p;
      }
   }

   #endregion

   #region I passaggi

   /// <summary>Fa qualcosa nel primo passaggio: luci, ombre, bianchi in su ed esposizione</summary>
   public bool ConPrima => valori.GuardaIVicini || valori.Bianchi > 0 || valori.Esposizione != 0;

   /// <summary>Fa qualcosa nel secondo: bianchi in giù e neri in su, che moltiplicano i tre canali per lo stesso numero</summary>
   public bool ConMezzo => valori.Bianchi < 0 || valori.Neri > 0;

   /// <summary>Fa qualcosa nell'ultimo: neri in giù e contrasto</summary>
   public bool ConFine => valori.Neri < 0 || valori.Contrasto != 0;

   /// <summary>Di quanti stop luci e ombre spostano un punto</summary>
   /// <param name="vicini">Gli stop dei punti intorno, senza i particolari</param>
   public double LuciEOmbre(double vicini)
   {
      if (!valori.GuardaIVicini)
      {
         return 0;
      }

      double h = valori.Luci / 100.0, s = valori.Ombre / 100.0;
      double luci = h * (0.079 + (scena.ForzaLuci * Gradino((vicini - scena.CentroLuci) / 0.493)));
      double ombre = s * ((0.04 * Gradino((-1.5 - vicini) / 0.7)) + (3.5 * Math.Tanh(scena.ForzaOmbre * 0.474 * Math.Log(1 + Math.Exp((scena.CentroOmbre - vicini) / 0.474)) / 3.5)));
      //Tirando da due parti insieme si frenano a vicenda
      return (luci + ombre) * (h * s < 0 ? 1 - (0.2 * Math.Min(Math.Abs(h), Math.Abs(s))) : 1);
   }

   /// <summary>Che cosa diventa una luce dopo il primo passaggio</summary>
   /// <param name="sposta">Di quanti stop la spostano luci e ombre</param>
   public double Prima(double luce, double sposta) => InLuce(Math.Min(1, Esposto(InStop(luce) + sposta) + Bagliore(luce)));

   /// <summary>Il tono di un punto dopo i bianchi in su e l'esposizione, partendo dai suoi stop; a parte resta <see cref="Bagliore"/></summary>
   public double Esposto(double stop)
   {
      double e = valori.Esposizione;
      double v = stop + e + (valori.Bianchi > 0 ? BianchiInSu(stop, valori.Bianchi / 50.0) : 0), tono = InTono(DaStop(v));
      if (e <= 1.5 || v <= Bianco - 1.5)
      {
         return tono;
      }

      //Con tanta luce le parti chiare arrivano al bianco piano, invece di tagliarsi
      double t = v - Bianco + 1.5, quanto = Math.Pow(Math.Min(1, (e - 1.5) / 1.5), 1.2), inizio = InTono(DaStop(Bianco - 1.5));
      return ((1 - quanto) * tono) + (quanto * (1 - ((1 - inizio) * Math.Exp((-0.86 * t) - (0.09 * t * t)))));
   }

   /// <summary>Togliendo luce il bianco pieno resta un po' più chiaro di quanto dovrebbe: è quello che si somma al tono di una luce</summary>
   public double Bagliore(double luce)
   {
      double e = valori.Esposizione;
      return e is >= 0 or <= -2 ? 0 : (1 - InTono(DaStop(Bianco + e))) * (e < -1 ? Math.Pow(2 + e, 1.96) : 1) * Math.Pow(InTono(luce), 18.7);
   }

   private double BianchiInSu(double stop, double w)
   {
      double forza = Math.Min(scena.ForzaBianchi * w * w * (w > 1 ? 1 + (0.3 * (w - 1)) : 1), 12), salita = 0.5836 / (1 + (0.1155 * forza)), q = Math.Min(stop, Bianco + 4) + 2.12;
      return forza * Math.Exp(salita * q) / (1 + (0.0578 * forza * Math.Exp(1.948 * q)));
   }

   /// <summary>Per quanto si moltiplica una luce, in stop, con i bianchi in giù e i neri in su</summary>
   public double Volte(double luce)
   {
      double prima = InStop(luce), stop = prima;
      if (valori.Bianchi < 0)
      {
         double w = -valori.Bianchi / 100.0, v = Math.Min(stop - Bianco, 0);
         stop = InStop(DaStop(stop - (((1.0149 * w) + (0.8099 * w * w)) * Math.Exp(v * 0.2946 * (1 + (1.6249 * w))) * (1 - Math.Exp(v * 1.6063)))));
      }

      if (valori.Neri > 0)
      {
         double b = valori.Neri / 100.0;
         stop += b * (1 - (0.0924 * b)) * ((0.3443 * Gradino((-3.017 - stop) / 0.7428)) + (0.6185 * Gradino((-5.0161 - stop) / 1.0773))) * (1 - Math.Exp(-2 * Math.Max(Bianco - stop, 0)));
      }

      return Math.Log2(DaStop(stop) / DaStop(prima));
   }

   /// <summary>Che cosa diventa una luce con i neri in giù e il contrasto</summary>
   public double Finita(double luce)
   {
      double stop = InStop(luce);
      if (valori.Neri < 0)
      {
         //Si toglie una luce quasi uguale a tutti i toni: i più scuri arrivano al nero
         double b = -valori.Neri / 100.0, tolta = Tolta(b), fondo = Math.Min(stop + 4, 0);
         double quanto = tolta * Math.Pow(2, (-0.0112 * fondo * fondo) - (0.3115 * Math.Exp(-2 * Math.Max(stop - Math.Log2(tolta), 0)))) * (1 - Math.Exp(1.1034 * Math.Min(stop - Bianco, 0))) * 1.03;
         luce = DaStop(Math.Log2(Math.Max(Math.Pow(2, stop) - quanto, 1e-9)));
         stop = InStop(luce);
      }

      if (valori.Contrasto == 0)
      {
         return luce;
      }

      double c = valori.Contrasto / 100.0, forza = c > 0 ? c * (1 + (0.0164 * c)) : c * (0.8552 + (0.0458 * c)), v = stop - scena.Perno, buio = Gradino((-7.6216 - stop) / 0.747);
      double sopra = 0.9896 * (1 - Math.Exp(-Math.Max(v, 0) / 1.3371)) * (1 - Math.Exp(-1.0749 * Math.Max(Bianco - stop, 0)));
      double sotto = (-1.3195 * (1 - Math.Exp(Math.Min(v, 0) / 1.8024))) - (v < 0 ? 1.1974 * buio * (1 - (0.3027 * (scena.Perno + 4))) : 0);
      return DaStop(stop + (forza * (sopra + (sotto * (1 + ((c > 0 ? 1.379 : -0.1041) * Math.Abs(c) * buio))))));
   }

   //Quanta luce tolgono i neri: di più se la scena, con l'esposizione che ha, non ha toni scuri. Se invece si è tolta luce, soprattutto di meno insieme a lei
   private double Tolta(double b)
   {
      const double ConLei = 0.55;
      double e = valori.Esposizione, stop = e >= 0 ? Spinta(e) : (ConLei * (Spinta(0) + e)) + ((1 - ConLei) * Spinta(e));
      return b * (0.0111 + (0.0232 * Math.Pow(b, 2.5969))) * Math.Pow(2, stop);

      double Spinta(double esposizione) => Math.Pow(b, 0.8576) * Math.Log(1 + Math.Exp(4.1261 * scena.SpintaNeri(esposizione))) / 4.1261;
   }

   /// <summary>Che cosa diventa un grigio, da 0 a 1, in una zona tutta uguale</summary>
   public double Grigio(double tono)
   {
      double luce = InLuce(tono);
      if (ConPrima)
      {
         luce = Prima(luce, LuciEOmbre(Math.Max(InStop(luce), Nero)));
      }

      luce = ConMezzo ? Math.Min(1, luce * Math.Pow(2, Volte(luce))) : luce;
      return InTono(ConFine ? Finita(luce) : luce);
   }

   private static double Gradino(double x) => 1 / (1 + Math.Exp(-x));

   #endregion
}
