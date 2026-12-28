using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Il documento in un momento preciso: dimensioni, risoluzione, livelli e livelli selezionati. Non cambia mai:
/// ogni operazione ne crea uno nuovo, che riusa le bitmap dei livelli che non ha toccato.
/// Gli stati e le istantanee della cronologia sono riferimenti a questi oggetti.
/// </summary>
public sealed class StatoDocumento
{
   /// <summary>Stato con un solo livello selezionato (-1 = nessuno)</summary>
   public StatoDocumento(int larghezza, int altezza, double risoluzione, IReadOnlyList<Livello> livelli, int indiceAttivo, LuceGlobale? luce = null, bool effettiNascosti = false)
      : this(larghezza, altezza, risoluzione, livelli, indiceAttivo < 0 ? [] : [Math.Min(indiceAttivo, livelli.Count - 1)], luce, effettiNascosti)
   {
   }

   public StatoDocumento(int larghezza, int altezza, double risoluzione, IReadOnlyList<Livello> livelli, IEnumerable<int> selezionati, LuceGlobale? luce = null, bool effettiNascosti = false)
   {
      Larghezza = larghezza;
      Altezza = altezza;
      Risoluzione = risoluzione;
      Luce = luce ?? LuceGlobale.Predefinita;
      EffettiNascosti = effettiNascosti;
      Livelli = Nascondi(Luce.Su(CollegaLivelli.Pulisci(livelli)), effettiNascosti);
      Selezionati = [.. selezionati.Where(i => i >= 0 && i < livelli.Count).Distinct().Order()];
   }

   public int Larghezza { get; }

   public int Altezza { get; }

   /// <summary>Pixel per pollice</summary>
   public double Risoluzione { get; }

   /// <summary>La luce comune agli effetti dei livelli: chi la segue ha già il suo angolo</summary>
   public LuceGlobale Luce { get; }

   /// <summary>Nessun effetto si vede, in tutto il documento. Gli occhi dei livelli e dei singoli effetti restano come sono</summary>
   public bool EffettiNascosti { get; }

   /// <summary>Pila dei livelli dal basso verso l'alto</summary>
   public IReadOnlyList<Livello> Livelli { get; }

   /// <summary>Posti dei livelli selezionati, dal basso; può non essercene nessuno</summary>
   public IReadOnlyList<int> Selezionati { get; }

   /// <summary>Il livello attivo: quello selezionato o, se sono più di uno, il più alto (-1 = nessuno)</summary>
   public int IndiceAttivo => Selezionati.Count > 0 ? Selezionati[^1] : -1;

   public Livello? LivelloAttivo => IndiceAttivo >= 0 ? Livelli[IndiceAttivo] : null;

   /// <summary>Fra i livelli selezionati ce n'è uno così</summary>
   public bool HaSelezionato(Func<Livello, bool> come) => Selezionati.Any(i => come(Livelli[i]));

   /// <summary>Le bitmap usate da questo stato: i pixel dei livelli e le maschere, anche dei gruppi</summary>
   public IEnumerable<SKBitmap> Bitmap => Livelli.Where(l => !l.Gruppo).Select(l => l.Pixel).Concat(Livelli.SelectMany(l => l.Maschera?.Bitmap ?? []));

   /// <summary>Lo stesso documento con un livello in più in cima, che diventa quello attivo</summary>
   public StatoDocumento ConLivello(Livello livello) => new(Larghezza, Altezza, Risoluzione, [.. Livelli, livello], Livelli.Count, Luce, EffettiNascosti);

   /// <summary>Lo stesso documento con altri livelli selezionati</summary>
   public StatoDocumento ConSelezionati(IEnumerable<int> indici) => new(Larghezza, Altezza, Risoluzione, Livelli, indici, Luce, EffettiNascosti);

   /// <summary>Lo stesso documento con un'altra pila di livelli (stesso numero o no); la selezione resta agli stessi posti</summary>
   public StatoDocumento ConLivelli(IReadOnlyList<Livello> livelli) => new(Larghezza, Altezza, Risoluzione, livelli, Selezionati, Luce, EffettiNascosti);

   /// <summary>Lo stesso documento con un'altra pila di livelli e un solo livello selezionato</summary>
   public StatoDocumento ConLivelli(IReadOnlyList<Livello> livelli, int attivo) => new(Larghezza, Altezza, Risoluzione, livelli, attivo, Luce, EffettiNascosti);

   /// <summary>Lo stesso documento con un'altra pila di livelli e altri livelli selezionati</summary>
   public StatoDocumento ConLivelli(IReadOnlyList<Livello> livelli, IEnumerable<int> selezionati) => new(Larghezza, Altezza, Risoluzione, livelli, selezionati, Luce, EffettiNascosti);

   /// <summary>Lo stesso documento con un'altra luce globale: le ombre che la seguono si spostano</summary>
   public StatoDocumento ConLuce(LuceGlobale luce) => luce == Luce ? this : new(Larghezza, Altezza, Risoluzione, Livelli, Selezionati, luce, EffettiNascosti);

   /// <summary>Lo stesso documento con tutti gli effetti nascosti, o di nuovo visibili dov'erano</summary>
   public StatoDocumento ConEffettiNascosti(bool nascosti) => nascosti == EffettiNascosti ? this : new(Larghezza, Altezza, Risoluzione, Livelli, Selezionati, Luce, nascosti);

   //Chi è già a posto resta lo stesso oggetto
   private static IReadOnlyList<Livello> Nascondi(IReadOnlyList<Livello> livelli, bool nascosti) => livelli.Any(l => DaCambiare(l, nascosti))
      ? [.. livelli.Select(l => DaCambiare(l, nascosti) ? l with { Effetti = l.Effetti with { NascostiOvunque = nascosti } } : l)]
      : livelli;

   private static bool DaCambiare(Livello livello, bool nascosti) => !livello.Effetti.Vuoto && livello.Effetti.NascostiOvunque != nascosti;

   /// <summary>I due stati hanno la stessa immagine e gli stessi livelli: la selezione e i gruppi e gli effetti aperti o chiusi non contano, non sono modifiche da salvare</summary>
   public bool StessoContenuto(StatoDocumento? altro) => altro is not null
      && (ReferenceEquals(this, altro)
         || (Larghezza == altro.Larghezza && Altezza == altro.Altezza && Risoluzione == altro.Risoluzione && Luce == altro.Luce && EffettiNascosti == altro.EffettiNascosti && Livelli.Count == altro.Livelli.Count
            && Livelli.Zip(altro.Livelli).All(c => ReferenceEquals(c.First, c.Second) || c.First with { Aperto = c.Second.Aperto, EffettiAperti = c.Second.EffettiAperti } == c.Second)));

   /// <summary>Immagine finale su una bitmap grande quanto il documento: i livelli visibili uno sopra l'altro, dal basso, con gruppi, metodo di fusione, opacità e ritaglio</summary>
   public void ComponiSu(SKBitmap risultato) => Fusione.Componi(Livelli, risultato);

   /// <summary>
   /// Miniatura con il lato lungo di <paramref name="lato"/> pixel: i livelli si disegnano già ridotti,
   /// senza comporre prima l'immagine intera
   /// </summary>
   public SKBitmap Miniatura(int lato)
   {
      double scala = Math.Min(1, (double)lato / Math.Max(Larghezza, Altezza));
      int w = Math.Max(1, (int)Math.Round(Larghezza * scala));
      int h = Math.Max(1, (int)Math.Round(Altezza * scala));
      SKBitmap miniatura = new(new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Premul));
      Fusione.Riduci(Livelli, miniatura);
      return miniatura;
   }

   /// <summary>I livelli visibili uniti in una bitmap nuova (istantanea "Livelli uniti", nuovo documento)</summary>
   public SKBitmap Unisci()
   {
      SKBitmap unita = NuovaBitmap(Larghezza, Altezza);
      ComponiSu(unita);
      return unita;
   }

   /// <summary>Bitmap vuota (trasparente) nel formato dei livelli; OutOfMemoryException se non c'è memoria</summary>
   public static SKBitmap NuovaBitmap(int larghezza, int altezza)
   {
      SKBitmap bitmap = new(new SKImageInfo(larghezza, altezza, SKColorType.Bgra8888, SKAlphaType.Premul));
      if (bitmap.GetPixels() == IntPtr.Zero)
      {
         bitmap.Dispose();
         throw new OutOfMemoryException($"Memoria insufficiente per {larghezza} × {altezza} pixel");
      }

      return bitmap;
   }
}
