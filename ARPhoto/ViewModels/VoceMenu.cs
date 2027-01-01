using System.Windows.Input;
using Avalonia.Media;
using ARPhoto.Catalogo;

namespace ARPhoto.ViewModels;

/// <summary>Voce della barra dei menu, generata dal catalogo delle funzioni</summary>
public sealed partial class VoceMenu : ObservableObject
{
   /// <summary>"-" = separatore (Avalonia lo disegna da solo). Può cambiare: "Annulla Rotazione 180°"</summary>
   public required string Titolo
   {
      get;
      set => SetProperty(ref field, value);
   }

   public Funzione? Funzione { get; init; }

   public MaterialIconKind? Icona { get; init; }

   /// <summary>Campione di un colore al posto dell'icona: il segno di spunta gli va sopra</summary>
   public IBrush? Tinta { get; init; }

   public bool ConTinta => Tinta is not null;

   public bool IconaVisibile => Icona is not null && !ConTinta && !Segnata;

   public string? Scorciatoia => Funzione?.Scorciatoia;

   public ICommand? Comando { get; init; }

   public object? Parametro { get; init; }

   public string? Suggerimento { get; init; }

   /// <summary>Si può scegliere (spenta per esempio per un file recente che non esiste più, o Annulla senza niente da annullare)</summary>
   public bool Attiva
   {
      get;
      set => SetProperty(ref field, value);
   } = true;

   public IReadOnlyList<VoceMenu> Voci { get; init; } = [];

   /// <summary>Voce accesa (pannello aperto, lingua scelta...): la spunta al posto dell'icona</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(IconaVisibile), nameof(Segnata), nameof(Segno))]
   public partial bool Spuntata { get; set; }

   /// <summary>Vale solo per alcuni dei livelli selezionati: un trattino al posto della spunta</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(IconaVisibile), nameof(Segnata), nameof(Segno))]
   public partial bool Parziale { get; set; }

   public bool Segnata => Spuntata || Parziale;

   public MaterialIconKind Segno => Spuntata ? MaterialIconKind.CheckBold : MaterialIconKind.MinusThick;

   /// <summary>Voce non ancora realizzata: resta cliccabile (spiega in che fase arriva) ma si vede attenuata</summary>
   public bool DaFare => Funzione is not null && Funzione.Stato != StatoFunzione.Completata;

   /// <summary>Un nome scritto da altri com'è: in un menu un trattino basso da solo sparirebbe</summary>
   public static string Letterale(string nome) => nome.Replace("_", "__", StringComparison.Ordinal);

   public static VoceMenu Separatore { get; } = new() { Titolo = "-" };
}
