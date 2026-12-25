namespace ARPhoto.Modello;

/// <summary>
/// Maschera di ritaglio: un livello si vede solo dov'è il primo livello, o gruppo, non ritagliato sotto di lui (<see cref="Livello.Ritaglio"/>).
/// Non si ritagliano i gruppi, lo Sfondo e il livello più basso della pila o di un gruppo, che sotto non ha niente; i blocchi non contano.
/// Come si vede lo decide <see cref="Fusione"/>; chi sposta o toglie livelli rimette a posto il ritaglio con <see cref="AlberoLivelli.Ritaglia"/>
/// </summary>
public static class RitaglioLivelli
{
   #region Leggere

   /// <summary>Il livello, o il gruppo, subito sotto a quello indicato nello stesso gruppo; -1 se non c'è. Un gruppo si salta con tutto il suo contenuto</summary>
   public static int Sotto(StatoDocumento stato, int indice)
   {
      IReadOnlyList<Livello> pila = stato.Livelli;
      int sotto = GruppiLivelli.Inizio(pila, indice) - 1;
      return sotto >= 0 && pila[sotto].Profondita == pila[indice].Profondita ? sotto : -1;
   }

   /// <summary>Il livello si può ritagliare, o lo è già</summary>
   public static bool Ritagliabile(StatoDocumento stato, int indice) => !stato.Livelli[indice].Gruppo && Sotto(stato, indice) >= 0;

   /// <summary>Fra i livelli indicati ce n'è almeno uno da ritagliare; gli altri non contano</summary>
   public static bool Creabile(StatoDocumento stato, IEnumerable<int> indici) => indici.Any(i => !stato.Livelli[i].Ritaglio && Ritagliabile(stato, i));

   /// <summary>Fra i livelli indicati ce n'è almeno uno ritagliato</summary>
   public static bool Rilasciabile(StatoDocumento stato, IEnumerable<int> indici) => indici.Any(i => stato.Livelli[i].Ritaglio);

   /// <summary>Il comando rilascia: fra i livelli selezionati quelli che si possono ritagliare lo sono già tutti</summary>
   public static bool Rilascia(StatoDocumento stato) => Rilasciabile(stato, stato.Selezionati) && !Creabile(stato, stato.Selezionati);

   #endregion

   #region Cambiare

   /// <summary>I livelli indicati si ritagliano su quello che hanno sotto; se sotto c'è un ritagliato, sul suo stesso fondo. Lo stesso stato se non cambia niente</summary>
   public static StatoDocumento Crea(StatoDocumento stato, IReadOnlyCollection<int> indici) => Creabile(stato, indici)
      ? stato.ConLivelli([.. stato.Livelli.Select((l, i) => !l.Ritaglio && indici.Contains(i) && Ritagliabile(stato, i) ? l with { Ritaglio = true } : l)])
      : stato;

   /// <summary>
   /// I livelli indicati tornano liberi, e con loro i ritagliati che hanno sopra: altrimenti passerebbero su di loro, cambiando fondo.
   /// Quelli sotto restano ritagliati. Lo stesso stato se non cambia niente
   /// </summary>
   public static StatoDocumento Rilascia(StatoDocumento stato, IReadOnlyCollection<int> indici)
   {
      if (!Rilasciabile(stato, indici))
      {
         return stato;
      }

      AlberoLivelli albero = AlberoLivelli.Da(stato);
      HashSet<int> liberi = [.. indici.Select(i => albero.Nodi[i]).Where(n => n.Livello.Ritaglio).SelectMany(n => AlberoLivelli.RitagliatiSopra(n).Prepend(n)).Select(n => n.Posto)];
      return stato.ConLivelli([.. stato.Livelli.Select((l, i) => liberi.Contains(i) ? l with { Ritaglio = false } : l)]);
   }

   #endregion
}
