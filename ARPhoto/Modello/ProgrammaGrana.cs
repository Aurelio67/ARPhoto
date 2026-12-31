using System.Globalization;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// I conti di una <see cref="GranaImmagine"/> per Skia. Lo stesso numero si somma ai tre canali, in uno spazio di colori più largo: così anche un colore pieno ha una grana. Vicino al nero e al bianco
/// di ogni canale ce n'è sempre meno
/// </summary>
internal static class ProgrammaGrana
{
   //Quanto dista dal nero, e dal bianco, il tono da cui la grana è intera
   private const double Estremo = 0.05;

   private const string Conto = """
      uniform shader colori;
      uniform shader fine;
      uniform shader morbida;
      uniform float2 parti;
      uniform float quanta;

      float3 inLuce(float3 x) { return mix(x / 12.92, pow((x + 0.055) / 1.055, float3(2.4)), step(0.04045, x)); }
      float3 inTono(float3 x) { return mix(x * 12.92, 1.055 * pow(x, float3(1.0 / 2.4)) - 0.055, step(0.0031308, x)); }

      half4 main(float2 p) {
         float4 c = float4(colori.eval(p));
         float3 luce = inLuce(clamp(c.rgb / max(c.a, 0.001), 0.0, 1.0));
         float3 x = inTono(max(float3(dot(luce, float3(LARGHI0)), dot(luce, float3(LARGHI1)), dot(luce, float3(LARGHI2))), 0.0));
         float grana = quanta * clamp(parti.x * float(fine.eval(p).a) + parti.y * float(morbida.eval(p).a), -1.0, 1.0);
         luce = inLuce(clamp(x + grana * clamp(min(x, 1.0 - x) * PENDENZA, 0.0, 1.0), 0.0, 1.0));
         x = clamp(float3(dot(luce, float3(STRETTI0)), dot(luce, float3(STRETTI1)), dot(luce, float3(STRETTI2))), 0.0, 1.0);
         return half4(half3(inTono(x)), 1.0);
      }
      """;

   private static readonly Lazy<SKRuntimeEffect> _programma = new(() =>
   {
      double[] stretti = ProgrammaLuce.Inversa(ProgrammaLuce.Larghi);
      string testo = Conto.Replace("PENDENZA", Numero(1 / Estremo));
      for (int riga = 0; riga < 3; riga++)
      {
         testo = testo.Replace("LARGHI" + riga, Tre(ProgrammaLuce.Larghi, riga)).Replace("STRETTI" + riga, Tre(stretti, riga));
      }

      return SKRuntimeEffect.CreateShader(testo, out string errori) ?? throw new InvalidOperationException(errori);

      static string Numero(double v) => v.ToString("F8", CultureInfo.InvariantCulture);

      static string Tre(double[] v, int riga) => string.Join(", ", v.Skip(riga * 3).Take(3).Select(Numero));
   });

   /// <param name="quadro">Dove sta l'immagine intera, nelle misure in cui si disegna</param>
   public static SKShader Applica(GranaImmagine valori, SKShader colori, SKRect quadro)
   {
      SKSizeI vera = valori.Misura ?? new((int)Math.Round(quadro.Width), (int)Math.Round(quadro.Height));
      double grandezza = TesseraGrana.Grandezza(valori.Dimensione, vera.Width, vera.Height);
      float ruvida = valori.Ruvidita / (float)GranaImmagine.Massimo;
      using SKRuntimeEffectUniforms numeri = new(_programma.Value) { ["parti"] = new[] { 1 - ruvida, ruvida }, ["quanta"] = valori.Quantita / (float)GranaImmagine.Massimo };
      using SKShader fine = Stesa(fine: true), morbida = Stesa(fine: false);
      using SKRuntimeEffectChildren figli = new(_programma.Value) { ["colori"] = colori, ["fine"] = fine, ["morbida"] = morbida };
      return _programma.Value.ToShader(numeri, figli);

      //Un punto della tessera per ogni punto dell'immagine. In una miniatura ce ne stanno tanti in uno: se ne prende la media, come farebbe chi riduce l'immagine finita
      SKShader Stesa(bool fine)
      {
         float x = quadro.Width / vera.Width, y = quadro.Height / vera.Height;
         TesseraGrana tessera = TesseraGrana.Di(valori.Seme, grandezza, fine);
         bool intera = Math.Abs(x - 1) < 1e-4 && Math.Abs(y - 1) < 1e-4;
         (SKImage immagine, int volte) = tessera.Ridotta(intera ? 1 : 1 / Math.Max(x, y));
         SKMatrix posto = SKMatrix.CreateScaleTranslation(x * volte, y * volte, quadro.Left, quadro.Top);
         return immagine.ToRawShader(SKShaderTileMode.Repeat, SKShaderTileMode.Repeat, intera ? SKSamplingOptions.Default : new SKSamplingOptions(SKFilterMode.Linear), posto);
      }
   }
}
