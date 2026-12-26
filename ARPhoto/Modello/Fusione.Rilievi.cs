using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Lo smusso con il suo rilievo (<see cref="FormaRilievo"/>). Si disegna come un'ombra per parte: quelle fuori dal livello stanno sopra gli altri effetti esterni,
/// quelle sui suoi pixel sopra tutti gli altri, e anche sopra la traccia. Una traccia esterna è una cosa sola con quello che c'è fuori dal livello, una interna con i suoi pixel;
/// con una traccia centrata, e a volte con lo stile Rilievo, il rilievo si aggiunge quando il livello è già unito a quello che c'è sotto
/// </summary>
public static partial class Fusione
{
   /// <summary>L'ultimo rilievo di un contenuto: cambiando solo la luce restano le altezze, cambiando solo colori e opacità resta tutto</summary>
   private sealed class MemoriaRilievo
   {
      public (Copertura Forma, int Raggio, TecnicaSmusso Tecnica, byte Intorno, FormaOmbra.Fine Valori)? Altezze { get; set; }

      public (FormaRilievo.Luce Luce, FormaRilievo Forma)? Rilievo { get; set; }
   }

   //Le luci e le ombre del rilievo di un livello, da una parte del suo bordo
   private static List<ParteSmusso> Parti(Livello livello, bool fuori, bool conForma) => EffettoDi<SmussoRilievo>(livello) is SmussoRilievo smusso ? [.. ParteSmusso.Di(smusso, fuori, conForma)] : [];

   //Il rilievo da una parte del bordo aspetta che la traccia, o tutto il livello, sia già unita a quello che c'è sotto. Con lo stile Rilievo senza traccia sarebbe sempre così:
   //con i metodi che cambiano in proporzione al colore di sotto il risultato è lo stesso, e il modo di sempre è più veloce
   private static bool RilievoSopra(Livello livello, bool fuori) => EffettoDi<SmussoRilievo>(livello) is SmussoRilievo smusso && EffettoDi<Traccia>(livello)?.Posizione switch
   {
      PosizioneTraccia.Esterna => fuori,
      PosizioneTraccia.Interna => !fuori,
      PosizioneTraccia.Centrata => true,
      _ => smusso.Stile == StileSmusso.Rilievo && ParteSmusso.Di(smusso, fuori: false, conForma: false).Any(p => !InProporzione(p.Metodo))
   };

   private static bool InProporzione(MetodoFusione metodo) => metodo is MetodoFusione.Normale or MetodoFusione.Moltiplica or MetodoFusione.Scolora or MetodoFusione.LuceIntensa or MetodoFusione.Esclusione;

   private static SagomaOmbra SagomaRilievo(Contenuto contenuto, Copertura forma, ParteSmusso parte, double scala, byte intorno)
   {
      SmussoRilievo smusso = parte.Smusso;
      int raggio = FormaRilievo.Raggio(smusso, scala);
      FormaRilievo.Luce luce = FormaRilievo.Di(smusso, raggio, scala, parte.ConForma);
      lock (contenuto)
      {
         MemoriaRilievo memoria = contenuto.Rilievo;
         if (memoria.Altezze is not { } altezze || altezze.Forma != forma || altezze.Raggio != raggio || altezze.Tecnica != smusso.Tecnica || altezze.Intorno != intorno)
         {
            memoria.Altezze = altezze = (forma, raggio, smusso.Tecnica, intorno, FormaRilievo.Altezze(forma, raggio, smusso.Tecnica, intorno));
            memoria.Rilievo = null;
         }

         if (memoria.Rilievo is not { } rilievo || rilievo.Luce != luce)
         {
            memoria.Rilievo = rilievo = (luce, FormaRilievo.Illumina(altezze.Valori, forma, luce));
         }

         return new(parte, parte.Fuori ? parte.Ombre ? rilievo.Forma.OmbreFuori : rilievo.Forma.LuciFuori : parte.Ombre ? rilievo.Forma.OmbreDentro : rilievo.Forma.LuciDentro, 0, 0);
      }
   }

   //Il rilievo sopra un livello già unito alla sua traccia, che ne tiene la trasparenza
   private static void DisegnaRilievo(SKBitmap pixel, List<SagomaOmbra> parti) => Parallel.For(0, (pixel.Height + RigheStriscia - 1) / RigheStriscia, n =>
   {
      int alto = n * RigheStriscia;
      using SKSurface striscia = SKSurface.Create(new SKImageInfo(pixel.Width, Math.Min(RigheStriscia, pixel.Height - alto), pixel.ColorType, pixel.AlphaType), pixel.GetPixels() + ((nint)alto * pixel.RowBytes), pixel.RowBytes);
      striscia.Canvas.Translate(0, -alto);
      DisegnaOmbre(new Foglio(striscia, false, []), parti, ritaglio: true);
   });

   //L'ultimo passo di un livello con un rilievo che aspetta la traccia: quello che si vede dove c'è il livello e quello che si vede fuori si preparano a parte, ognuno con la sua luce,
   //e solo dopo si dividono il punto secondo la forma del livello. La traccia allora non c'è più: è già in uno dei due, o in tutti e due se è centrata
   private static void ApplicaConRilievo(Foglio foglio, Livello livello, FormaTraccia bordo, Sagome sagome, SKImage sotto, SKImage sopra, SKImage? scoperto, SKRect? destinazione, bool ritaglio, SKImage? pixel, bool dissolvi, bool totale, int coperto, Ombrato? ombrato)
   {
      bool conDentro = RilievoSopra(livello, fuori: false), conFuori = RilievoSopra(livello, fuori: true);
      using SKImage? insieme = conDentro && conFuori ? foglio.AParte(null, t => Unisci(t, ParteTraccia.Tutta)) : null;
      using SKImage? dentro = conDentro ? ConLuce(ParteTraccia.Dentro, sagome.Rilievo) : null, fuori = conFuori ? ConLuce(ParteTraccia.Fuori, sagome.RilievoFuori) : null;
      UnisciTraccia(foglio, livello, new(bordo.Forma, bordo.Forma, bordo.Forma), sotto, dentro ?? sopra, dentro is null ? scoperto : null, destinazione, ritaglio, dentro is null ? pixel : null, dissolvi, totale && dentro is null, coperto,
         fuori is null ? ombrato : new Ombrato(fuori, null));

      SKImage ConLuce(ParteTraccia parte, IReadOnlyList<SagomaOmbra>? rilievo) => foglio.AParte(insieme, t =>
      {
         if (insieme is null)
         {
            Unisci(t, parte);
         }

         DisegnaOmbre(t, rilievo ?? [], ritaglio);
      });

      void Unisci(Foglio dove, ParteTraccia parte) => UnisciTraccia(dove, livello, bordo, sotto, sopra, scoperto, destinazione, ritaglio, pixel, dissolvi: false, totale, coperto, ombrato, parte);
   }
}
