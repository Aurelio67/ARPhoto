using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>I valori di Colore selettivo salvati dall'utente con un nome; dei gruppi ci sono solo quelli cambiati</summary>
public sealed record PredefinitoSelettivo(string Nome, IReadOnlyDictionary<GruppoColori, InchiostriColore> Gruppi, bool Assoluto)
{
   //Non un altro costruttore: con due il file delle impostazioni non si rileggerebbe
   public static PredefinitoSelettivo Di(string nome, ColoreSelettivo v) => new(nome, Enum.GetValues<GruppoColori>().Where(g => v.Di(g) != default).ToDictionary(g => g, v.Di), v.Assoluto);

   /// <summary>I valori dentro i limiti: il file delle impostazioni si può scrivere a mano</summary>
   public ColoreSelettivo Valori() => (Gruppi ?? new Dictionary<GruppoColori, InchiostriColore>()).Aggregate(ColoreSelettivo.Iniziale with { Assoluto = Assoluto }, (v, g) => v.Con(g.Key, g.Value));
}
