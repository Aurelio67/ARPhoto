using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using ARPhoto.Enums;
using ARPhoto.Modello;

namespace ARPhoto.Views;

/// <summary>
/// Una barra di Fondi se: la sfumatura del canale da 0 a 255 e sotto i cursori del nero e del bianco. Si trascinano; con Alt se ne muove solo metà, e il cursore si divide.
/// Doppio clic su un cursore: torna intero al suo estremo. Con il fuoco le frecce muovono l'ultimo toccato, con Shift di dieci, con Alt solo la metà toccata
/// </summary>
public sealed class BarraSoglie : Control
{
   public static readonly StyledProperty<SoglieFusione> SoglieProperty =
      AvaloniaProperty.Register<BarraSoglie, SoglieFusione>(nameof(Soglie), SoglieFusione.Piene, defaultBindingMode: BindingMode.TwoWay);

   public static readonly StyledProperty<CanaleFondiSe> CanaleProperty = AvaloniaProperty.Register<BarraSoglie, CanaleFondiSe>(nameof(Canale));

   public static readonly StyledProperty<IBrush?> BordoProperty = AvaloniaProperty.Register<BarraSoglie, IBrush?>(nameof(Bordo));

   public static readonly StyledProperty<IBrush?> FuocoProperty = AvaloniaProperty.Register<BarraSoglie, IBrush?>(nameof(Fuoco));

   private const double Margine = 8, AltezzaBarra = 14, AltezzaCursore = 12;

   //Le quattro metà, da sinistra: nero da, nero a, bianco da, bianco a. Quella toccata per ultima la muovono le frecce
   private int _parte;
   private bool _intero = true;
   private bool _trascina;
   private bool _daDividere;
   private double _scarto;
   private SoglieFusione _prima = SoglieFusione.Piene;

   static BarraSoglie()
   {
      AffectsRender<BarraSoglie>(SoglieProperty, CanaleProperty, BordoProperty, FuocoProperty, IsFocusedProperty);
      FocusableProperty.OverrideDefaultValue<BarraSoglie>(true);
   }

   public SoglieFusione Soglie
   {
      get => GetValue(SoglieProperty);
      set => SetValue(SoglieProperty, value);
   }

   public CanaleFondiSe Canale
   {
      get => GetValue(CanaleProperty);
      set => SetValue(CanaleProperty, value);
   }

   public IBrush? Bordo
   {
      get => GetValue(BordoProperty);
      set => SetValue(BordoProperty, value);
   }

   public IBrush? Fuoco
   {
      get => GetValue(FuocoProperty);
      set => SetValue(FuocoProperty, value);
   }

   protected override Size MeasureOverride(Size availableSize) =>
      new(double.IsInfinity(availableSize.Width) ? 255 + (2 * Margine) : availableSize.Width, AltezzaBarra + AltezzaCursore + 4);

   public override void Render(DrawingContext context)
   {
      double larghezza = Bounds.Width - (2 * Margine);
      //Lo sfondo trasparente fa arrivare i clic anche fra i cursori
      context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
      Color chiaro = Canale switch
      {
         CanaleFondiSe.Rosso => Color.FromRgb(255, 0, 0),
         CanaleFondiSe.Verde => Color.FromRgb(0, 255, 0),
         CanaleFondiSe.Blu => Color.FromRgb(0, 0, 255),
         _ => Colors.White
      };
      LinearGradientBrush sfumatura = new()
      {
         StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
         EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
         GradientStops = [new GradientStop(Colors.Black, 0), new GradientStop(chiaro, 1)]
      };
      context.DrawRectangle(sfumatura, new Pen(IsFocused ? Fuoco ?? Bordo : Bordo), new Rect(Margine, 1, larghezza, AltezzaBarra));

      Pen contorno = new(new SolidColorBrush(Color.FromRgb(150, 150, 150)));
      Triangolo(Soglie.NeroDa, sinistra: true, Brushes.Black);
      Triangolo(Soglie.NeroA, sinistra: false, Brushes.Black);
      Triangolo(Soglie.BiancoDa, sinistra: true, Brushes.White);
      Triangolo(Soglie.BiancoA, sinistra: false, Brushes.White);

      //Metà cursore: la punta è sul valore, il resto va dalla sua parte
      void Triangolo(byte valore, bool sinistra, IBrush tinta)
      {
         double x = X(valore), alto = AltezzaBarra + 2, basso = alto + AltezzaCursore - 1;
         StreamGeometry forma = new();
         using (StreamGeometryContext g = forma.Open())
         {
            g.BeginFigure(new Point(x, alto), isFilled: true);
            g.LineTo(new Point(x + (sinistra ? -6 : 6), basso));
            g.LineTo(new Point(x, basso));
            g.EndFigure(isClosed: true);
         }

         context.DrawGeometry(tinta, contorno, forma);
      }
   }

   protected override void OnPointerPressed(PointerPressedEventArgs e)
   {
      base.OnPointerPressed(e);
      if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
      {
         return;
      }

      _ = Focus();
      double x = e.GetPosition(this).X;
      _parte = Vicina(x);
      e.Handled = true;
      if (e.ClickCount == 2)
      {
         Soglie = _parte < 2 ? Soglie.Con(nero: true, 0, 0) : Soglie.Con(nero: false, 255, 255);
         return;
      }

      //Un cursore già diviso si muove a metà anche senza Alt
      _intero = !e.KeyModifiers.HasFlag(KeyModifiers.Alt) && Unito;
      //Dividendolo si muove la metà dalla parte in cui si va
      _daDividere = !_intero && Unito;
      _prima = Soglie;
      _trascina = true;
      //Il cursore resta dov'è rispetto al puntatore; premendo lontano ci va
      double distanza = X(Valore(Soglie, _parte)) - x;
      _scarto = Math.Abs(distanza) <= 8 ? distanza : 0;
      e.Pointer.Capture(this);
      if (_scarto == 0 && !_daDividere)
      {
         Muovi(x);
      }
   }

   protected override void OnPointerMoved(PointerEventArgs e)
   {
      base.OnPointerMoved(e);
      if (_trascina)
      {
         Muovi(e.GetPosition(this).X + _scarto);
         e.Handled = true;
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
      //Esc mentre si trascina annulla solo il trascinamento; Alt, che divide, non porta il fuoco altrove
      if (_trascina && e.Key == Key.Escape)
      {
         _trascina = false;
         Soglie = _prima;
         e.Handled = true;
      }
      else if (e.Key is Key.LeftAlt or Key.RightAlt)
      {
         e.Handled = true;
      }
      else if (e.Key is Key.Left or Key.Right)
      {
         _intero = !e.KeyModifiers.HasFlag(KeyModifiers.Alt) && Unito;
         Sposta(Valore(Soglie, _parte) + ((e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? 10 : 1) * (e.Key == Key.Right ? 1 : -1)));
         e.Handled = true;
      }

      base.OnKeyDown(e);
   }

   private bool Unito => _parte < 2 ? Soglie.NeroDa == Soglie.NeroA : Soglie.BiancoDa == Soglie.BiancoA;

   private double X(byte valore) => Margine + (valore / 255.0 * (Bounds.Width - (2 * Margine)));

   private static byte Valore(SoglieFusione soglie, int parte) => parte switch { 0 => soglie.NeroDa, 1 => soglie.NeroA, 2 => soglie.BiancoDa, _ => soglie.BiancoA };

   private void Muovi(double x)
   {
      int valore = (int)Math.Round((x - Margine) / (Bounds.Width - (2 * Margine)) * 255);
      if (_daDividere)
      {
         int adesso = Valore(Soglie, _parte);
         if (valore == adesso)
         {
            return;
         }

         _parte = (_parte < 2 ? 0 : 2) + (valore > adesso ? 1 : 0);
         _daDividere = false;
      }

      Sposta(valore);
   }

   private void Sposta(int valore)
   {
      int nuovo = Math.Clamp(valore, 0, 255);
      Soglie = (_parte, _intero) switch
      {
         (< 2, true) => Soglie.Con(nero: true, nuovo, nuovo),
         (_, true) => Soglie.Con(nero: false, nuovo, nuovo),
         //Una metà si ferma contro l'altra
         (0, _) => Soglie.Con(nero: true, Math.Min(nuovo, Soglie.NeroA), Soglie.NeroA),
         (1, _) => Soglie.Con(nero: true, Soglie.NeroDa, Math.Max(nuovo, Soglie.NeroDa)),
         (2, _) => Soglie.Con(nero: false, Math.Min(nuovo, Soglie.BiancoA), Soglie.BiancoA),
         _ => Soglie.Con(nero: false, Soglie.BiancoDa, Math.Max(nuovo, Soglie.BiancoDa))
      };
      AutomationProperties.SetHelpText(this, $"{Soglie.NeroDa}/{Soglie.NeroA} – {Soglie.BiancoDa}/{Soglie.BiancoA}");
   }

   //La metà più vicina, contando che ognuna sta dalla sua parte del valore
   private int Vicina(double x)
   {
      double[] centri = [X(Soglie.NeroDa) - 3, X(Soglie.NeroA) + 3, X(Soglie.BiancoDa) - 3, X(Soglie.BiancoA) + 3];
      int migliore = 0;
      for (int i = 1; i < 4; i++)
      {
         //Con nero e bianco nello stesso punto si prende quello che si può ancora muovere
         if (Math.Abs(centri[i] - x) < Math.Abs(centri[migliore] - x) || (i == 2 && Soglie.NeroA == 0 && Soglie.BiancoDa == 0))
         {
            migliore = i;
         }
      }

      return migliore;
   }
}
