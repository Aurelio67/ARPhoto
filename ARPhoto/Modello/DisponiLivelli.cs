using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>
/// L'ordine dei livelli nella pila: Livello › Disponi e righe trascinate nel pannello. Più livelli si muovono insieme e restano nel loro ordine,
/// uno accanto all'altro anche se prima erano sparsi. Lo Sfondo resta in fondo: non si muove e nessuno va sotto di lui.
/// </summary>
/// <remarks>
/// Un posto è lo spazio fra due livelli, contato dal basso: 0 = sotto tutti, 1 = sopra il primo, Livelli.Count = in cima
/// </remarks>
public static class DisponiLivelli
{
   /// <summary>I livelli indicati si possono spostare: ce n'è almeno uno e fra loro non c'è lo Sfondo</summary>
   public static bool Spostabili(StatoDocumento stato, IReadOnlyCollection<int> indici) => indici.Count > 0 && !indici.Any(i => stato.Livelli[i].Sfondo);

   /// <summary>La disposizione cambierebbe l'ordine dei livelli selezionati</summary>
   public static bool Possibile(StatoDocumento stato, Disposizione come) => Disponi(stato, come) != stato;

   /// <summary>Lo stato con i livelli selezionati disposti in un altro ordine; lo stesso stato se non cambia niente</summary>
   public static StatoDocumento Disponi(StatoDocumento stato, Disposizione come)
   {
      IReadOnlyList<int> scelti = stato.Selezionati;
      if (!Spostabili(stato, scelti))
      {
         return stato;
      }

      return come switch
      {
         Disposizione.PrimoPiano => Sposta(stato, scelti, stato.Livelli.Count),
         Disposizione.Avanti => Sposta(stato, scelti, scelti[^1] + 2),
         Disposizione.Indietro => Sposta(stato, scelti, scelti[0] - 1),
         Disposizione.InFondo => Sposta(stato, scelti, 0),
         _ => Inverti(stato, scelti)
      };
   }

   /// <summary>
   /// I livelli indicati (posti dal basso) vanno insieme nello spazio <paramref name="posto"/> e diventano i selezionati.
   /// Lo stesso stato se fra loro c'è lo Sfondo o se l'ordine non cambia
   /// </summary>
   public static StatoDocumento Sposta(StatoDocumento stato, IReadOnlyList<int> indici, int posto) =>
      Spostabili(stato, indici) ? Metti(stato, [.. indici.Distinct().Order()], posto, null) : stato;

   /// <summary>
   /// Come <see cref="Sposta"/>, ma ci vanno delle copie (un nome per ognuna) e gli originali restano dove sono.
   /// Dello Sfondo si ha un livello normale
   /// </summary>
   public static StatoDocumento Copia(StatoDocumento stato, IReadOnlyList<int> indici, int posto, IReadOnlyList<string> nomi) =>
      indici.Count > 0 ? Metti(stato, indici, posto, nomi) : stato;

   /// <summary>
   /// Il posto dello spazio fra due righe del pannello, che con il filtro può avere in mezzo dei livelli nascosti: chi sale va subito sotto la riga di sopra,
   /// chi scende subito sopra quella di sotto. Accanto a una riga trascinata vale il suo posto: non cambia niente
   /// </summary>
   /// <param name="sopra">Livello della riga di sopra (null = si è sopra la prima)</param>
   /// <param name="sotto">Livello della riga di sotto (null = si è sotto l'ultima)</param>
   public static int PostoFraRighe(int? sopra, int? sotto, IReadOnlyCollection<int> trascinati) =>
      sopra is not int alto ? sotto + 1 ?? 0
      : sotto is not int basso || trascinati.Contains(alto) ? alto
      : trascinati.Contains(basso) || trascinati.Any(i => i > alto) ? basso + 1
      : alto;

   /// <summary>
   /// Il ritaglio segue la pila: chi arriva fra un fondo e i suoi ritagliati (o fra due ritagliati) entra nel ritaglio;
   /// chi era ritagliato lo resta solo se è ancora sopra il suo fondo; chi resta senza fondo, perché si è spostato lui, torna libero
   /// </summary>
   private static StatoDocumento Metti(StatoDocumento stato, IReadOnlyList<int> indici, int posto, IReadOnlyList<string>? nomi)
   {
      IReadOnlyList<Livello> pila = stato.Livelli;
      bool copia = nomi is not null;
      posto = Math.Clamp(posto, pila.Count > 0 && pila[0].Sfondo ? 1 : 0, pila.Count);
      int[] fermi = [.. Enumerable.Range(0, pila.Count).Where(i => copia || !indici.Contains(i))];
      int[] sotto = [.. fermi.Where(i => i < posto)], sopra = [.. fermi.Where(i => i >= posto)];
      if (!copia && sotto.Concat(indici).Concat(sopra).SequenceEqual(Enumerable.Range(0, pila.Count)))
      {
         return stato;
      }

      Livello Fermo(int i) => pila[i].Ritaglio && !copia && indici.Contains(VisibilitaLivelli.Fondo(stato, i)) ? pila[i] with { Ritaglio = false } : pila[i];
      List<Livello> livelli = [.. sotto.Select(Fermo)];

      //Il fondo che ritaglierebbe il prossimo livello. Le copie hanno un numero loro (~i): non sono l'originale
      int fondo = sotto.Length == 0 ? -1 : livelli[^1].Ritaglio ? VisibilitaLivelli.Fondo(stato, sotto[^1]) : sotto[^1];
      bool dentro = sopra.Length > 0 && sotto.Length > 0 && Fermo(sopra[0]).Ritaglio;
      IReadOnlyList<Livello> mossi = copia ? DuplicaLivelli.Scelti(stato, indici) : [.. indici.Select(i => pila[i])];
      for (int n = 0; n < indici.Count; n++)
      {
         int suo = VisibilitaLivelli.Fondo(stato, indici[n]);
         bool ritaglio = dentro || (livelli.Count > 0 && mossi[n].Ritaglio && fondo == (copia && indici.Contains(suo) ? ~suo : suo));
         livelli.Add(mossi[n] with { Nome = nomi?[n] ?? mossi[n].Nome, Sfondo = false, Ritaglio = ritaglio });
         if (!ritaglio)
         {
            fondo = copia ? ~indici[n] : indici[n];
         }
      }

      livelli.AddRange(sopra.Select(Fermo));
      return stato.ConLivelli(livelli, Enumerable.Range(sotto.Length, indici.Count));
   }

   //Ognuno porta con sé il suo ritaglio, che vale sul fondo che trova; in fondo alla pila non c'è niente su cui ritagliare
   private static StatoDocumento Inverti(StatoDocumento stato, IReadOnlyList<int> indici)
   {
      if (indici.Count < 2)
      {
         return stato;
      }

      Livello[] livelli = [.. stato.Livelli];
      for (int n = 0; n < indici.Count; n++)
      {
         livelli[indici[n]] = stato.Livelli[indici[indici.Count - 1 - n]];
      }

      if (livelli[0].Ritaglio)
      {
         livelli[0] = livelli[0] with { Ritaglio = false };
      }

      return stato.ConLivelli(livelli);
   }
}
