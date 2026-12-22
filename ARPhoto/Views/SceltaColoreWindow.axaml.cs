using Avalonia.Controls;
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

   /// <summary>Apre la finestra sopra <paramref name="proprietaria"/> partendo da <paramref name="iniziale"/></summary>
   public static Task<Color?> Scegli(Window proprietaria, Color iniziale)
   {
      SceltaColoreWindow finestra = new();
      finestra.Selettore.Color = iniziale;
      return finestra.ShowDialog<Color?>(proprietaria);
   }

   private void Conferma_Click(object? sender, RoutedEventArgs e) => Close(Selettore.Color);

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close(null);
}
