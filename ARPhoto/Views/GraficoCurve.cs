using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using ARPhoto.Enums;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Views;

/// <summary>
/// Il grafico delle curve: in orizzontale i toni di prima, in verticale quelli che diventano. Vicino alla curva un clic aggiunge un punto, che si trascina; fuori dal grafico sparisce. Con la matita si
/// disegna a mano. Sotto, le maniglie del nero e del bianco: con Alt si vedono i punti tagliati. Con il fuoco: le frecce muovono i punti scelti, con Shift di dieci; + e − scelgono quello accanto, Canc
/// toglie, Esc annulla o lascia. Sul quadro si prova, lasciando il mouse vale
/// </summary>
public sealed class GraficoCurve : Control
{
   public static readonly StyledProperty<CurveRegolazioneViewModel?> CurveProperty = AvaloniaProperty.Register<GraficoCurve, CurveRegolazioneViewModel?>(nameof(Curve));

   public static readonly StyledProperty<IBrush?> SfondoProperty = AvaloniaProperty.Register<GraficoCurve, IBrush?>(nameof(Sfondo));

   public static readonly StyledProperty<IBrush?> BordoProperty = AvaloniaProperty.Register<GraficoCurve, IBrush?>(nameof(Bordo));

   public static readonly StyledProperty<IBrush?> SegnoProperty = AvaloniaProperty.Register<GraficoCurve, IBrush?>(nameof(Segno));

   public static readonly StyledProperty<IBrush?> FuocoProperty = AvaloniaProperty.Register<GraficoCurve, IBrush?>(nameof(Fuoco));

   private const int Massimo = ToniCanale.Massimo;
   private const double Barra = 10, Stacco = 4, Margine = 7, AltezzaManiglia = 11, LatoMassimo = 340;
   private const double Presa = 10, VicinoAllaCurva = 14, Fuori = 24;

   private enum Gesto
   {
      Nessuno,
      Punti,
      Matita,
      Nero,
      Bianco
   }

   private Gesto _gesto;
   //La curva e i punti scelti quando si è cominciato, dove e in che tono
   private CurvaCanale _inizio = CurvaCanale.Neutra;
   private int[] _scelti = [], _sceltiPrima = [];
   private PuntoCurva _da;
   private bool _mosso;
   //L'ultimo punto disegnato a mano: con Shift si continua da lì con una retta
   private PuntoCurva? _ultimo;
   private Point? _puntatore;
   private CurveRegolazioneViewModel? _ascoltate;
   private TopLevel? _finestra;

   static GraficoCurve()
   {
      AffectsRender<GraficoCurve>(SfondoProperty, BordoProperty, SegnoProperty, FuocoProperty, IsFocusedProperty, IsEffectivelyEnabledProperty);
      FocusableProperty.OverrideDefaultValue<GraficoCurve>(true);
      ClipToBoundsProperty.OverrideDefaultValue<GraficoCurve>(true);
   }

   public CurveRegolazioneViewModel? Curve
   {
      get => GetValue(CurveProperty);
      set => SetValue(CurveProperty, value);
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

   /// <summary>La curva e i punti</summary>
   public IBrush? Segno
   {
      get => GetValue(SegnoProperty);
      set => SetValue(SegnoProperty, value);
   }

   public IBrush? Fuoco
   {
      get => GetValue(FuocoProperty);
      set => SetValue(FuocoProperty, value);
   }

   private double Lato => Math.Max(1, Math.Min(LatoMassimo, Bounds.Width) - Barra - Stacco - Margine);

   private Rect Zona => new(Barra + Stacco, Margine, Lato, Lato);

   protected override Size MeasureOverride(Size availableSize)
   {
      double largo = Math.Min(LatoMassimo, double.IsInfinity(availableSize.Width) ? LatoMassimo : availableSize.Width);
      return new(largo, largo - Barra - Stacco + Stacco + Barra + AltezzaManiglia + 3);
   }

   #region Chi ascolta

   protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
   {
      base.OnPropertyChanged(change);
      if (change.Property == CurveProperty)
      {
         Ascolta(TopLevel.GetTopLevel(this) is not null ? Curve : null);
         InvalidateVisual();
      }
   }

   protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
   {
      base.OnAttachedToVisualTree(e);
      Ascolta(Curve);
      //Alt può portare il fuoco al menu: mentre si trascina i tasti si ascoltano dalla finestra
      _finestra = TopLevel.GetTopLevel(this);
      _finestra?.AddHandler(KeyDownEvent, Finestra_KeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);
      _finestra?.AddHandler(KeyUpEvent, Finestra_KeyUp, RoutingStrategies.Tunnel, handledEventsToo: true);
   }

   protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
   {
      base.OnDetachedFromVisualTree(e);
      Fine(conferma: false);
      Ascolta(null);
      _finestra?.RemoveHandler(KeyDownEvent, Finestra_KeyDown);
      _finestra?.RemoveHandler(KeyUpEvent, Finestra_KeyUp);
      _finestra = null;
   }

   private void Ascolta(CurveRegolazioneViewModel? nuove)
   {
      _ascoltate?.PropertyChanged -= Curve_PropertyChanged;
      _ascoltate?.DaUsare -= Curve_DaUsare;
      _ascoltate = nuove;
      _ascoltate?.PropertyChanged += Curve_PropertyChanged;
      _ascoltate?.DaUsare += Curve_DaUsare;
   }

   private void Curve_DaUsare() => _ = Focus();

   private void Curve_PropertyChanged(object? sender, PropertyChangedEventArgs e)
   {
      if (Curve is CurveRegolazioneViewModel curve)
      {
         if (!curve.Matita)
         {
            _ultimo = null;
         }

         Cursor = CursorePer(curve);
         AutomationProperties.SetHelpText(this, string.Join(" · ", curve.Scelti.Where(i => i < curve.Curva.Punti.Count).Select(i => curve.Descrivi(curve.Curva.Punti[i]))));
      }

      InvalidateVisual();
   }

   private static readonly Cursor _croce = new(StandardCursorType.Cross);

   private static Cursor CursorePer(CurveRegolazioneViewModel curve) => curve is { Matita: true, Puo: true } ? _croce : Cursor.Default;

   #endregion

   #region Disegno

   public override void Render(DrawingContext context)
   {
      //Lo sfondo trasparente fa arrivare i clic anche sui margini
      context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
      if (Curve is not CurveRegolazioneViewModel curve)
      {
         return;
      }

      OpzioniCurve vista = curve.Vista();
      CurvaCanale curva = curve.Mostrata;
      Rect zona = Zona;
      context.DrawRectangle(Sfondo, null, zona);
      if (vista.SfondoCanale && curve.Canale != CanaleToni.Rgb)
      {
         using (context.PushOpacity(0.12))
         {
            context.DrawRectangle(curve.TintaCanale, null, zona);
         }
      }

      if (vista.Istogramma && curve.Istogramma is IReadOnlyList<double> istogramma)
      {
         using (context.PushOpacity(0.55))
         {
            BarraToni.DisegnaIstogramma(context, zona, vista.Inchiostro ? [.. istogramma.Reverse()] : istogramma, curve.TintaCanale);
         }
      }

      Griglia(context, zona, vista.GrigliaFitta ? 10 : 4);
      Pen fine = new(Segno, 0.8);
      if (vista.Diagonale)
      {
         using (context.PushOpacity(0.35))
         {
            context.DrawLine(fine, zona.BottomLeft, zona.TopRight);
         }
      }

      IPen bordo = new Pen(IsFocused ? Fuoco ?? Bordo : Bordo);
      context.DrawRectangle(null, bordo, zona);
      Scale(context, zona, bordo, curve);
      using DrawingContext.PushedState _ = context.PushOpacity(curve.Puo ? 1 : 0.45);
      if (vista.AltriCanali)
      {
         foreach ((IBrush tinta, CurvaCanale altra) in curve.Altre)
         {
            context.DrawGeometry(null, new Pen(tinta, 1.2), Linea(altra));
         }
      }

      if (vista.Incrocio && _gesto is Gesto.Punti && curve.Scelti is [int unico] && unico < curva.Punti.Count)
      {
         Point centro = Posto(curva.Punti[unico]);
         Pen tratti = new(Segno, 0.8, new DashStyle([3, 3], 0));
         context.DrawLine(tratti, centro.WithX(zona.X), centro.WithX(zona.Right));
         context.DrawLine(tratti, centro.WithY(zona.Y), centro.WithY(zona.Bottom));
      }

      context.DrawGeometry(null, new Pen(curve.Canale == CanaleToni.Rgb ? Segno : curve.TintaCanale, 1.8), Linea(curva));
      if (!curve.Matita)
      {
         for (int i = 0; i < curva.Punti.Count; i++)
         {
            bool scelto = curve.Scelti.Contains(i);
            context.DrawEllipse(scelto ? Fuoco : Sfondo, new Pen(scelto ? Fuoco : Segno, 1.5), Posto(curva.Punti[i]), scelto ? 5 : 4.5, scelto ? 5 : 4.5);
         }
      }

      Valori(context, zona, curve, curva);
   }

   private void Griglia(DrawingContext context, Rect zona, int parti)
   {
      Pen riga = new(Bordo, 0.6);
      for (int i = 1; i < parti; i++)
      {
         double x = zona.X + (zona.Width * i / parti), y = zona.Y + (zona.Height * i / parti);
         context.DrawLine(riga, new Point(x, zona.Y), new Point(x, zona.Bottom));
         context.DrawLine(riga, new Point(zona.X, y), new Point(zona.Right, y));
      }
   }

   //Le due scale di grigi, o del colore del canale, e sotto le maniglie del nero e del bianco
   private void Scale(DrawingContext context, Rect zona, IPen bordo, CurveRegolazioneViewModel curve)
   {
      bool inchiostro = curve.Vista().Inchiostro;
      Color chiaro = curve.Vista().SfondoCanale && curve is { Canale: not CanaleToni.Rgb, TintaCanale: ISolidColorBrush tinta } ? tinta.Color : Colors.White;
      (Color prima, Color dopo) = inchiostro ? (chiaro, Colors.Black) : (Colors.Black, chiaro);
      context.DrawRectangle(Sfumatura(new(0, 1), new(0, 0)), bordo, new Rect(0.5, zona.Y, Barra - 1, zona.Height));
      double alto = zona.Bottom + Stacco;
      context.DrawRectangle(Sfumatura(new(0, 0), new(1, 0)), bordo, new Rect(zona.X, alto, zona.Width, Barra));
      if (!ConManiglie(curve))
      {
         return;
      }

      IReadOnlyList<PuntoCurva> punti = curve.Mostrata.Punti;
      using DrawingContext.PushedState _ = context.PushOpacity(curve.Puo ? 1 : 0.4);
      Maniglia(X(punti[0].Ingresso), Brushes.Black);
      Maniglia(X(punti[^1].Ingresso), Brushes.White);

      LinearGradientBrush Sfumatura(Point da, Point a) => new()
      {
         StartPoint = new RelativePoint(da, RelativeUnit.Relative), EndPoint = new RelativePoint(a, RelativeUnit.Relative), GradientStops = [new GradientStop(prima, 0), new GradientStop(dopo, 1)]
      };

      void Maniglia(double x, IBrush pieno)
      {
         double punta = alto + Barra + 1, basso = punta + AltezzaManiglia - 1;
         StreamGeometry forma = new();
         using (StreamGeometryContext g = forma.Open())
         {
            g.BeginFigure(new Point(x, punta), isFilled: true);
            g.LineTo(new Point(x + 5.5, basso));
            g.LineTo(new Point(x - 5.5, basso));
            g.EndFigure(isClosed: true);
         }

         context.DrawGeometry(pieno, _contorno, forma);
      }
   }

   private static readonly Pen _contorno = new(new SolidColorBrush(Color.FromRgb(150, 150, 150)).ToImmutable());

   private static bool ConManiglie(CurveRegolazioneViewModel curve) => curve.APunti && curve.Mostrata.Punti.Count >= CurvaCanale.PuntiMinimi;

   private StreamGeometry Linea(CurvaCanale curva)
   {
      StreamGeometry forma = new();
      using StreamGeometryContext g = forma.Open();
      IReadOnlyList<double> valori = curva.Valori;
      g.BeginFigure(new Point(X(0), Y(valori[0])), isFilled: false);
      for (int x = 1; x < valori.Count; x++)
      {
         //Un salto disegnato a mano è un gradino, non una rampa
         if (curva.AMano && Math.Abs(valori[x] - valori[x - 1]) > 8)
         {
            g.LineTo(new Point(X(x), Y(valori[x - 1])));
         }

         g.LineTo(new Point(X(x), Y(valori[x])));
      }

      g.EndFigure(isClosed: false);
      return forma;
   }

   //Sotto il puntatore, o del punto che si trascina: il tono e quello che diventa. Nell'angolo dove la curva passa di meno
   private void Valori(DrawingContext context, Rect zona, CurveRegolazioneViewModel curve, CurvaCanale curva)
   {
      PuntoCurva? punto = _gesto is Gesto.Punti && curve.Scelti is [int unico] && unico < curva.Punti.Count ? curva.Punti[unico]
         : _puntatore is Point qui && zona.Contains(qui) && Tono(qui).Ingresso is int x ? new(x, curva.Tabella()[x]) : null;
      if (punto is not PuntoCurva mostrato)
      {
         return;
      }

      FormattedText testo = new(curve.Descrivi(mostrato), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, 11, Segno);
      double sopra = curva.Valori.Take(ToniCanale.Toni / 3).Average(), sotto = Massimo - curva.Valori.Skip(2 * ToniCanale.Toni / 3).Average();
      bool inAlto = curve.Vista().Inchiostro ? sotto < Massimo * 0.6 : sopra < Massimo * 0.6;
      context.DrawText(testo, inAlto ? new Point(zona.X + 6, zona.Y + 4) : new Point(zona.X + 6, zona.Bottom - testo.Height - 4));
   }

   #endregion

   #region Posti e toni

   private bool Inchiostro => Curve?.Vista().Inchiostro == true;

   private double X(double tono) => Zona.X + ((Inchiostro ? Massimo - tono : tono) / Massimo * Zona.Width);

   private double Y(double tono) => Zona.Bottom - ((Inchiostro ? Massimo - tono : tono) / Massimo * Zona.Height);

   private Point Posto(PuntoCurva punto) => new(X(punto.Ingresso), Y(punto.Uscita));

   private PuntoCurva Tono(Point posto)
   {
      int x = Uno((posto.X - Zona.X) / Zona.Width), y = Uno((Zona.Bottom - posto.Y) / Zona.Height);
      return Inchiostro ? new(Massimo - x, Massimo - y) : new(x, y);

      static int Uno(double parte) => (int)Math.Round(Math.Clamp(parte, 0, 1) * Massimo);
   }

   private static double Distanza(Point uno, Point altro) => Point.Distance(uno, altro);

   //La curva passa vicino: in verticale o, dove è ripida, di lato
   private bool SullaCurva(CurvaCanale curva, Point posto) =>
      Enumerable.Range(0, ToniCanale.Toni).Any(x => Distanza(posto, new Point(X(x), Y(curva.Valori[x]))) <= VicinoAllaCurva);

   #endregion

   #region Mouse

   protected override void OnPointerPressed(PointerPressedEventArgs e)
   {
      base.OnPointerPressed(e);
      if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || Curve is not { Puo: true } curve)
      {
         return;
      }

      //Il fuoco conferma quello che si stava scrivendo in un campo
      _ = Focus();
      curve.ConfermaInSospeso();
      e.Handled = true;
      Point posto = e.GetPosition(this);
      bool shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift), alt = e.KeyModifiers.HasFlag(KeyModifiers.Alt), ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
      _inizio = curve.Curva;
      _sceltiPrima = _scelti = [.. curve.Scelti];
      _da = Tono(posto);
      _mosso = false;
      if (posto.Y > Zona.Bottom + Stacco)
      {
         PremiManiglia(e, curve, posto, alt);
         return;
      }

      int vicino = curve.Matita ? -1 : Enumerable.Range(0, _inizio.Punti.Count).MinBy(i => Distanza(posto, Posto(_inizio.Punti[i])));
      bool preso = vicino >= 0 && Distanza(posto, Posto(_inizio.Punti[vicino])) <= Presa;
      if (alt && !preso)
      {
         curve.Esegui(curve.Vista().GrigliaFitta ? "layer.adjustment.curve.quarterGrid" : "layer.adjustment.curve.tenthGrid");
      }
      else if (curve.Matita)
      {
         if (Zona.Inflate(Presa).Contains(posto))
         {
            Comincia(e, Gesto.Matita);
            PuntoCurva da = shift && _ultimo is PuntoCurva ultimo ? ultimo : _da;
            _ultimo = _da;
            curve.Prova(_inizio.Disegnata(da, _da), []);
         }
      }
      else if (preso)
      {
         PremiPunto(e, curve, vicino, shift, ctrl);
      }
      else if (Zona.Contains(posto) && SullaCurva(_inizio, posto))
      {
         if (_inizio.ConPunto(_da) is (CurvaCanale piu, int nuovo))
         {
            Comincia(e, Gesto.Punti);
            _inizio = piu;
            _scelti = [nuovo];
            curve.Prova(piu, _scelti);
         }
         else
         {
            curve.TroppiPunti();
         }
      }
      else
      {
         //Lontano dalla curva: nessun punto è più scelto
         curve.Scegli([]);
      }
   }

   private void PremiPunto(PointerPressedEventArgs e, CurveRegolazioneViewModel curve, int punto, bool shift, bool ctrl)
   {
      if (ctrl)
      {
         curve.Togli([punto]);
         return;
      }

      if (shift)
      {
         curve.Scegli(_scelti.Contains(punto) ? _scelti.Where(i => i != punto) : _scelti.Append(punto));
         if (_scelti.Contains(punto))
         {
            return;
         }
      }
      else if (!_scelti.Contains(punto))
      {
         curve.Scegli([punto]);
      }

      _scelti = [.. curve.Scelti];
      Comincia(e, Gesto.Punti);
      InvalidateVisual();
   }

   private void PremiManiglia(PointerPressedEventArgs e, CurveRegolazioneViewModel curve, Point posto, bool alt)
   {
      if (!ConManiglie(curve))
      {
         return;
      }

      double nero = Math.Abs(posto.X - X(_inizio.Punti[0].Ingresso)), bianco = Math.Abs(posto.X - X(_inizio.Punti[^1].Ingresso));
      bool diNero = nero < bianco || (nero == bianco && _da.Ingresso < _inizio.Punti[0].Ingresso);
      int quale = diNero ? 0 : _inizio.Punti.Count - 1;
      _scelti = [quale];
      curve.Scegli(_scelti);
      if (e.ClickCount == 2)
      {
         //La maniglia torna al suo posto
         curve.Prova(_inizio.Sposta(_scelti, diNero ? -Massimo : Massimo, 0));
         curve.Conferma();
         return;
      }

      //La maniglia resta dov'è rispetto al puntatore; premendo lontano ci va
      if (Math.Min(nero, bianco) > Margine)
      {
         _da = new(_inizio.Punti[quale].Ingresso, _da.Uscita);
      }

      Comincia(e, diNero ? Gesto.Nero : Gesto.Bianco);
      MuoviManiglia(curve, posto, alt);
   }

   private void Comincia(PointerPressedEventArgs e, Gesto gesto)
   {
      _gesto = gesto;
      Curve?.InTrascinamento(true);
      e.Pointer.Capture(this);
   }

   protected override void OnPointerMoved(PointerEventArgs e)
   {
      base.OnPointerMoved(e);
      Point posto = e.GetPosition(this);
      _puntatore = posto;
      InvalidateVisual();
      if (_gesto == Gesto.Nessuno || Curve is not CurveRegolazioneViewModel curve)
      {
         return;
      }

      e.Handled = true;
      PuntoCurva qui = Tono(posto);
      switch (_gesto)
      {
         case Gesto.Matita:
            curve.Prova(curve.Curva.Disegnata(_ultimo ?? qui, qui), []);
            _ultimo = qui;
            break;
         case Gesto.Nero or Gesto.Bianco:
            MuoviManiglia(curve, posto, e.KeyModifiers.HasFlag(KeyModifiers.Alt));
            break;
         case Gesto.Punti when _mosso || qui != _da:
            _mosso = true;
            //Ben fuori dal grafico il punto sparisce, e rientrando ricompare; i due capi restano
            bool via = _scelti is [int unico] && unico > 0 && unico < _inizio.Punti.Count - 1 && !Zona.Inflate(Fuori).Contains(posto);
            curve.Prova(via ? _inizio.Senza(_scelti) : _inizio.Sposta(_scelti, qui.Ingresso - _da.Ingresso, qui.Uscita - _da.Uscita), via ? [] : _scelti);
            break;
      }
   }

   private Point _maniglia;

   private void MuoviManiglia(CurveRegolazioneViewModel curve, Point posto, bool alt)
   {
      _maniglia = posto;
      PuntoToni? taglio = alt || curve.TaglioSempre ? _gesto == Gesto.Nero ? PuntoToni.Nero : PuntoToni.Bianco : null;
      curve.Prova(_inizio.Sposta(_scelti, Tono(posto).Ingresso - _da.Ingresso, 0), _scelti, taglio);
   }

   protected override void OnPointerReleased(PointerReleasedEventArgs e)
   {
      base.OnPointerReleased(e);
      if (_gesto != Gesto.Nessuno)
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

   protected override void OnPointerExited(PointerEventArgs e)
   {
      base.OnPointerExited(e);
      _puntatore = null;
      InvalidateVisual();
   }

   private void Fine(bool conferma)
   {
      if (_gesto == Gesto.Nessuno)
      {
         return;
      }

      _gesto = Gesto.Nessuno;
      if (Curve is CurveRegolazioneViewModel curve)
      {
         curve.InTrascinamento(false);
         if (conferma)
         {
            curve.Conferma();
         }
         else
         {
            curve.AnnullaProva(_sceltiPrima);
         }
      }

      InvalidateVisual();
   }

   #endregion

   #region Tasti

   private void Finestra_KeyDown(object? sender, KeyEventArgs e) => TastoTrascinando(e, premuto: true);

   private void Finestra_KeyUp(object? sender, KeyEventArgs e) => TastoTrascinando(e, premuto: false);

   //Mentre si trascina Esc annulla, e Alt mostra subito il taglio senza portare il fuoco al menu
   private void TastoTrascinando(KeyEventArgs e, bool premuto)
   {
      if (_gesto == Gesto.Nessuno || Curve is not CurveRegolazioneViewModel curve)
      {
         return;
      }

      if (e.Key is Key.LeftAlt or Key.RightAlt)
      {
         if (_gesto is Gesto.Nero or Gesto.Bianco)
         {
            MuoviManiglia(curve, _maniglia, premuto);
         }

         e.Handled = true;
      }
      else if (e.Key == Key.Escape && premuto)
      {
         Fine(conferma: false);
         e.Handled = true;
      }
   }

   /// <summary>Un tasto che di solito è della finestra adesso è del grafico. Canc lo è sempre: tolto un punto, premuto di nuovo non deve eliminare il livello</summary>
   public bool PrendeTasto(KeyEventArgs e) => e.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift
      && (e.Key is Key.Delete or Key.Back || (e.Key == Key.Escape && Curve is { Matita: false, Scelti.Count: > 0 }));

   protected override void OnKeyDown(KeyEventArgs e)
   {
      if (PrendeTasto(e) && Curve is null or { Puo: false } or { Matita: true } or { Scelti.Count: 0 })
      {
         e.Handled = true;
      }
      else if (!e.Handled && _gesto == Gesto.Nessuno && Curve is { Puo: true, Matita: false } curve && e.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift)
      {
         e.Handled = Tasto(curve, e.Key, e.KeySymbol, e.KeyModifiers == KeyModifiers.Shift ? 10 : 1);
      }

      base.OnKeyDown(e);
   }

   //Vero se il tasto è del grafico. Senza punti scelti le frecce non sono sue
   private bool Tasto(CurveRegolazioneViewModel curve, Key tasto, string? segno, int passo)
   {
      bool scelti = curve.Scelti.Count > 0;
      int verso = Inchiostro ? -passo : passo;
      switch (tasto)
      {
         case Key.Left or Key.Right when scelti:
            curve.SpostaScelti(tasto == Key.Right ? verso : -verso, 0);
            return true;
         case Key.Up or Key.Down when scelti:
            curve.SpostaScelti(0, tasto == Key.Up ? verso : -verso);
            return true;
         case Key.Delete or Key.Back when scelti:
            curve.TogliScelti();
            return true;
         case Key.Escape when scelti:
            curve.Scegli([]);
            return true;
         case Key.PageDown or Key.Add:
            Accanto(curve, 1);
            return true;
         case Key.PageUp or Key.Subtract:
            Accanto(curve, -1);
            return true;
      }

      if (segno is "+" or "-")
      {
         Accanto(curve, segno == "+" ? 1 : -1);
         return true;
      }

      return false;
   }

   private static void Accanto(CurveRegolazioneViewModel curve, int verso)
   {
      int quanti = curve.Curva.Punti.Count, adesso = curve.Scelti.Count == 0 ? verso > 0 ? -1 : quanti : verso > 0 ? curve.Scelti[^1] : curve.Scelti[0];
      curve.Scegli([((adesso + verso) + quanti) % quanti]);
   }

   #endregion
}
