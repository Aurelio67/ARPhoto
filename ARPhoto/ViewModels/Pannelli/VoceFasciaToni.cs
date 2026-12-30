using Avalonia.Media;
using ARPhoto.Enums;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Il pulsante di una fascia di toni: ombre, mezzi toni o luci, con il suo nome e se i suoi valori sono cambiati</summary>
public sealed partial class VoceFasciaToni(FasciaToni fascia, Action<FasciaToni> scegli, Func<FasciaToni, string> nome, Func<FasciaToni, string> descrivi) : ObservableObject
{
   public FasciaToni Fascia => fascia;

   /// <summary>Quanto sono chiari i toni che cambia</summary>
   public IBrush Tinta => fascia switch { FasciaToni.Ombre => Brushes.Black, FasciaToni.Luci => Brushes.White, _ => Brushes.Gray };

   [ObservableProperty]
   public partial bool Acceso { get; set; }

   /// <summary>I suoi valori non sono quelli di partenza: si vede da un punto sotto</summary>
   [ObservableProperty]
   public partial bool Modificato { get; set; }

   public string Nome => nome(fascia);

   public string Suggerimento => descrivi(fascia);

   [RelayCommand]
   private void Scegli() => scegli(fascia);

   internal void AggiornaTesti() => OnPropertyChanged(string.Empty);
}
