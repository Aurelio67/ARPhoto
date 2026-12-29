using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>Finestra di scelta di un colore: restituisce il colore confermato, oppure null se si annulla</summary>
public partial class SceltaColoreWindow : Window
{
   private const int CifreEsadecimali = 6;

   private bool _confermata;

   public SceltaColoreWindow()
   {
      InitializeComponent();
      //Il codice esadecimale vale appena è intero, senza Invio e senza lasciare il campo
      Selettore.AddHandler(TextBox.TextChangedEvent, Codice_TextChanged);
   }

   /// <summary>Il colore di un livello di riempimento: con gli ultimi colori scelti e il contagocce sul quadro</summary>
   public SceltaColoreWindow(SceltaTintaViewModel vm) : this()
   {
      DataContext = vm;
      Title = vm.Titolo;
      Riempimento.IsVisible = true;
      Prepara(vm.Colore, colore => vm.Colore = colore);
      Attuale.Background = new SolidColorBrush(vm.Iniziale);
      vm.PropertyChanged += Tinta_PropertyChanged;
      Closed += (_, _) => vm.PropertyChanged -= Tinta_PropertyChanged;
   }

   //Preso dal quadro o dai recenti
   private void Tinta_PropertyChanged(object? sender, PropertyChangedEventArgs e)
   {
      if (e.PropertyName == nameof(SceltaTintaViewModel.Colore) && sender is SceltaTintaViewModel vm)
      {
         Selettore.Color = vm.Colore;
      }
   }

   /// <summary>Vero se si preme OK: il colore è nel ViewModel. Non blocca da sola la finestra che la apre: lo fa <see cref="SoloQuadro"/>, che lascia lavorare sul quadro</summary>
   public Task<bool> Mostra(Window proprietaria)
   {
      TaskCompletionSource<bool> esito = new();
      Closed += (_, _) => esito.TrySetResult(_confermata);
      InAltoADestra(this, proprietaria);
      Show(proprietaria);
      return esito.Task;
   }

   /// <summary>La finestra si aprirà in alto a destra, sopra i pannelli del colore e delle proprietà: il quadro resta libero e la riga del livello si vede</summary>
   internal static void InAltoADestra(Window finestra, Window proprietaria) =>
      //Dopo l'apertura, che la mette al centro
      finestra.Opened += (_, _) => Dispatcher.UIThread.Post(() =>
      {
         PixelPoint angolo = proprietaria.PointToScreen(new Point(proprietaria.ClientSize.Width - finestra.ClientSize.Width - MargineDestro, MargineAlto));
         finestra.Position = new PixelPoint(Math.Max(proprietaria.Position.X, angolo.X), angolo.Y);
      }, DispatcherPriority.Background);

   private const double MargineDestro = 48, MargineAlto = 96;

   /// <summary>
   /// Apre la finestra sopra <paramref name="proprietaria"/> partendo da <paramref name="iniziale"/>. A ogni cambio avvisa <paramref name="prova"/>:
   /// se si annulla, chi l'ha aperta rimette il colore di prima. In questo caso si vedono anche il colore nuovo e quello di prima, vicini
   /// </summary>
   public static Task<Color?> Scegli(Window proprietaria, Color iniziale, Action<Color>? prova = null, string? titolo = null)
   {
      SceltaColoreWindow finestra = new();
      finestra.Title = titolo ?? finestra.Title;
      finestra.Prepara(iniziale, prova);
      return finestra.ShowDialog<Color?>(proprietaria);
   }

   private void Prepara(Color iniziale, Action<Color>? prova)
   {
      Selettore.Color = iniziale;
      Confronto.IsVisible = prova is not null;
      Nuovo.Background = new SolidColorBrush(iniziale);
      Attuale.Background = new SolidColorBrush(iniziale);
      Selettore.ColorChanged += (_, e) =>
      {
         Nuovo.Background = new SolidColorBrush(e.NewColor);
         prova?.Invoke(e.NewColor);
      };
   }

   private void Codice_TextChanged(object? sender, TextChangedEventArgs e)
   {
      if (e.Source is TextBox { Name: "PART_HexTextBox", IsFocused: true, Text: string testo } && testo.TrimStart('#') is { Length: CifreEsadecimali } codice
          && Color.TryParse("#" + codice, out Color colore) && colore != Selettore.Color)
      {
         Selettore.Color = colore;
      }
   }

   private void Conferma_Click(object? sender, RoutedEventArgs e)
   {
      _confermata = true;
      Close(Selettore.Color);
   }

   private void Attuale_PointerPressed(object? sender, PointerPressedEventArgs e) => Selettore.Color = (Attuale.Background as ISolidColorBrush)?.Color ?? Selettore.Color;

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close(null);
}
