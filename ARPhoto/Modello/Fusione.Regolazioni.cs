using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// I livelli di regolazione: non hanno colori loro, cambiano quelli che hanno sotto. Quello che c'è già si ricolora tutto, a parte, e poi entra nell'immagine
/// come un livello qualunque, con il metodo, l'opacità, la maschera e le opzioni della regolazione; la trasparenza di quello che c'è non cambia
/// </summary>
public static partial class Fusione
{
   //Un gruppo che attraversa e si prepara a parte: la regolazione cambia solo quello che il gruppo ha già. "prima" è il foglio com'era, e "gia" quanto copre il gruppo da solo:
   //con il primo si tolgono i colori che c'erano sotto, con il secondo si rimettono
   private const string SoloIlGruppo = """
      uniform shader foglio;
      uniform shader fondo;
      uniform shader gia;
      half4 main(float2 p) {
         float prima = float(gia.eval(p).a);
         return half4(half3(clamp(float3(foglio.eval(p).rgb) - float3(fondo.eval(p).rgb) * (1.0 - prima), 0.0, prima)), prima);
      }
      """;

   private static readonly Lazy<SKRuntimeEffect> _soloIlGruppo = new(() =>
      SKRuntimeEffect.CreateShader(SoloIlGruppo, out string errori) ?? throw new InvalidOperationException(errori));

   private static bool Regola(Livello livello) => livello.Contenuto is RegolazioneLivello;

   //Fra questi posti c'è una regolazione che si vede
   private static bool ConRegolazioni(IReadOnlyList<Livello> livelli, int da, int a) => livelli.Skip(da).Take(a - da).Any(l => l.Visibile && Regola(l));

   private static void RegolaIlGruppo(Foglio foglio, SKImage sotto, SKImage gia, Action<Foglio> disegna)
   {
      using SKImage prima = foglio.Adesso(), solo = foglio.AParte(null, t => t.SenzaMatrice(c =>
      {
         using SKShader colori = prima.ToShader(), fondo = sotto.ToShader(), copre = gia.ToShader();
         using SKRuntimeEffectUniforms valori = new(_soloIlGruppo.Value);
         using SKRuntimeEffectChildren figli = new(_soloIlGruppo.Value) { ["foglio"] = colori, ["fondo"] = fondo, ["gia"] = copre };
         using SKShader programma = _soloIlGruppo.Value.ToShader(valori, figli);
         using SKPaint pennello = new() { Shader = programma, BlendMode = SKBlendMode.Src };
         c.DrawRect(SKRect.Create(prima.Width, prima.Height), pennello);
      })), regolato = foglio.AParte(solo, disegna);
      foglio.SenzaMatrice(c =>
      {
         using SKPaint daCapo = new() { BlendMode = SKBlendMode.Src };
         c.DrawImage(sotto, 0, 0, daCapo);
         c.DrawImage(regolato, 0, 0);
      });
   }

   //I colori di quello che c'è sotto, cambiati e senza trasparenza. L'immagine è grande quanto la superficie, non quanto il documento: la matrice la rimette a posto
   private static SKShader Regolati(SKImage sotto, RegolazioneLivello regolazione, SKMatrix matrice)
   {
      using SKShader colori = sotto.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, SKSamplingOptions.Default, matrice.Invert());
      using SKColorFilter cambia = regolazione.Filtro();
      return colori.WithColorFilter(cambia);
   }
}
