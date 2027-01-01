namespace ARPhoto.Modello.Ocio;

/// <summary>Un colore a metà di una catena di conti: non ha limiti</summary>
public record struct Colore(double R, double G, double B)
{
   public readonly double Alto => Math.Max(R, Math.Max(G, B));

   public readonly double Basso => Math.Min(R, Math.Min(G, B));

   public readonly Colore Per(double quanto) => new(R * quanto, G * quanto, B * quanto);

   public readonly Colore Tutti(Func<double, double> come) => new(come(R), come(G), come(B));
}

/// <summary>Un passaggio di una trasformazione di colore. Non cambia mai, e sa dare il suo contrario</summary>
public abstract class OperazioneColore
{
   public abstract Colore Applica(Colore c);

   /// <summary>L'operazione che torna indietro. Quello che si è perso (un taglio, un colore schiacciato) non torna</summary>
   public abstract OperazioneColore Inversa();

   /// <summary>Lavora un canale alla volta</summary>
   public virtual bool PerCanale => false;

   /// <summary>Gli stessi conti divisi in operazioni che lavorano un canale alla volta e matrici, se si può</summary>
   public virtual IReadOnlyList<OperazioneColore> Semplici => [this];
}

/// <summary>Una matrice di tre righe per tre, più una somma</summary>
public sealed class OperazioneMatrice(double[] m, double[]? somma = null) : OperazioneColore
{
   private readonly double[] _s = somma ?? [0, 0, 0];

   public IReadOnlyList<double> Numeri => m;

   public IReadOnlyList<double> Somma => _s;

   public override bool PerCanale => m[1] == 0 && m[2] == 0 && m[3] == 0 && m[5] == 0 && m[6] == 0 && m[7] == 0;

   /// <summary>La matrice che fa prima questa e poi l'altra</summary>
   public OperazioneMatrice Poi(OperazioneMatrice altra)
   {
      Colore s = altra.Applica(new(_s[0], _s[1], _s[2]));
      return new(Prodotto([.. altra.Numeri], m), [s.R, s.G, s.B]);
   }

   /// <summary>I sedici numeri di una matrice con la trasparenza, che non conta</summary>
   public static OperazioneMatrice DaQuattro(double[]? quattro, double[]? somma)
   {
      if (quattro is { Length: not (9 or 16) } || somma is { Length: < 3 })
      {
         throw new InvalidDataException("La matrice non ha i numeri che dovrebbe");
      }

      return new(quattro is null ? [1, 0, 0, 0, 1, 0, 0, 0, 1] : quattro.Length == 9 ? quattro : [quattro[0], quattro[1], quattro[2], quattro[4], quattro[5], quattro[6], quattro[8], quattro[9], quattro[10]], somma);
   }

   public override Colore Applica(Colore c) => new(
      (m[0] * c.R) + (m[1] * c.G) + (m[2] * c.B) + _s[0], (m[3] * c.R) + (m[4] * c.G) + (m[5] * c.B) + _s[1], (m[6] * c.R) + (m[7] * c.G) + (m[8] * c.B) + _s[2]);

   public override OperazioneColore Inversa()
   {
      double[] i = Inversa(m);
      Colore s = new OperazioneMatrice(i).Applica(new(-_s[0], -_s[1], -_s[2]));
      return new OperazioneMatrice(i, [s.R, s.G, s.B]);
   }

   internal static double[] Inversa(double[] m)
   {
      double a = (m[4] * m[8]) - (m[5] * m[7]), b = (m[5] * m[6]) - (m[3] * m[8]), c = (m[3] * m[7]) - (m[4] * m[6]), d = (m[0] * a) + (m[1] * b) + (m[2] * c);
      return d == 0 || !double.IsFinite(d) ? throw new InvalidDataException("La matrice non si può invertire")
         : [a / d, ((m[2] * m[7]) - (m[1] * m[8])) / d, ((m[1] * m[5]) - (m[2] * m[4])) / d,
            b / d, ((m[0] * m[8]) - (m[2] * m[6])) / d, ((m[2] * m[3]) - (m[0] * m[5])) / d,
            c / d, ((m[1] * m[6]) - (m[0] * m[7])) / d, ((m[0] * m[4]) - (m[1] * m[3])) / d];
   }

   internal static double[] Prodotto(double[] a, double[] b)
   {
      double[] p = new double[9];
      for (int i = 0; i < 9; i++)
      {
         int r = i / 3 * 3, c = i % 3;
         p[i] = (a[r] * b[c]) + (a[r + 1] * b[c + 3]) + (a[r + 2] * b[c + 6]);
      }

      return p;
   }
}

/// <summary>Taglia quello che esce dai limiti e, se quelli di entrata e di uscita sono diversi, porta gli uni sugli altri. Un limite può mancare</summary>
public sealed class OperazioneLimiti(double? daMinimo, double? daMassimo, double? aMinimo, double? aMassimo, bool taglia = true) : OperazioneColore
{
   private readonly double _scala = daMinimo is double p && daMassimo is double q && aMinimo is double r && aMassimo is double s ? (s - r) / (q - p) : 1;
   private readonly double _somma = daMinimo is double p && daMassimo is double q && aMinimo is double r && aMassimo is double s ? r - ((s - r) / (q - p) * p)
      : daMinimo is double v && aMinimo is double w ? w - v : daMassimo is double x && aMassimo is double y ? y - x : 0;

   public override bool PerCanale => true;

   public override Colore Applica(Colore c) => new(Uno(c.R), Uno(c.G), Uno(c.B));

   private double Uno(double v)
   {
      v = (v * _scala) + _somma;
      return !taglia ? v : aMinimo is double basso && !(v >= basso) ? basso : aMassimo is double alto && v > alto ? alto : v;
   }

   public override OperazioneColore Inversa() => new OperazioneLimiti(aMinimo, aMassimo, daMinimo, daMassimo, taglia);
}

/// <summary>I numeri di un logaritmo per un canale. Sotto <paramref name="Rottura"/> la curva è una retta</summary>
public sealed record CanaleLogaritmo(double Pendenza = 1, double Somma = 0, double PendenzaLuce = 1, double SommaLuce = 0, double? Rottura = null, double? Retta = null);

/// <summary>Dalla quantità di luce al suo logaritmo, o il contrario</summary>
public sealed class OperazioneLogaritmo : OperazioneColore
{
   private const double Minimo = 1.17549435e-38;

   private readonly double _base;
   private readonly CanaleLogaritmo[] _canali;
   private readonly bool _versoLuce;
   private readonly double[] _retta = new double[3], _sommaRetta = new double[3], _rotturaLog = new double[3];

   public OperazioneLogaritmo(double baseLog, CanaleLogaritmo[] canali, bool versoLuce)
   {
      if (!(baseLog > 0) || baseLog == 1 || canali.Any(c => c.Pendenza == 0 || c.PendenzaLuce == 0))
      {
         throw new InvalidDataException("Il logaritmo non ha numeri giusti");
      }

      (_base, _canali, _versoLuce) = (baseLog, canali, versoLuce);
      for (int i = 0; i < 3; i++)
      {
         if (canali[i] is { Rottura: double rottura } c)
         {
            _retta[i] = c.Retta ?? c.Pendenza * c.PendenzaLuce / (((c.PendenzaLuce * rottura) + c.SommaLuce) * Math.Log(baseLog));
            _rotturaLog[i] = Curva(c, rottura);
            _sommaRetta[i] = _rotturaLog[i] - (_retta[i] * rottura);
         }
      }
   }

   /// <summary>Gli stessi numeri per i tre canali</summary>
   public static OperazioneLogaritmo Uguali(double baseLog, CanaleLogaritmo canale, bool versoLuce) => new(baseLog, [canale, canale, canale], versoLuce);

   public override bool PerCanale => true;

   private double Curva(CanaleLogaritmo c, double v) => (c.Pendenza * Math.Log(Math.Max(Minimo, (c.PendenzaLuce * v) + c.SommaLuce)) / Math.Log(_base)) + c.Somma;

   public override Colore Applica(Colore c) => new(Uno(0, c.R), Uno(1, c.G), Uno(2, c.B));

   private double Uno(int i, double v)
   {
      CanaleLogaritmo c = _canali[i];
      return _versoLuce
         ? c.Rottura is not null && v <= _rotturaLog[i] ? (v - _sommaRetta[i]) / _retta[i] : (Math.Pow(_base, (v - c.Somma) / c.Pendenza) - c.SommaLuce) / c.PendenzaLuce
         : v <= c.Rottura ? (_retta[i] * v) + _sommaRetta[i] : Curva(c, v);
   }

   public override OperazioneColore Inversa() => new OperazioneLogaritmo(_base, _canali, !_versoLuce);
}

/// <summary>Che cosa fa una curva a potenza con un valore sotto lo zero</summary>
public enum SottoZero
{
   /// <summary>Lo taglia a zero</summary>
   Taglia,

   /// <summary>Usa la stessa curva dall'altra parte</summary>
   Specchia,

   /// <summary>Lo lascia com'è</summary>
   Lascia
}

/// <summary>Una potenza per canale</summary>
public sealed class OperazionePotenza(double[] esponenti, SottoZero sotto) : OperazioneColore
{
   public override bool PerCanale => true;

   public override Colore Applica(Colore c) => new(Uno(c.R, esponenti[0]), Uno(c.G, esponenti[1]), Uno(c.B, esponenti[2]));

   private double Uno(double v, double e) => v > 0 ? Math.Pow(v, e) : sotto switch { SottoZero.Taglia => 0, SottoZero.Specchia => -Math.Pow(-v, e), _ => v };

   public override OperazioneColore Inversa() => new OperazionePotenza([.. esponenti.Select(e => e != 0 ? 1 / e : throw new InvalidDataException("Un esponente è zero"))], sotto);
}

/// <summary>Una potenza che vicino al nero diventa una retta, come nella curva sRGB</summary>
public sealed class OperazionePotenzaRetta : OperazioneColore
{
   private readonly double[] _gamma, _somma, _rottura = new double[3], _pendenza = new double[3];
   private readonly bool _specchia, _contraria;

   public OperazionePotenzaRetta(double[] gamma, double[] somma, bool specchia, bool contraria)
   {
      (_gamma, _somma, _specchia, _contraria) = (gamma, somma, specchia, contraria);
      for (int i = 0; i < 3; i++)
      {
         //Con numeri uguali a questi la retta non c'è più: si resta appena sopra
         double g = Math.Max(gamma[i], 1.000001), o = Math.Max(somma[i], 0.000001);
         (_gamma[i], _somma[i]) = (g, o);
         _rottura[i] = o / (g - 1);
         _pendenza[i] = (g - 1) / o * Math.Pow(o * g / ((g - 1) * (1 + o)), g);
      }
   }

   public override bool PerCanale => true;

   public override Colore Applica(Colore c) => new(Uno(0, c.R), Uno(1, c.G), Uno(2, c.B));

   private double Uno(int i, double v)
   {
      if (_specchia && v < 0)
      {
         return -Uno(i, -v);
      }

      return _contraria ? v <= _rottura[i] * _pendenza[i] ? v / _pendenza[i] : ((1 + _somma[i]) * Math.Pow(v, 1 / _gamma[i])) - _somma[i]
         : v <= _rottura[i] ? v * _pendenza[i] : Math.Pow((v + _somma[i]) / (1 + _somma[i]), _gamma[i]);
   }

   public override OperazioneColore Inversa() => new OperazionePotenzaRetta(_gamma, _somma, _specchia, !_contraria);
}

/// <summary>Pendenza, somma e potenza per canale, poi la saturazione (CDL). <paramref name="taglia"/>: i risultati restano fra 0 e 1, come dice la norma</summary>
public sealed class OperazioneCdl(double[] pendenza, double[] somma, double[] potenza, double saturazione, bool taglia, bool contraria = false) : OperazioneColore
{
   private const double Rosso = 0.2126, Verde = 0.7152, Blu = 0.0722;

   public override bool PerCanale => saturazione == 1;

   public override IReadOnlyList<OperazioneColore> Semplici
   {
      get
      {
         if (PerCanale)
         {
            return [this];
         }

         double s = contraria ? Contrario(saturazione) : saturazione, r = (1 - s) * Rosso, v = (1 - s) * Verde, b = (1 - s) * Blu;
         OperazioneColore canali = new OperazioneCdl(pendenza, somma, potenza, 1, taglia, contraria), colori = new OperazioneMatrice([r + s, v, b, r, v + s, b, r, v, b + s]);
         OperazioneColore[] limiti = taglia ? [new OperazioneLimiti(0, 1, 0, 1)] : [];
         return contraria ? [.. limiti, colori, canali] : [canali, colori, .. limiti];
      }
   }

   public override Colore Applica(Colore c)
   {
      if (!contraria)
      {
         return Tagliato(Saturo(new(Uno(0, c.R), Uno(1, c.G), Uno(2, c.B)), saturazione));
      }

      c = Tagliato(Saturo(Tagliato(c), Contrario(saturazione)));
      return Tagliato(new(Indietro(0, c.R), Indietro(1, c.G), Indietro(2, c.B)));
   }

   private double Uno(int i, double v) => Potenza((v * pendenza[i]) + somma[i], potenza[i]);

   private double Indietro(int i, double v) => (Potenza(v, Contrario(potenza[i])) - somma[i]) * Contrario(pendenza[i]);

   private double Potenza(double v, double e) => taglia ? Math.Pow(Math.Clamp(v, 0, 1), e) : v < 0 ? v : Math.Pow(v, e);

   private static double Contrario(double v) => v == 0 ? 1 : 1 / v;

   private Colore Tagliato(Colore c) => taglia ? new(Math.Clamp(c.R, 0, 1), Math.Clamp(c.G, 0, 1), Math.Clamp(c.B, 0, 1)) : c;

   private static Colore Saturo(Colore c, double quanto)
   {
      double luce = (Rosso * c.R) + (Verde * c.G) + (Blu * c.B);
      return new(luce + (quanto * (c.R - luce)), luce + (quanto * (c.G - luce)), luce + (quanto * (c.B - luce)));
   }

   public override OperazioneColore Inversa() => new OperazioneCdl(pendenza, somma, potenza, saturazione, taglia, !contraria);
}
