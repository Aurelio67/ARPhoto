using System.Globalization;
using System.Runtime.CompilerServices;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Quali righe mostra il pannello Livelli di un documento. Riguarda solo il pannello: l'immagine e la cronologia non cambiano.
/// I livelli che non si mostrano non sono mai selezionati (<see cref="Selezione"/>), così un comando non tocca quello che non si vede.
/// </summary>
/// <remarks>Un filtro non cambia mai: ogni scelta ne crea uno nuovo (con <c>with</c>). Ogni criterio ricorda il suo valore anche quando se ne usa un altro</remarks>
public sealed record FiltroLivelli
{
   //Se un livello è vuoto lo dicono i suoi pixel, che non cambiano mai: si guardano una volta sola
   private static readonly ConditionalWeakTable<SKBitmap, object> _vuoti = [];

   /// <summary>L'interruttore: spento, si vedono tutti i livelli e le scelte restano</summary>
   public bool Acceso { get; init; } = true;

   public CriterioFiltro Criterio { get; init; }

   /// <summary>I tipi scelti: basta che il livello sia di uno di questi (nessuno = tutti i livelli)</summary>
   public TipoLivello Tipi { get; init; }

   /// <summary>Le parole che il nome deve contenere (vuoto = tutti i livelli)</summary>
   public string Nome { get; init; } = string.Empty;

   public MetodoFusione Metodo { get; init; }

   public AttributoLivello Attributo { get; init; }

   /// <summary>Si vogliono i livelli che l'attributo non ce l'hanno</summary>
   public bool SenzaAttributo { get; init; }

   public ColoreLivello Colore { get; init; }

   /// <summary>Con Selezionati: i livelli che non lo erano quando si è scelto (<see cref="Livello.Id"/>). Quelli nati dopo si vedono</summary>
   public IReadOnlySet<long> Esclusi { get; init; } = new HashSet<long>();

   /// <summary>Nasconde delle righe, o potrebbe: è acceso e il criterio ha qualcosa da cercare</summary>
   public bool Attivo => Acceso && Criterio switch
   {
      CriterioFiltro.Tipo => Tipi != TipoLivello.Nessuno,
      CriterioFiltro.Nome => !string.IsNullOrWhiteSpace(Nome),
      _ => true
   };

   /// <summary>Si vedono solo i livelli selezionati in questo momento, anche se poi se ne scelgono altri fra loro</summary>
   public FiltroLivelli Isola(StatoDocumento stato) => this with
   {
      Acceso = true,
      Criterio = CriterioFiltro.Selezionati,
      Esclusi = stato.Livelli.Where((_, i) => !stato.Selezionati.Contains(i)).Select(l => l.Id).ToHashSet()
   };

   public bool Mostra(Livello livello) => !Attivo || Criterio switch
   {
      CriterioFiltro.Tipo => (Tipi & TipoDi(livello)) != 0,
      CriterioFiltro.Nome => NomeContiene(livello.Nome),
      CriterioFiltro.Metodo => livello.Metodo == Metodo,
      CriterioFiltro.Attributo => Ha(livello, Attributo) != SenzaAttributo,
      CriterioFiltro.Colore => livello.Colore == Colore,
      CriterioFiltro.Selezionati => !Esclusi.Contains(livello.Id),
      //Effetti, oggetti avanzati, tavole e gruppi: arrivano con le loro funzioni, e fino ad allora il criterio non si può scegliere
      _ => true
   };

   /// <summary>Posti nella pila, dal basso, dei livelli da mostrare</summary>
   public IReadOnlyList<int> Mostrati(StatoDocumento stato) => [.. Enumerable.Range(0, stato.Livelli.Count).Where(i => Mostra(stato.Livelli[i]))];

   /// <summary>Dei livelli selezionati, quelli che si vedono: gli altri smettono di esserlo</summary>
   public IReadOnlyList<int> Selezione(StatoDocumento stato) => [.. stato.Selezionati.Where(i => Mostra(stato.Livelli[i]))];

   /// <summary>Testo, forme, regolazioni e oggetti avanzati arrivano con le loro funzioni</summary>
   public static TipoLivello TipoDi(Livello _) => TipoLivello.Pixel;

   /// <summary>Il livello ha l'attributo. Lo Sfondo è sempre bloccato; per gli attributi che arrivano con altre funzioni la risposta è no</summary>
   public static bool Ha(Livello livello, AttributoLivello attributo) => attributo switch
   {
      AttributoLivello.Visibile => livello.Visibile,
      AttributoLivello.Bloccato => BlocchiLivelli.Di(livello) != BlocchiLivello.Nessuno,
      AttributoLivello.Vuoto => Vuoto(livello.Pixel),
      AttributoLivello.Ritagliato => livello.Ritaglio,
      _ => false
   };

   private static bool Vuoto(SKBitmap pixel) => (bool)_vuoti.GetValue(pixel, p => MiniaturaLivello.Vuota(p));

   //Tutte le parole, in qualunque ordine, senza badare a maiuscole e accenti
   private bool NomeContiene(string nome) => Nome.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
      .All(p => CultureInfo.CurrentCulture.CompareInfo.IndexOf(nome, p, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0);
}
