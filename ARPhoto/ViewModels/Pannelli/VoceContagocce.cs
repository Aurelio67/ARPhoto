using Avalonia.Media;
using ARPhoto.Enums;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Uno dei tre contagocce dei livelli tonali: acceso prende i colori dal quadro, e il doppio clic sceglie il colore a cui porta</summary>
public sealed partial class VoceContagocce(PuntoToni punto, Action<PuntoToni> scegli, Func<PuntoToni, string> descrivi, Func<PuntoToni, IBrush> tinta) : ObservableObject
{
   public PuntoToni Punto => punto;

   [ObservableProperty]
   public partial bool Acceso { get; set; }

   /// <summary>Il colore a cui porta</summary>
   public IBrush Tinta => tinta(punto);

   public string Suggerimento => descrivi(punto);

   [RelayCommand]
   private void Scegli() => scegli(punto);

   internal void AggiornaTesti()
   {
      OnPropertyChanged(nameof(Suggerimento));
      OnPropertyChanged(nameof(Tinta));
   }
}
