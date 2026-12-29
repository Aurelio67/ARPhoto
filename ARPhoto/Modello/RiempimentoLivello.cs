using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Che cosa contiene un livello di riempimento: copre tutto il quadro e si può cambiare quando si vuole. I pixel del livello sono il suo disegno,
/// grande quanto il documento: chi compone, salva o mostra il livello legge quelli, come per ogni altro
/// </summary>
public abstract record RiempimentoLivello
{
   /// <summary>I pixel del livello in un documento di quella grandezza</summary>
   public abstract SKBitmap Dipingi(int larghezza, int altezza);
}

/// <summary>Un colore solo, pieno</summary>
public sealed record TintaUnita(SKColor Colore) : RiempimentoLivello
{
   public override SKBitmap Dipingi(int larghezza, int altezza)
   {
      SKBitmap pixel = StatoDocumento.NuovaBitmap(larghezza, altezza);
      pixel.Erase(Colore.WithAlpha(255));
      return pixel;
   }
}
