namespace ARPhoto.Modello;

/// <summary>I valori di Chiarezza e rimozione foschia salvati dall'utente con un nome</summary>
public sealed record PredefinitoChiarezza(string Nome, int Chiarezza, int Foschia)
{
   //Non un altro costruttore: con due il file delle impostazioni non si rileggerebbe
   public static PredefinitoChiarezza Di(string nome, ChiarezzaFoschia v) => new(nome, v.Chiarezza, v.Foschia);

   /// <summary>I valori dentro i limiti: il file delle impostazioni si può scrivere a mano</summary>
   public ChiarezzaFoschia Valori() => new ChiarezzaFoschia(Chiarezza, Foschia).NeiLimiti();
}
