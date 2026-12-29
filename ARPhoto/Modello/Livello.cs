using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Un livello del documento con i suoi pixel (BGRA a 8 bit, alfa premoltiplicato).
/// Lo Sfondo è il livello di fondo senza trasparenza: bloccato, sempre in fondo alla pila.
/// </summary>
/// <remarks>
/// Un livello non cambia mai: una modifica crea un livello nuovo (con <c>with</c>) e, se tocca i pixel, una bitmap nuova.
/// Così gli stati della cronologia condividono le bitmap dei livelli non toccati e nessuno le modifica sotto gli altri.
/// Le bitmap le libera la <see cref="Cronologia"/> del documento, quando nessuno stato le usa più.
/// </remarks>
public sealed record Livello(string Nome, SKBitmap Pixel, bool Sfondo)
{
   private static long _ultimoId;

   /// <summary>Riconosce il livello mentre cambia: resta lo stesso con <c>with</c> (anche nelle copie), un livello nuovo ne ha uno suo</summary>
   public long Id { get; init; } = Interlocked.Increment(ref _ultimoId);

   /// <summary>
   /// Un livello di riempimento: che cosa contiene. I <see cref="Pixel"/> sono il suo disegno e cambiano insieme a lui (<see cref="RiempimentoLivelli"/>):
   /// chi dà al livello pixel diversi mette null. null = un livello di pixel
   /// </summary>
   public RiempimentoLivello? Contenuto { get; init; }

   public bool Visibile { get; init; } = true;

   /// <summary>Opacità da 0 a 1</summary>
   public double Opacita { get; init; } = 1;

   /// <summary>
   /// Riempimento da 0 a 1: quanto si vede il contenuto del livello. Con otto metodi agisce sul colore prima della fusione (<see cref="Fusione"/>),
   /// con gli altri è come l'opacità. Gli effetti di livello non lo seguono
   /// </summary>
   public double Riempimento { get; init; } = 1;

   /// <summary>Come si mescola con i livelli sotto</summary>
   public MetodoFusione Metodo { get; init; }

   /// <summary>Canali, foratura, soglie e le altre opzioni di fusione</summary>
   public FusioneAvanzata Avanzata { get; init; } = FusioneAvanzata.Predefinita;

   /// <summary>Gli effetti: non toccano i pixel, si aggiungono quando si compone l'immagine (<see cref="Fusione"/>)</summary>
   public EffettiLivello Effetti { get; init; } = EffettiLivello.Nessuno;

   /// <summary>Il pannello Livelli mostra una riga per ogni effetto. Come <see cref="Aperto"/>, non è una modifica del documento</summary>
   public bool EffettiAperti { get; init; } = true;

   /// <summary>Si vede solo dov'è il primo livello non ritagliato sotto di lui (maschera di ritaglio)</summary>
   public bool Ritaglio { get; init; }

   /// <summary>Etichetta nel pannello Livelli</summary>
   public ColoreLivello Colore { get; init; }

   /// <summary>Cosa non si può cambiare. Lo Sfondo ha blocchi suoi, che qui non si vedono: si chiede sempre a <see cref="BlocchiLivelli.Vale"/></summary>
   public BlocchiLivello Blocchi { get; init; }

   /// <summary>Nasconde una parte del livello, o di tutto il gruppo, senza cancellarla (<see cref="MascheraLivelli"/>); null = non c'è. Lo Sfondo non può averla</summary>
   public MascheraLivello? Maschera { get; init; }

   /// <summary>I livelli con lo stesso numero sono collegati (<see cref="CollegaLivelli"/>); 0 = non è collegato</summary>
   public long Collegamento { get; init; }

   /// <summary>Il collegamento c'è ma è sospeso: il livello non segue gli altri</summary>
   public bool CollegamentoDisattivato { get; init; }

   /// <summary>È un gruppo: non ha pixel suoi, contiene i livelli subito sotto di lui con una <see cref="Profondita"/> maggiore (<see cref="GruppiLivelli"/>)</summary>
   public bool Gruppo { get; init; }

   /// <summary>In quanti gruppi sta, uno dentro l'altro: 0 = in nessuno</summary>
   public int Profondita { get; init; }

   /// <summary>Per un gruppo: il pannello Livelli mostra quello che contiene. Non è una modifica del documento</summary>
   public bool Aperto { get; init; }
}
