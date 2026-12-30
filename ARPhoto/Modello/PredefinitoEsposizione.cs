namespace ARPhoto.Modello;

/// <summary>I valori di un'esposizione salvati dall'utente con un nome</summary>
public sealed record PredefinitoEsposizione(string Nome, double Esposizione, double Spostamento, double Gamma)
{
   //Non un altro costruttore: con due il file delle impostazioni non si rileggerebbe
   public static PredefinitoEsposizione Di(string nome, EsposizioneLuce valori) => new(nome, valori.Esposizione, valori.Spostamento, valori.Gamma);

   /// <summary>I valori dentro i limiti: il file delle impostazioni si può scrivere a mano</summary>
   public EsposizioneLuce Valori() => new EsposizioneLuce(Esposizione, Spostamento, Gamma).NeiLimiti();
}
