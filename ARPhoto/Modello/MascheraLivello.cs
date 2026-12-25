using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// La maschera di un livello o di un gruppo: un grigio per ogni punto del quadro (bitmap Alpha8), 255 = si vede, 0 = nascosto.
/// Come il livello non cambia mai: chi la modifica ne crea una nuova con una bitmap nuova
/// </summary>
/// <param name="Pixel">Grande quanto il documento; la possiede la <see cref="Cronologia"/>, come i pixel dei livelli</param>
/// <param name="Fuori">Il grigio oltre i bordi del quadro: serve quando il livello passa in un documento più grande, e nei file</param>
public sealed record MascheraLivello(SKBitmap Pixel, byte Fuori)
{
   /// <summary>C'è, ma per ora non nasconde niente</summary>
   public bool Disattivata { get; init; }

   /// <summary>Non segue il livello quando si sposta o si trasforma</summary>
   public bool Scollegata { get; init; }

   /// <summary>Una maschera tutta dello stesso grigio; OutOfMemoryException se non c'è memoria</summary>
   public static MascheraLivello Uniforme(int larghezza, int altezza, byte grigio) => new(NuovaBitmap(larghezza, altezza, grigio), grigio);

   internal static SKBitmap NuovaBitmap(int larghezza, int altezza, byte grigio)
   {
      SKBitmap bitmap = new(new SKImageInfo(larghezza, altezza, SKColorType.Alpha8, SKAlphaType.Premul));
      if (bitmap.GetPixels() == IntPtr.Zero)
      {
         bitmap.Dispose();
         throw new OutOfMemoryException($"Memoria insufficiente per una maschera di {larghezza} × {altezza} pixel");
      }

      bitmap.GetPixelSpan().Fill(grigio);
      return bitmap;
   }
}
