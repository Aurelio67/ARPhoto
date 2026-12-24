namespace ARPhoto.Modello;

/// <summary>
/// I livelli collegati: chi li sposta o li trasforma li muove insieme, anche se sono in gruppi diversi. Un collegamento è un numero comune
/// (<see cref="Livello.Collegamento"/>); da solo non vale niente, e chi resta senza compagni lo perde (<see cref="Pulisci"/>).
/// Un collegamento disattivato resta scritto, ma il livello non segue gli altri e gli altri non seguono lui
/// </summary>
public static class CollegaLivelli
{
   private static long _ultimo;

   /// <summary>Un numero di collegamento mai usato, in nessun documento</summary>
   internal static long Nuovo() => Interlocked.Increment(ref _ultimo);

   #region Leggere

   /// <summary>I livelli selezionati sono almeno due e non sono già tutti collegati. Vale anche per lo Sfondo e per i gruppi</summary>
   public static bool Collegabili(StatoDocumento stato) => stato.Selezionati.Count > 1 && !Scollegabili(stato);

   /// <summary>Tutti i livelli selezionati sono collegati, fra loro o ad altri: il comando li scollega</summary>
   public static bool Scollegabili(StatoDocumento stato) => stato.Selezionati.Count > 0 && stato.Selezionati.All(i => stato.Livelli[i].Collegamento != 0);

   /// <summary>I posti degli altri livelli collegati a questo, dal basso, anche se il collegamento è disattivato</summary>
   public static IReadOnlyList<int> Compagni(StatoDocumento stato, int indice) => stato.Livelli[indice].Collegamento is var numero && numero == 0 ? []
      : [.. Enumerable.Range(0, stato.Livelli.Count).Where(i => i != indice && stato.Livelli[i].Collegamento == numero)];

   /// <summary>
   /// I livelli indicati e quelli che li seguono, dal basso: è l'elenco su cui lavora chi sposta, trasforma o allinea.
   /// Chi ha il collegamento disattivato non porta con sé nessuno e non segue nessuno
   /// </summary>
   public static IReadOnlyList<int> ConCollegati(StatoDocumento stato, IReadOnlyCollection<int> indici)
   {
      HashSet<long> numeri = [.. indici.Select(i => stato.Livelli[i]).Where(Attivo).Select(l => l.Collegamento)];
      return [.. Enumerable.Range(0, stato.Livelli.Count).Where(i => indici.Contains(i) || (Attivo(stato.Livelli[i]) && numeri.Contains(stato.Livelli[i].Collegamento)))];
   }

   /// <summary>Almeno uno dei livelli selezionati ne porta con sé un altro</summary>
   public static bool Selezionabili(StatoDocumento stato) => stato.Selezionati.Any(i => ConCollegati(stato, [i]).Count > 1);

   private static bool Attivo(Livello livello) => livello is { Collegamento: not 0, CollegamentoDisattivato: false };

   #endregion

   #region Cambiare

   /// <summary>I livelli selezionati si collegano; quelli già collegati ad altri portano nel collegamento anche loro. Lo stesso stato se non si può</summary>
   public static StatoDocumento Collega(StatoDocumento stato)
   {
      if (!Collegabili(stato))
      {
         return stato;
      }

      HashSet<long> vecchi = [.. stato.Selezionati.Select(i => stato.Livelli[i].Collegamento).Where(n => n != 0)];
      long numero = Nuovo();
      return stato.ConLivelli([.. stato.Livelli.Select((l, i) => stato.Selezionati.Contains(i) || vecchi.Contains(l.Collegamento) ? l with { Collegamento = numero } : l)]);
   }

   /// <summary>I livelli selezionati escono dal loro collegamento; gli altri restano collegati fra loro, se sono almeno due</summary>
   public static StatoDocumento Scollega(StatoDocumento stato) => stato.HaSelezionato(l => l.Collegamento != 0)
      ? stato.ConLivelli([.. stato.Livelli.Select((l, i) => stato.Selezionati.Contains(i) ? Libero(l) : l)])
      : stato;

   /// <summary>Disattiva o riattiva il collegamento dei livelli indicati, che resta; quelli non collegati non cambiano</summary>
   public static StatoDocumento Attiva(StatoDocumento stato, IReadOnlyCollection<int> indici, bool attivo) =>
      indici.Any(i => stato.Livelli[i].Collegamento != 0 && stato.Livelli[i].CollegamentoDisattivato == attivo)
         ? stato.ConLivelli([.. stato.Livelli.Select((l, i) => indici.Contains(i) && l.Collegamento != 0 ? l with { CollegamentoDisattivato = !attivo } : l)])
         : stato;

   /// <summary>La pila senza collegamenti rimasti con un livello solo (gli altri eliminati, uniti o scollegati); la stessa se non ce ne sono. Lo fa ogni stato nuovo</summary>
   internal static IReadOnlyList<Livello> Pulisci(IReadOnlyList<Livello> livelli)
   {
      if (livelli.All(l => l.Collegamento == 0))
      {
         return livelli;
      }

      HashSet<long> soli = [.. livelli.Where(l => l.Collegamento != 0).CountBy(l => l.Collegamento).Where(n => n.Value == 1).Select(n => n.Key)];
      return soli.Count == 0 ? livelli : [.. livelli.Select(l => soli.Contains(l.Collegamento) ? Libero(l) : l)];
   }

   private static Livello Libero(Livello livello) => livello.Collegamento == 0 ? livello : livello with { Collegamento = 0, CollegamentoDisattivato = false };

   #endregion
}
