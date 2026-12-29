using System.Collections.Concurrent;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Gli effetti di livello. Quando sono soltanto una tinta dei pixel del livello passano da un filtro di colore, insieme al livello stesso;
/// negli altri casi si disegnano sopra il livello già mescolato con quello che c'è sotto, e alla fine tutto prende la sua forma (<c>Fusione.Avanzata</c>)
/// </summary>
public static partial class Fusione
{
   private static readonly ConcurrentDictionary<(MetodoFusione Metodo, bool ConRiempimento), SKRuntimeEffect> _tinte = new();

   //Un effetto con il suo metodo sul colore del livello, che tiene la sua trasparenza. L'opacità di un effetto agisce come il riempimento di un livello:
   //con i metodi di _conRiempimento ammorbidisce la tinta, invece di renderla trasparente
   private const string TintaConMetodo = """
      uniform float3 tinta;
      uniform float pieno;
      FUNZIONI
      half4 main(half4 c) {
         if (c.a <= 0.0) { return c; }
         float3 s = tinta;
         float3 b = clamp(float3(c.rgb) / c.a, 0.0, 1.0);
         float3 r = clamp(FORMULA, 0.0, 1.0);
         return half4(half3(mix(b, r, OPACITA) * c.a), c.a);
      }
      """;

   /// <summary>
   /// Gli effetti cambiano solo il colore dei pixel, prima che il livello entri nell'immagine: fanno parte di lui, oppure lui copre del tutto quello che ha sotto
   /// </summary>
   private static bool SoloTinta(Livello livello) => !livello.Effetti.SiVedono
      || (livello.Avanzata.TrasparenzaForma && livello.Metodo != MetodoFusione.Dissolvi && livello.Effetti.DaDisegnare.All(e => e is SovrapposizioneColore && e.Metodo != MetodoFusione.Dissolvi)
         && (livello.Avanzata.EffettiInsieme || livello is { Metodo: MetodoFusione.Normale or MetodoFusione.Attraversa, Riempimento: >= 1 }));

   /// <summary>Gli effetti come filtro di colore, dal più basso al più alto; null se il livello non ne ha</summary>
   private static SKColorFilter? Tinta(Livello livello)
   {
      SKColorFilter? tutti = null;
      foreach (SovrapposizioneColore effetto in livello.Effetti.DaDisegnare.OfType<SovrapposizioneColore>())
      {
         SKColorFilter questo = Tinta(effetto);
         if (tutti is null)
         {
            tutti = questo;
            continue;
         }

         using (questo)
         using (SKColorFilter precedenti = tutti)
         {
            tutti = SKColorFilter.CreateCompose(questo, precedenti);
         }
      }

      return tutti;
   }

   private static SKColorFilter Tinta(SovrapposizioneColore effetto)
   {
      if (effetto.Metodo == MetodoFusione.Normale)
      {
         return SKColorFilter.CreateBlendMode(effetto.Colore.WithAlpha((byte)Math.Round(effetto.Opacita * 255)), SKBlendMode.SrcATop);
      }

      SKRuntimeEffect programma = _tinte.GetOrAdd((effetto.Metodo, effetto.Opacita < 1 && _conRiempimento.Contains(effetto.Metodo)), c => SKRuntimeEffect.CreateColorFilter(
         Comuni + TintaConMetodo.Replace("FUNZIONI", c.ConRiempimento ? FunzioniRiempimento : string.Empty)
            .Replace("FORMULA", c.ConRiempimento ? FormulaRiempimento(c.Metodo) : Formula(c.Metodo)).Replace("OPACITA", c.ConRiempimento ? "1.0" : "pieno"),
         out string errori) ?? throw new InvalidOperationException($"{c.Metodo}: {errori}"));
      using SKRuntimeEffectUniforms valori = new(programma)
      {
         ["tinta"] = new[] { effetto.Colore.Red / 255f, effetto.Colore.Green / 255f, effetto.Colore.Blue / 255f },
         ["pieno"] = (float)effetto.Opacita
      };
      return programma.ToColorFilter(valori);
   }

   /// <summary>Gli effetti sopra il livello già mescolato: il pattern, le sfumature, le tinte, la finitura lucida e il bagliore interno, se non fanno parte dei suoi pixel, e le ombre interne e il rilievo, che non ne fanno mai parte</summary>
   private static void DisegnaSopra(Foglio foglio, Livello livello, bool ritaglio)
   {
      if (!livello.Avanzata.EffettiInsieme)
      {
         DisegnaTinte(foglio, livello, ritaglio);
      }

      DisegnaOmbre(foglio, foglio.Sagome(livello)?.OmbreInterne ?? [], ritaglio);

      //Il rilievo che copre anche la traccia arriva alla fine
      if (!RilievoSopra(livello, fuori: false))
      {
         DisegnaOmbre(foglio, foglio.Sagome(livello)?.Rilievo ?? [], ritaglio);
      }
   }

   /// <summary>Il pattern, le sfumature, le tinte, la finitura lucida e il bagliore interno su tutta la superficie, dalla più bassa: la forma del livello si applica dopo. Con <paramref name="ritaglio"/> la trasparenza di quello che c'è resta com'è</summary>
   private static void DisegnaTinte(Foglio foglio, Livello livello, bool ritaglio)
   {
      foreach (EffettoLivello tinta in livello.Effetti.DaDisegnare)
      {
         DisegnaCopertura(foglio, tinta, foglio.Sagome(livello)?.Distese ?? [], ritaglio);
      }

      if (foglio.Sagome(livello)?.Finitura is SagomaOmbra finitura)
      {
         DisegnaOmbra(foglio, finitura, ritaglio);
      }

      if (foglio.Sagome(livello)?.BaglioreInterno is SagomaOmbra bagliore)
      {
         DisegnaOmbra(foglio, bagliore, ritaglio);
      }
   }

   //Un effetto che copre il livello, se è uno di quelli: una tinta unita, una sfumatura o un pattern
   private static void DisegnaCopertura(Foglio foglio, EffettoLivello effetto, IReadOnlyList<Distesa> distese, bool ritaglio)
   {
      if (effetto is SovrapposizioneColore colore)
      {
         DisegnaTinta(foglio, colore, ritaglio);
      }
      else if (distese.FirstOrDefault(d => ReferenceEquals(d.Effetto, effetto)) is Distesa distesa)
      {
         DisegnaDistesa(foglio, distesa, ritaglio);
      }
   }

   private static void DisegnaTinta(Foglio foglio, SovrapposizioneColore effetto, bool ritaglio)
   {
      SKRect zona = foglio.Tela.LocalClipBounds;
      if (effetto.Metodo == MetodoFusione.Dissolvi)
      {
         using SKShader tinta = SKShader.CreateColor(effetto.Colore);
         Puntini(foglio.Tela, tinta, zona, effetto.Opacita, ritaglio, Sorteggio.Effetto);
         return;
      }

      if (!ritaglio && ConMetodo(effetto.Metodo) && foglio.SottoAlGruppo is SKImage sotto)
      {
         using SKShader colore = SKShader.CreateColor(effetto.Colore);
         StendiNelGruppo(foglio, colore, effetto.Metodo, effetto.Opacita, sotto, foglio.GruppoVuoto);
         return;
      }

      using SKPaint pennello = PennelloEffetto(effetto.Metodo, effetto.Opacita, ritaglio);
      pennello.Color = effetto.Colore.WithAlpha(pennello.Color.Alpha);
      foglio.Tela.DrawRect(zona, pennello);
   }
}
