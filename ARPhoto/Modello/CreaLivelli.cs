using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Crea livello: gli effetti di un livello diventano livelli normali. Quelli che stanno sui suoi pixel si ritagliano su di lui, sopra i ritagliati che ha già;
/// gli altri vanno sotto, e il rilievo che copre anche quello che c'è intorno sopra. I pixel li disegna <see cref="Fusione.Dipingi"/>
/// </summary>
public static class CreaLivelli
{
   /// <summary>È selezionato un livello solo, che si può modificare, con almeno un effetto acceso. Non conta se si vede</summary>
   public static bool Possibile(StatoDocumento stato) => stato.Selezionati is [int indice] && GestioneStile.Modificabile(stato, indice) && Accesi(stato.Livelli[indice]) > 0;

   /// <summary>Quanti effetti accesi ha il livello</summary>
   public static int Accesi(Livello livello) => livello.Effetti.Elenco.Count(e => e.Acceso);

   /// <summary>
   /// Gli effetti sui pixel del livello non hanno lui come fondo: è ritagliato, oppure si unisce ai ritagliati che ha già prima di mescolarsi con un metodo suo. Ritagliare anche gli effetti lo obbligherebbe
   /// a mescolare ognuno da solo, e i colori dei ritagliati cambierebbero. Non conta con gli effetti che coprono tutto il livello, o che ne prendono il posto: lì i ritagliati si vedono poco, e sui bordi trasparenti sarebbe peggio
   /// </summary>
   internal static bool Sciolti(IReadOnlyList<Livello> livelli, int posto)
   {
      Livello livello = livelli[posto];
      return livello.Ritaglio || (livello.Avanzata.RitagliatiInsieme && !(livello.Metodo == MetodoFusione.Normale && livello.Riempimento >= 1)
         && !livello.Effetti.Elenco.Any(e => e.Acceso && e is (SovrapposizioneColore or SovrapposizioneSfumatura or SovrapposizionePattern or Traccia { Posizione: not PosizioneTraccia.Esterna }))
         && livelli.Skip(posto + 1).TakeWhile(l => l.Ritaglio && l.Profondita == livello.Profondita).Any(l => l is { Visibile: true, Opacita: > 0 }));
   }

   /// <summary>Lo stesso documento con i livelli al posto degli effetti del livello selezionato, che resta selezionato</summary>
   /// <param name="nome">Il nome di un livello: la parte dell'effetto e il numero della copia, 0 per la più alta</param>
   public static StatoDocumento Applica(StatoDocumento stato, Func<ParteEffetto, int, string> nome)
   {
      if (!Possibile(stato))
      {
         return stato;
      }

      int posto = stato.Selezionati[0];
      Livello livello = stato.Livelli[posto];
      //Se gli effetti non si vedevano, i livelli nascono nascosti: l'immagine non cambia
      bool visibili = livello.Visibile && livello.Effetti.Visibili && !stato.EffettiNascosti;
      EffettiDipinti dipinti = Fusione.Dipingi(stato.Livelli, posto, new SKSizeI(stato.Larghezza, stato.Altezza));
      AlberoLivelli albero = AlberoLivelli.Da(stato);
      NodoLivello nodo = albero.Nodi[posto], padre = nodo.Padre!;
      //Gli effetti che fanno già parte dei suoi pixel si uniscono a lui prima che entri nell'immagine; gli altri si mescolano sopra il risultato
      bool sciolti = Sciolti(stato.Livelli, posto);
      bool conRitagliati = !sciolti && dipinti.Dentro.Count > 0 && !(livello.Avanzata.EffettiInsieme && dipinti.Dentro.TrueForAll(d => d.Parte is >= ParteEffetto.BaglioreInterno and <= ParteEffetto.Pattern));
      nodo.Livello = livello with { Effetti = EffettiLivello.Nessuno, Avanzata = conRitagliati ? livello.Avanzata with { RitagliatiInsieme = false } : livello.Avanzata };

      int sopra = nodo.Indice + 1 + (livello.Ritaglio ? 0 : AlberoLivelli.RitagliatiSopra(nodo).Count());
      padre.Inserisci(sopra, Nodi(dipinti.Sopra, livello.Ritaglio, suLivello: false));
      padre.Inserisci(sopra, Nodi(dipinti.Dentro, ritaglio: livello.Ritaglio || !sciolti, suLivello: !sciolti));
      padre.Inserisci(nodo.Indice, Nodi(dipinti.Fuori, livello.Ritaglio, suLivello: false));
      return albero.Stato(stato, [nodo]);

      IEnumerable<NodoLivello> Nodi(List<EffettoDipinto> loro, bool ritaglio, bool suLivello) => Enumerable.Reverse(loro).Select(d => new NodoLivello(Nuovo(d, ritaglio, suLivello, loro.Exists(s => s.SuTraccia)), -1));

      Livello Nuovo(EffettoDipinto dipinto, bool ritaglio, bool suLivello, bool conRilievo) => new(nome(dipinto.Parte, dipinto.Copia), dipinto.Pixel, false)
      {
         Visibile = visibili, Metodo = dipinto.Metodo, Opacita = dipinto.Opacita, Riempimento = dipinto.Riempimento, Ritaglio = ritaglio || dipinto.SuTraccia, Colore = livello.Colore, Maschera = dipinto.Maschera,
         Avanzata = (suLivello ? FusioneAvanzata.Predefinita : Comune(livello.Avanzata)) with
         {
            TrasparenzaForma = dipinto.Forma, Foratura = dipinto.Fora ? Foratura.Superficiale : Foratura.Nessuna, RitagliatiInsieme = !(conRilievo && dipinto.Parte == ParteEffetto.TracciaEsterna)
         }
      };
   }

   //Quello che vale per tutto il livello, effetti compresi: i canali e le soglie sui colori che ha sotto
   private static FusioneAvanzata Comune(FusioneAvanzata avanzata) => FusioneAvanzata.Predefinita with
   {
      Canali = avanzata.Canali, GrigioSotto = avanzata.GrigioSotto, RossoSotto = avanzata.RossoSotto, VerdeSotto = avanzata.VerdeSotto, BluSotto = avanzata.BluSotto
   };
}
