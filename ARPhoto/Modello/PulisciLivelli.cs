using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>Le scelte di Pulizia livelli, ricordate per la volta dopo</summary>
public sealed record OpzioniPulizia
{
   /// <summary>Toglie i livelli senza nemmeno un pixel e i gruppi che non contengono niente</summary>
   public bool EliminaVuoti { get; init; } = true;

   /// <summary>Dà un nome che dice che cosa c'è ai livelli che hanno ancora quello automatico</summary>
   public bool Rinomina { get; init; } = true;

   /// <summary>Solo i livelli selezionati; di loro si rinominano anche quelli con un nome scelto a mano</summary>
   public bool SoloSelezionati { get; init; }
}

/// <summary>Una cosa che la pulizia farebbe</summary>
/// <param name="Indice">Posto del livello nella pila</param>
/// <param name="Nome">Il nome nuovo; null = il livello, o il gruppo, è vuoto e si elimina</param>
public sealed record VocePulizia(int Indice, string? Nome);

/// <summary>Che cosa farebbe la pulizia, prima di farla</summary>
/// <param name="Voci">I livelli che cambiano, dal più alto</param>
/// <param name="Bloccati">Livelli che cambierebbero ma hanno un blocco, anche parziale: restano com'erano</param>
/// <param name="NomiPropri">Livelli con un nome scelto a mano, che su tutto il documento non si tocca</param>
/// <param name="VuotoRimasto">Sono tutti vuoti: il più alto resta, perché un documento ha sempre un livello</param>
public sealed record PianoPulizia(IReadOnlyList<VocePulizia> Voci, int Bloccati, int NomiPropri, bool VuotoRimasto);

/// <summary>
/// Pulizia livelli: elimina quelli vuoti e dà un nome agli altri. Prima si fa il piano, che si può correggere, poi lo si applica in una volta sola.
/// Un gruppo si elimina se è vuoto o se lo diventa, e tiene il suo nome. Un blocco qualsiasi protegge il livello, e Tutto su un gruppo quello che contiene; quelli nascosti, ritagliati o a opacità 0 contano come gli altri. Lo Sfondo non si tocca mai
/// </summary>
public static class PulisciLivelli
{
   /// <summary>C'è almeno un livello oltre allo Sfondo</summary>
   public static bool Possibile(StatoDocumento stato) => stato.Livelli.Any(l => !l.Sfondo);

   /// <param name="stato">Il documento</param>
   /// <param name="opzioni">Che cosa si vuole fare, e su quali livelli</param>
   /// <param name="automatico">Il nome è di quelli dati dall'app ("Livello 3", "Livello 3 copia")</param>
   /// <param name="nome">Il nome per un contenuto, senza o con il suo posto sul quadro</param>
   public static PianoPulizia Prepara(StatoDocumento stato, OpzioniPulizia opzioni, Func<string, bool> automatico, Func<DescrizioneLivello, bool, string> nome)
   {
      List<int> daEliminare = [], daRinominare = [];
      int bloccati = 0, nomiPropri = 0;
      IEnumerable<int> posti = opzioni.SoloSelezionati ? GruppiLivelli.ConContenuto(stato, stato.Selezionati) : Enumerable.Range(0, stato.Livelli.Count);
      //Dal basso: di un gruppo si sa già se il suo contenuto se ne va
      foreach (int i in posti)
      {
         Livello livello = stato.Livelli[i];
         if (livello.Sfondo)
         {
            continue;
         }

         bool vuoto = livello.Gruppo ? GruppiLivelli.Contenuto(stato, i).All(daEliminare.Contains) : FiltroLivelli.Ha(stato, i, AttributoLivello.Vuoto)
            //Senza pixel, ma con un effetto che copre tutto il quadro: si vede
            && (livello.Avanzata.TrasparenzaForma || !livello.Effetti.SiVedono);
         if (livello.Gruppo && !vuoto)
         {
            continue;
         }

         if (vuoto ? !opzioni.EliminaVuoti : !opzioni.Rinomina)
         {
            continue;
         }

         if (!vuoto && !opzioni.SoloSelezionati && !automatico(livello.Nome))
         {
            nomiPropri++;
         }
         else if (BlocchiLivelli.Di(livello) != BlocchiLivello.Nessuno || BlocchiLivelli.GruppoBloccato(stato, i) >= 0)
         {
            bloccati++;
         }
         else
         {
            (vuoto ? daEliminare : daRinominare).Add(i);
         }
      }

      bool tutti = daEliminare.Count == stato.Livelli.Count;
      if (tutti)
      {
         //Il più alto dei livelli, con i gruppi che lo contengono; se ci sono solo gruppi, quello in cima
         int resta = daEliminare.Where(i => !stato.Livelli[i].Gruppo).DefaultIfEmpty(daEliminare[^1]).Max();
         _ = daEliminare.RemoveAll(i => i == resta || GruppiLivelli.Contenitori(stato, resta).Contains(i));
      }

      //Dall'alto, come nel pannello: il numero più basso va al primo
      daRinominare.Reverse();
      Dictionary<int, string> nomi = Nomi(stato, daRinominare, daEliminare, nome);
      return new PianoPulizia(
         [.. daEliminare.Select(i => new VocePulizia(i, null))
            .Concat(nomi.Where(n => n.Value != stato.Livelli[n.Key].Nome).Select(n => new VocePulizia(n.Key, n.Value)))
            .OrderByDescending(v => v.Indice)],
         bloccati, nomiPropri, tutti);
   }

   /// <summary>Lo stato con le voci applicate: prima i nomi, poi via i vuoti (con le regole di <see cref="EliminaLivelli.Elimina"/>). Senza voci è lo stesso stato</summary>
   public static StatoDocumento Applica(StatoDocumento stato, IReadOnlyCollection<VocePulizia> voci)
   {
      foreach (VocePulizia voce in voci.Where(v => v.Nome is not null))
      {
         stato = RinominaLivelli.Rinomina(stato, voce.Indice, voce.Nome);
      }

      return EliminaLivelli.Elimina(stato, [.. voci.Where(v => v.Nome is null).Select(v => v.Indice)]);
   }

   /// <summary>Livelli ritagliati su uno di quelli che si eliminano: tornano liberi, e quello che non si vedeva si vede</summary>
   public static int Liberati(StatoDocumento stato, IReadOnlyCollection<int> eliminati) => Enumerable.Range(0, stato.Livelli.Count)
      .Count(i => stato.Livelli[i].Ritaglio && !eliminati.Contains(i) && eliminati.Contains(VisibilitaLivelli.Fondo(stato, i)));

   //Due livelli non prendono lo stesso nome: se il contenuto si somiglia si aggiunge il posto sul quadro, poi un numero
   private static Dictionary<int, string> Nomi(StatoDocumento stato, List<int> indici, List<int> eliminati, Func<DescrizioneLivello, bool, string> nome)
   {
      HashSet<string> usati = [.. stato.Livelli.Where((_, i) => !indici.Contains(i) && !eliminati.Contains(i)).Select(l => l.Nome)];
      List<(int Indice, DescrizioneLivello Descrizione, string Base)> da = [.. indici.Select(i =>
      {
         DescrizioneLivello descrizione = DescriviLivello.Descrivi(stato.Livelli[i].Pixel);
         return (i, descrizione, nome(descrizione, false));
      })];
      Dictionary<string, int> quanti = da.CountBy(d => d.Base).ToDictionary();
      Dictionary<int, string> nomi = [];
      foreach ((int indice, DescrizioneLivello descrizione, string semplice) in da)
      {
         bool conPosto = !descrizione.TuttoIlQuadro && (quanti[semplice] > 1 || usati.Contains(semplice));
         string radice = conPosto ? nome(descrizione, true) : semplice, scelto = radice;
         for (int n = 2; !usati.Add(scelto); n++)
         {
            scelto = $"{radice} {n}";
         }

         nomi[indice] = scelto;
      }

      return nomi;
   }
}
