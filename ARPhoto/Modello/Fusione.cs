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
   /// Un livello ritagliato si vede solo dov'è il primo livello non ritagliato sotto di lui, e sparisce se quello è nascosto
   /// </summary>
   public static void Disegna(SKCanvas tela, IReadOnlyList<Livello> livelli, SKRect? destinazione)
   {
      for (int i = 0; i < livelli.Count;)
      {
         Livello fondo = livelli[i];
         int fine = i + 1;
         while (fine < livelli.Count && livelli[fine].Ritaglio)
         {
            fine++;
         }

         List<Livello> ritagliati = [.. livelli.Skip(i + 1).Take(fine - i - 1).Where(Presente)];
         i = fine;
         if (!Presente(fondo))
         {
            continue;
         }

         if (ritagliati.Count == 0)
         {
            Livello(tela, fondo, destinazione, fondo.Metodo, fondo.Opacita, ritaglio: false);
            continue;
         }

         //Il fondo e i suoi ritagliati si uniscono fra loro, poi entrano nell'immagine con il metodo e l'opacità del fondo
         bool dissolvi = fondo.Metodo == MetodoFusione.Dissolvi;
         using SKPaint gruppo = Pennello(dissolvi ? MetodoFusione.Normale : fondo.Metodo, dissolvi ? 1 : fondo.Opacita, ritaglio: false);
         _ = tela.SaveLayer(gruppo);
         Livello(tela, fondo, destinazione, dissolvi ? MetodoFusione.Dissolvi : MetodoFusione.Normale, dissolvi ? fondo.Opacita : 1, ritaglio: false);
         foreach (Livello livello in ritagliati)
         {
            Livello(tela, livello, destinazione, livello.Metodo, livello.Opacita, ritaglio: true);
         }

         tela.Restore();
      }
   }

   private static bool Presente(Livello livello) => livello is { Visibile: true, Opacita: > 0 };

   private static void Livello(SKCanvas tela, Livello livello, SKRect? destinazione, MetodoFusione metodo, double opacita, bool ritaglio)
   {
      //L'immagine legge direttamente i pixel del livello, senza copiarli
      using SKPixmap mappa = livello.Pixel.PeekPixels();
      using SKImage immagine = SKImage.FromPixels(mappa);
      SKSamplingOptions campionamento = destinazione is null ? SKSamplingOptions.Default : new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);
      SKRect rettangolo = destinazione ?? SKRect.Create(immagine.Width, immagine.Height);
      if (metodo != MetodoFusione.Dissolvi)
      {
         using SKPaint pennello = Pennello(metodo, opacita, ritaglio);
         tela.DrawImage(immagine, rettangolo, campionamento, pennello);
         return;
      }

      using SKShader originale = immagine.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, campionamento,
         SKMatrix.CreateScale(rettangolo.Width / immagine.Width, rettangolo.Height / immagine.Height));
      using SKRuntimeEffectUniforms valori = new(_dissolvi.Value) { ["opacita"] = (float)opacita };
      using SKRuntimeEffectChildren figli = new(_dissolvi.Value) { ["immagine"] = originale };
      using SKShader puntini = _dissolvi.Value.ToShader(valori, figli);
      using SKPaint aPuntini = Pennello(MetodoFusione.Normale, 1, ritaglio);
      aPuntini.Shader = puntini;
      tela.DrawRect(rettangolo, aPuntini);
   }

   private static SKPaint Pennello(MetodoFusione metodo, double opacita, bool ritaglio)
   {
      SKPaint pennello = new() { Color = SKColors.White.WithAlpha((byte)Math.Round(opacita * 255)) };
      if (metodo != MetodoFusione.Normale)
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

   //Dove i due livelli si incontrano vale la formula, altrove il colore di quello che c'è. Con il ritaglio la trasparenza resta quella del fondo
   private static SKBlender Fusore(MetodoFusione metodo, bool ritaglio)
   {
      string programma = Comuni + $$"""
         half4 main(half4 sopra, half4 sotto) {
            if (sopra.a <= 0.0) { return sotto; }
            if (sotto.a <= 0.0) { return {{(ritaglio ? "sotto" : "sopra")}}; }
            float3 s = clamp(float3(sopra.rgb) / sopra.a, 0.0, 1.0);
            float3 b = clamp(float3(sotto.rgb) / sotto.a, 0.0, 1.0);
            float3 r = clamp({{Formula(metodo)}}, 0.0, 1.0);
            float3 insieme = r * sopra.a * sotto.a + sotto.rgb * (1.0 - sopra.a);
            return {{(ritaglio
               ? "half4(half3(insieme), sotto.a)"
               : "half4(half3(insieme + sopra.rgb * (1.0 - sotto.a)), sopra.a + sotto.a - sopra.a * sotto.a)")}};
         }
         """;
      using SKRuntimeEffect effetto = SKRuntimeEffect.CreateBlender(programma, out string errori) ?? throw new InvalidOperationException($"{metodo}: {errori}");
      return effetto.ToBlender();
   }
}
