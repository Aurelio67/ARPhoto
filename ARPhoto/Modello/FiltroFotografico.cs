using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Filtro fotografico: il vetro colorato davanti all'obiettivo. Ogni colore passa alla luce che lo compone e ne perde una parte, più dove il filtro è scuro; <paramref name="Densita"/> dice quanto è spesso il vetro.
/// Il colore è tenuto con la luce e i due assi verde-rosso e blu-giallo (Lab, due decimali): un filtro può essere più intenso di quello che si vede sullo schermo.
/// <paramref name="MantieniLuminosita"/> rende a ogni punto la luce che aveva: resta solo la dominante
/// </summary>
/// <param name="Chiarezza">Quanto è chiaro il filtro, da 0 a <see cref="Pieno"/></param>
/// <param name="A">Dal verde (negativo) al rosso</param>
/// <param name="B">Dal blu (negativo) al giallo</param>
public sealed record FiltroFotografico(double Chiarezza, double A, double B, int Densita, bool MantieniLuminosita = true) : RegolazioneLivello
{
   /// <summary>Il massimo di <see cref="Densita"/> e di <see cref="Chiarezza"/></summary>
   public const int Pieno = 100;

   /// <summary>La densità di partenza</summary>
   public const int DensitaIniziale = 25;

   private const int Decimali = 2, MinimoAsse = -128, MassimoAsse = 127;

   public static FiltroFotografico Neutri { get; } = new(67, 32, 120, DensitaIniziale);

   //Anche con i valori di partenza un filtro c'è: non cambia niente solo senza densità
   public override bool Neutra => Densita <= 0;

   public override RegolazioneLivello Ripristinata => Neutri;

   public FiltroFotografico NeiLimiti() => this with
   {
      Chiarezza = Entro(Chiarezza, 0, Pieno, Neutri.Chiarezza), A = Entro(A, MinimoAsse, MassimoAsse, Neutri.A), B = Entro(B, MinimoAsse, MassimoAsse, Neutri.B), Densita = Math.Clamp(Densita, 0, Pieno)
   };

   //Lo zero sommato toglie il segno a uno zero negativo: i valori si confrontano
   private static double Entro(double valore, double minimo, double massimo, double altrimenti) =>
      double.IsFinite(valore) ? Math.Clamp(Math.Round(valore, Decimali, MidpointRounding.AwayFromZero), minimo, massimo) + 0.0 : altrimenti;

   #region Il colore

   /// <summary>Il colore del filtro come si vede sullo schermo; i filtri più intensi ne escono, e qui sono il più vicino</summary>
   public SKColor Colore
   {
      get
      {
         double[] luci = Per(_aSchermo, Luce);
         return new SKColor(ATono(luci[0]), ATono(luci[1]), ATono(luci[2]));
      }
   }

   /// <summary>Con un altro colore; densità e luminosità restano</summary>
   public FiltroFotografico ConColore(SKColor colore) => ConLuce(Per(_aLuce, Luci(colore)));

   /// <summary>Il colore di un altro filtro, con la densità e la luminosità di questo</summary>
   public FiltroFotografico ConColoreDi(FiltroFotografico altro) => altro with { Densita = Densita, MantieniLuminosita = MantieniLuminosita };

   public bool StessoColore(FiltroFotografico altro) => (Chiarezza, A, B) == (altro.Chiarezza, altro.A, altro.B);

   /// <summary>Lo stesso filtro con il colore opposto: la dominante va dall'altra parte</summary>
   public FiltroFotografico Opposto() => (this with { A = -A, B = -B }).NeiLimiti();

   //Quanta luce lascia passare, per le tre parti in cui si divide la luce; 1 = tutta. Un colore troppo intenso avrebbe una parte negativa: più di niente non si può togliere
   private double[] Luce
   {
      get
      {
         double centro = (Chiarezza + 16) / 116;
         return [Parte(centro + (A / 500)), Parte(centro), Parte(centro - (B / 200))];

         static double Parte(double f) => Math.Max(0, f > Giunto ? f * f * f : 3 * Giunto * Giunto * (f - (4.0 / 29)));
      }
   }

   private const double Giunto = 6.0 / 29;

   private FiltroFotografico ConLuce(double[] luce)
   {
      double x = Radice(luce[0]), y = Radice(luce[1]), z = Radice(luce[2]);
      return (this with { Chiarezza = (116 * y) - 16, A = 500 * (x - y), B = 200 * (y - z) }).NeiLimiti();

      static double Radice(double v) => v > Giunto * Giunto * Giunto ? Math.Cbrt(v) : (v / (3 * Giunto * Giunto)) + (4.0 / 29);
   }

   #endregion

   #region La luce

   //Dal rosso, verde e blu dello schermo (sRGB) alle tre parti della luce (XYZ con il bianco D50), ognuna divisa per quella del bianco; e ritorno
   private static readonly double[][] _aLuce = [.. new double[][] { [0.4360747, 0.3850649, 0.1430804], [0.2225045, 0.7168786, 0.0606169], [0.0139322, 0.0971045, 0.7141733] }.Select(r => r.Select(v => v / r.Sum()).ToArray())];
   private static readonly double[][] _aSchermo = Inversa(_aLuce);

   private static double[][] Inversa(double[][] m)
   {
      double determinante = Enumerable.Range(0, 3).Sum(c => m[0][c] * Minore(0, c));
      return [.. Enumerable.Range(0, 3).Select(r => Enumerable.Range(0, 3).Select(c => Minore(c, r) / determinante).ToArray())];

      //Con gli indici in giro il segno viene da solo
      double Minore(int r, int c) => (m[(r + 1) % 3][(c + 1) % 3] * m[(r + 2) % 3][(c + 2) % 3]) - (m[(r + 1) % 3][(c + 2) % 3] * m[(r + 2) % 3][(c + 1) % 3]);
   }

   private static double[] Per(double[][] m, IReadOnlyList<double> v) => [.. m.Select(r => (r[0] * v[0]) + (r[1] * v[1]) + (r[2] * v[2]))];

   private static double ALuce(double tono) => tono <= 0.04045 ? tono / 12.92 : Math.Pow((tono + 0.055) / 1.055, 2.4);

   private static byte ATono(double luce)
   {
      double v = Math.Clamp(luce, 0, 1);
      return (byte)Math.Clamp(Math.Floor(((v <= 0.0031308 ? v * 12.92 : (1.055 * Math.Pow(v, 1 / 2.4)) - 0.055) * byte.MaxValue) + 0.5), 0, byte.MaxValue);
   }

   private static double[] Luci(SKColor c) => [ALuce(c.Red / (double)byte.MaxValue), ALuce(c.Green / (double)byte.MaxValue), ALuce(c.Blue / (double)byte.MaxValue)];

   //Il filtro in una sola moltiplicazione, dalla luce dello schermo a quella dello schermo
   private double[][] Matrice()
   {
      double quanto = Densita / (double)Pieno;
      double[] resta = [.. Luce.Select(f => 1 - quanto + (quanto * f))];
      return [.. _aSchermo.Select(r => Enumerable.Range(0, 3).Select(c => Enumerable.Range(0, 3).Sum(k => r[k] * resta[k] * _aLuce[k][c])).ToArray())];
   }

   #endregion

   #region Come cambiano i colori

   /// <summary>Che cosa diventa un colore</summary>
   public SKColor Cambiato(SKColor colore)
   {
      FiltroFotografico valori = NeiLimiti();
      if (valori.Neutra)
      {
         return colore.WithAlpha(byte.MaxValue);
      }

      double[] luci = Per(valori.Matrice(), Luci(colore));
      SKColor filtrato = new(ATono(luci[0]), ATono(luci[1]), ATono(luci[2]));
      if (!MantieniLuminosita)
      {
         return filtrato;
      }

      int luce = Quanta(colore), tolta = Quanta(filtrato), r = filtrato.Red - tolta, g = filtrato.Green - tolta, b = filtrato.Blue - tolta;
      int meno = Math.Min(r, Math.Min(g, b)), piu = Math.Max(r, Math.Max(g, b));
      //Dove il colore uscirebbe dai limiti si spegne quanto basta
      (int parte, int tutto) = luce + meno < 0 ? (luce, -meno) : luce + piu > byte.MaxValue ? (byte.MaxValue - luce, piu) : (0, 0);
      return new SKColor(Canale(r), Canale(g), Canale(b));

      byte Canale(int scarto) => (byte)Math.Clamp(luce + (tutto == 0 ? scarto : ((2 * scarto * parte) + tutto) / (2 * tutto)), 0, byte.MaxValue);

      static int Quanta(SKColor c) => ((30 * c.Red) + (59 * c.Green) + (11 * c.Blue) + 50) / 100;
   }

   //Le divisioni fra numeri interi hanno un'inezia in più: il conto con la virgola può restare appena sotto
   private const string Conto = """
      uniform float3 rosso;
      uniform float3 verde;
      uniform float3 blu;

      float quanta(float3 x) { return floor((dot(x, float3(30.0, 59.0, 11.0)) + 50.0) / 100.0 + 0.002); }

      half4 main(half4 c) {
         float3 prima = floor(clamp(float3(c.rgb) / max(float(c.a), 0.001), 0.0, 1.0) * 255.0 + 0.5), v = prima / 255.0;
         float3 luce = mix(pow((v + 0.055) / 1.055, float3(2.4)), v / 12.92, step(v, float3(0.04045)));
         luce = clamp(float3(dot(rosso, luce), dot(verde, luce), dot(blu, luce)), 0.0, 1.0);
         float3 x = floor(clamp(mix(1.055 * pow(luce, float3(1.0 / 2.4)) - 0.055, luce * 12.92, step(luce, float3(0.0031308))), 0.0, 1.0) * 255.0 + 0.5);
         FINE
         return half4(half3(x / 255.0), 1.0);
      }
      """;

   private const string Luminosita = """
      float resta = quanta(prima);
         float3 s = x - quanta(x);
         float meno = min(s.r, min(s.g, s.b)), piu = max(s.r, max(s.g, s.b));
         bool sotto = resta + meno < 0.0, sopra = !sotto && resta + piu > 255.0;
         float parte = sotto ? resta : 255.0 - resta, tutto = sotto ? -meno : max(piu, 1.0);
         float3 spento = (2.0 * s * parte + tutto) / (2.0 * tutto);
         x = clamp(resta + (sotto || sopra ? sign(spento) * floor(abs(spento) + 0.0005) : s), 0.0, 255.0);
      """;

   private static readonly Lazy<SKRuntimeEffect> _soloFiltro = new(() => Compila(Conto.Replace("FINE", string.Empty)));
   private static readonly Lazy<SKRuntimeEffect> _conLuminosita = new(() => Compila(Conto.Replace("FINE", Luminosita)));

   private static SKRuntimeEffect Compila(string testo) => SKRuntimeEffect.CreateColorFilter(testo, out string errori) ?? throw new InvalidOperationException(errori);

   public override SKColorFilter Filtro()
   {
      FiltroFotografico valori = NeiLimiti();
      if (valori.Neutra)
      {
         return SKColorFilter.CreateTable(_piena, _uguale, _uguale, _uguale);
      }

      SKRuntimeEffect programma = MantieniLuminosita ? _conLuminosita.Value : _soloFiltro.Value;
      double[][] matrice = valori.Matrice();
      using SKRuntimeEffectUniforms numeri = new(programma) { ["rosso"] = Riga(0), ["verde"] = Riga(1), ["blu"] = Riga(2) };
      return programma.ToColorFilter(numeri);

      float[] Riga(int r) => [.. matrice[r].Select(v => (float)v)];
   }

   private static readonly byte[] _piena = [.. Enumerable.Repeat(byte.MaxValue, ToniCanale.Toni)];
   private static readonly byte[] _uguale = [.. Enumerable.Range(0, ToniCanale.Toni).Select(v => (byte)v)];

   #endregion

   #region Contagocce e automatica

   /// <summary>
   /// Il filtro che rende grigio un colore: toglie la luce che ha di troppo. La densità resta quella di adesso, o sale solo quanto serve. Un colore già grigio non ha bisogno del filtro: la densità va a zero.
   /// null se nessun filtro ci arriva, o se il colore è nero
   /// </summary>
   public FiltroFotografico? SenzaDominante(SKColor colore)
   {
      if (colore is { Red: 0, Green: 0, Blue: 0 })
      {
         return null;
      }

      return Scarto(colore) == 0 ? this with { Densita = 0 } : Togli(Per(_aLuce, Luci(colore)));
   }

   /// <summary>Il filtro che toglie la dominante: rende grigio il colore medio dei punti quasi grigi. Se una dominante non c'è la densità va a zero; se di quei punti ce ne sono troppo pochi non cambia niente</summary>
   /// <param name="grigi">Il colore medio dei punti quasi grigi scuri, di mezzo e chiari; null = ce ne sono troppo pochi</param>
   public static FiltroFotografico Automatica(IReadOnlyList<SKColor?> grigi, FiltroFotografico adesso)
   {
      SKColor[] colori = [.. grigi.OfType<SKColor>().Where(c => c is not { Red: 0, Green: 0, Blue: 0 })];
      if (colori.Length == 0)
      {
         return adesso;
      }

      if (colori.All(c => Scarto(c) <= 1))
      {
         return adesso with { Densita = 0 };
      }

      //Conta di che colore è ogni fascia di toni, non quanto è chiara
      double[] media = new double[3];
      foreach (double[] luce in colori.Select(c => Per(_aLuce, Luci(c))))
      {
         for (int i = 0; i < media.Length; i++)
         {
            media[i] += luce[i] / luce[1];
         }
      }

      return adesso.Togli(media) ?? adesso;
   }

   private static int Scarto(SKColor c) => Math.Max(c.Red, Math.Max(c.Green, c.Blue)) - Math.Min(c.Red, Math.Min(c.Green, c.Blue));

   //Ogni parte della luce scende fino alla più scarsa delle tre
   private FiltroFotografico? Togli(double[] luce)
   {
      double[] resta = [.. luce.Select(v => luce.Min() / v)];
      for (int densita = Densita > 0 ? Densita : DensitaIniziale; densita <= Pieno; densita++)
      {
         double[] filtro = [.. resta.Select(r => 1 - ((1 - r) * Pieno / densita))];
         if (filtro.All(f => f >= 0) && (this with { Densita = densita }).ConLuce(filtro) is FiltroFotografico trovato && Vicino(trovato.Luce, filtro))
         {
            return trovato;
         }
      }

      return null;

      //Un colore fuori dai limiti è stato cambiato
      static bool Vicino(double[] uno, double[] altro) => uno.Zip(altro).All(c => Math.Abs(c.First - c.Second) < 0.002);
   }

   #endregion

   /// <summary>I filtri pronti, con la chiave del loro nome: contano solo per il colore</summary>
   public static IReadOnlyList<(string Chiave, FiltroFotografico Valori)> Predefiniti { get; } =
   [
      ("caldo85", Neutri),
      ("caldoLBA", Con(71.37, 32, 120)),
      ("caldo81", Con(76.06, 13.06, 75.8)),
      ("freddo80", Con(45, 18, -123)),
      ("freddoLBB", Con(48.24, 48, -122)),
      ("freddo82", Con(61, -59, -119)),
      ("rosso", Con(50.8, 73.49, 57.59)),
      ("arancione", Con(66.85, 39.25, 69.43)),
      ("giallo", Con(90, -5, 85)),
      ("verde", Con(70.97, -64.52, 64.71)),
      ("ciano", Con(74.79, -33.84, -27.75)),
      ("blu", Con(33.69, 46.8, -93.3)),
      ("violetto", Con(42.96, 70.76, -77.52)),
      ("magenta", Con(54.45, 83.7, -54.3)),
      ("seppia", Con(55.32, 15.2, 45.58)),
      ("rossoIntenso", Con(51.37, 115, 115)),
      ("bluIntenso", Con(14.12, 32, -110)),
      ("smeraldoIntenso", Con(46.27, -107, 106)),
      ("gialloIntenso", Con(87, 3, 120)),
      ("subacqueo", Con(70, -47, -4))
   ];

   private static FiltroFotografico Con(double chiarezza, double a, double b) => new(chiarezza, a, b, DensitaIniziale);
}
