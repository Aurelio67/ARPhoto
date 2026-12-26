using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using ARPhoto.Enums;
using ARPhoto.Modello;

namespace ARPhoto.Views;

/// <summary>Il disegno piccolo di una sfumatura, da sinistra a destra, sopra gli scacchi della trasparenza</summary>
public sealed class MiniaturaSfumatura : Control
{
   public static readonly StyledProperty<Gradiente?> GradienteProperty = AvaloniaProperty.Register<MiniaturaSfumatura, Gradiente?>(nameof(Gradiente));

   public static readonly StyledProperty<MetodoSfumatura> MetodoProperty = AvaloniaProperty.Register<MiniaturaSfumatura, MetodoSfumatura>(nameof(Metodo), MetodoSfumatura.Uniforme);

   public static readonly StyledProperty<bool> InvertiProperty = AvaloniaProperty.Register<MiniaturaSfumatura, bool>(nameof(Inverti));

   public static readonly StyledProperty<IBrush?> BordoProperty = AvaloniaProperty.Register<MiniaturaSfumatura, IBrush?>(nameof(Bordo));

   private const int Punti = 512;
   private const int Quadretto = 5;

   private static readonly ConditionalWeakTable<RampaSfumatura, Bitmap> _strisce = [];
   private static readonly IBrush _chiaro = new SolidColorBrush(Color.FromRgb(255, 255, 255)), _scuro = new SolidColorBrush(Color.FromRgb(204, 204, 204)),
      _notteChiaro = new SolidColorBrush(Color.FromRgb(96, 96, 96)), _notteScuro = new SolidColorBrush(Color.FromRgb(70, 70, 70));

   static MiniaturaSfumatura() => AffectsRender<MiniaturaSfumatura>(GradienteProperty, MetodoProperty, InvertiProperty, BordoProperty);

   public Gradiente? Gradiente
   {
      get => GetValue(GradienteProperty);
      set => SetValue(GradienteProperty, value);
   }

   /// <summary>Come si passa da un colore all'altro</summary>
   public MetodoSfumatura Metodo
   {
      get => GetValue(MetodoProperty);
      set => SetValue(MetodoProperty, value);
   }

   public bool Inverti
   {
      get => GetValue(InvertiProperty);
      set => SetValue(InvertiProperty, value);
   }

   public IBrush? Bordo
   {
      get => GetValue(BordoProperty);
      set => SetValue(BordoProperty, value);
   }

   public override void Render(DrawingContext context)
   {
      Rect tutto = new(Bounds.Size);
      if (Gradiente is Gradiente gradiente && tutto.Width > 2)
      {
         Disegna(context, tutto.Deflate(1), gradiente, Metodo, Inverti);
      }

      context.DrawRectangle(null, new Pen(Bordo), tutto.Deflate(0.5));
   }

   /// <summary>La sfumatura dentro un rettangolo, con gli scacchi solo se qualcosa è trasparente</summary>
   internal static void Disegna(DrawingContext context, Rect dentro, Gradiente gradiente, MetodoSfumatura metodo, bool inverti = false)
   {
      RampaSfumatura rampa = RampaSfumatura.Di(gradiente, metodo);
      if (rampa.ConTrasparenza)
      {
         Scacchi(context, dentro);
      }

      Bitmap striscia = _strisce.GetValue(rampa, Striscia);
      using (context.PushTransform(inverti ? Matrix.CreateScale(-1, 1) * Matrix.CreateTranslation(dentro.Left + dentro.Right, 0) : Matrix.Identity))
      {
         context.DrawImage(striscia, new Rect(striscia.Size), dentro);
      }
   }

   /// <param name="notte">Scacchi scuri, perché si veda un disegno chiaro</param>
   internal static void Scacchi(DrawingContext context, Rect dentro, bool notte = false)
   {
      context.FillRectangle(notte ? _notteChiaro : _chiaro, dentro);
      using (context.PushClip(dentro))
      {
         for (int y = 0; y * Quadretto < dentro.Height; y++)
         {
            for (int x = y % 2; x * Quadretto < dentro.Width; x += 2)
            {
               context.FillRectangle(notte ? _notteScuro : _scuro, new Rect(dentro.X + (x * Quadretto), dentro.Y + (y * Quadretto), Quadretto, Quadretto));
            }
         }
      }
   }

   private static Bitmap Striscia(RampaSfumatura rampa)
   {
      uint[] colori = new uint[Punti];
      for (int i = 0; i < Punti; i++)
      {
         colori[i] = rampa.Colori[(int)Math.Round((double)i * RampaSfumatura.Ultimo / (Punti - 1))];
      }

      GCHandle fermi = GCHandle.Alloc(colori, GCHandleType.Pinned);
      try
      {
         return new Bitmap(PixelFormat.Bgra8888, AlphaFormat.Premul, fermi.AddrOfPinnedObject(), new PixelSize(Punti, 1), new Vector(96, 96), Punti * 4);
      }
      finally
      {
         fermi.Free();
      }
   }
}
