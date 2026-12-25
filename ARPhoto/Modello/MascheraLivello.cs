using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// La maschera di un livello o di un gruppo: un grigio per ogni punto del quadro (bitmap Alpha8), 255 = si vede, 0 = nascosto.
/// Come il livello non cambia mai: chi la modifica ne crea una nuova con una bitmap nuova.
/// Densità e sfumatura (<see cref="ProprietaMaschera"/>) si vedono ma non toccano i suoi grigi: si possono sempre cambiare o togliere
/// </summary>
/// <remarks>Chi cambia i pixel usa <see cref="ConPixel"/>, non <c>with</c>: la copia sfumata va rifatta con loro. Chi mostra o applica la maschera legge <see cref="Visti"/> e <see cref="Densi"/>, chi la modifica o la salva legge Pixel</remarks>
/// <param name="Pixel">Grande quanto il documento; la possiede la <see cref="Cronologia"/>, come i pixel dei livelli</param>
/// <param name="Fuori">Il grigio oltre i bordi del quadro: serve quando il livello passa in un documento più grande, e nei file</param>
public sealed record MascheraLivello(SKBitmap Pixel, byte Fuori)
{
   /// <summary>C'è, ma per ora non nasconde niente</summary>
   public bool Disattivata { get; init; }

   /// <summary>Non segue il livello quando si sposta o si trasforma</summary>
   public bool Scollegata { get; init; }

   /// <summary>Quanto nasconde, da 0 a 100: con meno di 100 il nero diventa grigio, e quello che era nascosto si intravede</summary>
   public int Densita { get; init; } = 100;

   /// <summary>Quanto sono morbidi i bordi, in pixel da 0 a 1000; si cambia con <see cref="ConSfumatura"/></summary>
   public double Sfumatura { get; private init; }

   /// <summary>I grigi con i bordi ammorbiditi; null senza sfumatura. È della <see cref="Cronologia"/> come Pixel</summary>
   public SKBitmap? Sfumata { get; private init; }

   /// <summary>I grigi che si vedono, sfumati se c'è la sfumatura: manca solo la densità, che dà <see cref="Densi"/></summary>
   public SKBitmap Visti => Sfumata ?? Pixel;

   /// <summary>Il grigio che si vede per ognuno dei 256 della maschera, secondo la densità; null se è piena e non cambia niente</summary>
   public byte[]? Densi
   {
      get
      {
         if (Densita >= 100)
         {
            return null;
         }

         byte[] densi = new byte[256];
         int quanto = DensitaByte;
         for (int grigio = 0; grigio < 256; grigio++)
         {
            densi[grigio] = (byte)(255 - ((((255 - grigio) * quanto) + 127) / 255));
         }

         return densi;
      }
   }

   /// <summary>La densità da 0 a 255, come nei file</summary>
   public byte DensitaByte => (byte)(((Densita * 255) + 50) / 100);

   /// <summary>La stessa maschera con altri bordi; OutOfMemoryException se non c'è memoria</summary>
   public MascheraLivello ConSfumatura(double sfumatura) =>
      this with { Sfumatura = sfumatura, Sfumata = sfumatura > 0 ? SfumaMaschera.Crea(Pixel, Fuori, sfumatura) : null };

   /// <summary>La stessa maschera con altri grigi: densità, sfumatura e il resto restano</summary>
   public MascheraLivello ConPixel(SKBitmap pixel, byte fuori) => (this with { Pixel = pixel, Fuori = fuori }).ConSfumatura(Sfumatura);

   /// <summary>Una copia che non divide le bitmap con questa</summary>
   public MascheraLivello Copia() => this with { Pixel = Pixel.Copy(), Sfumata = Sfumata?.Copy() };

   /// <summary>Le bitmap che usa</summary>
   public IEnumerable<SKBitmap> Bitmap => Sfumata is null ? [Pixel] : [Pixel, Sfumata];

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
