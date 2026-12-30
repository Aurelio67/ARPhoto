namespace ARPhoto.Modello;

/// <summary>I valori di un'esposizione salvati dall'utente con un nome</summary>
public sealed record PredefinitoEsposizione(string Nome, double Esposizione, double Spostamento, double Gamma)
{
   public PredefinitoEsposizione(string nome, EsposizioneLuce valori) : this(nome, valori.Esposizione, valori.Spostamento, valori.Gamma)
   {
   }

   /// <summary>I valori dentro i limiti: il file delle impostazioni si può scrivere a mano</summary>
   public EsposizioneLuce Valori() => new EsposizioneLuce(Esposizione, Spostamento, Gamma).NeiLimiti();
}
