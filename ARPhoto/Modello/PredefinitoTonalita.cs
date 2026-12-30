namespace ARPhoto.Modello;

/// <summary>I valori di Tonalità/saturazione salvati dall'utente con un nome</summary>
public sealed record PredefinitoTonalita(string Nome, bool Colora, ValoriTinta Unica, ValoriTinta Tutte, IReadOnlyList<BandaTinte> Bande)
{
   public PredefinitoTonalita(string nome, TonalitaColori valori) : this(nome, valori.Colora, valori.Unica, valori.Tutte, valori.Bande)
   {
   }

   /// <summary>I valori dentro i limiti; null se mancano delle fasce: il file delle impostazioni si può scrivere a mano</summary>
   public TonalitaColori? Valori() => Bande is { Count: TonalitaColori.QuanteBande } && Bande.All(b => b is not null)
      ? new TonalitaColori { Colora = Colora, Unica = Unica, Tutte = Tutte, Bande = Bande }.NeiLimiti() : null;
}
