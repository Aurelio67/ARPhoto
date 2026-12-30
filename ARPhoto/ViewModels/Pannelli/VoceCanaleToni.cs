using Avalonia.Media;
using ARPhoto.Enums;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Il pulsante di un canale: quale si regola, e se i suoi valori sono già cambiati</summary>
public sealed partial class VoceCanaleToni(CanaleToni canale, IBrush tinta, Action<CanaleToni> scegli, Func<CanaleToni, string> descrivi) : ObservableObject
{
   public CanaleToni Canale => canale;

   public IBrush Tinta => tinta;

   [ObservableProperty]
   public partial bool Acceso { get; set; }

   /// <summary>I suoi valori non sono quelli di partenza: si vede da un punto sotto</summary>
   [ObservableProperty]
   public partial bool Modificato { get; set; }

   public string Suggerimento => descrivi(canale);

   [RelayCommand]
   private void Scegli() => scegli(canale);

   internal void AggiornaTesti() => OnPropertyChanged(nameof(Suggerimento));
}
