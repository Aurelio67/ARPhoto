using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace ARPhoto.Views;

/// <summary>Quanti punti ci sono per ogni tono, dal nero a sinistra al bianco a destra: solo da guardare. Con le maniglie c'è <see cref="BarraToni"/></summary>
public sealed class IstogrammaToni : Control
{
   public static readonly StyledProperty<IReadOnlyList<double>?> IstogrammaProperty = AvaloniaProperty.Register<IstogrammaToni, IReadOnlyList<double>?>(nameof(Istogramma));

   public static readonly StyledProperty<IBrush?> TintaProperty = AvaloniaProperty.Register<IstogrammaToni, IBrush?>(nameof(Tinta));

   public static readonly StyledProperty<IBrush?> SfondoProperty = AvaloniaProperty.Register<IstogrammaToni, IBrush?>(nameof(Sfondo));

   public static readonly StyledProperty<IBrush?> BordoProperty = AvaloniaProperty.Register<IstogrammaToni, IBrush?>(nameof(Bordo));

   static IstogrammaToni() => AffectsRender<IstogrammaToni>(IstogrammaProperty, TintaProperty, SfondoProperty, BordoProperty);

   public IReadOnlyList<double>? Istogramma
   {
      get => GetValue(IstogrammaProperty);
      set => SetValue(IstogrammaProperty, value);
   }

   /// <summary>Il colore dell'istogramma</summary>
   public IBrush? Tinta
   {
      get => GetValue(TintaProperty);
      set => SetValue(TintaProperty, value);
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

   public override void Render(DrawingContext context)
   {
      Rect zona = new Rect(Bounds.Size).Deflate(0.5);
      context.DrawRectangle(Sfondo ?? Brushes.Transparent, null, zona);
      BarraToni.DisegnaIstogramma(context, zona, Istogramma, Tinta);
      context.DrawRectangle(null, new Pen(Bordo), zona);
   }
}
