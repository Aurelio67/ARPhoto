using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>
/// Come i livelli selezionati si mescolano con quelli sotto: il metodo di fusione e chi può cambiare metodo, opacità e riempimento.
/// Lo Sfondo è sempre normale e opaco, e un livello bloccato del tutto, da solo o con il suo gruppo, resta com'è; quelli nascosti cambiano come gli altri
/// </summary>
public static class AspettoLivelli
{
   /// <summary>I metodi di un livello, nell'ordine dell'elenco</summary>
   public static IReadOnlyList<MetodoFusione> Metodi { get; } = [.. Enum.GetValues<MetodoFusione>().Where(m => m != MetodoFusione.Attraversa)];

   /// <summary>I metodi di un gruppo: Attraversa, il suo, per primo</summary>
   public static IReadOnlyList<MetodoFusione> MetodiGruppo { get; } = [MetodoFusione.Attraversa, .. Metodi];

   /// <summary>Posti dei livelli selezionati che possono cambiare: tutti tranne lo Sfondo e quelli bloccati del tutto</summary>
   public static IReadOnlyList<int> Modificabili(StatoDocumento stato) =>
      [.. stato.Selezionati.Where(i => !stato.Livelli[i].Sfondo && !BlocchiLivelli.Vale(stato, i, BlocchiLivello.Tutto))];

   public static bool Possibile(StatoDocumento stato) => Modificabili(stato).Count > 0;

   /// <summary>I livelli di cui si mostrano i valori: quelli che possono cambiare o, se sono tutti bloccati, loro</summary>
   public static IReadOnlyList<int> Mostrati(StatoDocumento stato) =>
      Modificabili(stato) is { Count: > 0 } indici ? indici : BlocchiLivelli.Modificabili(stato);

   /// <summary>Il metodo comune ai livelli selezionati; null se è diverso. Senza livelli da mostrare, o con il solo Sfondo, Normale</summary>
   public static MetodoFusione? MetodoComune(StatoDocumento stato)
   {
      MetodoFusione[] metodi = [.. Mostrati(stato).Select(i => stato.Livelli[i].Metodo).Distinct()];
      return metodi.Length switch { 0 => MetodoFusione.Normale, 1 => metodi[0], _ => null };
   }

   /// <summary>Fra i livelli di cui si mostrano i valori c'è un gruppo: si può scegliere anche Attraversa</summary>
   public static bool ConGruppi(StatoDocumento stato) => Mostrati(stato).Any(i => stato.Livelli[i].Gruppo);

   /// <summary>I livelli selezionati prendono il metodo indicato; se l'hanno già lo stato resta lo stesso. Attraversa vale solo per i gruppi: i livelli restano com'erano</summary>
   public static StatoDocumento ImpostaMetodo(StatoDocumento stato, MetodoFusione metodo)
   {
      int[] indici = [.. Modificabili(stato).Where(i => metodo != MetodoFusione.Attraversa || stato.Livelli[i].Gruppo)];
      return indici.All(i => stato.Livelli[i].Metodo == metodo)
         ? stato
         : stato.ConLivelli([.. stato.Livelli.Select((l, i) => indici.Contains(i) ? l with { Metodo = metodo } : l)]);
   }

   /// <summary>Il metodo dopo o prima di quello del più alto dei livelli che possono cambiare, nell'ordine dell'elenco: dall'ultimo si torna al primo, e viceversa</summary>
   public static MetodoFusione MetodoVicino(StatoDocumento stato, bool avanti)
   {
      Livello? livello = Modificabili(stato) is { Count: > 0 } indici ? stato.Livelli[indici[^1]] : null;
      IReadOnlyList<MetodoFusione> metodi = livello?.Gruppo == true ? MetodiGruppo : Metodi;
      int posto = livello is null ? 0 : metodi.TakeWhile(m => m != livello.Metodo).Count();
      return metodi[(posto + (avanti ? 1 : metodi.Count - 1)) % metodi.Count];
   }
}
