using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>
/// Come i livelli selezionati si mescolano con quelli sotto: il metodo di fusione e chi può cambiare metodo, opacità e riempimento.
/// Lo Sfondo è sempre normale e opaco, e un livello bloccato del tutto resta com'è; quelli nascosti cambiano come gli altri
/// </summary>
public static class AspettoLivelli
{
   private static readonly MetodoFusione[] _metodi = Enum.GetValues<MetodoFusione>();

   /// <summary>Posti dei livelli selezionati che possono cambiare: tutti tranne lo Sfondo e quelli bloccati del tutto</summary>
   public static IReadOnlyList<int> Modificabili(StatoDocumento stato) =>
      [.. stato.Selezionati.Where(i => !stato.Livelli[i].Sfondo && !BlocchiLivelli.Vale(stato.Livelli[i], BlocchiLivello.Tutto))];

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

   /// <summary>I livelli selezionati prendono il metodo indicato; se l'hanno già lo stato resta lo stesso</summary>
   public static StatoDocumento ImpostaMetodo(StatoDocumento stato, MetodoFusione metodo)
   {
      IReadOnlyList<int> indici = Modificabili(stato);
      return indici.All(i => stato.Livelli[i].Metodo == metodo)
         ? stato
         : stato.ConLivelli([.. stato.Livelli.Select((l, i) => indici.Contains(i) ? l with { Metodo = metodo } : l)]);
   }

   /// <summary>Il metodo dopo o prima di quello del più alto dei livelli che possono cambiare, nell'ordine dell'elenco: dall'ultimo si torna al primo, e viceversa</summary>
   public static MetodoFusione MetodoVicino(StatoDocumento stato, bool avanti)
   {
      int posto = Modificabili(stato) is { Count: > 0 } indici ? Array.IndexOf(_metodi, stato.Livelli[indici[^1]].Metodo) : 0;
      return _metodi[(posto + (avanti ? 1 : _metodi.Length - 1)) % _metodi.Length];
   }
}
