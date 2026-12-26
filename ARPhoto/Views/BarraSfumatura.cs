using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>
/// La barra di una sfumatura: sopra i punti di opacità, sotto quelli di colore, e accanto a quello scelto i rombi dei punti medi. Un clic lungo la barra aggiunge un punto,
/// trascinandolo si sposta (con Alt se ne fa una copia) e portandolo via sparisce. Con il fuoco: le frecce lo spostano, Canc lo toglie, Pag su e Pag giù passano a quello accanto
/// </summary>
public sealed class BarraSfumatura : Control
{
   public static readonly StyledProperty<IBrush?> BordoProperty = AvaloniaProperty.Register<BarraSfumatura, IBrush?>(nameof(Bordo));

   public static readonly StyledProperty<IBrush?> SegnoProperty = AvaloniaProperty.Register<BarraSfumatura, IBrush?>(nameof(Segno));

   public static readonly StyledProperty<IBrush?> SfondoProperty = AvaloniaProperty.Register<BarraSfumatura, IBrush?>(nameof(Sfondo));

   /// <summary>L'altezza che serve</summary>
   public const double Alta = 76;

   private const double Margine = 9;
   private const double AltoBarra = 22;
   private const double MezzoPunto = 6;
   private const double Presa = 8;
   private const double Fuori = 34;

   private bool _trascina;
   private bool _via;
   private Gradiente? _prima;
   private SceltaPunto _sceltoPrima;
   private Gradiente? _senza;
   private double _scarto;

   static BarraSfumatura()
   {
      AffectsRender<BarraSfumatura>(BordoProperty, SegnoProperty, SfondoProperty, IsFocusedProperty);
      FocusableProperty.OverrideDefaultValue<BarraSfumatura>(true);
   }

   /// <summary>Un doppio clic su un punto di colore: si sceglie il suo colore</summary>
   public event Action? RichiestaColore;

   public IBrush? Bordo
   {
      get => GetValue(BordoProperty);
      set => SetValue(BordoProperty, value);
   }

   /// <summary>Quello che è scelto</summary>
   public IBrush? Segno
   {
      get => GetValue(SegnoProperty);
      set => SetValue(SegnoProperty, value);
   }

   public IBrush? Sfondo
   {
      get => GetValue(SfondoProperty);
      set => SetValue(SfondoProperty, value);
   }

   private ModificaSfumaturaViewModel? ViewModel => DataContext as ModificaSfumaturaViewModel;

   private Rect Barra => new(Margine, AltoBarra, Math.Max(1, Bounds.Width - (2 * Margine)), Bounds.Height - (2 * AltoBarra));

   protected override void OnDataContextChanged(EventArgs e)
   {
      base.OnDataContextChanged(e);
      if (ViewModel is ModificaSfumaturaViewModel vm)
      {
         vm.PropertyChanged += (_, _) => Aggiorna();
         Aggiorna();
      }
   }

   private void Aggiorna()
   {
      if (ViewModel is ModificaSfumaturaViewModel vm)
      {
         AutomationProperties.SetHelpText(this, !vm.HaPunto ? string.Empty : string.Format(CultureInfo.CurrentCulture, "{0} {1}%", vm.HaColore ? vm.CodiceColore : vm.HaOpacita ? vm.Opacita + "%" : string.Empty, vm.Posto).Trim());
      }

      InvalidateVisual();
   }

   public override void Render(DrawingContext context)
   {
      //Lo sfondo trasparente fa arrivare i clic anche fuori dalla barra
      context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
      if (ViewModel is not ModificaSfumaturaViewModel vm)
      {
         return;
      }

      Rect barra = Barra;
      MiniaturaSfumatura.Disegna(context, barra, vm.Gradiente, vm.Metodo);
      context.DrawRectangle(null, new Pen(IsFocused ? Segno : Bordo), barra.Inflate(0.5));
      if (vm.ConDisturbo)
      {
         return;
      }

      SceltaPunto scelto = vm.Scelto;
      for (int i = 0; i < vm.Gradiente.Opacita.Count; i++)
      {
         byte grigio = (byte)(255 - (vm.Gradiente.Opacita[i].Opacita * 2.55));
         Punto(context, new SceltaPunto(true, i), new SolidColorBrush(Color.FromRgb(grigio, grigio, grigio)), !scelto.Medio && scelto.Opacita && scelto.Indice == i);
      }

      for (int i = 0; i < vm.Gradiente.Colori.Count; i++)
      {
         SkiaSharp.SKColor c = vm.Gradiente.Colori[i].Colore;
         Punto(context, new SceltaPunto(false, i), new SolidColorBrush(Color.FromRgb(c.Red, c.Green, c.Blue)), !scelto.Medio && !scelto.Opacita && scelto.Indice == i);
      }

      foreach (SceltaPunto medio in Medi(vm))
      {
         Point c = Centro(medio);
         StreamGeometry rombo = Forma([new(c.X - 4.5, c.Y), new(c.X, c.Y - 4.5), new(c.X + 4.5, c.Y), new(c.X, c.Y + 4.5)]);
         context.DrawGeometry(scelto == medio ? Segno : Sfondo, new Pen(Segno, 1.2), rombo);
      }
   }

   //Una casetta con la punta verso la barra e dentro il suo colore; quando è scelta la punta è piena
   private void Punto(DrawingContext context, SceltaPunto punto, IBrush colore, bool scelto)
   {
      double x = X(ViewModel!.PostoDi(punto)), verso = punto.Opacita ? -1 : 1, bordo = punto.Opacita ? Barra.Top - 1 : Barra.Bottom + 1;
      double tetto = bordo + (6 * verso), fondo = bordo + (18 * verso);
      Pen riga = new(scelto ? Segno : Bordo, scelto ? 1.6 : 1.1);
      context.DrawGeometry(Sfondo, riga, Forma([new(x, bordo), new(x + MezzoPunto, tetto), new(x + MezzoPunto, fondo), new(x - MezzoPunto, fondo), new(x - MezzoPunto, tetto)]));
      if (scelto)
      {
         context.DrawGeometry(Segno, null, Forma([new(x, bordo), new(x + MezzoPunto, tetto), new(x - MezzoPunto, tetto)]));
      }

      context.DrawRectangle(colore, new Pen(Bordo, 0.6), new Rect(x - MezzoPunto + 2, Math.Min(tetto + (1.5 * verso), fondo - (2 * verso)), (2 * MezzoPunto) - 4, 8.5));
   }

   private static StreamGeometry Forma(Point[] punti)
   {
      StreamGeometry forma = new();
      using StreamGeometryContext g = forma.Open();
      g.BeginFigure(punti[0], isFilled: true);
      foreach (Point punto in punti.Skip(1))
      {
         g.LineTo(punto);
      }

      g.EndFigure(isClosed: true);
      return forma;
   }

   //I punti medi accanto a quello scelto: prima e dopo di lui
   private static IEnumerable<SceltaPunto> Medi(ModificaSfumaturaViewModel vm)
   {
      if (!vm.HaPunto)
      {
         yield break;
      }

      SceltaPunto scelto = vm.Scelto;
      int quanti = scelto.Opacita ? vm.Gradiente.Opacita.Count : vm.Gradiente.Colori.Count;
      foreach (int i in scelto.Medio ? [scelto.Indice] : new[] { scelto.Indice, scelto.Indice + 1 })
      {
         if (i > 0 && i < quanti && vm.PostoDi(new(scelto.Opacita, i)) > vm.PostoDi(new(scelto.Opacita, i - 1)))
         {
            yield return new(scelto.Opacita, i, Medio: true);
         }
      }
   }

   protected override void OnPointerPressed(PointerPressedEventArgs e)
   {
      base.OnPointerPressed(e);
      if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || ViewModel is not { ConDisturbo: false } vm)
      {
         return;
      }

      _ = Focus();
      e.Handled = true;
      Point posto = e.GetPosition(this);
      (_prima, _sceltoPrima, _via) = (vm.Gradiente, vm.Scelto, false);
      if (Sotto(posto) is SceltaPunto preso)
      {
         vm.Scelto = preso;
         //Si tiene da dove lo si è preso: un clic non lo sposta
         _scarto = posto.X - (preso.Medio ? Centro(preso).X : X(vm.PostoDi(preso)));
         if (e.ClickCount == 2 && vm.HaColore)
         {
            RichiestaColore?.Invoke();
            return;
         }

         if (e.KeyModifiers.HasFlag(KeyModifiers.Alt) && !preso.Medio)
         {
            Copia(vm, preso);
         }
      }
      else
      {
         _scarto = 0;
         vm.Aggiungi(posto.Y < Barra.Center.Y, PostoIn(posto.X));
      }

      _trascina = true;
      e.Pointer.Capture(this);
   }

   protected override void OnPointerMoved(PointerEventArgs e)
   {
      base.OnPointerMoved(e);
      if (!_trascina || ViewModel is not ModificaSfumaturaViewModel vm)
      {
         return;
      }

      e.Handled = true;
      Point posto = e.GetPosition(this) - new Point(_scarto, 0);
      if (_via)
      {
         if (Lontano(posto))
         {
            return;
         }

         //Rientrando ricompare, dove adesso è il puntatore
         vm.Gradiente = _senza!;
         vm.Scelto = _sceltoPrima;
         _via = false;
      }

      if (!vm.HaPunto)
      {
         return;
      }

      if (vm.Scelto.Medio)
      {
         int da = vm.PostoDi(vm.Scelto with { Indice = vm.Scelto.Indice - 1 }), a = vm.PostoDi(vm.Scelto);
         vm.SpostaMedio(vm.Scelto, (int)Math.Round((PostoIn(posto.X) - da) * 100.0 / Math.Max(1, a - da)));
      }
      else if (Lontano(posto) && vm.PuoEliminare)
      {
         (_senza, _sceltoPrima, _via) = (vm.Gradiente, vm.Scelto, true);
         vm.Elimina();
      }
      else
      {
         vm.Sposta(PostoIn(posto.X));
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
      if (ViewModel is not { ConDisturbo: false } vm)
      {
         base.OnKeyDown(e);
         return;
      }

      int passo = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? 10 : 1;
      if (_trascina && e.Key == Key.Escape)
      {
         //Esc mentre si trascina annulla solo il trascinamento
         _trascina = false;
         vm.Gradiente = _prima!;
         vm.Scelto = _sceltoPrima;
      }
      else if (vm.HaPunto && e.Key is Key.Left or Key.Right)
      {
         vm.Posto = Math.Clamp((vm.Posto ?? 0) + (e.Key == Key.Right ? passo : -passo), vm.PostoMinimo, vm.PostoMassimo);
      }
      else if (e.Key is Key.PageUp or Key.PageDown)
      {
         int quanti = vm.Scelto.Opacita ? vm.Gradiente.Opacita.Count : vm.Gradiente.Colori.Count;
         vm.Scelto = new(vm.Scelto.Opacita, Math.Clamp(vm.Scelto.Indice + (e.Key == Key.PageDown ? 1 : -1), 0, quanti - 1));
      }
      else if (e.Key is Key.Up or Key.Down)
      {
         //Dai colori alle opacità e ritorno, sul punto più vicino
         bool sopra = e.Key == Key.Up;
         int qui = vm.HaPunto ? vm.PostoDi(vm.Scelto) : 0, quanti = sopra ? vm.Gradiente.Opacita.Count : vm.Gradiente.Colori.Count;
         vm.Scelto = new(sopra, Enumerable.Range(0, quanti).MinBy(i => Math.Abs(vm.PostoDi(new(sopra, i)) - qui)));
      }
      else if (vm.HaPunto && e.Key is Key.Delete or Key.Back)
      {
         vm.Elimina();
      }
      else
      {
         base.OnKeyDown(e);
         return;
      }

      e.Handled = true;
   }

   //La copia parte da dov'è il punto, e si trascina lei
   private static void Copia(ModificaSfumaturaViewModel vm, SceltaPunto punto)
   {
      vm.Gradiente = punto.Opacita
         ? new Gradiente(string.Empty, vm.Gradiente.Colori, [.. vm.Gradiente.Opacita, vm.Gradiente.Opacita[punto.Indice]], vm.Gradiente.Morbidezza)
         : new Gradiente(string.Empty, [.. vm.Gradiente.Colori, vm.Gradiente.Colori[punto.Indice]], vm.Gradiente.Opacita, vm.Gradiente.Morbidezza);
      vm.Scelto = punto with { Indice = punto.Indice + 1 };
   }

   private SceltaPunto? Sotto(Point posto)
   {
      ModificaSfumaturaViewModel vm = ViewModel!;
      foreach (SceltaPunto medio in Medi(vm))
      {
         Point c = Centro(medio);
         if (Math.Abs(posto.X - c.X) <= 6 && Math.Abs(posto.Y - c.Y) <= 7)
         {
            return medio;
         }
      }

      bool sopra = posto.Y < Barra.Top;
      if (!sopra && posto.Y <= Barra.Bottom)
      {
         return null;
      }

      int quanti = sopra ? vm.Gradiente.Opacita.Count : vm.Gradiente.Colori.Count;
      //Fra due uno sull'altro vale quello scelto, poi l'ultimo
      SceltaPunto[] vicini =
      [
         .. Enumerable.Range(0, quanti).Select(i => new SceltaPunto(sopra, i)).Where(p => Math.Abs(X(vm.PostoDi(p)) - posto.X) <= Presa)
            .OrderBy(p => Math.Abs(X(vm.PostoDi(p)) - posto.X)).ThenByDescending(p => p == vm.Scelto).ThenByDescending(p => p.Indice)
      ];
      return vicini.Length > 0 ? vicini[0] : null;
   }

   private Point Centro(SceltaPunto medio)
   {
      double da = X(ViewModel!.PostoDi(medio with { Indice = medio.Indice - 1 })), a = X(ViewModel.PostoDi(medio));
      return new(da + ((a - da) * ViewModel.MedioDi(medio) / 100), medio.Opacita ? Barra.Top - 6 : Barra.Bottom + 6);
   }

   private bool Lontano(Point posto) => posto.Y < Barra.Top - Fuori || posto.Y > Barra.Bottom + Fuori;

   private double X(int posto) => Barra.X + ((double)posto / Gradiente.Lunghezza * Barra.Width);

   private int PostoIn(double x) => (int)Math.Round(Math.Clamp((x - Barra.X) / Barra.Width, 0, 1) * Gradiente.Lunghezza);
}
