using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>
/// Gli stili che i livelli hanno già: copiarli, incollarli, cancellarli, spostarne gli effetti, togliere quelli spenti e nasconderli tutti.
/// Lo Sfondo e i livelli con il blocco Tutto, loro o del gruppo, restano com'erano
/// </summary>
public static class GestioneStile
{
   /// <summary>Lo Sfondo non ha uno stile, e il blocco Tutto lo protegge</summary>
   public static bool Modificabile(StatoDocumento stato, int indice) => !stato.Livelli[indice].Sfondo && !BlocchiLivelli.Vale(stato, indice, BlocchiLivello.Tutto);

   /// <summary>Ha un effetto, acceso o spento, o un'opzione di fusione diversa da quelle di un livello nuovo</summary>
   public static bool HaStile(Livello livello) => !livello.Effetti.Vuoto || HaOpzioni(livello);

   private static bool HaOpzioni(Livello livello) =>
      !livello.Sfondo && (livello.Metodo != StileCopiato.MetodoIniziale(livello) || livello.Opacita != 1 || livello.Riempimento != 1 || livello.Avanzata.Cambiata);

   /// <summary>È selezionato un livello solo, con qualcosa da copiare; anche bloccato, perché non cambia. Un effetto spento da solo non basta</summary>
   public static bool Copiabile(StatoDocumento stato) =>
      stato.Selezionati is [int indice] && stato.Livelli[indice] is { Sfondo: false } livello && (HaOpzioni(livello) || livello.Effetti.Elenco.Any(e => e.Acceso));

   public static bool Incollabile(StatoDocumento stato, StileCopiato? stile) => stile is not null && stato.Selezionati.Any(i => Modificabile(stato, i));

   public static bool Cancellabile(StatoDocumento stato) => stato.Selezionati.Any(i => Modificabile(stato, i) && HaStile(stato.Livelli[i]));

   public static StatoDocumento Incolla(StatoDocumento stato, StileCopiato stile) => Cambia(stato, stato.Selezionati, stile.Su);

   /// <summary>
   /// I livelli indicati prendono uno stile dell'elenco, con le misure per la risoluzione del documento. Un gruppo lo prende lui, e il suo contenuto resta com'era
   /// </summary>
   /// <param name="unisci">Gli effetti si aggiungono a quelli che ci sono, invece di prenderne il posto</param>
   public static StatoDocumento Applica(StatoDocumento stato, IEnumerable<int> quali, StilePronto stile, bool unisci) =>
      Cambia(stato, quali, l => stile.Su(l, stato.Risoluzione, unisci));

   /// <summary>Il livello che si vede in un punto del documento: il più alto con un pixel lì, contando maschere e ritagli. I gruppi non contano, lo Sfondo sì; null se non ce n'è uno</summary>
   public static int? SottoPunto(StatoDocumento stato, int x, int y)
   {
      if (x < 0 || y < 0 || x >= stato.Larghezza || y >= stato.Altezza)
      {
         return null;
      }

      for (int i = stato.Livelli.Count - 1; i >= 0; i--)
      {
         if (!stato.Livelli[i].Gruppo && GruppiLivelli.Visibile(stato, i) && Coperto(i) && Coperto(VisibilitaLivelli.Fondo(stato, i))
             && GruppiLivelli.Contenitori(stato, i).All(g => NonMascherato(stato.Livelli[g])))
         {
            return i;
         }
      }

      return null;

      //Il fondo di un ritaglio può essere un gruppo: basta che la sua maschera non lo nasconda
      bool Coperto(int indice) => NonMascherato(stato.Livelli[indice]) && (stato.Livelli[indice].Gruppo || stato.Livelli[indice].Pixel.GetPixel(x, y).Alpha > 0);

      bool NonMascherato(Livello livello) => MascheraLivelli.Attiva(livello) is not MascheraLivello maschera || maschera.Densita < 100 || maschera.Visti.GetPixel(x, y).Red > 0;
   }

   /// <summary>I livelli selezionati tornano con le opzioni di un livello nuovo e senza effetti</summary>
   public static StatoDocumento Cancella(StatoDocumento stato) => Cambia(stato, stato.Selezionati, l => l with
   {
      Metodo = StileCopiato.MetodoIniziale(l), Opacita = 1, Riempimento = 1, Avanzata = FusioneAvanzata.Predefinita, Effetti = EffettiLivello.Nessuno
   });

   /// <summary>Fra i livelli selezionati, o in tutto il documento, c'è un effetto spento</summary>
   public static bool ConSpenti(StatoDocumento stato, bool tutti) => Quali(stato, tutti).Any(i => Modificabile(stato, i) && HaSpenti(stato.Livelli[i].Effetti));

   /// <summary>Toglie gli effetti spenti. Un livello che ha chiuso l'occhio di tutti li perde tutti</summary>
   public static StatoDocumento CancellaSpenti(StatoDocumento stato, bool tutti) => Cambia(stato, Quali(stato, tutti), l => HaSpenti(l.Effetti) ? l with { Effetti = SenzaSpenti(l.Effetti) } : l);

   private static IEnumerable<int> Quali(StatoDocumento stato, bool tutti) => tutti ? Enumerable.Range(0, stato.Livelli.Count) : stato.Selezionati;

   private static bool HaSpenti(EffettiLivello effetti) => !effetti.Vuoto && (!effetti.Visibili || effetti.Elenco.Any(e => !e.Acceso));

   private static EffettiLivello SenzaSpenti(EffettiLivello effetti)
   {
      EffettoLivello[] accesi = effetti.Visibili ? [.. effetti.Elenco.Where(e => e.Acceso)] : [];
      return accesi.Length == 0 ? EffettiLivello.Nessuno : effetti with { Elenco = accesi };
   }

   /// <summary>
   /// Un effetto (o tutti, con <paramref name="posto"/> negativo) può passare da un livello a un altro. Copiandolo il primo non cambia, e può essere bloccato
   /// </summary>
   public static bool Spostabile(StatoDocumento stato, int da, int a, bool copia) =>
      da != a && !stato.Livelli[da].Effetti.Vuoto && Modificabile(stato, a) && (copia || Modificabile(stato, da));

   /// <summary>
   /// Porta un effetto su un altro livello. Tutti insieme prendono il posto dei suoi, con i loro occhi; uno solo si aggiunge, acceso, sopra le copie dello stesso tipo o al posto dell'unica ammessa.
   /// null = il livello ha già tutte le copie che può avere
   /// </summary>
   public static StatoDocumento? Sposta(StatoDocumento stato, int da, int posto, int a, bool copia)
   {
      EffettiLivello effetti = stato.Livelli[da].Effetti;
      if ((posto < 0 ? effetti : stato.Livelli[a].Effetti.ConAggiunto(effetti.Elenco[posto])) is not EffettiLivello arrivo)
      {
         return null;
      }

      StatoDocumento nuovo = StileLivello.ImpostaEffetti(stato, a, arrivo);
      return copia ? nuovo : StileLivello.ImpostaEffetti(nuovo, da, posto < 0 ? EffettiLivello.Nessuno : effetti.Senza(posto));
   }

   /// <summary>Un effetto c'è, e si può nascondere; se sono già nascosti si possono sempre mostrare</summary>
   public static bool Nascondibili(StatoDocumento stato) => stato.EffettiNascosti || stato.Livelli.Any(l => !l.Effetti.Vuoto);

   private static StatoDocumento Cambia(StatoDocumento stato, IEnumerable<int> quali, Func<Livello, Livello> come)
   {
      HashSet<int> posti = [.. quali.Where(i => Modificabile(stato, i))];
      Livello[] nuovi = [.. stato.Livelli.Select((l, i) => posti.Contains(i) ? come(l) : l)];
      return nuovi.SequenceEqual(stato.Livelli) ? stato : stato.ConLivelli(nuovi);
   }
}
