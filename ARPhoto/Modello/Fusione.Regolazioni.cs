using System.Collections.Concurrent;
using ARPhoto.Enums;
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

   //Un effetto di quella regolazione, con un metodo: si mescola anche con quello che c'è sotto al gruppo, come un livello del gruppo ("mescolaSulFoglio"), e del risultato resta solo la parte del gruppo
   private const string EffettoNelGruppo = """
      uniform shader tinta;
      half4 main(float2 p) {
         float4 s = float4(tinta.eval(p)), d = float4(sotto.eval(p));
         float parte = pieno * s.a;
         return half4(parte <= 0.0 ? d : mescolaNelSolo(colore(s), parte, 1.0, d, float4(fondo.eval(p)), forma.eval(p).a > 0.0));
      }
      """;

   //"foglio" è il gruppo da solo, e "k" quello che c'è sotto: si toglie quanto ne resta scoperto. Se nel gruppo sotto la regolazione non c'è nessun livello ("vuoto") il colore si mescola con il nero
   private const string MescolaNelSolo = """
      float4 mescolaNelSolo(float3 c, float parte, float f, float4 foglio, float4 k, bool vuoto) {
         if (vuoto && foglio.a <= 0.0) {
            float3 y = mescola(float4(c, 1.0), float4(0.0, 0.0, 0.0, 1.0), 1.0).rgb;
            return float4(clamp((y + (1.0 - parte) * c) / (2.0 - parte), 0.0, 1.0), 1.0) * parte * f;
         }
         float4 r = mescolaSulFoglio(c, parte, f, foglio, k, foglio.a);
         float dopo = foglio.a + parte * f * (1.0 - foglio.a);
         return float4(clamp(r.rgb - k.rgb * (1.0 - dopo), 0.0, dopo), dopo);
      }

      """;

   private static readonly ConcurrentDictionary<MetodoFusione, SKRuntimeEffect> _effettiNelGruppo = new();

   private static readonly Lazy<SKRuntimeEffect> _soloIlGruppo = new(() =>
      SKRuntimeEffect.CreateShader(SoloIlGruppo, out string errori) ?? throw new InvalidOperationException(errori));

   private static bool Regola(Livello livello) => livello.Contenuto is RegolazioneLivello;

   //Fra questi posti c'è una regolazione che si vede
   private static bool ConRegolazioni(IReadOnlyList<Livello> livelli, int da, int a) => livelli.Skip(da).Take(a - da).Any(l => l.Visibile && Regola(l));

   //Prima di questo posto il gruppo ha un livello che si vede, anche senza pixel: le regolazioni senza effetti, i gruppi vuoti e i livelli con l'opacità a zero non contano
   private static bool ConLivelliPrima(IReadOnlyList<Livello> livelli, int da, int fino)
   {
      for (int i = fino - 1; i >= da; i--)
      {
         Livello livello = livelli[i];
         if (livello is { Visibile: true, Gruppo: false, Ritaglio: false, Opacita: > 0 } && (!Regola(livello) || livello.Effetti.SiVedono))
         {
            return true;
         }

         //Il contenuto di un gruppo nascosto non si vede
         while (livello is { Gruppo: true, Visibile: false } && i > da && livelli[i - 1].Profondita > livello.Profondita)
         {
            i--;
         }
      }

      return false;
   }

   private static void RegolaIlGruppo(Foglio foglio, Livello regolazione, SKImage sotto, SKImage gia, bool vuoto, Action<Foglio> disegna)
   {
      //Con una sfumatura, un'ombra o un altro effetto che non è solo un colore il gruppo non conta come vuoto, e neppure se la regolazione lo buca
      vuoto &= regolazione.Avanzata.Foratura == Foratura.Nessuna && regolazione.Effetti.DaDisegnare.All(e => e is SovrapposizioneColore or Traccia { Riempimento: RiempimentoTraccia.Colore });
      using ColoriDelGruppo colori = new(regolazione, sotto, gia, vuoto ? NelGruppo.Vuoto : NelGruppo.DaSolo);
      using SKImage prima = foglio.Adesso(), solo = foglio.AParte(null, t => t.SenzaMatrice(c =>
      {
         using SKShader adesso = prima.ToShader(), fondo = sotto.ToShader(), copre = gia.ToShader();
         using SKRuntimeEffectUniforms valori = new(_soloIlGruppo.Value);
         using SKRuntimeEffectChildren figli = new(_soloIlGruppo.Value) { ["foglio"] = adesso, ["fondo"] = fondo, ["gia"] = copre };
         using SKShader programma = _soloIlGruppo.Value.ToShader(valori, figli);
         using SKPaint pennello = new() { Shader = programma, BlendMode = SKBlendMode.Src };
         c.DrawRect(SKRect.Create(prima.Width, prima.Height), pennello);
      })), regolato = foglio.AParte(solo, disegna, conColori: colori);
      foglio.SenzaMatrice(c =>
      {
         using SKPaint daCapo = new() { BlendMode = SKBlendMode.Src };
         c.DrawImage(sotto, 0, 0, daCapo);
         c.DrawImage(regolato, 0, 0);
      });
   }

   //Una tinta, una sfumatura, un'ombra o un bagliore di una regolazione che cambia solo il gruppo
   private static void StendiNelGruppo(Foglio foglio, SKShader tinta, MetodoFusione metodo, double opacita, SKImage sotto, bool vuoto = false)
   {
      SKRuntimeEffect effetto = _effettiNelGruppo.GetOrAdd(metodo, m => CompilaAvanzato(MescolaNelGruppo(m) + MescolaNelSolo + EffettoNelGruppo));
      SKMatrix inversa = foglio.Tela.TotalMatrix.Invert();
      using SKImage adesso = foglio.Adesso();
      using SKShader disopra = Posto(adesso), disotto = Posto(sotto), nero = SKShader.CreateColor(vuoto ? SKColors.Black : SKColors.Transparent);
      using SKRuntimeEffectUniforms valori = new(effetto) { ["pieno"] = (float)opacita };
      using SKRuntimeEffectChildren figli = new(effetto) { ["tinta"] = tinta, ["sotto"] = disopra, ["fondo"] = disotto, ["forma"] = nero };
      using SKShader programma = effetto.ToShader(valori, figli);
      using SKPaint pennello = new() { Shader = programma, BlendMode = SKBlendMode.Src };
      foglio.Tela.DrawRect(foglio.Tela.LocalClipBounds, pennello);

      SKShader Posto(SKImage immagine) => immagine.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, SKSamplingOptions.Default, inversa);
   }

   //I colori di quello che c'è sotto, cambiati e senza trasparenza. L'immagine è grande quanto la superficie, non quanto il documento: la matrice la rimette a posto
   private static SKShader Regolati(SKImage sotto, RegolazioneLivello regolazione, SKMatrix matrice, SKRect quadro)
   {
      using SKShader colori = sotto.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, SKSamplingOptions.Default, matrice.Invert());
      return regolazione.Applica(colori, quadro);
   }

   //Luce, e Chiarezza e rimozione foschia, fanno cose diverse secondo com'è l'immagine sotto, e qui si disegna una striscia alla volta: prima di cominciare si guarda l'immagine intera. Di quella Grana vuole solo le misure
   private static IReadOnlyList<Livello> ConLuci(IReadOnlyList<Livello> livelli)
   {
      List<Livello>? nuovi = null;
      //Dal basso: quella più alta guarda anche quello che ha fatto la più bassa
      for (int i = 0; i < livelli.Count; i++)
      {
         if (livelli[i] is { Visibile: true, Opacita: > 0, Contenuto: LuceImmagine { Neutra: false, Pronta: null } luce } livello)
         {
            nuovi ??= [.. livelli];
            LuceImmagine valori = luce.NeiLimiti();
            ScenaLuce scena = valori.GuardaLaScena ? ScenaLuce.Sotto(RegolazioneLivelli.Sotto(nuovi, i), livello.Pixel.Width, livello.Pixel.Height) : ScenaLuce.Media;
            nuovi[i] = livello with { Contenuto = valori with { Pronta = new(valori, scena) } };
         }
         else if (livelli[i] is { Visibile: true, Opacita: > 0, Contenuto: ChiarezzaFoschia { Neutra: false, Pronta: null } chiarezza } altro)
         {
            nuovi ??= [.. livelli];
            ChiarezzaFoschia valori = chiarezza.NeiLimiti();
            nuovi[i] = altro with { Contenuto = valori with { Pronta = new(valori, ScenaLuce.Sotto(RegolazioneLivelli.Sotto(nuovi, i), altro.Pixel.Width, altro.Pixel.Height)) } };
         }
         else if (livelli[i] is { Visibile: true, Opacita: > 0, Contenuto: GranaImmagine { Neutra: false, Misura: null } grana } conGrana)
         {
            //In una miniatura i punti devono essere quelli dell'immagine vera
            nuovi ??= [.. livelli];
            nuovi[i] = conGrana with { Contenuto = grana with { Misura = conGrana.Pixel.Info.Size } };
         }
      }

      return nuovi ?? livelli;
   }
}
