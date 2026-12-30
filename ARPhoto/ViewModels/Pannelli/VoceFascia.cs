using Avalonia.Media;
using ARPhoto.Enums;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Il pulsante di una fascia di tinte: da che colore parte, che cosa diventa e se i suoi valori sono cambiati</summary>
public sealed partial class VoceFascia(FasciaTinte fascia, Action<FasciaTinte> scegli, Func<FasciaTinte, string> descrivi) : ObservableObject
{
   public FasciaTinte Fascia => fascia;

   [ObservableProperty]
   public partial bool Acceso { get; set; }

   /// <summary>I suoi valori non sono quelli di partenza: si vede da un punto sotto</summary>
   [ObservableProperty]
   public partial bool Modificato { get; set; }

   /// <summary>Il colore di partenza, nella metà a sinistra</summary>
   [ObservableProperty]
   public partial IBrush? Prima { get; set; }

   /// <summary>Che cosa diventa, nella metà a destra</summary>
   [ObservableProperty]
   public partial IBrush? Dopo { get; set; }

   public string Suggerimento => descrivi(fascia);

   [RelayCommand]
   private void Scegli() => scegli(fascia);

   internal void AggiornaTesti() => OnPropertyChanged(nameof(Suggerimento));
}
