using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Views;

/// <summary>
/// La scala dei toni da 0 a 255 con le sue maniglie: il nero, il bianco e, se c'è, la gamma, che sta fra i due. Sopra può avere l'istogramma. Le maniglie muovono i campi del pannello:
/// trascinando si prova, lasciando vale. Doppio clic: la maniglia torna al suo posto. Con Alt si vedono i punti tagliati. Con il fuoco le frecce muovono l'ultima toccata, con Shift di dieci
/// </summary>
public sealed class BarraToni : Control
{
   public static readonly StyledProperty<CampoRegolazione?> NeroProperty = AvaloniaProperty.Register<BarraToni, CampoRegolazione?>(nameof(Nero));

   public static readonly StyledProperty<CampoRegolazione?> GammaProperty = AvaloniaProperty.Register<BarraToni, CampoRegolazione?>(nameof(Gamma));

   public static readonly StyledProperty<CampoRegolazione?> BiancoProperty = AvaloniaProperty.Register<BarraToni, CampoRegolazione?>(nameof(Bianco));

   public static readonly StyledProperty<bool> ConIstogrammaProperty = AvaloniaProperty.Register<BarraToni, bool>(nameof(ConIstogramma));

   public static readonly StyledProperty<bool> ConLineaProperty = AvaloniaProperty.Register<BarraToni, bool>(nameof(ConLinea));

   public static readonly StyledProperty<IReadOnlyList<double>?> IstogrammaProperty = AvaloniaProperty.Register<BarraToni, IReadOnlyList<double>?>(nameof(Istogramma));

   public static readonly StyledProperty<bool> TaglioProperty = AvaloniaProperty.Register<BarraToni, bool>(nameof(Taglio), defaultBindingMode: BindingMode.OneWayToSource);

   public static readonly StyledProperty<bool> TaglioSempreProperty = AvaloniaProperty.Register<BarraToni, bool>(nameof(TaglioSempre));

   public static readonly StyledProperty<IBrush?> TintaProperty = AvaloniaProperty.Register<BarraToni, IBrush?>(nameof(Tinta));

   public static readonly StyledProperty<IBrush?> SfondoProperty = AvaloniaProperty.Register<BarraToni, IBrush?>(nameof(Sfondo));

   public static readonly StyledProperty<IBrush?> BordoProperty = AvaloniaProperty.Register<BarraToni, IBrush?>(nameof(Bordo));

   public static readonly StyledProperty<IBrush?> FuocoProperty = AvaloniaProperty.Register<BarraToni, IBrush?>(nameof(Fuoco));

   private const double Margine = 7, AltezzaBarra = 10, AltezzaManiglia = 11, AltezzaIstogramma = 92;

   private readonly CampoRegolazione?[] _ascoltati = new CampoRegolazione?[3];
   private CampoRegolazione? _toccato;
   private bool _trascina;
   private double _scarto;
   private TopLevel? _finestra;

   static BarraToni()
   {
      AffectsRender<BarraToni>(ConLineaProperty, IstogrammaProperty, TintaProperty, SfondoProperty, BordoProperty, FuocoProperty, IsFocusedProperty, IsEffectivelyEnabledProperty);
      AffectsMeasure<BarraToni>(ConIstogrammaProperty);
      FocusableProperty.OverrideDefaultValue<BarraToni>(true);
   }

   public CampoRegolazione? Nero
   {
      get => GetValue(NeroProperty);
      set => SetValue(NeroProperty, value);
   }

   /// <summary>La maniglia in mezzo; null = la barra ha solo i due estremi, che si possono anche scambiare</summary>
   public CampoRegolazione? Gamma
   {
      get => GetValue(GammaProperty);
      set => SetValue(GammaProperty, value);
   }

   public CampoRegolazione? Bianco
   {
      get => GetValue(BiancoProperty);
      set => SetValue(BiancoProperty, value);
   }

   public bool ConIstogramma
   {
      get => GetValue(ConIstogrammaProperty);
      set => SetValue(ConIstogrammaProperty, value);
   }

   /// <summary>La prima maniglia divide i toni in due: nell'istogramma c'è una linea che la segue, e si sposta anche premendo lì</summary>
   public bool ConLinea
   {
      get => GetValue(ConLineaProperty);
      set => SetValue(ConLineaProperty, value);
   }

   public IReadOnlyList<double>? Istogramma
   {
      get => GetValue(IstogrammaProperty);
      set => SetValue(IstogrammaProperty, value);
   }

   /// <summary>Si stanno guardando i punti tagliati: lo dice la barra a chi fa la prova</summary>
   public bool Taglio
   {
      get => GetValue(TaglioProperty);
      set => SetValue(TaglioProperty, value);
   }

   /// <summary>I punti tagliati si vedono anche senza Alt</summary>
   public bool TaglioSempre
   {
      get => GetValue(TaglioSempreProperty);
      set => SetValue(TaglioSempreProperty, value);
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

   public IBrush? Fuoco
   {
      get => GetValue(FuocoProperty);
      set => SetValue(FuocoProperty, value);
   }

   private double AltoBarra => ConIstogramma ? AltezzaIstogramma : 0;

   private double Lunghezza => Math.Max(1, Bounds.Width - (2 * Margine));

   protected override Size MeasureOverride(Size availableSize) =>
      new(double.IsInfinity(availableSize.Width) ? ToniCanale.Massimo + (2 * Margine) : availableSize.Width, AltoBarra + AltezzaBarra + AltezzaManiglia + 3);

   #region Chi ascolta

   protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
   {
      base.OnPropertyChanged(change);
      if (change.Property == NeroProperty || change.Property == GammaProperty || change.Property == BiancoProperty)
      {
         _toccato = null;
         Ascolta(TopLevel.GetTopLevel(this) is not null);
         InvalidateVisual();
      }
   }

   protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
   {
      base.OnAttachedToVisualTree(e);
      Ascolta(true);
      //Alt può portare il fuoco al menu: mentre si trascina i tasti si ascoltano dalla finestra
      _finestra = TopLevel.GetTopLevel(this);
      _finestra?.AddHandler(KeyDownEvent, Finestra_KeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);
      _finestra?.AddHandler(KeyUpEvent, Finestra_KeyUp, RoutingStrategies.Tunnel, handledEventsToo: true);
   }

   //Il pannello vive più della barra: tolta dallo schermo, smette di ascoltarlo
   protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
   {
      base.OnDetachedFromVisualTree(e);
      Fine(conferma: false);
      Ascolta(false);
      _finestra?.RemoveHandler(KeyDownEvent, Finestra_KeyDown);
      _finestra?.RemoveHandler(KeyUpEvent, Finestra_KeyUp);
      _finestra = null;
   }

   private void Ascolta(bool si)
   {
      CampoRegolazione?[] nuovi = si ? [Nero, Gamma, Bianco] : [null, null, null];
      for (int i = 0; i < _ascoltati.Length; i++)
      {
         _ascoltati[i]?.PropertyChanged -= Campo_PropertyChanged;
         _ascoltati[i] = nuovi[i];
         _ascoltati[i]?.PropertyChanged += Campo_PropertyChanged;
      }
   }

   private void Campo_PropertyChanged(object? sender, PropertyChangedEventArgs e) => InvalidateVisual();

   #endregion

   #region Disegno

   public override void Render(DrawingContext context)
   {
      //Lo sfondo trasparente fa arrivare i clic anche fra le maniglie
      context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
      double alto = AltoBarra;
      IPen bordo = new Pen(IsFocused ? Fuoco ?? Bordo : Bordo);
      if (ConIstogramma)
      {
         Rect zona = new(Margine, 0.5, Lunghezza, alto - 0.5);
         context.DrawRectangle(Sfondo, null, zona);
         DisegnaIstogramma(context, zona, Istogramma, Tinta);
         if (ConLinea && Nero is CampoRegolazione divide)
         {
            double x = Math.Round(X(divide)) + 0.5;
            context.DrawLine(new Pen(Fuoco, 1.5), new Point(x, zona.Top), new Point(x, zona.Bottom));
         }

         context.DrawRectangle(null, bordo, zona);
      }

      LinearGradientBrush sfumatura = new()
      {
         StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
         GradientStops = [new GradientStop(Colors.Black, 0), new GradientStop(Colors.White, 1)]
      };
      context.DrawRectangle(sfumatura, bordo, new Rect(Margine, alto + 0.5, Lunghezza, AltezzaBarra));
      using DrawingContext.PushedState _ = context.PushOpacity(Nero?.Possibile == true ? 1 : 0.4);
      Maniglia(Nero, ConLinea ? Brushes.Gray : Brushes.Black);
      Maniglia(Gamma, Brushes.Gray);
      Maniglia(Bianco, Brushes.White);

      void Maniglia(CampoRegolazione? campo, IBrush tinta)
      {
         if (campo is null)
         {
            return;
         }

         double x = X(campo), punta = alto + AltezzaBarra + 1, basso = punta + AltezzaManiglia - 1;
         StreamGeometry forma = new();
         using (StreamGeometryContext g = forma.Open())
         {
            g.BeginFigure(new Point(x, punta), isFilled: true);
            g.LineTo(new Point(x + 5.5, basso));
            g.LineTo(new Point(x - 5.5, basso));
            g.EndFigure(isClosed: true);
         }

         bool scelta = IsFocused && _toccato == campo;
         context.DrawGeometry(tinta, new Pen(scelta ? Fuoco : _contorno, scelta ? 1.6 : 1), forma);
      }
   }

   private static readonly IBrush _contorno = new SolidColorBrush(Color.FromRgb(150, 150, 150)).ToImmutable();

   //I picchi isolati (un fondo bianco, una zona piatta) non schiacciano il resto: l'altezza si misura senza di loro
   internal static void DisegnaIstogramma(DrawingContext context, Rect zona, IReadOnlyList<double>? istogramma, IBrush? tinta)
   {
      if (istogramma is not { Count: ToniCanale.Toni } valori || valori.Max() is not (> 0 and double massimo))
      {
         return;
      }

      const double PicchiEsclusi = 0.02;
      double[] ordinati = [.. valori.Order()];
      double pieno = Math.Max(ordinati[(int)(ordinati.Length * (1 - PicchiEsclusi))] * 1.1, massimo / 20);
      StreamGeometry forma = new();
      using (StreamGeometryContext g = forma.Open())
      {
         double passo = zona.Width / valori.Count;
         g.BeginFigure(zona.BottomLeft, isFilled: true);
         for (int v = 0; v < valori.Count; v++)
         {
            double y = zona.Bottom - (Math.Min(1, valori[v] / pieno) * (zona.Height - 2));
            g.LineTo(new Point(zona.X + (v * passo), y));
            g.LineTo(new Point(zona.X + ((v + 1) * passo), y));
         }

         g.LineTo(zona.BottomRight);
         g.EndFigure(isClosed: true);
      }

      context.DrawGeometry(tinta, null, forma);
   }

   #endregion

   #region Posti e valori

   private double X(CampoRegolazione campo) => Margine + (Tono(campo) / ToniCanale.Massimo * Lunghezza);

   //La gamma sta sul tono che diventa metà
   private double Tono(CampoRegolazione campo) => campo == Gamma && Nero is not null && Bianco is not null
      ? Nero.Valore + ((Bianco.Valore - Nero.Valore) * Math.Pow(0.5, campo.Valore)) : campo.Valore;

   private double Valore(CampoRegolazione campo, double x)
   {
      double tono = Math.Clamp((x - Margine) / Lunghezza, 0, 1) * ToniCanale.Massimo;
      if (campo != Gamma || Nero is null || Bianco is null)
      {
         return tono;
      }

      double posto = (tono - Nero.Valore) / (Bianco.Valore - Nero.Valore);
      return posto <= 0 ? campo.Massimo : posto >= 1 ? campo.Minimo : Math.Log(posto) / Math.Log(0.5);
   }

   private CampoRegolazione? Vicino(double x)
   {
      CampoRegolazione? migliore = null;
      foreach (CampoRegolazione campo in new[] { Nero, Gamma, Bianco }.OfType<CampoRegolazione>())
      {
         //A pari distanza si prende quello che si può muovere dalla parte del puntatore
         if (migliore is null || Math.Abs(X(campo) - x) < Math.Abs(X(migliore) - x) || (X(campo) == X(migliore) && x > X(campo)))
         {
            migliore = campo;
         }
      }

      return migliore;
   }

   #endregion

   #region Mouse e tasti

   protected override void OnPointerPressed(PointerPressedEventArgs e)
   {
      base.OnPointerPressed(e);
      Point punto = e.GetPosition(this);
      if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || Nero?.Possibile != true)
      {
         return;
      }

      //Il fuoco conferma quello che si stava scrivendo in un campo
      _ = Focus();
      e.Handled = true;
      if ((punto.Y < AltoBarra && !ConLinea) || Vicino(punto.X) is not CampoRegolazione campo)
      {
         return;
      }

      _toccato = campo;
      InvalidateVisual();
      if (e.ClickCount == 2)
      {
         campo.Prova(campo.Neutro);
         campo.Conferma();
         return;
      }

      //La maniglia resta dov'è rispetto al puntatore; premendo lontano ci va
      double distanza = X(campo) - punto.X;
      _scarto = Math.Abs(distanza) <= 7 ? distanza : 0;
      _trascina = true;
      campo.InTrascinamento(true);
      e.Pointer.Capture(this);
      ConTaglio(e.KeyModifiers.HasFlag(KeyModifiers.Alt));
      if (_scarto == 0 && distanza != 0)
      {
         campo.Prova(Valore(campo, punto.X));
      }
      else if (Taglio)
      {
         campo.Prova(campo.Valore);
      }
   }

   protected override void OnPointerMoved(PointerEventArgs e)
   {
      base.OnPointerMoved(e);
      if (_trascina && _toccato is CampoRegolazione campo)
      {
         ConTaglio(e.KeyModifiers.HasFlag(KeyModifiers.Alt));
         campo.Prova(Valore(campo, e.GetPosition(this).X + _scarto));
         e.Handled = true;
      }
   }

   protected override void OnPointerReleased(PointerReleasedEventArgs e)
   {
      base.OnPointerReleased(e);
      if (_trascina)
      {
         Fine(conferma: true);
         e.Pointer.Capture(null);
         e.Handled = true;
      }
   }

   protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
   {
      base.OnPointerCaptureLost(e);
      Fine(conferma: true);
   }

   private void ConTaglio(bool alt) => Taglio = alt || TaglioSempre;

   private void Fine(bool conferma)
   {
      if (!_trascina)
      {
         return;
      }

      _trascina = false;
      Taglio = false;
      _toccato?.InTrascinamento(false);
      if (conferma)
      {
         _toccato?.Conferma();
      }
      else
      {
         _toccato?.Annulla();
      }
   }

   private void Finestra_KeyDown(object? sender, KeyEventArgs e) => TastoTrascinando(e, premuto: true);

   private void Finestra_KeyUp(object? sender, KeyEventArgs e) => TastoTrascinando(e, premuto: false);

   //Mentre si trascina Esc annulla, e Alt mostra subito il taglio senza portare il fuoco al menu
   private void TastoTrascinando(KeyEventArgs e, bool premuto)
   {
      if (!_trascina)
      {
         return;
      }

      if (e.Key is Key.LeftAlt or Key.RightAlt)
      {
         CambiaTaglio(premuto);
         e.Handled = true;
      }
      else if (e.Key == Key.Escape && premuto)
      {
         Fine(conferma: false);
         e.Handled = true;
      }
   }

   protected override void OnKeyDown(KeyEventArgs e)
   {
      if (e.Key == Key.Escape && _toccato?.InSospeso == true)
      {
         _toccato.Annulla();
         e.Handled = true;
      }
      else if (e.Key is Key.Left or Key.Right or Key.Up or Key.Down && e.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift && !_trascina)
      {
         _toccato ??= Nero;
         //La gamma cresce verso sinistra
         int verso = e.Key is Key.Right or Key.Up ? 1 : -1;
         if (_toccato == Gamma && e.Key is (Key.Left or Key.Right))
         {
            verso = -verso;
         }

         _toccato?.Passo(verso * (e.KeyModifiers == KeyModifiers.Shift ? 10 : 1));
         e.Handled = true;
      }

      base.OnKeyDown(e);
   }

   protected override void OnKeyUp(KeyEventArgs e)
   {
      if (e.Key is Key.Left or Key.Right or Key.Up or Key.Down && !_trascina)
      {
         _toccato?.Conferma();
      }

      base.OnKeyUp(e);
   }

   private void CambiaTaglio(bool alt)
   {
      bool prima = Taglio;
      ConTaglio(alt);
      if (Taglio != prima && _toccato is CampoRegolazione campo)
      {
         campo.Prova(campo.Valore);
      }
   }

   protected override void OnLostFocus(FocusChangedEventArgs e)
   {
      base.OnLostFocus(e);
      if (!_trascina)
      {
         _toccato?.Conferma();
      }
   }

   #endregion
}
