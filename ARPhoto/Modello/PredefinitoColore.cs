namespace ARPhoto.Modello;

/// <summary>I valori di Colore e vividezza salvati dall'utente con un nome</summary>
public sealed record PredefinitoColore(string Nome, int Temperatura, int Tinta, int Vividezza, int Saturazione, bool ModoPrecedente)
{
   //Non un altro costruttore: con due il file delle impostazioni non si rileggerebbe
   public static PredefinitoColore Di(string nome, ColoreVividezza v) => new(nome, v.Temperatura, v.Tinta, v.Vividezza, v.Saturazione, v.ModoPrecedente);

   /// <summary>I valori dentro i limiti: il file delle impostazioni si può scrivere a mano</summary>
   public ColoreVividezza Valori() => new ColoreVividezza(Temperatura, Tinta, Vividezza, Saturazione, ModoPrecedente).NeiLimiti();
}
