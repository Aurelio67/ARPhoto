using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// I gruppi di livelli. La pila resta un elenco solo: un gruppo è una riga sopra i livelli che contiene, che stanno subito sotto di lui con una
/// <see cref="Livello.Profondita"/> maggiore. Qui si leggono (contenuto, gruppo che contiene), si creano e si sciolgono
/// </summary>
public static class GruppiLivelli
{
   //Un gruppo non ha pixel: tutti usano questa, che non è di nessun documento e non si libera mai
   private static readonly SKBitmap _senzaPixel = StatoDocumento.NuovaBitmap(1, 1);

   /// <summary>Un gruppo vuoto con le scelte della finestra; di suo Attraversa, aperto</summary>
   public static Livello Crea(OpzioniNuovoLivello opzioni) => new(opzioni.Nome, _senzaPixel, Sfondo: false)
   {
      Gruppo = true,
      Aperto = true,
      Colore = opzioni.Colore,
      Metodo = opzioni.Metodo,
      Opacita = Math.Clamp(opzioni.Opacita, 0, 1)
   };

   #region Leggere

   /// <summary>Il posto più basso di quello che il gruppo contiene; il suo, se è vuoto o se è un livello</summary>
   public static int Inizio(IReadOnlyList<Livello> livelli, int indice)
   {
      int inizio = indice;
      while (livelli[indice].Gruppo && inizio > 0 && livelli[inizio - 1].Profondita > livelli[indice].Profondita)
      {
         inizio--;
      }

      return inizio;
   }

   /// <summary>I posti di quello che il gruppo contiene, a ogni profondità, dal basso (nessuno per un livello)</summary>
   public static IEnumerable<int> Contenuto(StatoDocumento stato, int indice)
   {
      int inizio = Inizio(stato.Livelli, indice);
      return Enumerable.Range(inizio, indice - inizio);
   }

   /// <summary>Il gruppo che contiene direttamente il livello (-1 = nessuno)</summary>
   public static int Padre(StatoDocumento stato, int indice)
   {
      for (int i = indice + 1; i < stato.Livelli.Count; i++)
      {
         if (stato.Livelli[i].Profondita < stato.Livelli[indice].Profondita)
         {
            return i;
         }
      }

      return -1;
   }

   /// <summary>I gruppi che contengono il livello, dal più vicino</summary>
   public static IEnumerable<int> Contenitori(StatoDocumento stato, int indice)
   {
      for (int padre = Padre(stato, indice); padre >= 0; padre = Padre(stato, padre))
      {
         yield return padre;
      }
   }

   /// <summary>I livelli indicati senza quelli già compresi in un gruppo indicato: un gruppo si sposta, si copia e si elimina con tutto il suo contenuto</summary>
   public static IReadOnlyList<int> Principali(StatoDocumento stato, IReadOnlyCollection<int> indici) =>
      [.. indici.Where(i => !Contenitori(stato, i).Any(indici.Contains)).Order()];

   /// <summary>I livelli indicati e tutto quello che contengono</summary>
   public static IReadOnlyList<int> ConContenuto(StatoDocumento stato, IReadOnlyCollection<int> indici) =>
      [.. indici.SelectMany(i => Contenuto(stato, i).Append(i)).Distinct().Order()];

   /// <summary>Nessun gruppo chiuso nasconde la riga del livello nel pannello</summary>
   public static bool InVista(StatoDocumento stato, int indice) => Contenitori(stato, indice).All(i => stato.Livelli[i].Aperto);

   /// <summary>Il livello si vede: né lui, né il fondo del suo ritaglio, né i gruppi che lo contengono sono nascosti</summary>
   public static bool Visibile(StatoDocumento stato, int indice) =>
      Contenitori(stato, indice).Prepend(indice).All(i => stato.Livelli[i].Visibile && stato.Livelli[VisibilitaLivelli.Fondo(stato, i)].Visibile);

   #endregion

   #region Creare

   /// <summary>I livelli selezionati si possono raggruppare: c'è almeno un livello e non c'è lo Sfondo</summary>
   public static bool Raggruppabili(StatoDocumento stato) => stato.Selezionati.Count > 0 && !stato.HaSelezionato(l => l.Sfondo);

   /// <summary>Un gruppo vuoto sopra il più alto dei selezionati, nello stesso gruppo; mai in mezzo a livelli ritagliati, che cambierebbero fondo</summary>
   public static StatoDocumento Nuovo(StatoDocumento stato, OpzioniNuovoLivello opzioni)
   {
      AlberoLivelli albero = AlberoLivelli.Da(stato);
      NodoLivello gruppo = new(Crea(opzioni), -1);
      if (stato.IndiceAttivo < 0)
      {
         albero.Radice.Inserisci(albero.Radice.Figli.Count, [gruppo]);
      }
      else
      {
         NodoLivello attivo = albero.Nodi[stato.IndiceAttivo];
         attivo.Padre!.Inserisci(attivo.Indice + 1 + AlberoLivelli.RitagliatiSopra(attivo).Count(), [gruppo]);
      }

      return albero.Stato(stato, [gruppo]);
   }

   /// <summary>
   /// I livelli selezionati vanno in un gruppo, al posto del più alto e nel loro ordine, anche se erano sparsi. Un fondo porta con sé i suoi ritagliati;
   /// i ritagliati presi senza fondo tornano liberi, e quelli rimasti sopra sono ritagliati dal gruppo. Con un livello solo il gruppo resta aperto
   /// </summary>
   public static StatoDocumento Raggruppa(StatoDocumento stato, OpzioniNuovoLivello opzioni)
   {
      if (!Raggruppabili(stato))
      {
         return stato;
      }

      AlberoLivelli albero = AlberoLivelli.Da(stato);
      List<NodoLivello> scelti = albero.Scelti(stato.Selezionati);
      NodoLivello alto = scelti[^1];
      HashSet<NodoLivello> dentro = [.. scelti, .. scelti.Where(n => n.Fondo is null).SelectMany(AlberoLivelli.RitagliatiSopra)];
      NodoLivello padre = alto.Padre!, gruppo = new(Crea(opzioni) with { Aperto = dentro.Count == 1 }, -1);
      List<NodoLivello> suoi = alto.Fondo is null || dentro.Contains(alto.Fondo) ? [] : [.. AlberoLivelli.RitagliatiSopra(alto)];
      int indice = padre.Figli.Take(alto.Indice).Count(n => !dentro.Contains(n));
      foreach (NodoLivello nodo in dentro)
      {
         nodo.Togli();
      }

      gruppo.Inserisci(0, dentro.OrderBy(n => n.Posto));
      padre.Inserisci(indice, [gruppo]);
      suoi.ForEach(n => n.Fondo = gruppo);
      albero.Ritaglia([]);
      return albero.Stato(stato, [gruppo]);
   }

   /// <summary>Il colore dell'etichetta di quello che nasce accanto ai livelli selezionati: quello del gruppo in cui capita</summary>
   public static ColoreLivello ColoreDelGruppo(StatoDocumento stato, bool nuovoGruppo = false, bool sotto = false)
   {
      AlberoLivelli albero = AlberoLivelli.Da(stato);
      NodoLivello padre = nuovoGruppo && stato.IndiceAttivo >= 0 ? albero.Nodi[albero.Scelti(stato.Selezionati)[^1].Posto].Padre! : albero.PostoNuovo(stato, sotto).Padre;
      return padre == albero.Radice ? ColoreLivello.Nessuno : padre.Livello.Colore;
   }

   #endregion

   #region Sciogliere

   /// <summary>Fra i livelli selezionati c'è un gruppo</summary>
   public static bool Separabili(StatoDocumento stato) => stato.HaSelezionato(l => l.Gruppo);

   /// <summary>
   /// I gruppi selezionati si sciolgono: il contenuto resta al loro posto e diventa la selezione, con gli altri livelli già selezionati.
   /// Opacità e metodo del gruppo si perdono, e chi era ritagliato da lui torna libero
   /// </summary>
   public static StatoDocumento Separa(StatoDocumento stato) => Sciogli(stato, stato.Selezionati, out _);

   /// <summary>
   /// Elimina i gruppi indicati ma tiene quello che contengono; gli altri livelli indicati si eliminano. Lo stesso stato se uno è bloccato o se non resterebbe niente
   /// </summary>
   public static StatoDocumento EliminaSoloGruppi(StatoDocumento stato, IReadOnlyCollection<int> indici)
   {
      if (!PossibileSoloGruppi(stato, indici))
      {
         return stato;
      }

      StatoDocumento sciolto = Sciogli(stato, indici, out IReadOnlyList<int> altri);
      if (altri.Count > 0)
      {
         sciolto = EliminaLivelli.Elimina(sciolto, altri);
      }

      return sciolto.Selezionati.Count > 1 ? sciolto.ConSelezionati([sciolto.IndiceAttivo]) : sciolto;
   }

   /// <summary>Dopo aver tolto i gruppi indicati, e gli altri livelli indicati, resta qualcosa; e nessuno di loro è bloccato</summary>
   public static bool PossibileSoloGruppi(StatoDocumento stato, IReadOnlyCollection<int> indici) =>
      indici.Any(i => stato.Livelli[i].Gruppo) && indici.Count < stato.Livelli.Count && EliminaLivelli.Bloccati(stato, indici).Count == 0;

   private static StatoDocumento Sciogli(StatoDocumento stato, IReadOnlyCollection<int> indici, out IReadOnlyList<int> altri)
   {
      AlberoLivelli albero = AlberoLivelli.Da(stato);
      HashSet<NodoLivello> gruppi = [.. indici.Select(i => albero.Nodi[i]).Where(n => n.Livello.Gruppo)];
      List<NodoLivello> scelti = [.. indici.Select(i => albero.Nodi[i]).Where(n => !n.Livello.Gruppo)];
      HashSet<NodoLivello> selezionati = [.. scelti, .. gruppi.SelectMany(g => g.Figli).Where(n => !gruppi.Contains(n))];
      foreach (NodoLivello gruppo in gruppi)
      {
         int indice = gruppo.Indice;
         NodoLivello padre = gruppo.Padre!;
         NodoLivello[] figli = [.. gruppo.Figli];
         gruppo.Togli();
         gruppo.Figli.Clear();
         padre.Inserisci(indice, figli);
      }

      if (gruppi.Count > 0)
      {
         albero.Ritaglia([]);
      }

      StatoDocumento sciolto = gruppi.Count > 0 ? albero.Stato(stato, selezionati) : stato;
      altri = [.. albero.Stato(stato, scelti).Selezionati];
      return sciolto;
   }

   #endregion

   /// <summary>Lo stato con i gruppi aperti e chiusi come nell'altro (quelli che ci sono in tutti e due); lo stesso se lo erano già</summary>
   internal static StatoDocumento ConAperture(StatoDocumento stato, StatoDocumento come)
   {
      //Una copia ha lo stesso Id dell'originale: si va per ordine
      Dictionary<long, Queue<bool>> aperti = come.Livelli.Where(l => l.Gruppo).GroupBy(l => l.Id).ToDictionary(g => g.Key, g => new Queue<bool>(g.Select(l => l.Aperto)));
      Livello[] livelli = [.. stato.Livelli.Select(l => l.Gruppo && aperti.GetValueOrDefault(l.Id)?.TryDequeue(out bool aperto) == true && aperto != l.Aperto ? l with { Aperto = aperto } : l)];
      return livelli.SequenceEqual(stato.Livelli, ReferenceEqualityComparer.Instance) ? stato : stato.ConLivelli(livelli);
   }
}
