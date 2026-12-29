using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Livello › Nuovo livello di riempimento, Opzioni contenuto livello e Rasterizza. Un livello di riempimento non ha pixel da modificare
/// (<see cref="BlocchiLivelli.Vale(Livello, BlocchiLivello)"/> risponde come se fossero bloccati): si cambia il suo contenuto, o lo si rasterizza
/// </summary>
public static class RiempimentoLivelli
{
   /// <summary>Il livello nuovo, dove nascerebbe un livello vuoto, con la maschera indicata (null = senza)</summary>
   public static StatoDocumento Nuovo(StatoDocumento stato, OpzioniNuovoLivello opzioni, RiempimentoLivello contenuto, MascheraLivello? maschera) =>
      NuovoLivello.Aggiungi(stato, opzioni, contenuto, maschera);

   /// <summary>Posti dei livelli selezionati di cui si può cambiare il contenuto: sono di riempimento e non sono bloccati del tutto</summary>
   public static IReadOnlyList<int> Modificabili(StatoDocumento stato) =>
      [.. stato.Selezionati.Where(i => stato.Livelli[i].Contenuto is not null && !BlocchiLivelli.Vale(stato, i, BlocchiLivello.Tutto))];

   /// <summary>Fra questi, quelli con lo stesso tipo di contenuto del più alto: le opzioni si scelgono per loro</summary>
   public static IReadOnlyList<int> Simili(StatoDocumento stato) =>
      Modificabili(stato) is { Count: > 0 } posti ? [.. posti.Where(i => stato.Livelli[i].Contenuto!.GetType() == stato.Livelli[posti[^1]].Contenuto!.GetType())] : [];

   /// <summary>Fra questi, quelli con un contenuto di quel tipo</summary>
   public static IReadOnlyList<int> Di<T>(StatoDocumento stato) where T : RiempimentoLivello => [.. Modificabili(stato).Where(i => stato.Livelli[i].Contenuto is T)];

   /// <summary>I livelli indicati prendono quel contenuto. Se ce l'hanno già tutti è lo stesso stato</summary>
   public static StatoDocumento Cambia(StatoDocumento stato, IReadOnlyCollection<int> indici, RiempimentoLivello contenuto) => Cambia(stato, indici, _ => contenuto);

   /// <summary>I contenuti dei livelli indicati cambiano, ognuno a partire dal suo: quello che non si tocca resta diverso da un livello all'altro</summary>
   public static StatoDocumento Cambia(StatoDocumento stato, IReadOnlyCollection<int> indici, Func<RiempimentoLivello, RiempimentoLivello> come) => Cambia(stato, indici, (_, c) => come(c));

   /// <summary>I pattern dei livelli indicati cominciano dall'origine, ognuno dalla sua</summary>
   public static StatoDocumento AllOrigine(StatoDocumento stato, IReadOnlyCollection<int> indici) =>
      Cambia(stato, indici, (l, c) => c is RiempimentoPattern pattern ? pattern with { Stesura = RiempimentoPattern.AllOrigine(pattern.Stesura, l.Maschera) } : c);

   /// <summary>Le sfumature dei livelli indicati vanno da un bordo all'altro del documento, ognuna partendo da dove si misura</summary>
   public static StatoDocumento SulDocumento(StatoDocumento stato, IReadOnlyCollection<int> indici) =>
      Cambia(stato, indici, (l, c) => c is RiempimentoSfumatura sfumatura
         ? sfumatura with { Stesura = sfumatura.Stesura.SulDocumento(c.Misurato(stato.Larghezza, stato.Altezza, l.Maschera), stato.Larghezza, stato.Altezza) } : c);

   private static StatoDocumento Cambia(StatoDocumento stato, IReadOnlyCollection<int> indici, Func<Livello, RiempimentoLivello, RiempimentoLivello> come)
   {
      Dictionary<int, RiempimentoLivello> diversi = indici.Where(i => stato.Livelli[i].Contenuto is not null)
         .Select(i => (Posto: i, Contenuto: come(stato.Livelli[i], stato.Livelli[i].Contenuto!))).Where(c => c.Contenuto != stato.Livelli[c.Posto].Contenuto).ToDictionary(c => c.Posto, c => c.Contenuto);
      if (diversi.Count == 0)
      {
         return stato;
      }

      //Con lo stesso contenuto, misurato allo stesso modo, anche i pixel sono gli stessi
      Dictionary<(RiempimentoLivello, SKRectI), SKBitmap> dipinti = [];
      return stato.ConLivelli([.. stato.Livelli.Select((l, i) => diversi.TryGetValue(i, out RiempimentoLivello? contenuto) ? l with { Contenuto = contenuto, Pixel = Dipinto(l, contenuto) } : l)]);

      SKBitmap Dipinto(Livello livello, RiempimentoLivello contenuto)
      {
         //I pixel di una regolazione non dipendono dai suoi valori
         if (contenuto is RegolazioneLivello && livello.Contenuto is RegolazioneLivello)
         {
            return livello.Pixel;
         }

         SKRectI su = contenuto.Misurato(stato.Larghezza, stato.Altezza, livello.Maschera);
         return dipinti.TryGetValue((contenuto, su), out SKBitmap? pronto) ? pronto : dipinti[(contenuto, su)] = contenuto.Dipingi(stato.Larghezza, stato.Altezza, su);
      }
   }

   /// <summary>La maschera è cambiata: un riempimento che si misura su di lei si ridipinge, se il riquadro non è più lo stesso</summary>
   internal static Livello Rimisurato(StatoDocumento stato, Livello prima, Livello dopo)
   {
      if (dopo.Contenuto is not RiempimentoLivello contenuto || dopo.Maschera == prima.Maschera || dopo.Pixel != prima.Pixel)
      {
         return dopo;
      }

      SKRectI su = contenuto.Misurato(stato.Larghezza, stato.Altezza, dopo.Maschera);
      return su == contenuto.Misurato(stato.Larghezza, stato.Altezza, prima.Maschera) ? dopo : dopo with { Pixel = contenuto.Dipingi(stato.Larghezza, stato.Altezza, su) };
   }

   /// <summary>Il documento senza i livelli indicati, che coprono quello che hanno sotto: è l'immagine da cui il contagocce prende i colori</summary>
   public static StatoDocumento Senza(StatoDocumento stato, IReadOnlyCollection<int> indici) =>
      stato.ConLivelli([.. stato.Livelli.Select((l, i) => indici.Contains(i) ? l with { Visibile = false } : l)]);

   /// <summary>
   /// Posti dei livelli che si possono rasterizzare: di riempimento (una regolazione da sola non ha colori) e non bloccati del tutto, fra quelli selezionati (con il contenuto dei gruppi) o fra tutti
   /// </summary>
   public static IReadOnlyList<int> Rasterizzabili(StatoDocumento stato, bool tutti) =>
      [.. (tutti ? Enumerable.Range(0, stato.Livelli.Count) : GruppiLivelli.ConContenuto(stato, stato.Selezionati))
         .Where(i => stato.Livelli[i].Contenuto is not (null or RegolazioneLivello) && !BlocchiLivelli.Vale(stato, i, BlocchiLivello.Tutto))];

   /// <summary>I livelli indicati diventano di pixel: l'immagine non cambia, e maschera, effetti e fusione restano</summary>
   public static StatoDocumento Rasterizza(StatoDocumento stato, IReadOnlyCollection<int> indici) =>
      MascheraLivelli.Cambia(stato, indici, Fusione.Rasterizzato);
}
