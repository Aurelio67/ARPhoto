using Avalonia.Media;
using Avalonia.Media.Immutable;
using ARPhoto.Localizzazione;
using SkiaSharp;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Un colore pronto per la tinta di Bianco e nero, sul suo pulsante</summary>
public sealed class VoceTintaPronta(string chiave, SKColor colore, Action<SKColor> scegli) : ObservableObject
{
   public SKColor Colore => colore;

   public IBrush Pennello { get; } = new ImmutableSolidColorBrush(Color.FromRgb(colore.Red, colore.Green, colore.Blue));

   public string Nome => Lingua.Istanza.T("regolazione.biancoNero.tinta." + chiave);

   public RelayCommand ScegliCommand { get; } = new(() => scegli(colore));

   /// <summary>È il colore della tinta di adesso</summary>
   public bool Acceso
   {
      get;
      set => SetProperty(ref field, value);
   }

   public void AggiornaTesti() => OnPropertyChanged(nameof(Nome));
}
