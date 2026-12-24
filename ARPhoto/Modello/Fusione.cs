using System.Collections.Concurrent;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// I metodi di fusione: il colore neutro di ognuno e la composizione della pila dei livelli.
/// Le formule lavorano in virgola mobile con programmi Skia (SkSL), uno per metodo, preparati la prima volta che servono.
/// </summary>
public static class Fusione
{
   //Righe disegnate da ogni attività: le strisce si compongono in parallelo
   private const int RigheStriscia = 256;

   private static readonly ConcurrentDictionary<(MetodoFusione Metodo, bool Ritaglio), SKBlender> _fusori = new();

   //Con un riempimento sotto il 100% questi metodi ammorbidiscono il colore del livello, invece di renderlo trasparente
   private static readonly HashSet<MetodoFusione> _conRiempimento =
   [
      MetodoFusione.ColoreBrucia, MetodoFusione.LineareBrucia, MetodoFusione.ColoreScherma, MetodoFusione.LineareScherma,
      MetodoFusione.LuceVivida, MetodoFusione.LuceLineare, MetodoFusione.MiscelaDura, MetodoFusione.Differenza
   ];

   private static readonly ConcurrentDictionary<(MetodoFusione Metodo, bool Ritaglio), SKRuntimeEffect> _fusoriRiempimento = new();
   private static readonly Lazy<SKRuntimeEffect> _dissolvi = new(() =>
      SKRuntimeEffect.CreateShader(Dissolvenza, out string errori) ?? throw new InvalidOperationException(errori));

   //Funzioni comuni. meta() porta il grigio 128 esattamente a metà: riempire con il grigio neutro non cambia niente
   private const string Comuni = """
      float3 meta(float3 s) { float3 v = s * 255.0; return mix(v / 256.0, (v - 128.0) / 254.0 + 0.5, step(127.5, v)); }
      float lum(float3 c) { return dot(c, float3(0.3, 0.59, 0.11)); }
      float sat(float3 c) { return max(c.r, max(c.g, c.b)) - min(c.r, min(c.g, c.b)); }
      float3 conLum(float3 c, float l) {
         c += l - lum(c);
         float n = min(c.r, min(c.g, c.b));
         float x = max(c.r, max(c.g, c.b));
         if (n < 0.0) { c = l + (c - l) * l / max(l - n, 0.00001); }
         if (x > 1.0) { c = l + (c - l) * (1.0 - l) / max(x - l, 0.00001); }
         return c;
      }
      float3 conSat(float3 c, float s) {
         float n = min(c.r, min(c.g, c.b));
         float d = max(c.r, max(c.g, c.b)) - n;
         return d <= 0.0 ? float3(0.0) : (c - n) * s / d;
      }
      float brucia(float b, float s) { return b >= 1.0 ? 1.0 : (s <= 0.0 ? 0.0 : 1.0 - min(1.0, (1.0 - b) / s)); }
      float scherma(float b, float s) { return b <= 0.0 ? 0.0 : (s >= 1.0 ? 1.0 : min(1.0, b / (1.0 - s))); }
      float vivida(float b, float s) { return s <= 0.0 ? 0.0 : s >= 1.0 ? 1.0 : s < 0.5 ? brucia(b, 2.0 * s) : scherma(b, 2.0 * s - 1.0); }
      float soffusa(float b, float s) {
         float chiaro = b <= 0.25 ? ((16.0 * b - 12.0) * b + 4.0) * b : sqrt(b);
         return s < 0.5 ? b - (1.0 - 2.0 * s) * b * (1.0 - b) : b + (2.0 * s - 1.0) * (chiaro - b);
      }
      float dura(float b, float s) { return b + s > (s < 0.5 ? 0.999 : 1.001) ? 1.0 : 0.0; }
      float dividi(float b, float s) { return s <= 0.0 ? (b <= 0.0 ? 0.0 : 1.0) : b / s; }
      float3 intensa(float3 b, float3 s) { return mix(2.0 * b * s, 1.0 - 2.0 * (1.0 - b) * (1.0 - s), step(0.5, s)); }

      """;

   //Puntini a caso ma sempre uguali nello stesso punto: quanti ne restano lo decide l'opacità
   private const string Dissolvenza = """
      uniform shader immagine;
      uniform float opacita;
      half4 main(float2 p) {
         half4 c = immagine.eval(p);
         float3 q = fract(float3(floor(p).xyx) * 0.1031);
         q += dot(q, q.yzx + 33.33);
         float caso = fract((q.x + q.y) * q.z);
         return c.a > 0.0 && c.a * opacita > caso ? half4(c.rgb / c.a, 1.0) : half4(0.0);
      }
      """;

   /// <summary>Il colore che con quel metodo non cambia i livelli sotto; null se il metodo non ne ha</summary>
   public static SKColor? ColoreNeutro(MetodoFusione metodo) => metodo switch
   {
      MetodoFusione.Scurisci or MetodoFusione.Moltiplica or MetodoFusione.ColoreBrucia or MetodoFusione.LineareBrucia
         or MetodoFusione.ColorePiuScuro or MetodoFusione.Dividi => SKColors.White,
      MetodoFusione.Schiarisci or MetodoFusione.Scolora or MetodoFusione.ColoreScherma or MetodoFusione.LineareScherma
         or MetodoFusione.ColorePiuChiaro or MetodoFusione.Differenza or MetodoFusione.Esclusione or MetodoFusione.Sottrai => SKColors.Black,
      MetodoFusione.Sovrapponi or MetodoFusione.LuceSoffusa or MetodoFusione.LuceIntensa or MetodoFusione.LuceVivida
         or MetodoFusione.LuceLineare or MetodoFusione.LucePuntiforme => new SKColor(128, 128, 128),
      _ => null
   };

   /// <summary>Compone i livelli visibili, dal basso, su una bitmap grande quanto il documento</summary>
   public static void Componi(IReadOnlyList<Livello> livelli, SKBitmap risultato)
   {
      int larghezza = risultato.Width, altezza = risultato.Height, passo = risultato.RowBytes;
      IntPtr pixel = risultato.GetPixels();
      _ = Parallel.For(0, (altezza + RigheStriscia - 1) / RigheStriscia, n =>
      {
         int alto = n * RigheStriscia;
         SKImageInfo info = new(larghezza, Math.Min(RigheStriscia, altezza - alto), risultato.ColorType, risultato.AlphaType);
         using SKSurface striscia = SKSurface.Create(info, pixel + ((nint)alto * passo), passo);
         striscia.Canvas.Clear(SKColors.Transparent);
         striscia.Canvas.Translate(0, -alto);
         Disegna(striscia.Canvas, livelli, null);
      });
   }

   /// <summary>
   /// Disegna la pila su una tela; con <paramref name="destinazione"/> ogni livello è ridotto a quel rettangolo (miniature).
   /// Un livello ritagliato si vede solo dov'è il primo livello, o gruppo, non ritagliato sotto di lui, e sparisce se quello è nascosto
   /// </summary>
   public static void Disegna(SKCanvas tela, IReadOnlyList<Livello> livelli, SKRect? destinazione) => Disegna(tela, livelli, 0, livelli.Count, 0, destinazione);

   //Il tratto della pila da un posto a un altro (escluso), con i livelli e i gruppi che stanno a quella profondità
   private static void Disegna(SKCanvas tela, IReadOnlyList<Livello> livelli, int da, int a, int profondita, SKRect? destinazione)
   {
      for (int i = da; i < a;)
      {
         int inizio = i, posto = Prossimo(i);
         Livello fondo = livelli[posto];
         List<Livello> ritagliati = [];
         i = posto + 1;
         while (i < a && livelli[i] is { Ritaglio: true } ritagliato && ritagliato.Profondita == profondita)
         {
            if (Presente(ritagliato))
            {
               ritagliati.Add(ritagliato);
            }

            i++;
         }

         if (!Presente(fondo))
         {
            continue;
         }

         if (ritagliati.Count == 0)
         {
            Elemento(tela, fondo, fondo.Metodo, fondo.Opacita, fondo.Riempimento);
            continue;
         }

         if (fondo.Metodo == MetodoFusione.Attraversa)
         {
            //Non c'è un'unione a parte: anche i ritagliati si mescolano con quello che c'è sotto, ma solo dov'è il contenuto del gruppo
            Gruppo(tela, t =>
            {
               Disegna(t, livelli, inizio, posto, profondita + 1, destinazione);
               foreach (Livello livello in ritagliati)
               {
                  Gruppo(t, r => NellaForma(r, livello), livello.Metodo, livello.Opacita, livello.Riempimento);
               }
            }, MetodoFusione.Attraversa, fondo.Opacita, fondo.Riempimento);
            continue;
         }

         //Il fondo e i suoi ritagliati si uniscono fra loro, poi entrano nell'immagine con il metodo, l'opacità e il riempimento del fondo
         bool dissolvi = fondo.Metodo == MetodoFusione.Dissolvi;
         using SKPaint insieme = Pennello(dissolvi ? MetodoFusione.Normale : fondo.Metodo, dissolvi ? 1 : fondo.Opacita, dissolvi ? 1 : fondo.Riempimento, ritaglio: false);
         _ = tela.SaveLayer(insieme);
         Elemento(tela, fondo, dissolvi ? MetodoFusione.Dissolvi : MetodoFusione.Normale, dissolvi ? fondo.Opacita : 1, dissolvi ? fondo.Riempimento : 1);
         foreach (Livello livello in ritagliati)
         {
            Livello(tela, livello, destinazione, livello.Metodo, livello.Opacita, livello.Riempimento, ritaglio: true);
         }

         tela.Restore();

         void NellaForma(SKCanvas dove, Livello livello)
         {
            Livello(dove, livello, destinazione, MetodoFusione.Normale, 1, 1, ritaglio: false);
            using SKPaint forma = new() { BlendMode = SKBlendMode.DstIn };
            _ = dove.SaveLayer(forma);
            Disegna(dove, livelli, inizio, posto, profondita + 1, destinazione);
            dove.Restore();
         }

         void Elemento(SKCanvas dove, Livello livello, MetodoFusione metodo, double opacita, double riempimento)
         {
            if (livello.Gruppo)
            {
               Gruppo(dove, t => Disegna(t, livelli, inizio, posto, profondita + 1, destinazione), metodo, opacita, riempimento);
            }
            else
            {
               Livello(dove, livello, destinazione, metodo, opacita, riempimento, ritaglio: false);
            }
         }
      }

      //Il livello o il gruppo di questa profondità che comincia qui: il contenuto di un gruppo viene prima di lui
      int Prossimo(int i)
      {
         while (i < a - 1 && livelli[i].Profondita > profondita)
         {
            i++;
         }

         return i;
      }
   }

   /// <summary>
   /// Un gruppo che attraversa mescola i suoi livelli direttamente con quello che c'è sotto; con meno del 100% si vede una via di mezzo fra prima e dopo.
   /// Con gli altri metodi il contenuto si unisce da solo, e poi entra nell'immagine come un livello
   /// </summary>
   private static void Gruppo(SKCanvas tela, Action<SKCanvas> contenuto, MetodoFusione metodo, double opacita, double riempimento)
   {
      double insieme = opacita * riempimento;
      if (metodo == MetodoFusione.Attraversa && insieme >= 1)
      {
         contenuto(tela);
         return;
      }

      if (metodo == MetodoFusione.Attraversa)
      {
         using SKBlender mescola = SKBlender.CreateArithmetic(0, (float)insieme, (float)(1 - insieme), 0, true);
         using SKPaint via = new() { Blender = mescola };
         _ = tela.SaveLayer(new SKCanvasSaveLayerRec { Paint = via, Flags = SKCanvasSaveLayerRecFlags.InitializeWithPrevious });
         contenuto(tela);
         tela.Restore();
         return;
      }

      if (metodo != MetodoFusione.Dissolvi)
      {
         using SKPaint pennello = Pennello(metodo, opacita, riempimento, ritaglio: false);
         _ = tela.SaveLayer(pennello);
         contenuto(tela);
         tela.Restore();
         return;
      }

      //I puntini si scelgono sul contenuto già unito, che si disegna a parte; la posizione è quella nel documento, uguale in ogni striscia
      SKRectI zona = tela.DeviceClipBounds;
      SKMatrix matrice = tela.TotalMatrix;
      using SKSurface parte = SKSurface.Create(new SKImageInfo(zona.Width, zona.Height, SKColorType.Bgra8888, SKAlphaType.Premul));
      parte.Canvas.Clear(SKColors.Transparent);
      parte.Canvas.SetMatrix(SKMatrix.CreateTranslation(-zona.Left, -zona.Top).PreConcat(matrice));
      contenuto(parte.Canvas);
      using SKImage unito = parte.Snapshot();
      using SKShader originale = unito.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, SKSamplingOptions.Default,
         matrice.Invert().PreConcat(SKMatrix.CreateTranslation(zona.Left, zona.Top)));
      Puntini(tela, originale, matrice.Invert().MapRect(zona), opacita * riempimento, ritaglio: false);
   }

   //Senza riempimento il contenuto non cambia niente, con nessun metodo. Gli stili di livello si vedranno lo stesso: con loro va rivisto
   private static bool Presente(Livello livello) => livello is { Visibile: true, Opacita: > 0, Riempimento: > 0 };

   private static void Livello(SKCanvas tela, Livello livello, SKRect? destinazione, MetodoFusione metodo, double opacita, double riempimento, bool ritaglio)
   {
      //L'immagine legge direttamente i pixel del livello, senza copiarli
      using SKPixmap mappa = livello.Pixel.PeekPixels();
      using SKImage immagine = SKImage.FromPixels(mappa);
      SKSamplingOptions campionamento = destinazione is null ? SKSamplingOptions.Default : new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);
      SKRect rettangolo = destinazione ?? SKRect.Create(immagine.Width, immagine.Height);
      if (metodo != MetodoFusione.Dissolvi)
      {
         using SKPaint pennello = Pennello(metodo, opacita, riempimento, ritaglio);
         tela.DrawImage(immagine, rettangolo, campionamento, pennello);
         return;
      }

      using SKShader originale = immagine.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, campionamento,
         SKMatrix.CreateScale(rettangolo.Width / immagine.Width, rettangolo.Height / immagine.Height));
      Puntini(tela, originale, rettangolo, opacita * riempimento, ritaglio);
   }

   private static void Puntini(SKCanvas tela, SKShader originale, SKRect rettangolo, double opacita, bool ritaglio)
   {
      using SKRuntimeEffectUniforms valori = new(_dissolvi.Value) { ["opacita"] = (float)opacita };
      using SKRuntimeEffectChildren figli = new(_dissolvi.Value) { ["immagine"] = originale };
      using SKShader puntini = _dissolvi.Value.ToShader(valori, figli);
      using SKPaint aPuntini = Pennello(MetodoFusione.Normale, 1, 1, ritaglio);
      aPuntini.Shader = puntini;
      tela.DrawRect(rettangolo, aPuntini);
   }

   private static SKPaint Pennello(MetodoFusione metodo, double opacita, double riempimento, bool ritaglio)
   {
      if (riempimento < 1 && _conRiempimento.Contains(metodo))
      {
         SKRuntimeEffect effetto = _fusoriRiempimento.GetOrAdd((metodo, ritaglio), chiave => Compila(chiave.Metodo, chiave.Ritaglio, conRiempimento: true));
         using SKRuntimeEffectUniforms valori = new(effetto) { ["pieno"] = (float)riempimento };
         return new SKPaint { Color = SKColors.White.WithAlpha((byte)Math.Round(opacita * 255)), Blender = effetto.ToBlender(valori) };
      }

      SKPaint pennello = new() { Color = SKColors.White.WithAlpha((byte)Math.Round(opacita * riempimento * 255)) };
      if (metodo is not (MetodoFusione.Normale or MetodoFusione.Attraversa))
      {
         pennello.Blender = _fusori.GetOrAdd((metodo, ritaglio), chiave => Fusore(chiave.Metodo, chiave.Ritaglio));
      }
      else if (ritaglio)
      {
         pennello.BlendMode = SKBlendMode.SrcATop;
      }

      return pennello;
   }

   //b = colore sotto, s = colore del livello, da 0 a 1 e non premoltiplicati
   private static string Formula(MetodoFusione metodo) => metodo switch
   {
      MetodoFusione.Scurisci => "min(b, s)",
      MetodoFusione.Moltiplica => "b * s",
      MetodoFusione.ColoreBrucia => "float3(brucia(b.r, s.r), brucia(b.g, s.g), brucia(b.b, s.b))",
      MetodoFusione.LineareBrucia => "b + s - 1.0",
      MetodoFusione.ColorePiuScuro => "lum(s) < lum(b) ? s : b",
      MetodoFusione.Schiarisci => "max(b, s)",
      MetodoFusione.Scolora => "b + s - b * s",
      MetodoFusione.ColoreScherma => "float3(scherma(b.r, s.r), scherma(b.g, s.g), scherma(b.b, s.b))",
      MetodoFusione.LineareScherma => "b + s",
      MetodoFusione.ColorePiuChiaro => "lum(s) > lum(b) ? s : b",
      MetodoFusione.Sovrapponi => "intensa(meta(s), b)",
      MetodoFusione.LuceSoffusa => "float3(soffusa(b.r, meta(s).r), soffusa(b.g, meta(s).g), soffusa(b.b, meta(s).b))",
      MetodoFusione.LuceIntensa => "intensa(b, meta(s))",
      MetodoFusione.LuceVivida => "float3(vivida(b.r, meta(s).r), vivida(b.g, meta(s).g), vivida(b.b, meta(s).b))",
      MetodoFusione.LuceLineare => "b + 2.0 * meta(s) - 1.0",
      MetodoFusione.LucePuntiforme => "mix(min(b, 2.0 * meta(s)), max(b, 2.0 * meta(s) - 1.0), step(0.5, meta(s)))",
      MetodoFusione.MiscelaDura => "float3(dura(b.r, s.r), dura(b.g, s.g), dura(b.b, s.b))",
      MetodoFusione.Differenza => "abs(b - s)",
      MetodoFusione.Esclusione => "b + s - 2.0 * b * s",
      MetodoFusione.Sottrai => "b - s",
      MetodoFusione.Dividi => "float3(dividi(b.r, s.r), dividi(b.g, s.g), dividi(b.b, s.b))",
      MetodoFusione.Tonalita => "conLum(conSat(s, sat(b)), lum(b))",
      MetodoFusione.Saturazione => "conLum(conSat(b, sat(s)), lum(b))",
      MetodoFusione.Colore => "conLum(s, lum(b))",
      MetodoFusione.Luminosita => "conLum(b, lum(s))",
      _ => "s"
   };

   //Come Formula, con il colore del livello portato verso quello neutro del metodo: "pieno" è il riempimento, da 0 a 1 (1 escluso)
   private static string FormulaRiempimento(MetodoFusione metodo) => metodo switch
   {
      MetodoFusione.ColoreBrucia => "float3(brucia(b.r, piena(s).r), brucia(b.g, piena(s).g), brucia(b.b, piena(s).b))",
      MetodoFusione.LineareBrucia => "b + piena(s) - 1.0",
      MetodoFusione.ColoreScherma => "float3(scherma(b.r, pieno * s.r), scherma(b.g, pieno * s.g), scherma(b.b, pieno * s.b))",
      MetodoFusione.LineareScherma => "b + pieno * s",
      MetodoFusione.LuceVivida => "float3(vivida(b.r, media(s).r), vivida(b.g, media(s).g), vivida(b.b, media(s).b))",
      MetodoFusione.LuceLineare => "b + 2.0 * media(s) - 1.0",
      MetodoFusione.MiscelaDura => "(b - pieno * (1.0 - s)) / (1.0 - pieno)",
      MetodoFusione.Differenza => "abs(b - pieno * s)",
      _ => throw new ArgumentOutOfRangeException(nameof(metodo), metodo, null)
   };

   private static SKBlender Fusore(MetodoFusione metodo, bool ritaglio)
   {
      using SKRuntimeEffect effetto = Compila(metodo, ritaglio, conRiempimento: false);
      return effetto.ToBlender();
   }

   //Dove i due livelli si incontrano vale la formula, altrove il colore di quello che c'è. Con il ritaglio la trasparenza resta quella del fondo
   //Con il riempimento il livello da solo è più trasparente, ma sull'altro la formula vale per intero: ci pensa già il colore
   private static SKRuntimeEffect Compila(MetodoFusione metodo, bool ritaglio, bool conRiempimento)
   {
      string valore = conRiempimento
         ? "uniform float pieno;\nfloat3 piena(float3 s) { return 1.0 - pieno * (1.0 - s); }\nfloat3 media(float3 s) { return 0.5 + pieno * (meta(s) - 0.5); }\n"
         : "const float pieno = 1.0;\n";
      string programma = Comuni + valore + $$"""
         half4 main(half4 sopra, half4 sotto) {
            if (sopra.a <= 0.0) { return sotto; }
            if (sotto.a <= 0.0) { return {{(ritaglio ? "sotto" : "sopra * half(pieno)")}}; }
            float3 s = clamp(float3(sopra.rgb) / sopra.a, 0.0, 1.0);
            float3 b = clamp(float3(sotto.rgb) / sotto.a, 0.0, 1.0);
            float3 r = clamp({{(conRiempimento ? FormulaRiempimento(metodo) : Formula(metodo))}}, 0.0, 1.0);
            float3 insieme = r * sopra.a * sotto.a + sotto.rgb * (1.0 - sopra.a);
            return {{(ritaglio
               ? "half4(half3(insieme), sotto.a)"
               : "half4(half3(insieme + sopra.rgb * pieno * (1.0 - sotto.a)), sotto.a + sopra.a * pieno * (1.0 - sotto.a))")}};
         }
         """;
      return SKRuntimeEffect.CreateBlender(programma, out string errori) ?? throw new InvalidOperationException($"{metodo}: {errori}");
   }
}
