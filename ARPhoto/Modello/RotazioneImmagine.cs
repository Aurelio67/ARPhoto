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
/// Immagine › Rotazione immagine: ruota o riflette tutti i livelli insieme, con le loro maschere. Con 90° larghezza e altezza si scambiano.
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
      Livello[] ruotati = new Livello[stato.Livelli.Count];
      _ = Parallel.For(0, ruotati.Length, i =>
      {
         Livello livello = stato.Livelli[i];
         ruotati[i] = livello with
         {
            Pixel = livello.Gruppo ? livello.Pixel : Ruota(livello.Pixel, StatoDocumento.NuovaBitmap(larghezza, altezza), tipo),
            Maschera = livello.Maschera is not MascheraLivello maschera ? null
               : maschera.ConPixel(Ruota(maschera.Pixel, MascheraLivello.NuovaBitmap(larghezza, altezza, 0), tipo), maschera.Fuori)
         };
      });
      return new StatoDocumento(larghezza, altezza, stato.Risoluzione, ruotati, stato.Selezionati);
   }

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
