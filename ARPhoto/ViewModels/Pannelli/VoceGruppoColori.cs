using Avalonia.Media;
using ARPhoto.Enums;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Il pulsante di un gruppo di colori: com'è quel colore, che cosa diventa e se i suoi inchiostri sono cambiati</summary>
public sealed partial class VoceGruppoColori(GruppoColori gruppo, IBrush prima, Action<GruppoColori> scegli, Func<GruppoColori, string> descrivi) : ObservableObject
{
   public GruppoColori Gruppo => gruppo;

   /// <summary>Il colore di partenza, nella metà a sinistra</summary>
   public IBrush Prima => prima;

   /// <summary>Che cosa diventa, nella metà a destra</summary>
   [ObservableProperty]
   public partial IBrush? Dopo { get; set; }

   [ObservableProperty]
   public partial bool Acceso { get; set; }

   /// <summary>I suoi inchiostri non sono a zero: si vede da un punto sotto</summary>
   [ObservableProperty]
   public partial bool Modificato { get; set; }

   public string Suggerimento => descrivi(gruppo);

   [RelayCommand]
   private void Scegli() => scegli(gruppo);

   internal void AggiornaTesti() => OnPropertyChanged(nameof(Suggerimento));
}
