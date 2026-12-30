namespace ARPhoto.Modello;

/// <summary>I valori di Bilanciamento colore salvati dall'utente con un nome</summary>
public sealed record PredefinitoBilanciamento(string Nome, SpostamentoColori Ombre, SpostamentoColori Mezzitoni, SpostamentoColori Luci, bool MantieniLuminosita)
{
   //Non un altro costruttore: con due il file delle impostazioni non si rileggerebbe
   public static PredefinitoBilanciamento Di(string nome, BilanciamentoColore valori) => new(nome, valori.Ombre, valori.Mezzitoni, valori.Luci, valori.MantieniLuminosita);

   /// <summary>I valori dentro i limiti: il file delle impostazioni si può scrivere a mano</summary>
   public BilanciamentoColore Valori() => new BilanciamentoColore(Ombre, Mezzitoni, Luci, MantieniLuminosita).NeiLimiti();
}
