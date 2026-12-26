using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using ARPhoto.Modello;

namespace ARPhoto.Views;

/// <summary>
/// Il cerchio da cui si sceglie la direzione della luce: 0° a destra, 90° in alto. Si trascina, con Shift di 15° in 15°; con il fuoco le frecce cambiano di uno, con Shift di dieci.
/// Con <see cref="ConAltezza"/> mostra un punto invece di una linea: più è vicino al centro, più la luce è alta
/// </summary>
public sealed class Quadrante : Control
{
   public static readonly StyledProperty<int> AngoloProperty = AvaloniaProperty.Register<Quadrante, int>(nameof(Angolo), defaultBindingMode: BindingMode.TwoWay);

   public static readonly StyledProperty<int> AltezzaProperty = AvaloniaProperty.Register<Quadrante, int>(nameof(Altezza), defaultBindingMode: BindingMode.TwoWay);

   public static readonly StyledProperty<bool> ConAltezzaProperty = AvaloniaProperty.Register<Quadrante, bool>(nameof(ConAltezza));

   public static readonly StyledProperty<IBrush?> BordoProperty = AvaloniaProperty.Register<Quadrante, IBrush?>(nameof(Bordo));

   public static readonly StyledProperty<IBrush?> SegnoProperty = AvaloniaProperty.Register<Quadrante, IBrush?>(nameof(Segno));

   private const int Scatto = 15;

   private bool _trascina;
   private (int Angolo, int Altezza) _prima;

   static Quadrante()
   {
      AffectsRender<Quadrante>(AngoloProperty, AltezzaProperty, ConAltezzaProperty, BordoProperty, SegnoProperty, IsFocusedProperty);
      FocusableProperty.OverrideDefaultValue<Quadrante>(true);
   }

   public int Angolo
   {
      get => GetValue(AngoloProperty);
      set => SetValue(AngoloProperty, value);
   }

   /// <summary>Da 0, sul bordo, a 90, al centro</summary>
   public int Altezza
   {
      get => GetValue(AltezzaProperty);
      set => SetValue(AltezzaProperty, value);
   }

   public bool ConAltezza
   {
      get => GetValue(ConAltezzaProperty);
      set => SetValue(ConAltezzaProperty, value);
   }

   public IBrush? Bordo
   {
      get => GetValue(BordoProperty);
      set => SetValue(BordoProperty, value);
   }

   /// <summary>La linea o il punto, e il bordo quando ha il fuoco</summary>
   public IBrush? Segno
   {
      get => GetValue(SegnoProperty);
      set => SetValue(SegnoProperty, value);
   }

   private Point Centro => new(Bounds.Width / 2, Bounds.Height / 2);

   private double Raggio => (Math.Min(Bounds.Width, Bounds.Height) / 2) - 2;

   protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
   {
      base.OnPropertyChanged(change);
      if (change.Property == AngoloProperty || change.Property == AltezzaProperty)
      {
         AutomationProperties.SetHelpText(this, Angolo.ToString(CultureInfo.CurrentCulture) + "°" + (ConAltezza ? " / " + Altezza.ToString(CultureInfo.CurrentCulture) + "°" : string.Empty));
      }
   }

   public override void Render(DrawingContext context)
   {
      double radianti = Angolo * Math.PI / 180, lontano = ConAltezza ? Raggio * (LuceGlobale.AltezzaMassima - Altezza) / LuceGlobale.AltezzaMassima : Raggio;
      Point punta = new(Centro.X + (lontano * Math.Cos(radianti)), Centro.Y - (lontano * Math.Sin(radianti)));
      Pen linea = new(Segno, 1.5);
      context.DrawEllipse(Brushes.Transparent, new Pen(IsFocused ? Segno : Bordo, 1.5), Centro, Raggio, Raggio);
      if (ConAltezza)
      {
         context.DrawEllipse(Bordo, null, Centro, 1.5, 1.5);
         context.DrawLine(linea, punta - new Point(5, 0), punta + new Point(5, 0));
         context.DrawLine(linea, punta - new Point(0, 5), punta + new Point(0, 5));
      }
      else
      {
         context.DrawLine(linea, Centro, punta);
         context.DrawEllipse(Segno, null, Centro, 2, 2);
      }
   }

   protected override void OnPointerPressed(PointerPressedEventArgs e)
   {
      base.OnPointerPressed(e);
      if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
      {
         _ = Focus();
         _prima = (Angolo, Altezza);
         _trascina = true;
         e.Pointer.Capture(this);
         Muovi(e);
      }
   }

   protected override void OnPointerMoved(PointerEventArgs e)
   {
      base.OnPointerMoved(e);
      if (_trascina)
      {
         Muovi(e);
      }
   }

   protected override void OnPointerReleased(PointerReleasedEventArgs e)
   {
      base.OnPointerReleased(e);
      _trascina = false;
      e.Pointer.Capture(null);
   }

   protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
   {
      base.OnPointerCaptureLost(e);
      _trascina = false;
   }

   protected override void OnKeyDown(KeyEventArgs e)
   {
      int passo = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? 10 : 1;
      switch (e.Key)
      {
         //Esc mentre si trascina annulla solo il trascinamento
         case Key.Escape when _trascina:
            _trascina = false;
            Angolo = _prima.Angolo;
            Altezza = _prima.Altezza;
            break;
         case Key.Up or Key.Down when ConAltezza:
            Altezza = Math.Clamp(Altezza + (e.Key == Key.Up ? passo : -passo), 0, LuceGlobale.AltezzaMassima);
            break;
         case Key.Up or Key.Left:
            Angolo = LuceGlobale.Giro(Angolo + passo);
            break;
         case Key.Down or Key.Right:
            Angolo = LuceGlobale.Giro(Angolo - passo);
            break;
         default:
            base.OnKeyDown(e);
            return;
      }

      e.Handled = true;
   }

   private void Muovi(PointerEventArgs e)
   {
      e.Handled = true;
      Point punto = e.GetPosition(this) - Centro;
      double lontano = Math.Sqrt((punto.X * punto.X) + (punto.Y * punto.Y));
      if (ConAltezza)
      {
         Altezza = (int)Math.Round(LuceGlobale.AltezzaMassima * (1 - Math.Min(1, lontano / Raggio)));
      }

      //Proprio al centro non c'è una direzione
      if (lontano >= 1)
      {
         double gradi = Math.Atan2(-punto.Y, punto.X) * 180 / Math.PI;
         Angolo = LuceGlobale.Giro(e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? (int)Math.Round(gradi / Scatto) * Scatto : (int)Math.Round(gradi));
      }
   }
}
