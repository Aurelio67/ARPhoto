using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using ARPhoto.Modello;
using SkiaSharp;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Il contenuto di un livello di riempimento in piccolo, per la sua riga nel pannello Livelli: il colore, la sfumatura stesa come sul quadro o il pattern, sopra gli scacchi se è trasparente</summary>
internal static class CampioneRiempimento
{
   private const int Lato = 96, Quadretto = 12;

   private static readonly ConditionalWeakTable<RiempimentoLivello, IBrush> _pronti = [];

   public static IBrush? Di(RiempimentoLivello? contenuto) => contenuto is null ? null : _pronti.GetValue(contenuto, Crea);

   private static IBrush Crea(RiempimentoLivello contenuto)
   {
      if (contenuto is TintaUnita tinta)
      {
         return new SolidColorBrush(Color.FromRgb(tinta.Colore.Red, tinta.Colore.Green, tinta.Colore.Blue));
      }

      using SKBitmap disegno = contenuto.InPiccolo(Lato), campione = StatoDocumento.NuovaBitmap(Lato, Lato);
      using (SKCanvas tela = new(campione))
      using (SKPaint scuro = new() { Color = new SKColor(204, 204, 204) })
      {
         tela.Clear(SKColors.White);
         for (int posto = 0; posto < Lato / Quadretto * (Lato / Quadretto); posto++)
         {
            (int y, int x) = Math.DivRem(posto, Lato / Quadretto);
            if ((x + y) % 2 == 1)
            {
               tela.DrawRect(x * Quadretto, y * Quadretto, Quadretto, Quadretto, scuro);
            }
         }

         tela.DrawBitmap(disegno, 0, 0);
      }

      return new ImageBrush(new Bitmap(PixelFormat.Bgra8888, AlphaFormat.Premul, campione.GetPixels(), new PixelSize(Lato, Lato), new Vector(96, 96), campione.RowBytes)) { Stretch = Stretch.Fill };
   }
}
