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
      public (Copertura Forma, int Raggio, TecnicaSmusso Tecnica, byte Intorno, bool ConProfilo, FormaOmbra.Fine Valori)? Altezze { get; set; }

      /// <summary>Le stesse altezze passate dal contorno del rilievo</summary>
      public (StileSmusso Stile, ProfiloRilievo Profilo, FormaRilievo.Contornate Valori)? Contornate { get; set; }

      /// <summary>Quanto è chiaro il pattern della texture, e le altezze con lei sopra</summary>
      public (StesuraPattern Stesura, double Scala, byte[] Valori)? Chiari { get; set; }

      public (byte[] Chiari, FormaRilievo.Contornate? Sotto, double Forza, FormaRilievo.Contornate Valori)? ConTrama { get; set; }

      public (FormaRilievo.Luce Luce, FormaRilievo.Contornate? Contornate, FormaRilievo Forma)? Rilievo { get; set; }
   }

   //Le luci e le ombre del rilievo di un livello, da una parte del suo bordo
   private static List<ParteSmusso> Parti(Livello livello, bool fuori, bool conForma) => EffettoDi<SmussoRilievo>(livello) is SmussoRilievo smusso ? [.. ParteSmusso.Di(smusso, fuori, conForma, TracceInsieme(livello), TracceMiste(livello))] : [];

   //Il rilievo da una parte del bordo aspetta che la traccia, o tutto il livello, sia già unita a quello che c'è sotto. Con lo stile Rilievo senza traccia sarebbe sempre così:
   //con i metodi che cambiano in proporzione al colore di sotto il risultato è lo stesso, e il modo di sempre è più veloce
   private static bool RilievoSopra(Livello livello, bool fuori) => EffettoDi<SmussoRilievo>(livello) is SmussoRilievo smusso && TracceInsieme(livello)?.Posizione switch
   {
      PosizioneTraccia.Esterna => fuori,
      PosizioneTraccia.Interna => !fuori,
      PosizioneTraccia.Centrata => true,
      _ => smusso.Stile == StileSmusso.Rilievo && ParteSmusso.Di(smusso, fuori: false, conForma: false, null).Any(p => !InProporzione(p.Metodo))
   };

   private static bool InProporzione(MetodoFusione metodo) => metodo is MetodoFusione.Normale or MetodoFusione.Moltiplica or MetodoFusione.Scolora or MetodoFusione.LuceIntensa or MetodoFusione.Esclusione;

   private static SagomaOmbra SagomaRilievo(Contenuto contenuto, Copertura forma, ParteSmusso parte, double scala, byte intorno)
   {
      SmussoRilievo smusso = parte.Smusso;
      int raggio = FormaRilievo.Raggio(smusso, scala);
      bool conProfilo = FormaRilievo.ConProfilo(smusso);
      FormaRilievo.Luce luce = FormaRilievo.Di(smusso, raggio, scala, parte.ConForma, parte.SuTraccia);
      lock (contenuto)
      {
         MemoriaRilievo memoria = contenuto.Rilievo;
         if (memoria.Altezze is not { } altezze || altezze.Forma != forma || altezze.Raggio != raggio || altezze.Tecnica != smusso.Tecnica || altezze.Intorno != intorno || altezze.ConProfilo != conProfilo)
         {
            memoria.Altezze = altezze = (forma, raggio, smusso.Tecnica, intorno, conProfilo, FormaRilievo.Altezze(forma, raggio, smusso.Tecnica, intorno, conProfilo));
            memoria.Contornate = null;
            memoria.ConTrama = null;
            memoria.Rilievo = null;
         }

         FormaRilievo.Contornate? contornate = null;
         if (conProfilo)
         {
            if (memoria.Contornate is not { } ultime || ultime.Stile != smusso.Stile || ultime.Profilo != smusso.Profilo)
            {
               memoria.Contornate = ultime = (smusso.Stile, smusso.Profilo, FormaRilievo.Contorna(altezze.Valori, smusso.Stile, smusso.Profilo));
            }

            contornate = ultime.Valori;
         }

         if (smusso.Trama is { Accesa: true } trama)
         {
            if (memoria.Chiari is not { } chiari || chiari.Stesura != trama.Stesura || chiari.Scala != scala || chiari.Valori.Length != altezze.Valori.Valori.Length)
            {
               memoria.Chiari = chiari = (trama.Stesura, scala, FormaRilievo.Chiari(altezze.Valori, trama.Stesura, scala));
            }

            if (memoria.ConTrama is not { } sopra || sopra.Chiari != chiari.Valori || sopra.Sotto != contornate || sopra.Forza != trama.Forza)
            {
               memoria.ConTrama = sopra = (chiari.Valori, contornate, trama.Forza, FormaRilievo.ConTrama(altezze.Valori, contornate, chiari.Valori, trama.Forza));
            }

            contornate = sopra.Valori;
         }
         else
         {
            (memoria.Chiari, memoria.ConTrama) = (null, null);
         }

         if (memoria.Rilievo is not { } rilievo || rilievo.Luce != luce || rilievo.Contornate != contornate)
         {
            memoria.Rilievo = rilievo = (luce, contornate, FormaRilievo.Illumina(altezze.Valori, forma, luce, contornate));
         }

         FormaRilievo visto = rilievo.Forma;
         return new(parte, parte.Fuori ? parte.Ombre ? visto.OmbreFuori : visto.LuciFuori : parte.Ombre ? visto.OmbreDentro : visto.LuciDentro, 0, 0);
      }
   }

   //Il rilievo sopra un livello già unito alla sua traccia, che ne tiene la trasparenza
   private static void DisegnaRilievo(SKBitmap pixel, List<SagomaOmbra> parti) => Parallel.For(0, (pixel.Height + RigheStriscia - 1) / RigheStriscia, n =>
   {
      int alto = n * RigheStriscia;
      using SKSurface striscia = SKSurface.Create(new SKImageInfo(pixel.Width, Math.Min(RigheStriscia, pixel.Height - alto), pixel.ColorType, pixel.AlphaType), pixel.GetPixels() + ((nint)alto * pixel.RowBytes), pixel.RowBytes);
      striscia.Canvas.Translate(0, -alto);
      DisegnaOmbre(new Foglio(striscia, false, [], []), parti, ritaglio: true);
   });

   //L'ultimo passo di un livello con un rilievo che aspetta la traccia: quello che si vede dove c'è il livello e quello che si vede fuori si preparano a parte, ognuno con la sua luce,
   //e solo dopo si dividono il punto secondo la forma del livello. La traccia allora non c'è più: è già in uno dei due, o in tutti e due se è centrata
   private static void ApplicaConRilievo(Foglio foglio, Livello livello, FormaTraccia bordo, Sagome sagome, SKImage sotto, SKImage sopra, SKImage? scoperto, SKRect? destinazione, bool ritaglio, SKImage? pixel, bool dissolvi, bool totale, int coperto, Ombrato? ombrato)
   {
      if (EffettoDi<SmussoRilievo>(livello) is { Stile: StileSmusso.Traccia })
      {
         //Un rilievo che sta solo sulla traccia: si illumina la traccia come se coprisse tutto, e poi se ne prende quanta ce n'è in ogni punto
         //Con la sovrastampa quella sul livello e quella fuori si mescolano con colori diversi, e si uniscono solo dopo
         Traccia traccia = EffettoDi<Traccia>(livello)!;
         using SKImage? sulFondo = traccia is { Sovrastampa: true, Posizione: PosizioneTraccia.Interna } ? null : Accesa(ParteTraccia.SulFondo),
            sulLivello = traccia is { Sovrastampa: true, Posizione: not PosizioneTraccia.Esterna } ? Accesa(ParteTraccia.SulLivello) : null;
         UnisciTraccia(foglio, livello, bordo, sotto, sopra, scoperto, destinazione, ritaglio, pixel, dissolvi, totale, coperto, ombrato, accesa: ((sulFondo ?? sulLivello)!, (sulLivello ?? sulFondo)!));
         return;
      }

      bool conDentro = RilievoSopra(livello, fuori: false), conFuori = RilievoSopra(livello, fuori: true);
      using SKImage? insieme = conDentro && conFuori ? foglio.AParte(null, t => Unisci(t, ParteTraccia.Tutta)) : null;
      using SKImage? dentro = conDentro ? ConLuce(ParteTraccia.Dentro, sagome.Rilievo) : null, fuori = conFuori ? ConLuce(ParteTraccia.Fuori, sagome.RilievoFuori) : null;
      UnisciTraccia(foglio, livello, new(bordo.Forma, bordo.Forma, bordo.Forma), sotto, dentro ?? sopra, dentro is null ? scoperto : null, destinazione, ritaglio, dentro is null ? pixel : null, dissolvi, totale && dentro is null, coperto,
         fuori is null ? ombrato : new Ombrato(fuori, null));

      SKImage Accesa(ParteTraccia parte) => foglio.AParte(null, t =>
      {
         Unisci(t, parte);
         DisegnaOmbre(t, sagome.RilievoFuori is { Count: > 0 } ? sagome.RilievoFuori : sagome.Rilievo ?? [], ritaglio);
      });

      SKImage ConLuce(ParteTraccia parte, IReadOnlyList<SagomaOmbra>? rilievo) => foglio.AParte(insieme, t =>
      {
         if (insieme is null)
         {
            Unisci(t, parte);
         }

         DisegnaOmbre(t, rilievo ?? [], ritaglio);
      });

      void Unisci(Foglio dove, ParteTraccia parte) => UnisciTraccia(dove, livello, bordo, sotto, sopra, scoperto, destinazione, ritaglio, pixel, dissolvi: false, totale, coperto, ombrato, parte, aPuntini: dissolvi);
   }
}
