using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace ARPhoto.Views;

/// <summary>Finestra di scelta di un colore: restituisce il colore confermato, oppure null se si annulla</summary>
public partial class SceltaColoreWindow : Window
{
   public SceltaColoreWindow()
   {
      InitializeComponent();
   }

   /// <summary>
   /// Apre la finestra sopra <paramref name="proprietaria"/> partendo da <paramref name="iniziale"/>. A ogni cambio avvisa <paramref name="prova"/>:
   /// se si annulla, chi l'ha aperta rimette il colore di prima. In questo caso si vedono anche il colore nuovo e quello di prima, vicini
   /// </summary>
   public static Task<Color?> Scegli(Window proprietaria, Color iniziale, Action<Color>? prova = null, string? titolo = null)
   {
      SceltaColoreWindow finestra = new();
      finestra.Title = titolo ?? finestra.Title;
      finestra.Selettore.Color = iniziale;
      finestra.Confronto.IsVisible = prova is not null;
      finestra.Nuovo.Background = new SolidColorBrush(iniziale);
      finestra.Attuale.Background = new SolidColorBrush(iniziale);
      finestra.Selettore.ColorChanged += (_, e) =>
      {
         finestra.Nuovo.Background = new SolidColorBrush(e.NewColor);
         prova?.Invoke(e.NewColor);
      };
      return finestra.ShowDialog<Color?>(proprietaria);
   }

   private void Conferma_Click(object? sender, RoutedEventArgs e) => Close(Selettore.Color);

   private void Attuale_PointerPressed(object? sender, PointerPressedEventArgs e) => Selettore.Color = (Attuale.Background as ISolidColorBrush)?.Color ?? Selettore.Color;

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close(null);
}
