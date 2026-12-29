using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>Le rotazioni e i riflessi di tutto il quadro (Immagine › Rotazione immagine)</summary>
public enum TipoRotazione
{
   Ruota180,
   Orario90,
   Antiorario90,
   RiflettiOrizzontale,
   RiflettiVerticale
}

/// <summary>
/// Immagine › Rotazione immagine: ruota o riflette tutti i livelli insieme, con le loro maschere, le ombre, che restano dalla stessa parte del disegno, i pattern degli effetti, le sfumature e i pattern dei livelli di riempimento. Con 90° larghezza e altezza si scambiano.
/// I pixel si spostano senza ricampionare: l'immagine ruotata è identica, pixel per pixel.
/// </summary>
public static class RotazioneImmagine
{
   public static StatoDocumento Applica(StatoDocumento stato, TipoRotazione tipo)
   {
      bool scambia = tipo is TipoRotazione.Orario90 or TipoRotazione.Antiorario90;
      int larghezza = scambia ? stato.Altezza : stato.Larghezza;
      int altezza = scambia ? stato.Larghezza : stato.Altezza;

      //I livelli sono indipendenti: si ruotano insieme
      Lazy<SKBitmap?> regolazioni = new(() => stato.Livelli.FirstOrDefault(l => l.Contenuto is RegolazioneLivello)?.Contenuto!.Dipingi(larghezza, altezza, null));
      Livello[] ruotati = new Livello[stato.Livelli.Count];
      _ = Parallel.For(0, ruotati.Length, i =>
      {
         Livello livello = stato.Livelli[i];
         MascheraLivello? girata = livello.Maschera is not MascheraLivello maschera ? null
            : maschera.ConPixel(Ruota(maschera.Pixel, MascheraLivello.NuovaBitmap(larghezza, altezza, 0), tipo), maschera.Fuori);
         RiempimentoLivello? contenuto = livello.Contenuto?.Girato(tipo, stato.Larghezza, stato.Altezza);
         ruotati[i] = livello with
         {
            Contenuto = contenuto,
            Pixel = livello.Gruppo ? livello.Pixel : (contenuto is RegolazioneLivello ? regolazioni.Value : null) ?? contenuto?.Dipingi(larghezza, altezza, girata) ?? Ruota(livello.Pixel, StatoDocumento.NuovaBitmap(larghezza, altezza), tipo),
            Maschera = girata,
            Effetti = livello.Effetti.Vuoto ? livello.Effetti
               : livello.Effetti with { Elenco = [.. livello.Effetti.Elenco.Select(e => e switch
               {
                  Ombra ombra => ombra with { Angolo = Ruota(ombra.Angolo, tipo) },
                  Finitura finitura => finitura with { Angolo = Ruota(finitura.Angolo, tipo) },
                  SmussoRilievo smusso => smusso with
                  {
                     Luce = smusso.Luce with { Angolo = Ruota(smusso.Luce.Angolo, tipo) },
                     Trama = smusso.Trama.Accesa ? smusso.Trama with { Stesura = smusso.Trama.Stesura.Girata(tipo, stato.Larghezza, stato.Altezza) } : smusso.Trama
                  },
                  SovrapposizionePattern pattern => pattern with { Stesura = pattern.Stesura.Girata(tipo, stato.Larghezza, stato.Altezza) },
                  Traccia { Riempimento: RiempimentoTraccia.Pattern } traccia => traccia with { Disegno = traccia.Disegno.Girata(tipo, stato.Larghezza, stato.Altezza) },
                  _ => e
               })] }
         };
      });
      return new StatoDocumento(larghezza, altezza, stato.Risoluzione, ruotati, stato.Selezionati, stato.Luce with { Angolo = Ruota(stato.Luce.Angolo, tipo) }, stato.EffettiNascosti);
   }

   //Anche la luce gira con il quadro
   internal static int Ruota(int angolo, TipoRotazione tipo) => LuceGlobale.Giro(tipo switch
   {
      TipoRotazione.Ruota180 => angolo + 180,
      TipoRotazione.Orario90 => angolo - 90,
      TipoRotazione.Antiorario90 => angolo + 90,
      TipoRotazione.RiflettiOrizzontale => 180 - angolo,
      _ => -angolo
   });

   private static SKBitmap Ruota(SKBitmap sorgente, SKBitmap ruotata, TipoRotazione tipo)
   {
      using SKCanvas tela = new(ruotata);
      int w = sorgente.Width, h = sorgente.Height;
      switch (tipo)
      {
         case TipoRotazione.Ruota180:
            tela.Translate(w, h);
            tela.RotateDegrees(180);
            break;
         case TipoRotazione.Orario90:
            tela.Translate(h, 0);
            tela.RotateDegrees(90);
            break;
         case TipoRotazione.Antiorario90:
            tela.Translate(0, w);
            tela.RotateDegrees(-90);
            break;
         case TipoRotazione.RiflettiOrizzontale:
            tela.Translate(w, 0);
            tela.Scale(-1, 1);
            break;
         case TipoRotazione.RiflettiVerticale:
            tela.Translate(0, h);
            tela.Scale(1, -1);
            break;
      }

      //Copia esatta (anche dei pixel semitrasparenti): niente fusione con il trasparente sotto
      using SKPaint copia = new() { BlendMode = SKBlendMode.Src };
      tela.DrawBitmap(sorgente, 0, 0, copia);
      return ruotata;
   }
}
