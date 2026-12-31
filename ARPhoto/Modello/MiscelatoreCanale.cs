using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Miscelatore canale: ogni canale si rifà mescolando il rosso, il verde e il blu di prima. Con <paramref name="Monocromatico"/> la miscela è una sola e il risultato è un grigio: le tre sono uguali.
/// I conti sono a numeri interi, da 0 a 255 per canale
/// </summary>
/// <param name="Rosso">Di che cosa è fatto il rosso nuovo</param>
/// <param name="Verde">Di che cosa è fatto il verde nuovo</param>
/// <param name="Blu">Di che cosa è fatto il blu nuovo</param>
public sealed record MiscelatoreCanale(MiscelaCanale Rosso, MiscelaCanale Verde, MiscelaCanale Blu, bool Monocromatico = false) : RegolazioneLivello
{
   //In quante parti si divide un canale intero
   private const int Parti = 1024;

   private const int Toni = 256;

   public static MiscelatoreCanale Neutri { get; } = new(new(100, 0, 0), new(0, 100, 0), new(0, 0, 100));

   /// <summary>La miscela con cui comincia un'immagine in grigio</summary>
   public static MiscelaCanale GrigioIniziale { get; } = new(40, 40, 20);

   public override bool Neutra => NeiLimiti() == Neutri;

   public override RegolazioneLivello Ripristinata => Neutri;

   public MiscelatoreCanale NeiLimiti() => Monocromatico ? InGrigio(Rosso.NeiLimiti()) : new(Rosso.NeiLimiti(), Verde.NeiLimiti(), Blu.NeiLimiti());

   #region Le miscele

   /// <summary>Un'immagine in grigio con quella miscela</summary>
   public static MiscelatoreCanale InGrigio(MiscelaCanale miscela) => new(miscela, miscela, miscela, true);

   /// <summary>La miscela di un canale; in monocromatico, o con <see cref="CanaleToni.Rgb"/>, quella del grigio</summary>
   public MiscelaCanale Di(CanaleToni canale) => canale switch
   {
      CanaleToni.Verde => Verde,
      CanaleToni.Blu => Blu,
      _ => Rosso
   };

   /// <summary>Con un'altra miscela per un canale; in monocromatico vale per il grigio</summary>
   public MiscelatoreCanale Con(CanaleToni canale, MiscelaCanale miscela) => Monocromatico ? InGrigio(miscela.NeiLimiti()) : canale switch
   {
      CanaleToni.Verde => this with { Verde = miscela.NeiLimiti() },
      CanaleToni.Blu => this with { Blu = miscela.NeiLimiti() },
      _ => this with { Rosso = miscela.NeiLimiti() }
   };

   /// <summary>
   /// In grigio o a colori. Tornando ai colori ogni canale resta con la miscela del grigio: cambiandone uno solo i grigi prendono una tinta. Se i tre canali sono già uguali l'immagine è già grigia, e la miscela resta;
   /// altrimenti si comincia da <see cref="GrigioIniziale"/>
   /// </summary>
   public MiscelatoreCanale ConMonocromatico(bool si) => si == Monocromatico ? this : !si ? this with { Monocromatico = false } : InGrigio(Rosso == Verde && Verde == Blu ? Rosso : GrigioIniziale);

   #endregion

   #region Come cambiano i colori

   //Una parte si tronca, non si arrotonda: le miscele di un PSD danno così gli stessi numeri
   private static int Parte(int centesimi) => centesimi * Parti / 100;

   private static double Somma(MiscelaCanale m, double r, double g, double b) => ((Parte(m.Rosso) * r) + (Parte(m.Verde) * g) + (Parte(m.Blu) * b) + (Parte(m.Costante) * (double)byte.MaxValue)) / Parti;

   private static byte Mescola(MiscelaCanale m, SKColor c) => (byte)Math.Clamp(Math.Floor(Somma(m, c.Red, c.Green, c.Blue) + 0.5), 0, byte.MaxValue);

   /// <summary>Che cosa diventa un colore</summary>
   public SKColor Cambiato(SKColor colore)
   {
      MiscelatoreCanale valori = NeiLimiti();
      return new SKColor(Mescola(valori.Rosso, colore), Mescola(valori.Verde, colore), Mescola(valori.Blu, colore));
   }

   //Ogni riga: le parti dei tre canali e la costante, già moltiplicata per il bianco. I numeri interi restano esatti anche con la virgola
   private const string Conto = """
      uniform float4 rosso;
      uniform float4 verde;
      uniform float4 blu;

      half4 main(half4 c) {
         float4 x = float4(floor(clamp(float3(c.rgb) / max(float(c.a), 0.001), 0.0, 1.0) * 255.0 + 0.5), 1.0);
         float3 y = clamp(floor(float3(dot(rosso, x), dot(verde, x), dot(blu, x)) / 1024.0 + 0.5), 0.0, 255.0);
         return half4(half3(y / 255.0), 1.0);
      }
      """;

   private static readonly Lazy<SKRuntimeEffect> _programma = new(() => SKRuntimeEffect.CreateColorFilter(Conto, out string errori) ?? throw new InvalidOperationException(errori));

   private static readonly byte[] _piena = [.. Enumerable.Repeat(byte.MaxValue, Toni)];
   private static readonly byte[] _uguale = [.. Enumerable.Range(0, Toni).Select(v => (byte)v)];

   public override SKColorFilter Filtro()
   {
      MiscelatoreCanale valori = NeiLimiti();
      if (valori.Neutra)
      {
         return SKColorFilter.CreateTable(_piena, _uguale, _uguale, _uguale);
      }

      using SKRuntimeEffectUniforms numeri = new(_programma.Value) { ["rosso"] = Riga(valori.Rosso), ["verde"] = Riga(valori.Verde), ["blu"] = Riga(valori.Blu) };
      return _programma.Value.ToColorFilter(numeri);

      static float[] Riga(MiscelaCanale m) => [Parte(m.Rosso), Parte(m.Verde), Parte(m.Blu), Parte(m.Costante) * byte.MaxValue];
   }

   #endregion

   #region Contagocce e automatica

   /// <summary>
   /// La stessa miscela con ogni canale più forte o più debole quanto basta perché quel colore diventi grigio, chiaro com'è adesso; le costanti restano. Se è già grigio non cambia niente.
   /// null se non si può: un canale lì non ha luce, una parte uscirebbe dai limiti, o l'immagine è già in grigio
   /// </summary>
   public MiscelatoreCanale? SenzaDominante(SKColor colore) => Monocromatico ? null : Scarto(Cambiato(colore)) == 0 && Cambiato(colore) is not { Red: 0 or byte.MaxValue } ? this
      : Pareggia(colore.Red, colore.Green, colore.Blue);

   private static int Scarto(SKColor c) => Math.Max(c.Red, Math.Max(c.Green, c.Blue)) - Math.Min(c.Red, Math.Min(c.Green, c.Blue));

   private MiscelatoreCanale? Pareggia(double r, double g, double b)
   {
      double luce = Math.Clamp((0.30 * Somma(Rosso, r, g, b)) + (0.59 * Somma(Verde, r, g, b)) + (0.11 * Somma(Blu, r, g, b)), 0, byte.MaxValue);
      return Riga(Rosso) is MiscelaCanale rosso && Riga(Verde) is MiscelaCanale verde && Riga(Blu) is MiscelaCanale blu ? new(rosso, verde, blu) : null;

      MiscelaCanale? Riga(MiscelaCanale m)
      {
         double fissa = m.Costante * byte.MaxValue / 100.0, mossa = Somma(m, r, g, b) - fissa, volte = (luce - fissa) / mossa;
         if (mossa < 1 || !double.IsFinite(volte) || volte <= 0 || m.Parti.Any(p => Math.Abs(p * volte) > MiscelaCanale.Massimo))
         {
            return null;
         }

         //I centesimi interi più vicini, provando anche quelli accanto; un canale che non c'era non entra
         int[] centro = [.. m.Parti.Select(p => (int)Math.Round(p * volte))];
         (MiscelaCanale Miscela, double Errore) migliore = (default, double.MaxValue);
         foreach (int i in Vicini(0))
         {
            foreach (int j in Vicini(1))
            {
               foreach (int k in Vicini(2))
               {
                  MiscelaCanale prova = new(i, j, k, m.Costante);
                  double errore = Math.Abs(Somma(prova, r, g, b) - luce) + (0.01 * (Math.Abs(i - centro[0]) + Math.Abs(j - centro[1]) + Math.Abs(k - centro[2])));
                  migliore = errore < migliore.Errore ? (prova, errore) : migliore;
               }
            }
         }

         return migliore.Miscela;

         IEnumerable<int> Vicini(int c) => m.Parti[c] == 0 ? [0] : new[] { centro[c] - 1, centro[c], centro[c] + 1 }.Where(v => Math.Abs(v) <= MiscelaCanale.Massimo);
      }
   }

   /// <summary>
   /// A colori toglie la dominante: ogni canale si rinforza o si indebolisce finché il colore medio dei punti quasi grigi è un grigio. In monocromatico cerca la miscela, con il totale a 100, con cui i grigi si distribuiscono
   /// meglio dal nero al bianco
   /// </summary>
   public static MiscelatoreCanale Automatica(ToniSotto toni, MiscelatoreCanale adesso) => adesso.Monocromatico ? InGrigio(GrigioMigliore(toni.Colori)) : adesso.SenzaDominanteMedia(toni.QuasiGrigi);

   private MiscelatoreCanale SenzaDominanteMedia(IReadOnlyList<SKColor?> grigi)
   {
      //Lo scarto che resta arrotondando a centesimi interi: sotto non c'è niente da togliere
      const double Inezia = 2;
      double[][] colori = [.. grigi.OfType<SKColor>().Where(c => c is not { Red: 0, Green: 0, Blue: 0 }).Select(c => new double[] { c.Red, c.Green, c.Blue })];
      if (colori.Length == 0)
      {
         return this;
      }

      //Conta di che colore è ogni fascia di toni, non quanto è chiara
      const double Mezzo = 128;
      double[] media = [.. Enumerable.Range(0, 3).Select(i => colori.Average(c => c[i] * Mezzo / ((0.30 * c[0]) + (0.59 * c[1]) + (0.11 * c[2]))))];
      double[] esce = [Somma(Rosso, media[0], media[1], media[2]), Somma(Verde, media[0], media[1], media[2]), Somma(Blu, media[0], media[1], media[2])];
      return esce.Max() - esce.Min() <= Inezia ? this : Pareggia(media[0], media[1], media[2]) ?? this;
   }

   private static MiscelaCanale GrigioMigliore(IReadOnlyList<double> colori)
   {
      const int Largo = 5;
      const double Cautela = 0.012;
      List<(int R, int G, int B, double Peso)> presenti = [];
      double somma = 0, colorati = 0;
      for (int i = 0; i < colori.Count; i++)
      {
         if (colori[i] > 0)
         {
            (int r, int g, int b) = ToniSotto.ColoreDi(i);
            presenti.Add((r, g, b, colori[i]));
            somma += colori[i];
            colorati += r == g && g == b ? 0 : colori[i];
         }
      }

      if (somma <= 0 || colorati / somma < 0.001)
      {
         return GrigioIniziale;
      }

      //Prima tutte le miscele a passi larghi, poi quelle vicine alla migliore
      MiscelaCanale larga = Migliore(from r in Enumerable.Range(0, (100 / Largo) + 1) from g in Enumerable.Range(0, (100 / Largo) + 1) where r + g <= 100 / Largo select (r * Largo, g * Largo));
      return Migliore(from r in Enumerable.Range(larga.Rosso - Largo + 1, (2 * Largo) - 1) from g in Enumerable.Range(larga.Verde - Largo + 1, (2 * Largo) - 1) where r >= 0 && g >= 0 && r + g <= 100 select (r, g));

      MiscelaCanale Migliore(IEnumerable<(int R, int G)> prove) => prove.Select(p => new MiscelaCanale(p.R, p.G, 100 - p.R - p.G)).AsParallel().AsOrdered().Select(m => (m, Errore(m))).AsEnumerable().MinBy(p => p.Item2).m;

      //Quanto la distribuzione dei grigi è lontana da una uguale per tutti i toni, più quanto la miscela è lontana da quella di partenza
      double Errore(MiscelaCanale m)
      {
         double[] istogramma = new double[Toni];
         foreach ((int r, int g, int b, double peso) in presenti)
         {
            istogramma[(int)Math.Clamp(Math.Floor(Somma(m, r, g, b) + 0.5), 0, byte.MaxValue)] += peso / somma;
         }

         double fino = 0, lontano = 0;
         for (int v = 0; v < Toni; v++)
         {
            fino += istogramma[v];
            lontano += Quadrato(fino - ((v + 1.0) / Toni)) / Toni;
         }

         return lontano + (Cautela * (Quadrato((m.Rosso - GrigioIniziale.Rosso) / 100.0) + Quadrato((m.Verde - GrigioIniziale.Verde) / 100.0) + Quadrato((m.Blu - GrigioIniziale.Blu) / 100.0)) / 3);
      }

      static double Quadrato(double v) => v * v;
   }

   #endregion

   /// <summary>Le miscele pronte, con la chiave del loro nome: le prime in grigio, le altre a colori</summary>
   public static IReadOnlyList<(string Chiave, MiscelatoreCanale Valori)> Predefiniti { get; } =
   [
      ("infrarosso", InGrigio(new(-70, 200, -30))),
      ("filtroBlu", InGrigio(new(0, 0, 100))),
      ("filtroVerde", InGrigio(new(0, 100, 0))),
      ("filtroArancione", InGrigio(new(50, 50, 0))),
      ("filtroRosso", InGrigio(new(100, 0, 0))),
      ("filtroGiallo", InGrigio(new(34, 66, 0))),
      ("luce", InGrigio(new(30, 59, 11))),
      ("scambiaRossoBlu", new(new(0, 0, 100), new(0, 100, 0), new(100, 0, 0))),
      ("scambiaRossoVerde", new(new(0, 100, 0), new(100, 0, 0), new(0, 0, 100))),
      ("scambiaVerdeBlu", new(new(100, 0, 0), new(0, 0, 100), new(0, 100, 0))),
      ("seppia", new(new(39, 77, 19), new(35, 69, 17), new(27, 53, 13)))
   ];
}
