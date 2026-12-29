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

   /// <summary>I livelli indicati prendono quel contenuto. Se ce l'hanno già tutti è lo stesso stato</summary>
   public static StatoDocumento Cambia(StatoDocumento stato, IReadOnlyCollection<int> indici, RiempimentoLivello contenuto)
   {
      int[] diversi = [.. indici.Where(i => stato.Livelli[i].Contenuto != contenuto)];
      if (diversi.Length == 0)
      {
         return stato;
      }

      //Con lo stesso contenuto anche i pixel sono gli stessi
      SKBitmap pixel = contenuto.Dipingi(stato.Larghezza, stato.Altezza);
      return stato.ConLivelli([.. stato.Livelli.Select((l, i) => diversi.Contains(i) ? l with { Contenuto = contenuto, Pixel = pixel } : l)]);
   }

   /// <summary>Il documento senza i livelli indicati, che coprono quello che hanno sotto: è l'immagine da cui il contagocce prende i colori</summary>
   public static StatoDocumento Senza(StatoDocumento stato, IReadOnlyCollection<int> indici) =>
      stato.ConLivelli([.. stato.Livelli.Select((l, i) => indici.Contains(i) ? l with { Visibile = false } : l)]);

   /// <summary>
   /// Posti dei livelli che si possono rasterizzare: di riempimento e non bloccati del tutto, fra quelli selezionati (con il contenuto dei gruppi) o fra tutti
   /// </summary>
   public static IReadOnlyList<int> Rasterizzabili(StatoDocumento stato, bool tutti) =>
      [.. (tutti ? Enumerable.Range(0, stato.Livelli.Count) : GruppiLivelli.ConContenuto(stato, stato.Selezionati))
         .Where(i => stato.Livelli[i].Contenuto is not null && !BlocchiLivelli.Vale(stato, i, BlocchiLivello.Tutto))];

   /// <summary>I livelli indicati diventano di pixel: l'immagine non cambia, e maschera, effetti e fusione restano</summary>
   public static StatoDocumento Rasterizza(StatoDocumento stato, IReadOnlyCollection<int> indici) =>
      MascheraLivelli.Cambia(stato, indici, l => l with { Contenuto = null });
}
