using ARPhoto.Catalogo;

namespace ARPhoto.ViewModels;

/// <summary>
/// Pulsante della barra degli strumenti: un gruppo (es. Lazo, Lazo poligonale, Lazo magnetico) di cui se ne vede uno.
/// Il triangolino indica che ce ne sono altri: tasto destro o pressione lunga per sceglierli.
/// </summary>
public sealed partial class GruppoStrumentiViewModel : ObservableObject
{
   public GruppoStrumentiViewModel(GruppoCatalogo gruppo)
   {
      Gruppo = gruppo;
      Varianti = [.. gruppo.Funzioni];
      Attivo = Varianti[0];
   }

   public GruppoCatalogo Gruppo { get; }

   public IReadOnlyList<Funzione> Varianti { get; }

   public bool HaVarianti => Varianti.Count > 1;

   /// <summary>Strumento del gruppo in vista sul pulsante</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(Suggerimento))]
   public partial Funzione Attivo { get; set; }

   /// <summary>È lo strumento in uso</summary>
   [ObservableProperty]
   public partial bool Selezionato { get; set; }

   public string Suggerimento => Attivo.Scorciatoia is { Length: > 0 } tasto
      ? $"{Attivo.Titolo} ({tasto})"
      : Attivo.Titolo;

   /// <summary>Lingua cambiata</summary>
   public void AggiornaTesti() => OnPropertyChanged(nameof(Suggerimento));
}
