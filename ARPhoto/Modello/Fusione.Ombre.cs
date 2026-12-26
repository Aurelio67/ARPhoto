using System.Collections.Concurrent;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Le ombre. Quella esterna sta sotto il livello: se lui la copre del tutto, o se deve vedersi attraverso di lui, si disegna prima, e lui si compone come sempre.
/// Altrimenti il livello si mescola con quello che c'è senza l'ombra, che si vede solo fuori dalla sua forma. Quella interna è una tinta sopra il livello
/// </summary>
public static partial class Fusione
{
   //La grana resta ferma rispetto al quadro. I valori bassi ne prendono poca: una sfumatura che finisce non si riempie di punti
   private const string Grana = """
      uniform shader forma;
      uniform float quanta;
      half4 main(float2 p) {
         float v = float(forma.eval(p).a);
         if (v <= 0.0) { return half4(0.0); }
         float3 q = fract(float3((floor(p) + 71.0).yxy) * 0.1031);
         q += dot(q, q.yzx + 33.33);
         float caso = fract((q.x + q.y) * q.z) * 2.0 - 1.0;
         return half4(0.0, 0.0, 0.0, clamp(min(v + caso * quanta, v * 8.3 + 0.016), 0.0, 1.0));
      }
      """;

   //Con i metodi in cui l'opacità agisce come riempimento lo fa anche la copertura: dove l'ombra sfuma il suo colore va verso quello neutro, invece di diventare trasparente
   private const string OmbraConRiempimento = """
      uniform float forza;
      float3 piena(float3 s, float pieno) { return 1.0 - pieno * (1.0 - s); }
      float3 media(float3 s, float pieno) { return 0.5 + pieno * (meta(s) - 0.5); }
      half4 main(half4 sopra, half4 sotto) {
         float pieno = forza * sopra.a;
         if (pieno <= 0.0) { return sotto; }
         float3 s = clamp(float3(sopra.rgb) / sopra.a, 0.0, 1.0);
         if (sotto.a <= 0.0) { return VUOTO; }
         float3 b = clamp(float3(sotto.rgb) / sotto.a, 0.0, 1.0);
         float3 r = clamp(pieno >= 1.0 ? INTERA : FORMULA, 0.0, 1.0) * sotto.a;
         return RISULTATO;
      }
      """;

   private static readonly ConcurrentDictionary<(MetodoFusione Metodo, bool Ritaglio), SKRuntimeEffect> _fusoriOmbra = new();

   private static readonly Lazy<SKRuntimeEffect> _grana = new(() =>
      SKRuntimeEffect.CreateShader(Grana, out string errori) ?? throw new InvalidOperationException(errori));

   /// <summary>Un'ombra pronta: la sua forma e di quanto si sposta</summary>
   private sealed record SagomaOmbra(Ombra Effetto, FormaOmbra Forma, int X, int Y);

   /// <summary>Le forme degli effetti di un livello che si uniscono mentre si compone. Senza <paramref name="Bordo"/> c'è solo un'ombra esterna, da disegnare prima di lui</summary>
   private sealed record Sagome(FormaTraccia? Bordo, SagomaOmbra? Esterna, SagomaOmbra? Interna);

   private static T? EffettoDi<T>(Livello livello) where T : EffettoLivello => livello.Effetti.Vuoto ? null : livello.Effetti.DaDisegnare.OfType<T>().LastOrDefault();

   //Ha effetti che non sono solo una tinta: la loro forma si prepara prima di comporre
   private static bool ConSagome(Livello livello) => !livello.Effetti.Vuoto && livello.Effetti.DaDisegnare.Any(e => e is Traccia or Ombra);

   private static Livello SenzaOmbra(Livello livello) => livello with { Effetti = livello.Effetti with { Elenco = [.. livello.Effetti.Elenco.Where(e => e is not OmbraEsterna)] } };

   private static void DisegnaOmbra(Foglio foglio, SagomaOmbra ombra, bool ritaglio)
   {
      Ombra effetto = ombra.Effetto;
      using SKImage immagine = ombra.Forma.Valori.Immagine();
      using SKShader ferma = immagine.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, SKSamplingOptions.Default, SKMatrix.CreateTranslation(ombra.X - ombra.Forma.Margine, ombra.Y - ombra.Forma.Margine));
      using SKShader? mossa = effetto.Disturbo > 0 ? ConGrana(ferma, effetto.Disturbo / 100f) : null;
      using SKShader colore = SKShader.CreateColor(effetto.Colore), tinta = SKShader.CreateCompose(colore, mossa ?? ferma, SKBlendMode.DstIn);
      SKRect zona = foglio.Tela.LocalClipBounds;
      if (effetto.Metodo == MetodoFusione.Dissolvi)
      {
         Puntini(foglio.Tela, tinta, zona, effetto.Opacita, ritaglio);
      }
      else
      {
         using SKPaint pennello = PennelloOmbra(effetto.Metodo, effetto.Opacita, ritaglio);
         pennello.Shader = tinta;
         foglio.Tela.DrawRect(zona, pennello);
      }

      GC.KeepAlive(ombra);

      static SKShader ConGrana(SKShader forma, float quanta)
      {
         using SKRuntimeEffectUniforms valori = new(_grana.Value) { ["quanta"] = quanta };
         using SKRuntimeEffectChildren figli = new(_grana.Value) { ["forma"] = forma };
         return _grana.Value.ToShader(valori, figli);
      }
   }

   private static SKPaint PennelloOmbra(MetodoFusione metodo, double opacita, bool ritaglio)
   {
      if (!_conRiempimento.Contains(metodo))
      {
         return Pennello(metodo, 1, opacita, ritaglio);
      }

      SKRuntimeEffect effetto = _fusoriOmbra.GetOrAdd((metodo, ritaglio), c => SKRuntimeEffect.CreateBlender(
         Comuni + OmbraConRiempimento.Replace("INTERA", Formula(c.Metodo)).Replace("FORMULA", FormulaRiempimento(c.Metodo).Replace("piena(s)", "piena(s, pieno)").Replace("media(s)", "media(s, pieno)"))
            .Replace("VUOTO", c.Ritaglio ? "sotto" : "half4(half3(s * pieno), pieno)")
            .Replace("RISULTATO", c.Ritaglio ? "half4(half3(r), sotto.a)" : "half4(half3(r + s * pieno * (1.0 - sotto.a)), sotto.a + pieno * (1.0 - sotto.a))"),
         out string errori) ?? throw new InvalidOperationException($"{c.Metodo}: {errori}"));
      using SKRuntimeEffectUniforms valori = new(effetto) { ["forza"] = (float)opacita };
      return new SKPaint { Blender = effetto.ToBlender(valori) };
   }

   //Quello che c'è sotto con l'ombra esterna del livello, che si vede fuori dalla sua forma
   private static SKImage? ConOmbra(Foglio foglio, Livello livello, SKImage sotto, bool ritaglio) =>
      foglio.Sagome(livello)?.Esterna is SagomaOmbra ombra ? foglio.AParte(sotto, t => DisegnaOmbra(t, ombra, ritaglio)) : null;

   //Quello con cui si mescola il livello: senza la sua ombra, se lui la fora
   private static SKImage Dietro(Livello livello, SKImage sotto, SKImage? ombrato) => ombrato is not null && EffettoDi<OmbraEsterna>(livello) is { Fora: false } ? ombrato : sotto;

   //Un livello che non fora la sua ombra e ha anche una traccia la lascia vedere due volte: chi riapre un documento deve ritrovare gli stessi colori
   private static SKImage? ConOmbraDoppia(Foglio foglio, Livello livello, SKImage ombrato, bool ritaglio) =>
      EffettoDi<OmbraEsterna>(livello) is { Fora: false } && EffettoDi<Traccia>(livello) is not null ? ConOmbra(foglio, livello, ombrato, ritaglio) : null;

   //L'ombra che il livello non fora si vede anche dove lui buca quelli sotto
   private static void OmbraNelBuco(Foglio foglio, Livello livello, bool ritaglio)
   {
      if (foglio.Sagome(livello)?.Esterna is { Effetto: OmbraEsterna { Fora: false } } ombra)
      {
         DisegnaOmbra(foglio, ombra, ritaglio);
      }
   }

   private static SagomaOmbra? Sagoma(Contenuto contenuto, Copertura forma, Ombra? ombra, double scala, byte intorno)
   {
      if (ombra is null)
      {
         return null;
      }

      bool dentro = ombra is OmbraInterna;
      double dimensione = ombra.Dimensione * scala, estensione = ombra.Estensione / 100.0;
      (int x, int y) = LuceGlobale.Spostamento(ombra.AngoloVisto, ombra.Distanza * scala);
      lock (contenuto)
      {
         int posto = dentro ? 1 : 0;
         if (contenuto.Ombre[posto] is not { } ultima || ultima.Forma != forma || ultima.Dimensione != dimensione || ultima.Estensione != estensione || ultima.Intorno != intorno)
         {
            contenuto.Ombre[posto] = ultima = (forma, dimensione, estensione, intorno, FormaOmbra.Crea(forma, dimensione, estensione, dentro, intorno));
         }

         return new(ombra, ultima.Ombra, x, y);
      }
   }

   //Disegnare l'ombra e poi il livello dà il risultato giusto: lui la copre del tutto dov'è pieno, oppure deve lasciarla vedere.
   //Un gruppo che attraversa va bene se il suo contenuto si mescola in Normale
   private static bool OmbraPrima(IReadOnlyList<Livello> livelli, int inizio, int posto, int fine)
   {
      Livello livello = livelli[posto];
      if (EffettoDi<OmbraEsterna>(livello) is not OmbraEsterna ombra || EffettoDi<Traccia>(livello) is not null || EffettoDi<OmbraInterna>(livello) is not null || livello.Ritaglio || !OmbraLibera(livello))
      {
         return false;
      }

      List<Livello> ritagliati = [.. livelli.Skip(posto + 1).Take(fine - posto - 1).Where(l => Presente(l, conRitagliati: false))];
      return livello.Metodo == MetodoFusione.Attraversa
         ? livello.Riempimento >= 1 && livello.Avanzata.RitagliatiInsieme && livelli.Skip(inizio).Take(posto - inizio).Concat(ritagliati).Where(l => l.Visibile).All(SiUnisce)
         : !ombra.Fora || (livello is { Metodo: MetodoFusione.Normale, Riempimento: >= 1 } && (livello.Avanzata.RitagliatiInsieme || ritagliati.Count == 0));
   }

   private static bool OmbraLibera(Livello livello) => !MascheraSopra(livello) && livello.Metodo != MetodoFusione.Dissolvi
      && livello.Avanzata is { Foratura: Foratura.Nessuna, TrasparenzaForma: true, Canali: CanaliFusione.Tutti } avanzata && !avanzata.ConSoglie;
}
