namespace ARPhoto.Modello;

/// <summary>Un livello o un gruppo con quello che contiene, mentre si cambia la pila (<see cref="AlberoLivelli"/>)</summary>
internal sealed class NodoLivello(Livello? livello, int posto)
{
   /// <summary>Il livello; la radice, che contiene la pila intera, non ne ha uno</summary>
   public Livello Livello { get; set; } = livello!;

   /// <summary>Posto nella pila di partenza, dal basso (-1 = livello nuovo)</summary>
   public int Posto { get; } = posto;

   public NodoLivello? Padre { get; private set; }

   /// <summary>Quello che contiene, dal basso</summary>
   public List<NodoLivello> Figli { get; } = [];

   /// <summary>Il livello che lo ritaglia (null = non è ritagliato)</summary>
   public NodoLivello? Fondo { get; set; }

   /// <summary>Il posto fra i suoi vicini, dal basso</summary>
   public int Indice => Padre?.Figli.IndexOf(this) ?? -1;

   public void Inserisci(int indice, IEnumerable<NodoLivello> nodi)
   {
      NodoLivello[] nuovi = [.. nodi];
      foreach (NodoLivello nodo in nuovi)
      {
         nodo.Padre = this;
      }

      Figli.InsertRange(indice, nuovi);
   }

   public void Togli()
   {
      _ = Padre?.Figli.Remove(this);
      Padre = null;
   }

   /// <summary>I gruppi che lo contengono, dal più vicino; per ultima la radice</summary>
   public IEnumerable<NodoLivello> Sopra()
   {
      for (NodoLivello? nodo = Padre; nodo is not null; nodo = nodo.Padre)
      {
         yield return nodo;
      }
   }

   /// <summary>Lui e quello che contiene, nell'ordine della pila: un gruppo viene dopo il suo contenuto</summary>
   public IEnumerable<NodoLivello> Tutti() => Figli.SelectMany(f => f.Tutti()).Append(this);
}

/// <summary>
/// La pila dei livelli come albero, per spostare, raggruppare e togliere senza contare le profondità: si legge da uno stato,
/// si cambia e si riscrive. I livelli che non cambiano restano gli stessi oggetti
/// </summary>
internal sealed class AlberoLivelli
{
   private AlberoLivelli(IReadOnlyList<Livello> livelli)
   {
      Nodi = [.. livelli.Select((l, i) => new NodoLivello(l, i))];
      List<List<NodoLivello>> aperti = [[]];
      foreach (NodoLivello nodo in Nodi)
      {
         int profondita = nodo.Livello.Profondita;
         while (aperti.Count <= profondita + 1)
         {
            aperti.Add([]);
         }

         if (nodo.Livello.Gruppo)
         {
            nodo.Inserisci(0, aperti[profondita + 1]);
            aperti[profondita + 1].Clear();
         }

         aperti[profondita].Add(nodo);
      }

      Radice.Inserisci(0, aperti[0]);
      foreach (NodoLivello padre in Nodi.Where(n => n.Figli.Count > 0).Append(Radice))
      {
         NodoLivello? fondo = null;
         foreach (NodoLivello nodo in padre.Figli)
         {
            nodo.Fondo = nodo.Livello.Ritaglio ? fondo : null;
            fondo = nodo.Fondo ?? nodo;
         }
      }
   }

   public NodoLivello Radice { get; } = new(null, -1);

   /// <summary>I livelli com'erano nella pila, dal basso</summary>
   public IReadOnlyList<NodoLivello> Nodi { get; }

   public static AlberoLivelli Da(StatoDocumento stato) => new(stato.Livelli);

   /// <summary>I livelli indicati, dal basso, senza quelli già compresi in un gruppo indicato</summary>
   public List<NodoLivello> Scelti(IReadOnlyCollection<int> indici)
   {
      HashSet<NodoLivello> tutti = [.. indici.Select(i => Nodi[i])];
      return [.. tutti.Where(n => !n.Sopra().Any(tutti.Contains)).OrderBy(n => n.Posto)];
   }

   /// <summary>I livelli ritagliati subito sopra il nodo, sullo stesso fondo o su di lui</summary>
   public static IEnumerable<NodoLivello> RitagliatiSopra(NodoLivello nodo) => nodo.Padre!.Figli.Skip(nodo.Indice + 1).TakeWhile(n => n.Fondo is not null);

   /// <summary>
   /// Rimette a posto il ritaglio dopo uno spostamento. Chi arriva fra un fondo e i suoi ritagliati entra nel ritaglio; un gruppo non si ritaglia,
   /// quindi lo interrompe. Chi era ritagliato lo resta solo se è ancora sopra il suo fondo
   /// </summary>
   public void Ritaglia(IReadOnlyCollection<NodoLivello> mossi)
   {
      foreach (NodoLivello padre in Radice.Tutti())
      {
         NodoLivello? fondo = null;
         for (int i = 0; i < padre.Figli.Count; i++)
         {
            NodoLivello nodo = padre.Figli[i];
            bool ritaglio = fondo is not null && !nodo.Livello.Gruppo
               && (nodo.Fondo == fondo || (mossi.Contains(nodo) && padre.Figli.Skip(i + 1).FirstOrDefault(n => !mossi.Contains(n))?.Fondo == fondo));
            if (ritaglio != nodo.Livello.Ritaglio)
            {
               nodo.Livello = nodo.Livello with { Ritaglio = ritaglio };
            }

            fondo = ritaglio ? fondo : nodo;
         }
      }
   }

   /// <summary>La pila dell'albero, con i livelli indicati selezionati</summary>
   public StatoDocumento Stato(StatoDocumento prima, IEnumerable<NodoLivello> selezionati)
   {
      List<NodoLivello> nodi = [.. Radice.Tutti().Where(n => n != Radice)];
      return prima.ConLivelli(Pila(Radice.Figli), selezionati.Select(n => nodi.IndexOf(n)));
   }

   /// <summary>I nodi e quello che contengono come una pila a sé, dal basso</summary>
   public static IReadOnlyList<Livello> Pila(IEnumerable<NodoLivello> nodi)
   {
      List<Livello> livelli = [];
      Aggiungi(nodi, 0);
      return livelli;

      void Aggiungi(IEnumerable<NodoLivello> figli, int profondita)
      {
         foreach (NodoLivello nodo in figli)
         {
            Aggiungi(nodo.Figli, profondita + 1);
            livelli.Add(nodo.Livello.Profondita == profondita ? nodo.Livello : nodo.Livello with { Profondita = profondita });
         }
      }
   }

   /// <summary>Dove nasce un livello: sopra il più alto dei selezionati (in cima al gruppo, se è un gruppo aperto) o sotto il più basso; senza selezione, in cima a tutto</summary>
   public (NodoLivello Padre, int Indice) PostoNuovo(StatoDocumento stato, bool sotto)
   {
      if (stato.Selezionati.Count == 0)
      {
         return (Radice, Radice.Figli.Count);
      }

      if (sotto && !Nodi[stato.Selezionati[0]].Livello.Sfondo)
      {
         NodoLivello basso = Nodi[stato.Selezionati[0]];
         return (basso.Padre!, basso.Indice);
      }

      NodoLivello alto = Nodi[stato.IndiceAttivo];
      return alto.Livello is { Gruppo: true, Aperto: true } ? (alto, alto.Figli.Count) : (alto.Padre!, alto.Indice + 1);
   }
}
