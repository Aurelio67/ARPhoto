using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>Togliere livelli dalla pila: ne resta sempre almeno uno, e quelli bloccati del tutto non si eliminano</summary>
public static class EliminaLivelli
{
   /// <summary>I livelli indicati si possono eliminare (anche lo Sfondo) se non sono tutti e nessuno è bloccato del tutto</summary>
   public static bool Possibile(StatoDocumento stato, IReadOnlyCollection<int> indici) =>
      indici.Count > 0 && indici.Count < stato.Livelli.Count && Bloccati(stato, indici).Count == 0;

   /// <summary>Quelli bloccati del tutto fra i livelli indicati: ne basta uno per non eliminare nessuno</summary>
   public static IReadOnlyList<int> Bloccati(StatoDocumento stato, IReadOnlyCollection<int> indici) =>
      [.. indici.Where(i => BlocchiLivelli.Vale(stato.Livelli[i], BlocchiLivello.Tutto))];

   /// <summary>
   /// I livelli che non si vedono: quelli nascosti e quelli ritagliati su un livello nascosto, che spariscono con lui
   /// </summary>
   public static IReadOnlyList<int> Nascosti(StatoDocumento stato) =>
      [.. Enumerable.Range(0, stato.Livelli.Count).Where(i => !stato.Livelli[i].Visibile || !stato.Livelli[VisibilitaLivelli.Fondo(stato, i)].Visibile)];

   /// <summary>Ci sono livelli nascosti da eliminare, nessuno è bloccato e ne resta almeno uno visibile</summary>
   public static bool PossibileNascosti(StatoDocumento stato) => Possibile(stato, Nascosti(stato));

   /// <summary>
   /// Lo stato senza i livelli indicati; lo stesso stato se non ne resterebbe nessuno o se uno è bloccato. I selezionati rimasti restano selezionati;
   /// se vanno via tutti, lo diventa il primo rimasto sotto il più alto di loro o, in fondo alla pila, sopra. Chi era ritagliato su un livello eliminato torna libero
   /// </summary>
   public static StatoDocumento Elimina(StatoDocumento stato, IReadOnlyCollection<int> indici)
   {
      int[] rimasti = [.. Enumerable.Range(0, stato.Livelli.Count).Where(i => !indici.Contains(i))];
      if (rimasti.Length == 0 || rimasti.Length == stato.Livelli.Count || Bloccati(stato, indici).Count > 0)
      {
         return stato;
      }

      Livello[] livelli = [.. rimasti.Select(i => stato.Livelli[i].Ritaglio && indici.Contains(VisibilitaLivelli.Fondo(stato, i))
         ? stato.Livelli[i] with { Ritaglio = false }
         : stato.Livelli[i])];
      int[] selezionati = [.. Enumerable.Range(0, rimasti.Length).Where(n => stato.Selezionati.Contains(rimasti[n]))];
      return selezionati.Length > 0 || stato.Selezionati.Count == 0
         ? stato.ConLivelli(livelli, selezionati)
         : stato.ConLivelli(livelli, Math.Max(0, rimasti.Count(i => i <= stato.IndiceAttivo) - 1));
   }
}
