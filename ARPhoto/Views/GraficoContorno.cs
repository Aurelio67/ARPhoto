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
/// La curva di un contorno da modificare: premendo sul grafico nasce un punto, trascinandolo la curva lo segue, trascinandolo fuori sparisce.
/// Con il fuoco: le frecce muovono il punto scelto, con Shift di dieci volte tanto; Pag su e Pag giù scelgono quello accanto, Canc lo toglie
/// </summary>
public sealed class GraficoContorno : Control
{
   public static readonly StyledProperty<IReadOnlyList<PuntoContorno>> PuntiProperty =
      AvaloniaProperty.Register<GraficoContorno, IReadOnlyList<PuntoContorno>>(nameof(Punti), Contorno.Lineare.Punti, defaultBindingMode: BindingMode.TwoWay);

   public static readonly StyledProperty<int> SceltoProperty = AvaloniaProperty.Register<GraficoContorno, int>(nameof(Scelto), -1, defaultBindingMode: BindingMode.TwoWay);

   public static readonly StyledProperty<IBrush?> SfondoProperty = AvaloniaProperty.Register<GraficoContorno, IBrush?>(nameof(Sfondo));

   public static readonly StyledProperty<IBrush?> BordoProperty = AvaloniaProperty.Register<GraficoContorno, IBrush?>(nameof(Bordo));

   public static readonly StyledProperty<IBrush?> SegnoProperty = AvaloniaProperty.Register<GraficoContorno, IBrush?>(nameof(Segno));

   private const double Margine = 8, Presa = 9, Fuori = 24;
   private const int Quadretti = 10;

   private bool _trascina;
   //I punti senza quello trascinato, e com'erano tutti prima di cominciare
   private List<PuntoContorno> _altri = [];
   private PuntoContorno _punto;
   private (IReadOnlyList<PuntoContorno> Punti, int Scelto) _prima = ([], -1);

   static GraficoContorno()
   {
      AffectsRender<GraficoContorno>(PuntiProperty, SceltoProperty, SfondoProperty, BordoProperty, SegnoProperty, IsFocusedProperty);
      FocusableProperty.OverrideDefaultValue<GraficoContorno>(true);
   }

   public IReadOnlyList<PuntoContorno> Punti
   {
      get => GetValue(PuntiProperty);
      set => SetValue(PuntiProperty, value);
   }

   /// <summary>Il posto del punto scelto; -1 se nessuno</summary>
   public int Scelto
   {
      get => GetValue(SceltoProperty);
      set => SetValue(SceltoProperty, value);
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

   private Rect Dentro => new Rect(Bounds.Size).Deflate(Margine);

   protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
   {
      base.OnPropertyChanged(change);
      if (change.Property == PuntiProperty || change.Property == SceltoProperty)
      {
         AutomationProperties.SetHelpText(this, Scelto >= 0 && Scelto < Punti.Count
            ? string.Format(CultureInfo.CurrentCulture, "{0} → {1}", Punti[Scelto].Ingresso, Punti[Scelto].Uscita) : string.Empty);
      }
   }

   public override void Render(DrawingContext context)
   {
      Rect dentro = Dentro;
      Contorno contorno = new(string.Empty, Punti);
      //Lo sfondo trasparente fa arrivare i clic anche sul margine
      context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
      context.DrawRectangle(Sfondo, null, dentro);
      Pen riga = new(Bordo, 0.5);
      for (int i = 1; i < Quadretti; i++)
      {
         double x = dentro.X + (dentro.Width * i / Quadretti), y = dentro.Y + (dentro.Height * i / Quadretti);
         context.DrawLine(riga, new Point(x, dentro.Y), new Point(x, dentro.Bottom));
         context.DrawLine(riga, new Point(dentro.X, y), new Point(dentro.Right, y));
      }

      using (context.PushOpacity(0.18))
      {
         context.DrawGeometry(Segno, null, MiniaturaContorno.Curva(contorno, dentro, piena: true));
      }

      context.DrawRectangle(null, new Pen(IsFocused ? Segno : Bordo), dentro);
      context.DrawGeometry(null, new Pen(Segno, 1.5), MiniaturaContorno.Curva(contorno, dentro, piena: false));
      for (int i = 0; i < Punti.Count; i++)
      {
         //Un angolo è un quadrato, un punto morbido è tondo; quello scelto è pieno
         Point centro = Posto(Punti[i]);
         IBrush? pieno = i == Scelto ? Segno : Sfondo;
         if (Punti[i].Angolo)
         {
            context.DrawRectangle(pieno, new Pen(Segno, 1.5), new Rect(centro.X - 4, centro.Y - 4, 8, 8));
         }
         else
         {
            context.DrawEllipse(pieno, new Pen(Segno, 1.5), centro, 4.5, 4.5);
         }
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
      e.Handled = true;
      Point posto = e.GetPosition(this);
      _prima = (Punti, Scelto);
      int vicino = Enumerable.Range(0, Punti.Count).MinBy(i => Distanza(posto, Punti[i]));
      if (Distanza(posto, Punti[vicino]) <= Presa)
      {
         _punto = Punti[vicino];
         _altri = [.. Punti.Where((_, i) => i != vicino)];
         Scelto = vicino;
      }
      else
      {
         if (Punti.Count >= Contorno.PuntiMassimi)
         {
            return;
         }

         _punto = Livelli(posto);
         _altri = [.. Punti];
         Metti();
      }

      _trascina = true;
      e.Pointer.Capture(this);
   }

   protected override void OnPointerMoved(PointerEventArgs e)
   {
      base.OnPointerMoved(e);
      if (!_trascina)
      {
         return;
      }

      e.Handled = true;
      Point posto = e.GetPosition(this);
      //Ben fuori dal grafico il punto sparisce, e rientrando ricompare; due devono restare
      if (!Dentro.Inflate(Fuori).Contains(posto) && _altri.Count >= 2)
      {
         Scelto = -1;
         Punti = [.. _altri];
         return;
      }

      _punto = Livelli(posto) with { Angolo = _punto.Angolo };
      Metti();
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
      bool scelto = Scelto >= 0 && Scelto < Punti.Count;
      int passo = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? 10 : 1;
      if (_trascina && e.Key == Key.Escape)
      {
         //Esc mentre si trascina annulla solo il trascinamento
         _trascina = false;
         (Punti, Scelto) = _prima;
         e.Handled = true;
      }
      else if (scelto && e.Key is Key.Left or Key.Right or Key.Up or Key.Down)
      {
         PuntoContorno punto = Punti[Scelto];
         punto = e.Key switch
         {
            Key.Left => punto with { Ingresso = Contorno.Fra(Punti, Scelto, punto.Ingresso - passo) },
            Key.Right => punto with { Ingresso = Contorno.Fra(Punti, Scelto, punto.Ingresso + passo) },
            Key.Up => punto with { Uscita = Math.Min(255, punto.Uscita + passo) },
            _ => punto with { Uscita = Math.Max(0, punto.Uscita - passo) }
         };
         Punti = [.. Punti.Select((p, i) => i == Scelto ? punto : p)];
         e.Handled = true;
      }
      else if (e.Key is Key.PageUp or Key.PageDown)
      {
         Scelto = Math.Clamp(Scelto + (e.Key == Key.PageDown ? 1 : -1), 0, Punti.Count - 1);
         e.Handled = true;
      }
      else if (scelto && e.Key is Key.Delete or Key.Back)
      {
         if (scelto && Punti.Count > 2)
         {
            int via = Scelto;
            Scelto = -1;
            Punti = [.. Punti.Where((_, i) => i != via)];
         }

         e.Handled = true;
      }

      base.OnKeyDown(e);
   }

   //Il punto trascinato va fra gli altri, senza scavalcarli né finirci sopra
   private void Metti()
   {
      int posto = _altri.Count(p => p.Ingresso < _punto.Ingresso);
      if (_prima.Punti.Count > _altri.Count)
      {
         //Uno che c'era già resta fra i suoi vicini
         posto = Math.Min(_altri.Count(p => p.Ingresso < _prima.Punti.First(q => !_altri.Contains(q)).Ingresso), _altri.Count);
      }

      List<PuntoContorno> nuovi = [.. _altri];
      nuovi.Insert(posto, _punto);
      int ingresso = Contorno.Fra(nuovi, posto, _punto.Ingresso);
      if (_altri.Exists(p => p.Ingresso == ingresso))
      {
         return;
      }

      nuovi[posto] = _punto with { Ingresso = ingresso };
      Punti = nuovi;
      Scelto = posto;
   }

   private PuntoContorno Livelli(Point posto) => new(
      (int)Math.Round(Math.Clamp((posto.X - Dentro.X) / Dentro.Width, 0, 1) * 255), (int)Math.Round(Math.Clamp((Dentro.Bottom - posto.Y) / Dentro.Height, 0, 1) * 255));

   private Point Posto(PuntoContorno punto) => new(Dentro.X + (punto.Ingresso / 255.0 * Dentro.Width), Dentro.Bottom - (punto.Uscita / 255.0 * Dentro.Height));

   private double Distanza(Point da, PuntoContorno punto)
   {
      Point posto = Posto(punto);
      return Math.Sqrt(((da.X - posto.X) * (da.X - posto.X)) + ((da.Y - posto.Y) * (da.Y - posto.Y)));
   }
}
