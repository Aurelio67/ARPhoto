using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>Uno spazio nella pila dove può andare un livello</summary>
/// <param name="Posto">Lo spazio fra due livelli, contato dal basso: 0 = sotto tutti, 1 = sopra il primo, Livelli.Count = in cima</param>
/// <param name="Profondita">In quanti gruppi si entra lì: fra il livello più basso di un gruppo e quello sotto si può stare dentro o fuori</param>
public readonly record struct PostoPila(int Posto, int Profondita);

/// <summary>
/// L'ordine dei livelli nella pila: Livello › Disponi e righe trascinate nel pannello. Più livelli si muovono insieme e restano nel loro ordine,
/// uno accanto all'altro anche se prima erano sparsi; un gruppo si muove con quello che contiene. Lo Sfondo resta in fondo: non si muove e nessuno va sotto di lui.
/// </summary>
public static class DisponiLivelli
{
   /// <summary>I livelli indicati si possono spostare: ce n'è almeno uno e fra loro non c'è lo Sfondo</summary>
   public static bool Spostabili(StatoDocumento stato, IReadOnlyCollection<int> indici) => indici.Count > 0 && !indici.Any(i => stato.Livelli[i].Sfondo);

   /// <summary>La disposizione cambierebbe l'ordine dei livelli selezionati</summary>
   public static bool Possibile(StatoDocumento stato, Disposizione come) => Disponi(stato, come) != stato;

   /// <summary>
   /// Lo stato con i livelli selezionati disposti in un altro ordine; lo stesso stato se non cambia niente. Avanti e indietro vanno di un passo come si vede
   /// nel pannello: si entra nei gruppi aperti e se ne esce, quelli chiusi si saltano. In primo piano e in fondo vanno prima al capo del gruppo, poi del documento
   /// </summary>
   public static StatoDocumento Disponi(StatoDocumento stato, Disposizione come)
   {
      if (!Spostabili(stato, stato.Selezionati))
      {
         return stato;
      }

      AlberoLivelli albero = AlberoLivelli.Da(stato);
      List<NodoLivello> scelti = albero.Scelti(stato.Selezionati);
      if (come == Disposizione.Inverti)
      {
         return Inverti(stato, albero, scelti);
      }

      bool su = come is Disposizione.PrimoPiano or Disposizione.Avanti;
      //Decide il primo nel verso del movimento, gli altri lo seguono
      NodoLivello primo = su ? scelti[^1] : scelti[0];
      (NodoLivello padre, int indice) = come is Disposizione.Avanti or Disposizione.Indietro ? Passo(albero, primo, su) : Capo(albero, primo, su);
      return Metti(stato, albero, scelti, padre, indice);
   }

   //Un passo: dentro il gruppo aperto che si incontra, oltre il livello o il gruppo chiuso, o fuori dal proprio gruppo
   private static (NodoLivello Padre, int Indice) Passo(AlberoLivelli albero, NodoLivello nodo, bool su)
   {
      NodoLivello padre = nodo.Padre!;
      int indice = nodo.Indice, vicino = su ? indice + 1 : indice - 1;
      if (vicino >= 0 && vicino < padre.Figli.Count)
      {
         NodoLivello altro = padre.Figli[vicino];
         return altro.Livello is { Gruppo: true, Aperto: true } ? (altro, su ? 0 : altro.Figli.Count) : (padre, su ? vicino + 1 : vicino);
      }

      return padre == albero.Radice ? (padre, su ? padre.Figli.Count : 0) : (padre.Padre!, padre.Indice + (su ? 1 : 0));
   }

   //Il capo del gruppo più vicino dove il livello cambierebbe posto fra gli altri; altrimenti quello del documento
   private static (NodoLivello Padre, int Indice) Capo(AlberoLivelli albero, NodoLivello nodo, bool su)
   {
      foreach (NodoLivello gruppo in nodo.Sopra())
      {
         //Dentro il gruppo il livello è già al suo capo se lui e tutti quelli che lo contengono lo sono
         bool giaLi = nodo.Sopra().TakeWhile(g => g != gruppo).Prepend(nodo).All(n => n.Indice == (su ? n.Padre!.Figli.Count - 1 : 0));
         if (!giaLi || gruppo == albero.Radice)
         {
            return (gruppo, su ? gruppo.Figli.Count : 0);
         }
      }

      return (albero.Radice, 0);
   }

   /// <summary>
   /// I livelli indicati (posti dal basso) vanno insieme nello spazio <paramref name="posto"/> e diventano i selezionati.
   /// Lo stesso stato se fra loro c'è lo Sfondo, se un gruppo andrebbe dentro sé stesso o se l'ordine non cambia
   /// </summary>
   public static StatoDocumento Sposta(StatoDocumento stato, IReadOnlyList<int> indici, PostoPila posto)
   {
      if (!Spostabili(stato, indici))
      {
         return stato;
      }

      AlberoLivelli albero = AlberoLivelli.Da(stato);
      (NodoLivello padre, int indice) = Trova(albero, posto);
      return Metti(stato, albero, albero.Scelti(indici), padre, indice);
   }

   /// <summary>
   /// Come <see cref="Sposta"/>, ma ci vanno delle copie (un nome per ognuna) e gli originali restano dove sono.
   /// Dello Sfondo si ha un livello normale
   /// </summary>
   /// <param name="indici">Senza livelli compresi in un gruppo indicato (<see cref="GruppiLivelli.Principali"/>)</param>
   public static StatoDocumento Copia(StatoDocumento stato, IReadOnlyList<int> indici, PostoPila posto, IReadOnlyList<string> nomi)
   {
      if (indici.Count == 0)
      {
         return stato;
      }

      AlberoLivelli albero = AlberoLivelli.Da(stato);
      List<NodoLivello> copie = DuplicaLivelli.Copie(albero, indici, nomi);
      (NodoLivello padre, int indice) = Trova(albero, posto);
      padre.Inserisci(SopraSfondo(albero, padre, indice), copie);
      albero.Ritaglia(copie);
      return albero.Stato(stato, copie);
   }

   /// <summary>
   /// Lo spazio fra due righe del pannello, che può avere in mezzo dei livelli non mostrati (filtro, gruppi chiusi). Se le due righe sono in gruppi diversi
   /// lo decide <paramref name="profondita"/>: si resta con quella di sopra, con quella di sotto o in mezzo. A pari profondità chi sale va subito sotto la riga
   /// di sopra, chi scende subito sopra quella di sotto. Accanto a una riga trascinata vale il suo posto: non cambia niente
   /// </summary>
   /// <param name="sopra">Livello della riga di sopra (null = si è sopra la prima)</param>
   /// <param name="sotto">Livello della riga di sotto (null = si è sotto l'ultima)</param>
   public static PostoPila PostoFraRighe(StatoDocumento stato, int? sopra, int? sotto, IReadOnlyCollection<int> trascinati, int profondita)
   {
      (int minima, int massima) = Profondita(stato, sopra, sotto);
      profondita = Math.Clamp(profondita, minima, massima);
      IReadOnlyList<Livello> pila = stato.Livelli;
      //Subito sotto la riga di sopra, o sotto il gruppo che la contiene a quella profondità; in cima a lei, se è un gruppo aperto
      PostoPila? sottoAlta = sopra is not int alto ? null
         : profondita > pila[alto].Profondita ? pila[alto] is { Gruppo: true, Aperto: true } ? new PostoPila(alto, profondita) : null
         : Contenitore(alto) is int alta && pila[alta].Profondita == profondita ? new PostoPila(GruppiLivelli.Inizio(pila, alta), profondita) : null;
      PostoPila? sopraBassa = sotto is int basso && Contenitore(basso) is int bassa && pila[bassa].Profondita == profondita ? new PostoPila(bassa + 1, profondita) : null;
      return sottoAlta is PostoPila a && sopraBassa is PostoPila b
         ? trascinati.Contains(sopra!.Value) ? a : trascinati.Contains(sotto!.Value) || trascinati.Any(i => i > sopra.Value) ? b : a
         : sottoAlta ?? sopraBassa ?? new PostoPila(0, 0);

      int? Contenitore(int riga) => GruppiLivelli.Contenitori(stato, riga).Prepend(riga).Select(i => (int?)i).FirstOrDefault(i => pila[i!.Value].Profondita <= profondita);
   }

   /// <summary>Le profondità possibili fra due righe del pannello</summary>
   public static (int Minima, int Massima) Profondita(StatoDocumento stato, int? sopra, int? sotto)
   {
      int alta = sopra is int a ? stato.Livelli[a].Profondita + (stato.Livelli[a] is { Gruppo: true, Aperto: true } ? 1 : 0) : 0;
      int bassa = sotto is int b ? stato.Livelli[b].Profondita : 0;
      //Fra un gruppo aperto e la prima riga che contiene si può solo entrare
      bool dentro = sopra is int g && sotto is int c && stato.Livelli[g].Gruppo && GruppiLivelli.Contenitori(stato, c).Contains(g);
      return sopra is null ? (0, 0) : dentro ? (alta, alta) : (Math.Min(alta, bassa), Math.Max(alta, bassa));
   }

   //Il gruppo e il posto fra i suoi livelli che corrispondono a uno spazio della pila
   private static (NodoLivello Padre, int Indice) Trova(AlberoLivelli albero, PostoPila posto)
   {
      if (posto.Posto >= albero.Nodi.Count)
      {
         return (albero.Radice, albero.Radice.Figli.Count);
      }

      NodoLivello sopra = albero.Nodi[Math.Max(0, posto.Posto)];
      if (sopra.Livello.Gruppo && posto.Profondita > sopra.Livello.Profondita)
      {
         return (sopra, sopra.Figli.Count);
      }

      while (sopra.Livello.Profondita > posto.Profondita)
      {
         sopra = sopra.Padre!;
      }

      return (sopra.Padre!, sopra.Indice);
   }

   private static int SopraSfondo(AlberoLivelli albero, NodoLivello padre, int indice) =>
      padre == albero.Radice && padre.Figli.Count > 0 && padre.Figli[0].Livello.Sfondo ? Math.Max(1, indice) : indice;

   private static StatoDocumento Metti(StatoDocumento stato, AlberoLivelli albero, List<NodoLivello> mossi, NodoLivello padre, int indice)
   {
      if (mossi.Contains(padre) || padre.Sopra().Any(mossi.Contains))
      {
         return stato;
      }

      (int, int)[] prima = Forma(albero);
      indice = SopraSfondo(albero, padre, indice);
      indice -= padre.Figli.Take(indice).Count(mossi.Contains);
      mossi.ForEach(n => n.Togli());
      padre.Inserisci(indice, mossi);
      if (prima.SequenceEqual(Forma(albero)))
      {
         return stato;
      }

      albero.Ritaglia(mossi);
      return albero.Stato(stato, mossi);

      //Chi c'è, in che ordine e in quale gruppo
      static (int, int)[] Forma(AlberoLivelli albero) => [.. albero.Radice.Tutti().Select(n => (n.Posto, n.Padre?.Posto ?? -1))];
   }

   //Ognuno porta con sé il suo ritaglio, che vale sul fondo che trova; in fondo alla pila o a un gruppo non c'è niente su cui ritagliare
   private static StatoDocumento Inverti(StatoDocumento stato, AlberoLivelli albero, List<NodoLivello> scelti)
   {
      if (scelti.Count < 2)
      {
         return stato;
      }

      (NodoLivello Padre, int Indice)[] posti = [.. scelti.Select(n => (n.Padre!, n.Indice))];
      //Dal basso: ogni posto si riempie quando quelli prima, nello stesso gruppo, ci sono già
      scelti.ForEach(n => n.Togli());
      for (int n = 0; n < scelti.Count; n++)
      {
         posti[n].Padre.Inserisci(posti[n].Indice, [scelti[scelti.Count - 1 - n]]);
      }

      foreach (NodoLivello primo in albero.Radice.Tutti().Where(n => n.Figli.Count > 0).Select(n => n.Figli[0]).Where(n => n.Livello.Ritaglio))
      {
         primo.Livello = primo.Livello with { Ritaglio = false };
      }

      return albero.Stato(stato, scelti);
   }
}
