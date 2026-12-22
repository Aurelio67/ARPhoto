using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>
/// I blocchi dei livelli selezionati. Lo Sfondo ha i suoi, fissi (trasparenza, posizione, annidamento): non si mettono e non si tolgono.
/// Nome, etichetta, visibilità, ordine, ritaglio e copie restano liberi anche con <see cref="BlocchiLivello.Tutto"/>
/// </summary>
public static class BlocchiLivelli
{
   /// <summary>I singoli blocchi, nell'ordine del pannello</summary>
   public static IReadOnlyList<BlocchiLivello> Tutti { get; } =
      [BlocchiLivello.Trasparenza, BlocchiLivello.Immagine, BlocchiLivello.Posizione, BlocchiLivello.Annidamento, BlocchiLivello.Tutto];

   private const BlocchiLivello DelloSfondo = BlocchiLivello.Trasparenza | BlocchiLivello.Posizione | BlocchiLivello.Annidamento;

   /// <summary>I blocchi scritti nel livello; per lo Sfondo, i suoi</summary>
   public static BlocchiLivello Di(Livello livello) => livello.Sfondo ? DelloSfondo : livello.Blocchi;

   /// <summary>
   /// Il blocco vale per il livello, da solo o perché è compreso in un altro (la trasparenza nell'immagine, tutti in Tutto).
   /// È la domanda da fare prima di dipingere, spostare o annidare
   /// </summary>
   public static bool Vale(Livello livello, BlocchiLivello blocco)
   {
      BlocchiLivello bastano = blocco | BlocchiLivello.Tutto | (blocco == BlocchiLivello.Trasparenza ? BlocchiLivello.Immagine : BlocchiLivello.Nessuno);
      return (Di(livello) & bastano) != 0;
   }

   /// <summary>Posti dei livelli selezionati che si possono bloccare: tutti tranne lo Sfondo</summary>
   public static IReadOnlyList<int> Modificabili(StatoDocumento stato) => [.. stato.Selezionati.Where(i => !stato.Livelli[i].Sfondo)];

   public static bool Possibile(StatoDocumento stato) => stato.Selezionati.Any(i => !stato.Livelli[i].Sfondo);

   /// <summary>Il blocco vale per tutti i livelli selezionati (true), per nessuno (false) o solo per alcuni (null)</summary>
   public static bool? Comune(StatoDocumento stato, BlocchiLivello blocco) => Comune(stato, l => Vale(l, blocco));

   /// <summary>Come <see cref="Comune(StatoDocumento, BlocchiLivello)"/>, ma conta solo il blocco messo apposta, non quello compreso in un altro</summary>
   public static bool? ComuneProprio(StatoDocumento stato, BlocchiLivello blocco) => Comune(stato, l => l.Blocchi.HasFlag(blocco));

   private static bool? Comune(StatoDocumento stato, Func<Livello, bool> ha)
   {
      bool[] valori = [.. Modificabili(stato).Select(i => ha(stato.Livelli[i])).Distinct()];
      return valori.Length switch { 0 => false, 1 => valori[0], _ => null };
   }

   /// <summary>Ai livelli selezionati si mettono e si tolgono i blocchi indicati; gli altri di ognuno restano com'erano</summary>
   public static StatoDocumento Imposta(StatoDocumento stato, BlocchiLivello metti, BlocchiLivello togli) =>
      Con(stato, Modificabili(stato), l => (l.Blocchi & ~togli) | metti);

   /// <summary>Un pulsante: se il blocco vale già per tutti si toglie, altrimenti lo prendono tutti</summary>
   public static StatoDocumento Commuta(StatoDocumento stato, BlocchiLivello blocco) => Comune(stato, blocco) == true
      ? Imposta(stato, BlocchiLivello.Nessuno, blocco)
      : Imposta(stato, blocco, BlocchiLivello.Nessuno);

   /// <summary>
   /// Il tasto /: se i livelli selezionati hanno tutti almeno un blocco si tolgono tutti, e si restituiscono quelli del più alto, da rimettere la prossima volta;
   /// altrimenti si aggiungono i <paramref name="ricordati"/>
   /// </summary>
   public static (StatoDocumento Stato, BlocchiLivello Ricordati) CommutaUltimi(StatoDocumento stato, BlocchiLivello ricordati)
   {
      IReadOnlyList<int> indici = Modificabili(stato);
      return indici.Count == 0 ? (stato, ricordati)
         : indici.All(i => stato.Livelli[i].Blocchi != 0) ? (Con(stato, indici, _ => BlocchiLivello.Nessuno), stato.Livelli[indici[^1]].Blocchi)
         : (Imposta(stato, ricordati, BlocchiLivello.Nessuno), ricordati);
   }

   /// <summary>Toglie tutti i blocchi ai livelli indicati (lucchetto della riga)</summary>
   public static StatoDocumento Sblocca(StatoDocumento stato, IReadOnlyList<int> indici) => Con(stato, indici, _ => BlocchiLivello.Nessuno);

   private static StatoDocumento Con(StatoDocumento stato, IReadOnlyList<int> indici, Func<Livello, BlocchiLivello> blocchi)
   {
      BlocchiLivello[] nuovi = [.. stato.Livelli.Select((l, i) => indici.Contains(i) && !l.Sfondo ? blocchi(l) : l.Blocchi)];
      return stato.Livelli.Select((l, i) => l.Blocchi == nuovi[i]).All(uguale => uguale)
         ? stato
         : stato.ConLivelli([.. stato.Livelli.Select((l, i) => l.Blocchi == nuovi[i] ? l : l with { Blocchi = nuovi[i] })]);
   }
}
