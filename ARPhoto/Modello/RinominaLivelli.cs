namespace ARPhoto.Modello;

/// <summary>Dare un altro nome a un livello: i pixel restano gli stessi</summary>
public static class RinominaLivelli
{
   /// <summary>Lo Sfondo non si rinomina: per dargli un nome va prima trasformato in un livello</summary>
   public static bool Possibile(StatoDocumento stato, int indice) =>
      indice >= 0 && indice < stato.Livelli.Count && !stato.Livelli[indice].Sfondo;

   /// <summary>Il livello indicato prende il nome scritto; con un nome vuoto o uguale lo stato resta lo stesso (nessuna operazione). Due livelli possono avere lo stesso nome</summary>
   public static StatoDocumento Rinomina(StatoDocumento stato, int indice, string? nome)
   {
      string pulito = Pulisci(nome);
      return !Possibile(stato, indice) || pulito.Length == 0 || pulito == stato.Livelli[indice].Nome
         ? stato
         : stato.ConLivelli([.. stato.Livelli.Select((l, i) => i == indice ? l with { Nome = pulito } : l)]);
   }

   //Un nome incollato può avere a capo e tabulazioni: diventano spazi, quelli ai bordi si tolgono
   private static string Pulisci(string? nome) =>
      string.Concat((nome ?? string.Empty).ReplaceLineEndings(" ").Select(c => char.IsControl(c) ? ' ' : c)).Trim();
}
