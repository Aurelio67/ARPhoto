using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>Togliere livelli dalla pila: ne resta sempre almeno uno, e quelli bloccati del tutto non si eliminano</summary>
public static class EliminaLivelli
{
   /// <summary>I livelli indicati si possono eliminare (anche lo Sfondo, e i gruppi con quello che contengono) se resta qualcosa e nessuno è bloccato del tutto</summary>
   public static bool Possibile(StatoDocumento stato, IReadOnlyCollection<int> indici) =>
      indici.Count > 0 && Restano(stato, indici) && Bloccati(stato, indici).Count == 0;

   /// <summary>Come <see cref="Possibile"/>, o almeno si possono togliere i gruppi tenendo il loro contenuto</summary>
   public static bool PossibileInParte(StatoDocumento stato, IReadOnlyCollection<int> indici) =>
      Possibile(stato, indici) || (ConGruppiPieni(stato, indici) && GruppiLivelli.PossibileSoloGruppi(stato, indici));

   /// <summary>Fra i livelli indicati c'è un gruppo che contiene qualcosa</summary>
   public static bool ConGruppiPieni(StatoDocumento stato, IReadOnlyCollection<int> indici) => indici.Any(i => GruppiLivelli.Contenuto(stato, i).Any());

   /// <summary>Quelli bloccati del tutto fra i livelli indicati e quello che contengono, o perché lo è il loro gruppo: ne basta uno per non eliminare nessuno</summary>
   public static IReadOnlyList<int> Bloccati(StatoDocumento stato, IReadOnlyCollection<int> indici) =>
      [.. GruppiLivelli.ConContenuto(stato, indici).Where(i => BlocchiLivelli.Vale(stato, i, BlocchiLivello.Tutto))];

   /// <summary>
   /// I livelli che non si vedono: quelli nascosti, quelli ritagliati su un livello nascosto, che spariscono con lui, e il contenuto dei gruppi nascosti
   /// </summary>
   public static IReadOnlyList<int> Nascosti(StatoDocumento stato) =>
      [.. Enumerable.Range(0, stato.Livelli.Count).Where(i => !GruppiLivelli.Visibile(stato, i))];

   /// <summary>Ci sono livelli nascosti da eliminare, nessuno è bloccato e ne resta almeno uno visibile</summary>
   public static bool PossibileNascosti(StatoDocumento stato) => Possibile(stato, Nascosti(stato));

   /// <summary>
   /// Lo stato senza i livelli indicati e quello che contengono; lo stesso stato se non ne resterebbe nessuno o se uno è bloccato. I selezionati rimasti restano
   /// selezionati; se vanno via tutti, lo diventa il primo rimasto sotto il più alto di loro nello stesso gruppo, o sopra; se il gruppo resta vuoto, il gruppo.
   /// Chi era ritagliato su un livello eliminato torna libero
   /// </summary>
   public static StatoDocumento Elimina(StatoDocumento stato, IReadOnlyCollection<int> indici)
   {
      if (!Possibile(stato, indici))
      {
         return stato;
      }

      AlberoLivelli albero = AlberoLivelli.Da(stato);
      List<NodoLivello> tolti = albero.Scelti(indici);
      HashSet<NodoLivello> via = [.. tolti.SelectMany(n => n.Tutti())];
      List<NodoLivello> selezionati = [.. stato.Selezionati.Select(i => albero.Nodi[i])];
      if (selezionati.Count > 0 && selezionati.TrueForAll(via.Contains))
      {
         NodoLivello alto = tolti.Last(n => n.Tutti().Contains(selezionati[^1]));
         List<NodoLivello> vicini = alto.Padre!.Figli;
         NodoLivello? vicino = vicini.Take(alto.Indice).LastOrDefault(n => !via.Contains(n)) ?? vicini.Find(n => !via.Contains(n));
         selezionati = [vicino ?? alto.Padre];
      }

      tolti.ForEach(n => n.Togli());
      albero.Ritaglia([]);
      return albero.Stato(stato, selezionati.Where(n => !via.Contains(n)));
   }

   private static bool Restano(StatoDocumento stato, IReadOnlyCollection<int> indici) =>
      Enumerable.Range(0, stato.Livelli.Count).Any(i => stato.Livelli[i].Profondita == 0 && !indici.Contains(i));
}
