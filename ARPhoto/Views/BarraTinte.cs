using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Views;

/// <summary>
/// La ruota dei colori distesa: sopra com'è, sotto come diventa. In mezzo i limiti della fascia che si regola: la parte piena, dove l'effetto è intero, e ai lati quelle dove sale e scende.
/// Trascinando il centro si sposta tutto, una delle parti chiare la salita o la discesa intera, i segni un limite solo. Con il fuoco le frecce girano la fascia di un grado, con Shift di dieci
/// </summary>
public sealed class BarraTinte : Control
{
   public static readonly StyledProperty<TonalitaRegolazioneViewModel?> TonalitaProperty = AvaloniaProperty.Register<BarraTinte, TonalitaRegolazioneViewModel?>(nameof(Tonalita));

   public static readonly StyledProperty<IBrush?> TintaProperty = AvaloniaProperty.Register<BarraTinte, IBrush?>(nameof(Tinta));

   public static readonly StyledProperty<IBrush?> BordoProperty = AvaloniaProperty.Register<BarraTinte, IBrush?>(nameof(Bordo));

   public static readonly StyledProperty<IBrush?> FuocoProperty = AvaloniaProperty.Register<BarraTinte, IBrush?>(nameof(Fuoco));

   private const double Margine = 7, AltezzaColori = 12, AltezzaLimiti = 14, Presa = 4;
   private const int Giro = ValoriTinta.Giro;

   private static readonly Cursor _sposta = new(StandardCursorType.SizeAll), _limite = new(StandardCursorType.SizeWestEast);

   //Che cosa si trascina
   private enum Parte
   {
      Nessuna,
      Tutto,
      Inizio,
      Salita,
      Pieno,
      FinePieno,
      Discesa,
      Fine
   }

   private TonalitaRegolazioneViewModel? _ascoltata;
   private TopLevel? _finestra;
   private Parte _presa;
   private IntervalloTinte _partenza;
   private double _da;
   //Il grado al centro della barra: mentre si trascina resta fermo
   private int _centro;

   static BarraTinte()
   {
      AffectsRender<BarraTinte>(TintaProperty, BordoProperty, FuocoProperty, IsFocusedProperty, IsEffectivelyEnabledProperty);
      FocusableProperty.OverrideDefaultValue<BarraTinte>(true);
   }

   public TonalitaRegolazioneViewModel? Tonalita
   {
      get => GetValue(TonalitaProperty);
      set => SetValue(TonalitaProperty, value);
   }

   /// <summary>Il colore dei limiti</summary>
   public IBrush? Tinta
   {
      get => GetValue(TintaProperty);
      set => SetValue(TintaProperty, value);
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

   private double Lunghezza => Math.Max(1, Bounds.Width - (2 * Margine));

   protected override Size MeasureOverride(Size availableSize) => new(double.IsInfinity(availableSize.Width) ? Giro : availableSize.Width, (2 * AltezzaColori) + AltezzaLimiti + 1);

   #region Chi ascolta

   protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
   {
      base.OnPropertyChanged(change);
      if (change.Property == TonalitaProperty)
      {
         Ascolta(TopLevel.GetTopLevel(this) is null ? null : Tonalita);
         InvalidateVisual();
      }
   }

   protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
   {
      base.OnAttachedToVisualTree(e);
      Ascolta(Tonalita);
      _finestra = TopLevel.GetTopLevel(this);
      _finestra?.AddHandler(KeyDownEvent, Finestra_KeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);
   }

   //Il pannello vive più della barra: tolta dallo schermo, smette di ascoltarlo
   protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
   {
      base.OnDetachedFromVisualTree(e);
      Fine(conferma: false);
      Ascolta(null);
      _finestra?.RemoveHandler(KeyDownEvent, Finestra_KeyDown);
      _finestra = null;
   }

   private void Ascolta(TonalitaRegolazioneViewModel? nuova)
   {
      _ascoltata?.Ridisegna -= InvalidateVisual;
      _ascoltata = nuova;
      nuova?.Ridisegna += InvalidateVisual;
   }

   #endregion

   #region Posti

   //Il grado a sinistra della barra. Con tutte le tinte si comincia dal rosso
   private int Sinistra => Centro - (Giro / 2);

   private int Centro => _presa != Parte.Nessuna ? _centro : Tonalita?.Limiti is IntervalloTinte t ? (int)t.Centro : Giro / 2;

   private double X(double gradi) => Margine + (gradi / Giro * Lunghezza);

   //Dove comincia la fascia, in gradi dal bordo sinistro: la parte piena sta sempre vicina al centro
   private double Inizio(IntervalloTinte t) => IntervalloTinte.Gradi(t.Pieno - Sinistra) - t.Salita;

   private (double Inizio, double Pieno, double FinePieno, double Fine) Posti(IntervalloTinte t)
   {
      double inizio = Inizio(t), pieno = inizio + t.Salita, finePieno = pieno + t.Intero;
      return (X(inizio), X(pieno), X(finePieno), X(finePieno + t.Discesa));
   }

   private Parte Sotto(Point punto)
   {
      if (Tonalita is not { PuoLimiti: true, Limiti: IntervalloTinte limiti })
      {
         return Parte.Nessuna;
      }

      (double inizio, double pieno, double finePieno, double fine) = Posti(limiti);
      //Oltre un capo la fascia ricomincia dall'altro
      foreach (double x in new[] { punto.X, punto.X + Lunghezza, punto.X - Lunghezza })
      {
         Parte parte = x < inizio - Presa || x > fine + Presa ? Parte.Nessuna
            //Se due limiti sono insieme, fuori si prende quello esterno
            : x <= inizio + 1 || (x - inizio <= Presa && pieno - inizio > 2 * Presa) ? Parte.Inizio
            : x >= fine - 1 || (fine - x <= Presa && fine - finePieno > 2 * Presa) ? Parte.Fine
            : Math.Abs(x - pieno) <= Presa && x - pieno <= (finePieno - pieno) / 3 ? Parte.Pieno
            : Math.Abs(x - finePieno) <= Presa && finePieno - x <= (finePieno - pieno) / 3 ? Parte.FinePieno
            : x < pieno ? Parte.Salita : x > finePieno ? Parte.Discesa : Parte.Tutto;
         if (parte != Parte.Nessuna)
         {
            return parte;
         }
      }

      return Parte.Nessuna;
   }

   #endregion

   #region Disegno

   public override void Render(DrawingContext context)
   {
      context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
      if (Tonalita is not TonalitaRegolazioneViewModel tonalita)
      {
         return;
      }

      (IBrush prima, IBrush dopo) = tonalita.Barra(Sinistra);
      IPen bordo = new Pen(IsFocused ? Fuoco ?? Bordo : Bordo);
      double sotto = AltezzaColori + AltezzaLimiti;
      context.DrawRectangle(prima, bordo, new Rect(Margine, 0.5, Lunghezza, AltezzaColori));
      context.DrawRectangle(dopo, bordo, new Rect(Margine, sotto + 0.5, Lunghezza, AltezzaColori));
      if (tonalita.Limiti is not IntervalloTinte limiti)
      {
         return;
      }

      using DrawingContext.PushedState taglio = context.PushClip(new Rect(Margine - 6, 0, Lunghezza + 12, Bounds.Height));
      using DrawingContext.PushedState opaco = context.PushOpacity(tonalita.PuoLimiti ? 1 : 0.4);
      (double inizio, double pieno, double finePieno, double fine) = Posti(limiti);
      foreach (double giro in new[] { 0, Lunghezza, -Lunghezza })
      {
         if (fine + giro >= Margine && inizio + giro <= Margine + Lunghezza)
         {
            Fascia(context, inizio + giro, pieno + giro, finePieno + giro, fine + giro);
         }
      }
   }

   private void Fascia(DrawingContext context, double inizio, double pieno, double finePieno, double fine)
   {
      const double alto = AltezzaColori + 1, altezza = AltezzaLimiti - 1;
      using (context.PushClip(new Rect(Margine, alto, Lunghezza, altezza)))
      {
         using (context.PushOpacity(0.35))
         {
            context.FillRectangle(Tinta ?? Brushes.Gray, new Rect(inizio, alto + 3, fine - inizio, altezza - 6));
         }

         context.FillRectangle(Tinta ?? Brushes.Gray, new Rect(pieno, alto + 3, Math.Max(1, finePieno - pieno), altezza - 6));
      }

      foreach (double x in new[] { pieno, finePieno })
      {
         context.DrawRectangle(Brushes.White, _contorno, new Rect(x - 1.5, alto, 3, altezza));
      }

      Capo(inizio, 1);
      Capo(fine, -1);

      //Un triangolo con la punta sul limite, girato verso la fascia
      void Capo(double x, int verso)
      {
         StreamGeometry forma = new();
         using (StreamGeometryContext g = forma.Open())
         {
            g.BeginFigure(new Point(x, alto), isFilled: true);
            g.LineTo(new Point(x - (5 * verso), alto + (altezza / 2)));
            g.LineTo(new Point(x, alto + altezza));
            g.EndFigure(isClosed: true);
         }

         context.DrawGeometry(Brushes.White, _contorno, forma);
      }
   }

   private static readonly IPen _contorno = new Pen(new SolidColorBrush(Color.FromRgb(90, 90, 90)).ToImmutable()).ToImmutable();

   #endregion

   #region Mouse e tasti

   protected override void OnPointerPressed(PointerPressedEventArgs e)
   {
      base.OnPointerPressed(e);
      if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || Tonalita is not { PuoLimiti: true } tonalita)
      {
         return;
      }

      //Il fuoco conferma quello che si stava scrivendo in un campo
      _ = Focus();
      e.Handled = true;
      Parte parte = Sotto(e.GetPosition(this));
      if (parte == Parte.Nessuna || tonalita.Limiti is not IntervalloTinte limiti)
      {
         return;
      }

      _centro = Centro;
      (_presa, _partenza, _da) = (parte, limiti, e.GetPosition(this).X);
      tonalita.InTrascinamento(true);
      e.Pointer.Capture(this);
   }

   protected override void OnPointerMoved(PointerEventArgs e)
   {
      base.OnPointerMoved(e);
      if (_presa == Parte.Nessuna)
      {
         Parte parte = Sotto(e.GetPosition(this));
         Cursor = parte switch { Parte.Nessuna => Cursor.Default, Parte.Tutto => _sposta, _ => _limite };
         ToolTip.SetTip(this, Descrivi(parte));
         return;
      }

      int gradi = (int)Math.Round((e.GetPosition(this).X - _da) / Lunghezza * Giro);
      Tonalita?.ProvaLimiti(_presa switch
      {
         Parte.Inizio => _partenza.ConInizio(gradi),
         Parte.Salita => _partenza.ConSalita(gradi),
         Parte.Pieno => _partenza.ConPieno(gradi),
         Parte.FinePieno => _partenza.ConFinePieno(gradi),
         Parte.Discesa => _partenza.ConDiscesa(gradi),
         Parte.Fine => _partenza.ConFine(gradi),
         _ => _partenza.Sposta(gradi)
      });
      e.Handled = true;
   }

   protected override void OnPointerReleased(PointerReleasedEventArgs e)
   {
      base.OnPointerReleased(e);
      if (_presa != Parte.Nessuna)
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

   private void Fine(bool conferma)
   {
      if (_presa == Parte.Nessuna)
      {
         return;
      }

      _presa = Parte.Nessuna;
      if (Tonalita is TonalitaRegolazioneViewModel tonalita)
      {
         tonalita.InTrascinamento(false);
         if (conferma)
         {
            tonalita.ConfermaLimiti();
         }
         else
         {
            tonalita.AnnullaLimiti();
         }
      }

      InvalidateVisual();
   }

   private static string Descrivi(Parte parte) => parte switch
   {
      Parte.Tutto => Lingua.Istanza.T("regolazione.tonalita.barra.tutto", "Trascina: sposta tutta la fascia sulla ruota dei colori"),
      Parte.Salita or Parte.Discesa => Lingua.Istanza.T("regolazione.tonalita.barra.lato", "Trascina: allarga o stringe la parte piena, e la sfumatura resta lunga uguale"),
      Parte.Inizio or Parte.Fine => Lingua.Istanza.T("regolazione.tonalita.barra.capo", "Trascina: allunga o accorcia la sfumatura"),
      Parte.Pieno or Parte.FinePieno => Lingua.Istanza.T("regolazione.tonalita.barra.pieno", "Trascina: allarga o stringe la parte dove l'effetto è intero, dentro i limiti di fuori"),
      _ => Lingua.Istanza.T("regolazione.tonalita.barra", "Sopra i colori come sono, sotto come diventano")
   };

   //Mentre si trascina Esc annulla
   private void Finestra_KeyDown(object? sender, KeyEventArgs e)
   {
      if (_presa != Parte.Nessuna && e.Key == Key.Escape)
      {
         Fine(conferma: false);
         e.Handled = true;
      }
   }

   /// <summary>Le frecce girano la fascia: la finestra lo chiede prima di usarle per altro</summary>
   public bool PrendeTasto(KeyEventArgs e)
   {
      if (e.Key is not (Key.Left or Key.Right) || e.KeyModifiers is not (KeyModifiers.None or KeyModifiers.Shift) || _presa != Parte.Nessuna || Tonalita is not { PuoLimiti: true } tonalita)
      {
         return false;
      }

      tonalita.GiraLimiti((e.Key == Key.Right ? 1 : -1) * (e.KeyModifiers == KeyModifiers.Shift ? 10 : 1));
      e.Handled = true;
      return true;
   }

   #endregion
}
