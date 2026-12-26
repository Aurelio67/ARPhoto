using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using ARPhoto.Modello;

namespace ARPhoto.Views;

/// <summary>Il disegno piccolo di un contorno: la curva, piena sotto</summary>
public sealed class MiniaturaContorno : Control
{
   public static readonly StyledProperty<Contorno?> ContornoProperty = AvaloniaProperty.Register<MiniaturaContorno, Contorno?>(nameof(Contorno));

   public static readonly StyledProperty<IBrush?> SfondoProperty = AvaloniaProperty.Register<MiniaturaContorno, IBrush?>(nameof(Sfondo));

   public static readonly StyledProperty<IBrush?> BordoProperty = AvaloniaProperty.Register<MiniaturaContorno, IBrush?>(nameof(Bordo));

   public static readonly StyledProperty<IBrush?> SegnoProperty = AvaloniaProperty.Register<MiniaturaContorno, IBrush?>(nameof(Segno));

   static MiniaturaContorno() => AffectsRender<MiniaturaContorno>(ContornoProperty, SfondoProperty, BordoProperty, SegnoProperty);

   public Contorno? Contorno
   {
      get => GetValue(ContornoProperty);
      set => SetValue(ContornoProperty, value);
   }

   public IBrush? Sfondo
   {
      get => GetValue(SfondoProperty);
      set => SetValue(SfondoProperty, value);
   }

   public IBrush? Bordo
   {
      get => GetValue(BordoProperty);
      set => SetValue(BordoProperty, value);
   }

   /// <summary>La parte sotto la curva</summary>
   public IBrush? Segno
   {
      get => GetValue(SegnoProperty);
      set => SetValue(SegnoProperty, value);
   }

   public override void Render(DrawingContext context)
   {
      Rect dentro = new Rect(Bounds.Size).Deflate(1);
      context.DrawRectangle(Sfondo, new Pen(Bordo), new Rect(Bounds.Size).Deflate(0.5));
      if (Contorno is Contorno contorno && dentro.Width > 0)
      {
         context.DrawGeometry(Segno, null, Curva(contorno, dentro, piena: true));
      }
   }

   /// <summary>La curva dentro un rettangolo, con lo zero in basso a sinistra; <paramref name="piena"/> la chiude sotto</summary>
   internal static StreamGeometry Curva(Contorno contorno, Rect dentro, bool piena)
   {
      StreamGeometry forma = new();
      using StreamGeometryContext g = forma.Open();
      Point primo = Punto(0);
      g.BeginFigure(piena ? dentro.BottomLeft : primo, piena);
      if (piena)
      {
         g.LineTo(primo);
      }

      for (int x = 1; x < 256; x++)
      {
         g.LineTo(Punto(x));
      }

      if (piena)
      {
         g.LineTo(dentro.BottomRight);
      }

      g.EndFigure(piena);
      return forma;

      Point Punto(int x) => new(dentro.X + (x / 255.0 * dentro.Width), dentro.Bottom - (contorno.Tabella[x] / 255 * dentro.Height));
   }
}
