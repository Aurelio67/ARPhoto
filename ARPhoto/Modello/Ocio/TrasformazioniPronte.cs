using System.Collections.Concurrent;
using System.Globalization;
using Avalonia.Platform;

namespace ARPhoto.Modello.Ocio;

/// <summary>
/// Le trasformazioni che una configurazione chiama per nome: spazi delle cineprese, curve, schermi e uscite ACES. Stanno in un file di testo, un'operazione per riga; le curve che non sono matrici o logaritmi sono scritte qui
/// </summary>
public static class TrasformazioniPronte
{
   private static readonly Lazy<Dictionary<string, List<string>>> _righe = new(Leggi);
   private static readonly ConcurrentDictionary<string, OperazioneColore[]> _pronte = new(StringComparer.OrdinalIgnoreCase);
   private static readonly ConcurrentDictionary<string, CurvaPunti> _curve = new();

   /// <summary>I nomi, nell'ordine del file</summary>
   public static IReadOnlyCollection<string> Nomi => _righe.Value.Keys;

   /// <summary>Le operazioni di una trasformazione</summary>
   public static IReadOnlyList<OperazioneColore> Trova(string nome) => _pronte.GetOrAdd(nome, n =>
      _righe.Value.TryGetValue(n, out List<string>? righe) ? [.. righe.Select(Operazione)] : throw new ErroreConfigurazione(TipoErrore.TrasformazioneSconosciuta, n));

   private static Dictionary<string, List<string>> Leggi()
   {
      Dictionary<string, List<string>> letti = new(StringComparer.OrdinalIgnoreCase);
      List<string> qui = [];
      foreach (string riga in ConfigurazioniIncluse.Testo("trasformazioni.txt").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
      {
         if (riga.StartsWith("# "))
         {
            letti[riga[2..]] = qui = [];
         }
         else
         {
            qui.Add(riga);
         }
      }

      return letti;
   }

   private static OperazioneColore Operazione(string riga)
   {
      string[] parole = riga.Split(' ');
      bool contraria = parole.Length > 1 && parole[1] == "i";
      switch (parole[0])
      {
         case "matrice":
            return new OperazioneMatrice(Numeri(1)[..9], parole.Length > 10 ? Numeri(10) : null);
         case "limiti":
            double?[] l = [.. parole.Skip(1).Select(p => p == "-" ? (double?)null : Numero(p))];
            return new OperazioneLimiti(l[0], l[1], l[2], l[3]);
         case "log":
            return OperazioneLogaritmo.Uguali(Numero(parole[2]), new(), contraria);
         case "logaritmo":
            double[] n = Numeri(2);
            return OperazioneLogaritmo.Uguali(n[0], new(n[1], n[2], n[3], n[4], n.Length > 5 ? n[5] : null, n.Length > 6 ? n[6] : null), contraria);
         case "curva":
            CurvaPunti curva = _curve.GetOrAdd(parole[2], Curva);
            return new OperazionePunti([curva, curva, curva], contraria);
         case "spline":
            double[][] punti = [.. parole.Skip(2).Select(p => p.Split(',').Select(Numero).ToArray())];
            return new OperazioneCurve([null, null, null], new([.. punti.Select(p => (p[0], p[1]))], [.. punti.Select(p => p[2])]), contraria);
         case "esponente":
            OperazionePotenza potenza = new([.. Enumerable.Repeat(Numero(parole[2]), 3)], parole[3] == "mirror" ? SottoZero.Specchia : SottoZero.Taglia);
            return contraria ? potenza.Inversa() : potenza;
         case "esponenteretta":
            return new OperazionePotenzaRetta([.. Enumerable.Repeat(Numero(parole[2]), 3)], [.. Enumerable.Repeat(Numero(parole[3]), 3)], parole[4] == "mirror", contraria);
         case "funzione" when parole[2] == "aces2":
            return new UscitaAces(Numeri(3));
         default:
            return new FunzioneAces(parole[2] switch
            {
               "glow10" => FunzioneAces.Tipo.Alone10,
               "red10" => FunzioneAces.Tipo.Rossi10,
               "dim10" => FunzioneAces.Tipo.BuioPenombra,
               "gamut13" => FunzioneAces.Tipo.Rientro13,
               _ => FunzioneAces.Tipo.Ambiente
            }, Numeri(3), contraria);
      }

      double[] Numeri(int da) => [.. parole.Skip(da).Select(Numero)];
   }

   private static double Numero(string testo) => double.Parse(testo, NumberStyles.Float, CultureInfo.InvariantCulture);

   private static CurvaPunti Curva(string nome) => nome switch
   {
      "acescc" => CurvaPunti.Uniforme(4096, v =>
      {
         double x = (v * 1.86) - 0.36, luce = Math.Pow(2, (x * 17.52) - 9.72);
         return x < (9.72 - 15) / 17.52 ? (luce - Math.Pow(2, -16)) * 2 : luce;
      }),
      "clog2" => CurvaPunti.Uniforme(4096, v => 0.9 / 87.099375 * (v < 0.092864125 ? 1 - Math.Pow(10, (0.092864125 - v) / 0.24136077) : Math.Pow(10, (v - 0.092864125) / 0.24136077) - 1)),
      "clog3" => CurvaPunti.Uniforme(4096, v => 0.9 * (v < 0.097465473 ? (1 - Math.Pow(10, (0.12783901 - v) / 0.36726845)) / 14.98325
         : v <= 0.15277891 ? (v - 0.12512219) / 1.9754798 : (Math.Pow(10, (v - 0.12240537) / 0.36726845) - 1) / 14.98325)),
      "adx" => CurvaPunti.Fitta(Pellicola),
      "bianco60" => CurvaPunti.Fitta(v => Bianco(v, 0.918)),
      "bianco65" => CurvaPunti.Fitta(v => Bianco(v, 0.908)),
      "applelog" => CurvaPunti.Fitta(v => v >= 47.28711236 * Math.Pow(0.01 + 0.05641088, 2) ? Math.Pow(2, (v - 0.69336945) / 0.08550479) - 0.00964052 : v >= 0 ? Math.Sqrt(v / 47.28711236) - 0.05641088 : -0.05641088),
      "dapq" => CurvaPunti.Fitta(DaPq),
      "pq" => CurvaPunti.Fitta(InPq),
      "dahlg" => CurvaPunti.Fitta(v => Math.CopySign(Math.Abs(v) < 0.5 ? v * v : Math.Exp((Math.Abs(v) - HlgC) / HlgA) + HlgB, v)),
      "hlg" => CurvaPunti.Fitta(v => Math.CopySign(Math.Abs(v) < 0.25 ? Math.Sqrt(Math.Abs(v)) : (HlgA * Math.Log(Math.Abs(v) - HlgB)) + HlgC, v)),
      _ => throw new ErroreConfigurazione(TipoErrore.TrasformazioneSconosciuta, nome)
   };

   #region Curve degli schermi HDR

   private const double M1 = 0.25 * 2610 / 4096, M2 = 128.0 * 2523 / 4096, C2 = 32.0 * 2413 / 4096, C3 = 32.0 * 2392 / 4096, C1 = C3 - C2 + 1;
   private const double HlgA = 0.17883277, HlgB = (1 - (4 * HlgA)) * 0.25;

   private static readonly double HlgC = (Math.Log(4) * HlgA) + 0.5 - (HlgA * Math.Log(4 * HlgA));

   private static double DaPq(double v)
   {
      double x = Math.Pow(Math.Abs(v), 1 / M2);
      return Math.CopySign(100 * Math.Pow(Math.Max(0, x - C1) / (C2 - (C3 * x)), 1 / M1), v);
   }

   private static double InPq(double v)
   {
      double y = Math.Pow(Math.Abs(v * 0.01), M1);
      return Math.CopySign(Math.Pow(Math.Max(0, (C1 + (C2 * y)) / (1 + (C3 * y))), M2), v);
   }

   #endregion

   //Dalla densità della pellicola al logaritmo dell'esposizione
   private static double Pellicola(double v)
   {
      double[] x = [-0.19, 0.01, 0.028, 0.054, 0.095, 0.145, 0.22, 0.3, 0.4, 0.5, 0.6];
      double[] y = [-6, -2.721718645, -2.521718645, -2.321718645, -2.121718645, -1.921718645, -1.721718645, -1.521718645, -1.321718645, -1.121718645, -0.926545676714876];
      if (v > x[^1])
      {
         return Math.Min(4.8162678, (100 / 55.0 * v) - ((7120.0 - 1520) / 8000 * (100 / 55.0)) + Math.Log10(0.18));
      }

      int i = Math.Clamp(Array.FindIndex(x, p => p >= v), 1, x.Length - 1);
      return Math.Max(-10, y[i - 1] + ((v - x[i - 1]) / (x[i] - x[i - 1]) * (y[i] - y[i - 1])));
   }

   //Il bianco di una luce diversa da quella dello schermo: le luci più alte si piegano per restarci dentro
   private static double Bianco(double v, double nuovo)
   {
      const double Largo = 0.5;
      double a = -nuovo + Largo + Largo, b = (2 * (nuovo - Largo)) - Largo, t = (1 - v) / Largo;
      return t < 0 ? nuovo - (t * b) : t > 1 ? v : nuovo - (((t * a) + b) * t);
   }
}

/// <summary>Le configurazioni che ARPhoto ha già dentro</summary>
public static class ConfigurazioniIncluse
{
   /// <summary>Quella di partenza: Studio con ACES 1.3</summary>
   public const string Predefinita = "studio-config-v2.2.0";

   private static readonly ConcurrentDictionary<string, ConfigurazioneColore> _lette = new();

   /// <summary>I nomi, dalla più recente</summary>
   public static IReadOnlyList<string> Nomi { get; } = ["cg-config-v4.0.0", "studio-config-v4.0.0", Predefinita];

   /// <summary>Quella con quel nome; null se non c'è</summary>
   public static ConfigurazioneColore? Trova(string? nome) => nome is not null && Nomi.Contains(nome) ? _lette.GetOrAdd(nome, n => ConfigurazioneColore.Leggi(Testo(n + ".ocio"), n, null)) : null;

   /// <summary>Quella delle trasformazioni nuove: la sceglie l'utente</summary>
   public static Func<ConfigurazioneColore?> DiPartenza { get; set; } = () => null;

   internal static ConfigurazioneColore PerLeNuove => DiPartenza() ?? Trova(Predefinita)!;

   internal static string Testo(string nome)
   {
      using StreamReader lettore = new(AssetLoader.Open(new Uri("avares://ARPhoto/Assets/Ocio/" + nome)));
      return lettore.ReadToEnd();
   }
}
