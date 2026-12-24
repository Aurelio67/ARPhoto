using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>Il colore dell'etichetta dei livelli selezionati. Lo Sfondo non ne ha uno; nessun blocco lo ferma, e l'immagine non cambia</summary>
public static class ColoreLivelli
{
   /// <summary>Posti dei livelli selezionati che possono avere un colore: tutti tranne lo Sfondo</summary>
   public static IReadOnlyList<int> Modificabili(StatoDocumento stato) => [.. stato.Selezionati.Where(i => !stato.Livelli[i].Sfondo)];

   public static bool Possibile(StatoDocumento stato) => stato.Selezionati.Any(i => !stato.Livelli[i].Sfondo);

   /// <summary>Il colore è di tutti i livelli selezionati (true), di nessuno (false) o solo di alcuni (null)</summary>
   public static bool? Comune(StatoDocumento stato, ColoreLivello colore)
   {
      IReadOnlyList<int> indici = Modificabili(stato);
      int quanti = indici.Count(i => stato.Livelli[i].Colore == colore);
      return quanti == 0 ? false : quanti == indici.Count ? true : null;
   }

   /// <summary>I livelli selezionati, e quello che contengono se sono gruppi, prendono il colore indicato; se l'hanno già lo stato resta lo stesso</summary>
   public static StatoDocumento Imposta(StatoDocumento stato, ColoreLivello colore)
   {
      IReadOnlyList<int> indici = GruppiLivelli.ConContenuto(stato, Modificabili(stato));
      return indici.All(i => stato.Livelli[i].Colore == colore)
         ? stato
         : stato.ConLivelli([.. stato.Livelli.Select((l, i) => indici.Contains(i) ? l with { Colore = colore } : l)]);
   }
}
