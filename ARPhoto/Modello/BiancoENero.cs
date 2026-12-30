using System.Runtime.InteropServices;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Bianco e nero: ogni punto diventa un grigio, e sei valori dicono quanto sono chiari i rossi, i gialli, i verdi, i cianici, i blu e i magenta. Un punto grigio resta com'è.
/// Con <see cref="ConTinta"/> i grigi prendono un colore, tenuto come tinta, saturazione e luminosità: così la tinta resta anche con la saturazione a zero.
/// I conti sono a numeri interi, da 0 a 255 per canale
/// </summary>
public sealed record BiancoENero(int Rossi, int Gialli, int Verdi, int Cianici, int Blu, int Magenta) : RegolazioneLivello
{
   public const int Minimo = -200, Massimo = 300, QuantiColori = 6;

   /// <summary>I limiti di <see cref="Saturazione"/> e <see cref="Luminosita"/></summary>
   public const int Pieno = 100;

   private const int Toni = 256;

   //Le parti in cui si divide un valore
   private const int Parti = 4096;

   /// <summary>I grigi prendono il colore scelto</summary>
   public bool ConTinta { get; init; }

   /// <summary>La tinta del colore, in gradi</summary>
   public double Tonalita { get; init; } = _partenza.Tonalita;

   /// <summary>Quanto è intenso il colore, da 0 a <see cref="Pieno"/></summary>
   public double Saturazione { get; init; } = _partenza.Saturazione;

   /// <summary>Quanto è chiaro il colore, da 0 a <see cref="Pieno"/></summary>
   public double Luminosita { get; init; } = _partenza.Luminosita;

   private static readonly (double Tonalita, double Saturazione, double Luminosita) _partenza = Tre(new SKColor(225, 211, 179));

   public static BiancoENero Neutri { get; } = new(40, 60, 40, 60, 20, 80);

   //Toglie sempre i colori, anche con i valori di partenza
   public override bool Neutra => false;

   public override RegolazioneLivello Ripristinata => Neutri;

   public BiancoENero NeiLimiti() => this with
   {
      Rossi = Limita(Rossi), Gialli = Limita(Gialli), Verdi = Limita(Verdi), Cianici = Limita(Cianici), Blu = Limita(Blu), Magenta = Limita(Magenta),
      //Quella che va già bene resta uguale fino all'ultima cifra: i valori si confrontano
      Tonalita = Tonalita is >= 0 and < ValoriTinta.Giro ? Tonalita : double.IsFinite(Tonalita) ? ((Tonalita % ValoriTinta.Giro) + ValoriTinta.Giro) % ValoriTinta.Giro : _partenza.Tonalita,
      Saturazione = double.IsFinite(Saturazione) ? Math.Clamp(Saturazione, 0, Pieno) : _partenza.Saturazione,
      Luminosita = double.IsFinite(Luminosita) ? Math.Clamp(Luminosita, 0, Pieno) : _partenza.Luminosita
   };

   private static int Limita(int valore) => Math.Clamp(valore, Minimo, Massimo);

   #region I sei valori

   /// <summary>I sei valori, nell'ordine dei colori</summary>
   public IReadOnlyList<int> Valori => [Rossi, Gialli, Verdi, Cianici, Blu, Magenta];

   /// <summary>Quanto sono chiari i punti di quel colore</summary>
   public int Di(FasciaTinte colore) => Valori[(int)colore - 1];

   public BiancoENero Con(FasciaTinte colore, int valore) => colore switch
   {
      FasciaTinte.Rossi => this with { Rossi = Limita(valore) },
      FasciaTinte.Gialli => this with { Gialli = Limita(valore) },
      FasciaTinte.Verdi => this with { Verdi = Limita(valore) },
      FasciaTinte.Cianici => this with { Cianici = Limita(valore) },
      FasciaTinte.Blu => this with { Blu = Limita(valore) },
      FasciaTinte.Magenta => this with { Magenta = Limita(valore) },
      _ => this
   };

   /// <summary>Gli stessi sei valori, qualunque sia la tinta</summary>
   public bool StessiValori(BiancoENero altro) => Valori.SequenceEqual(altro.Valori);

   /// <summary>I sei valori di un'altra, con la tinta di questa</summary>
   public BiancoENero ConValoriDi(BiancoENero altra) => altra with { ConTinta = ConTinta, Tonalita = Tonalita, Saturazione = Saturazione, Luminosita = Luminosita };

   /// <summary>Il colore che pesa di più in un punto: cambiando il suo valore il punto cambia più che con gli altri; null se è un grigio</summary>
   public static FasciaTinte? Prevalente(SKColor colore)
   {
      (_, int secondo, int primo, FasciaTinte dueCanali, FasciaTinte uno) = Scomposto(colore.Red, colore.Green, colore.Blue);
      return primo == 0 && secondo == 0 ? null : primo >= secondo ? uno : dueCanali;
   }

   //Un colore è un grigio (il canale più scuro), un po' del colore di due canali (giallo, ciano o magenta) e un po' di quello di uno solo (rosso, verde o blu)
   private static (int Basso, int Secondo, int Primo, FasciaTinte DueCanali, FasciaTinte Uno) Scomposto(int r, int g, int b)
   {
      int alto = Math.Max(r, Math.Max(g, b)), basso = Math.Min(r, Math.Min(g, b)), mezzo = r + g + b - alto - basso;
      return (basso, mezzo - basso, alto - mezzo, r == basso ? FasciaTinte.Cianici : g == basso ? FasciaTinte.Magenta : FasciaTinte.Gialli,
         r == alto ? FasciaTinte.Rossi : g == alto ? FasciaTinte.Verdi : FasciaTinte.Blu);
   }

   #endregion

   #region Tinta

   /// <summary>Il colore che prendono i grigi</summary>
   public SKColor Colore
   {
      get
      {
         double lungo = Tonalita / 60, alto = Luminosita / Pieno, largo = alto * Saturazione / Pieno;
         return new SKColor(Canale(5), Canale(3), Canale(1));

         byte Canale(int da)
         {
            double k = (da + lungo) % 6;
            return (byte)Math.Clamp(Math.Round((alto - (largo * Math.Clamp(Math.Min(k, 4 - k), 0, 1))) * byte.MaxValue), 0, byte.MaxValue);
         }
      }
   }

   /// <summary>Con un altro colore per i grigi. Un colore senza tinta tiene quella di prima</summary>
   public BiancoENero ConColore(SKColor colore)
   {
      (double tonalita, double saturazione, double luminosita) = Tre(colore);
      return this with { Tonalita = saturazione > 0 ? tonalita : Tonalita, Saturazione = saturazione, Luminosita = luminosita };
   }

   private static (double Tonalita, double Saturazione, double Luminosita) Tre(SKColor colore)
   {
      double r = colore.Red, g = colore.Green, b = colore.Blue, alto = Math.Max(r, Math.Max(g, b)), largo = alto - Math.Min(r, Math.Min(g, b));
      double tratto = largo == 0 ? 0 : alto == r ? (g - b) / largo : alto == g ? 2 + ((b - r) / largo) : 4 + ((r - g) / largo);
      return ((tratto < 0 ? tratto + 6 : tratto) * 60, alto == 0 ? 0 : largo / alto * Pieno, alto / byte.MaxValue * Pieno);
   }

   /// <summary>Che cosa diventa ogni grigio con quel colore: la sua luce resta, e dove il colore uscirebbe dai limiti si spegne quanto basta</summary>
   internal static SKColor[] Tinte(SKColor colore)
   {
      int luce = ((30 * colore.Red) + (59 * colore.Green) + (11 * colore.Blue)) / 100;
      int r = colore.Red - luce, g = colore.Green - luce, b = colore.Blue - luce, meno = Math.Min(r, Math.Min(g, b)), piu = Math.Max(r, Math.Max(g, b));
      return [.. Enumerable.Range(0, Toni).Select(v =>
      {
         (int parte, int tutto) = v + meno < 0 ? (v, -meno) : v + piu > byte.MaxValue ? (byte.MaxValue - v, piu) : (1, 0);
         return new SKColor(Canale(r), Canale(g), Canale(b));

         byte Canale(int scarto) => (byte)Math.Clamp(v + (tutto == 0 ? scarto : ((2 * scarto * parte) + tutto) / (2 * tutto)), 0, byte.MaxValue);
      })];
   }

   #endregion

   #region Come cambiano i colori

   //Per quanto si moltiplica la parte di un colore, in 4096 parti
   private static int Peso(int valore) => valore * Parti / 100;

   private static int Grigio(int r, int g, int b, IReadOnlyList<int> valori)
   {
      (int basso, int secondo, int primo, FasciaTinte dueCanali, FasciaTinte uno) = Scomposto(r, g, b);
      double somma = basso + (((secondo * (double)Peso(valori[(int)dueCanali - 1])) + (primo * (double)Peso(valori[(int)uno - 1]))) / Parti);
      return (int)Math.Clamp(Math.Floor(somma + 0.5), 0, byte.MaxValue);
   }

   /// <summary>Che cosa diventa un colore</summary>
   public SKColor Cambiato(SKColor colore)
   {
      BiancoENero valori = NeiLimiti();
      int grigio = Grigio(colore.Red, colore.Green, colore.Blue, valori.Valori);
      return ConTinta ? Tinte(valori.Colore)[grigio] : new SKColor((byte)grigio, (byte)grigio, (byte)grigio);
   }

   //"uno" sono i pesi di rossi, verdi e blu, "due" quelli di cianici, magenta e gialli: li sceglie il canale più chiaro e il più scuro
   private const string Conto = """
      uniform float3 uno;
      uniform float3 due;
      TINTE

      half4 main(half4 c) {
         float3 x = floor(clamp(float3(c.rgb) / max(float(c.a), 0.001), 0.0, 1.0) * 255.0 + 0.5);
         float alto = max(x.r, max(x.g, x.b)), basso = min(x.r, min(x.g, x.b)), mezzo = x.r + x.g + x.b - alto - basso;
         float primo = x.r == alto ? uno.r : x.g == alto ? uno.g : uno.b;
         float secondo = x.r == basso ? due.r : x.g == basso ? due.g : due.b;
         float grigio = clamp(floor(basso + ((mezzo - basso) * secondo + (alto - mezzo) * primo) / 4096.0 + 0.5), 0.0, 255.0);
         return FINE;
      }
      """;

   private static readonly Lazy<SKRuntimeEffect> _grigi = new(() => Compila(Conto.Replace("TINTE", string.Empty).Replace("FINE", "half4(half3(grigio / 255.0), 1.0)")));
   private static readonly Lazy<SKRuntimeEffect> _tinti = new(() => Compila(Conto.Replace("TINTE", "uniform shader tinte;").Replace("FINE", "half4(tinte.eval(float2(grigio + 0.5, 0.5)).rgb, 1.0)")));

   private static SKRuntimeEffect Compila(string testo) => SKRuntimeEffect.CreateColorFilter(testo, out string errori) ?? throw new InvalidOperationException(errori);

   public override SKColorFilter Filtro()
   {
      BiancoENero valori = NeiLimiti();
      SKRuntimeEffect programma = ConTinta ? _tinti.Value : _grigi.Value;
      using SKRuntimeEffectUniforms numeri = new(programma)
      {
         ["uno"] = new float[] { Peso(valori.Rossi), Peso(valori.Verdi), Peso(valori.Blu) },
         ["due"] = new float[] { Peso(valori.Cianici), Peso(valori.Magenta), Peso(valori.Gialli) }
      };
      if (!ConTinta)
      {
         return programma.ToColorFilter(numeri);
      }

      using SKImage tabella = Tabella(Tinte(valori.Colore));
      using SKShader posti = tabella.ToRawShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp);
      using SKRuntimeEffectChildren figli = new(programma) { ["tinte"] = posti };
      return programma.ToColorFilter(numeri, figli);
   }

   private static SKImage Tabella(SKColor[] tinte)
   {
      const float Uno = byte.MaxValue;
      float[] punti = [.. tinte.SelectMany(t => new[] { t.Red / Uno, t.Green / Uno, t.Blue / Uno, 1f })];
      return SKImage.FromPixelCopy(new SKImageInfo(Toni, 1, SKColorType.RgbaF32, SKAlphaType.Opaque), MemoryMarshal.AsBytes(punti.AsSpan()), 4 * Toni * sizeof(float));
   }

   #endregion

   #region Automatica e valori pronti

   /// <summary>
   /// I sei valori con cui i grigi si distribuiscono meglio dal nero al bianco, senza allontanarsi troppo da quelli di partenza: colori diversi ma ugualmente chiari si separano.
   /// La tinta resta quella di adesso. Un'immagine senza colori prende i valori di partenza
   /// </summary>
   /// <param name="colori">Quanto pesa ogni colore, come in <see cref="ToniSotto.Colori"/></param>
   /// <param name="adesso">Da dove si prende la tinta</param>
   public static BiancoENero Automatica(IReadOnlyList<double> colori, BiancoENero adesso)
   {
      const int Alto = 130, Largo = 16, Giri = 3;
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

      int[] partenza = [.. Neutri.Valori], valori = [.. partenza];
      if (somma <= 0 || colorati / somma < 0.001)
      {
         return adesso.ConValoriDi(Neutri);
      }

      //Un valore alla volta, prima a passi larghi e poi sempre più stretti
      double minimo = Errore();
      for (int passo = Largo; passo > 0; passo /= 2)
      {
         for (int giro = 0; giro < Giri; giro++)
         {
            bool meglio = false;
            for (int c = 0; c < valori.Length; c++)
            {
               int migliore = valori[c];
               foreach (int prova in new[] { valori[c] - (2 * passo), valori[c] - passo, valori[c] + passo, valori[c] + (2 * passo) })
               {
                  if (prova is >= 0 and <= Alto)
                  {
                     valori[c] = prova;
                     double errore = Errore();
                     if (errore < minimo)
                     {
                        (minimo, migliore, meglio) = (errore, prova, true);
                     }
                  }
               }

               valori[c] = migliore;
            }

            if (!meglio)
            {
               break;
            }
         }
      }

      return adesso.ConValoriDi(new(valori[0], valori[1], valori[2], valori[3], valori[4], valori[5]));

      //Quanto la distribuzione dei grigi è lontana da una uguale per tutti i toni, più quanto i valori sono lontani da quelli di partenza
      double Errore()
      {
         double[] istogramma = new double[Toni];
         foreach ((int r, int g, int b, double peso) in presenti)
         {
            istogramma[Grigio(r, g, b, valori)] += peso / somma;
         }

         double fino = 0, lontano = 0, distanza = 0;
         for (int v = 0; v < Toni; v++)
         {
            fino += istogramma[v];
            lontano += Quadrato(fino - ((v + 1.0) / Toni)) / Toni;
         }

         for (int c = 0; c < valori.Length; c++)
         {
            distanza += Quadrato((valori[c] - partenza[c]) / 100.0);
         }

         return lontano + (Cautela * distanza / valori.Length);
      }

      static double Quadrato(double v) => v * v;
   }

   /// <summary>I valori pronti, con la chiave del loro nome; la tinta non ne fa parte</summary>
   public static IReadOnlyList<(string Chiave, BiancoENero Valori)> Predefiniti { get; } =
   [
      ("filtroBlu", new(0, 0, 0, 110, 110, 110)),
      ("piuScuro", new(30, 50, 30, 50, 10, 70)),
      ("filtroVerde", new(50, 120, 90, 50, 0, 0)),
      ("bluContrasto", new(-50, -50, -50, 150, 150, 150)),
      ("rossoContrasto", new(120, 120, -10, -50, -50, 120)),
      ("infrarosso", new(-40, 235, 144, -68, -3, -107)),
      ("piuChiaro", new(50, 70, 50, 70, 30, 90)),
      ("neroMassimo", new(0, 0, 0, 0, 0, 0)),
      ("biancoMassimo", new(100, 100, 100, 100, 100, 100)),
      ("densitaNeutra", new(128, 128, 100, 100, 128, 100)),
      ("filtroRosso", new(120, 110, -10, -50, 0, 120)),
      ("filtroGiallo", new(120, 110, 40, -30, 0, 70))
   ];

   /// <summary>I colori pronti per la tinta, con la chiave del loro nome</summary>
   public static IReadOnlyList<(string Chiave, SKColor Colore)> TintePronte { get; } =
   [
      ("seppia", new(225, 211, 179)),
      ("seppiaIntensa", new(212, 172, 116)),
      ("oro", new(232, 198, 112)),
      ("selenio", new(196, 174, 190)),
      ("cianotipia", new(134, 176, 220)),
      ("platino", new(206, 210, 214))
   ];

   #endregion
}
