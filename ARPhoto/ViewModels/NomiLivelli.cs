using Avalonia.Media;
using Avalonia.Media.Immutable;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;

namespace ARPhoto.ViewModels;

/// <summary>Nomi tradotti dei metodi di fusione, dei colori e dei blocchi dei livelli, e le tinte delle etichette</summary>
public static class NomiLivelli
{
   private static readonly Dictionary<ColoreLivello, IBrush> _tinte = new()
   {
      [ColoreLivello.Rosso] = Tinta("#FF756E"),
      [ColoreLivello.Arancione] = Tinta("#FAA855"),
      [ColoreLivello.Giallo] = Tinta("#E3DB5D"),
      [ColoreLivello.Verde] = Tinta("#94DF7D"),
      [ColoreLivello.VerdeAcqua] = Tinta("#1B959A"),
      [ColoreLivello.Blu] = Tinta("#89BDF8"),
      [ColoreLivello.Indaco] = Tinta("#6767EC"),
      [ColoreLivello.Magenta] = Tinta("#D83790"),
      [ColoreLivello.Fucsia] = Tinta("#C038CC"),
      [ColoreLivello.Viola] = Tinta("#A38DDD"),
      [ColoreLivello.Grigio] = Tinta("#ACACAC")
   };

   /// <summary>I metodi che aprono un gruppo dell'elenco: prima di loro va una riga di separazione</summary>
   public static IReadOnlySet<MetodoFusione> IniziGruppo { get; } = new HashSet<MetodoFusione>
   {
      MetodoFusione.Scurisci, MetodoFusione.Schiarisci, MetodoFusione.Sovrapponi, MetodoFusione.Differenza, MetodoFusione.Tonalita
   };

   public static string Metodo(MetodoFusione metodo) => Lingua.Istanza.T("fusione." + Chiave(metodo.ToString()), metodo.ToString());

   public static string Colore(ColoreLivello colore) => Lingua.Istanza.T("coloreLivello." + Chiave(colore.ToString()), colore.ToString());

   /// <summary>Tinta dell'etichetta; null senza colore</summary>
   public static IBrush? Pennello(ColoreLivello colore) => _tinte.GetValueOrDefault(colore);

   public static string Blocco(BlocchiLivello blocco) => Lingua.Istanza.T("blocco." + Chiave(blocco.ToString()), blocco.ToString());

   /// <summary>Cosa impedisce il blocco</summary>
   public static string SpiegaBlocco(BlocchiLivello blocco) => Lingua.Istanza.T("blocco." + Chiave(blocco.ToString()) + ".descrizione", Blocco(blocco));

   /// <summary>I blocchi messi, separati da virgole; con Tutto basta lui</summary>
   public static string Blocchi(BlocchiLivello blocchi) => blocchi.HasFlag(BlocchiLivello.Tutto)
      ? Blocco(BlocchiLivello.Tutto)
      : string.Join(", ", BlocchiLivelli.Tutti.Where(b => blocchi.HasFlag(b)).Select(Blocco));

   public static MaterialIconKind Icona(BlocchiLivello blocco) => blocco switch
   {
      BlocchiLivello.Trasparenza => MaterialIconKind.Checkerboard,
      BlocchiLivello.Immagine => MaterialIconKind.Brush,
      BlocchiLivello.Posizione => MaterialIconKind.CursorMove,
      BlocchiLivello.Annidamento => MaterialIconKind.Crop,
      _ => MaterialIconKind.Lock
   };

   private static string Chiave(string nome) => char.ToLowerInvariant(nome[0]) + nome[1..];

   private static ImmutableSolidColorBrush Tinta(string colore) => new(Color.Parse(colore));
}
