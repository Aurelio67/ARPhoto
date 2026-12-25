using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using SkiaSharp;

namespace ARPhoto.Views;

/// <summary>Opzioni maschera di livello: il colore della sovrapposizione e quanto copre l'immagine, provati subito sul quadro</summary>
public partial class OpzioniMascheraWindow : Window
{
   private Action<SKColor>? _prova;
   private Color _colore;

   public OpzioniMascheraWindow()
   {
      InitializeComponent();
   }

   /// <summary>Apre la finestra con il colore attuale (l'alfa è l'opacità) e avvisa <paramref name="prova"/> a ogni cambio; null se si annulla</summary>
   public static async Task<SKColor?> Mostra(Window proprietaria, SKColor attuale, Action<SKColor> prova)
   {
      OpzioniMascheraWindow finestra = new() { _colore = Color.FromRgb(attuale.Red, attuale.Green, attuale.Blue) };
      finestra.Opacita.Value = Math.Round(attuale.Alpha / 2.55);
      finestra.Aggiorna();
      finestra._prova = prova;
      finestra.Opacita.ValueChanged += (_, _) => finestra.Aggiorna();
      return await finestra.ShowDialog<bool>(proprietaria) ? finestra.Scelto : null;
   }

   private SKColor Scelto => new(_colore.R, _colore.G, _colore.B, (byte)Math.Round(Opacita.Value * 2.55));

   private void Aggiorna()
   {
      Campione.Background = new SolidColorBrush(_colore);
      Valore.Text = $"{Opacita.Value:0}%";
      _prova?.Invoke(Scelto);
   }

   private async void Colore_Click(object? sender, RoutedEventArgs e)
   {
      if (await SceltaColoreWindow.Scegli(this, _colore) is Color scelto)
      {
         _colore = Color.FromRgb(scelto.R, scelto.G, scelto.B);
         Aggiorna();
      }
   }

   private void Ok_Click(object? sender, RoutedEventArgs e) => Close(true);

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close(false);
}
