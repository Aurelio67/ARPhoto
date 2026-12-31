namespace ARPhoto.Modello;

/// <summary>I valori del Miscelatore canale salvati dall'utente con un nome</summary>
public sealed record PredefinitoMiscela(string Nome, MiscelaCanale Rosso, MiscelaCanale Verde, MiscelaCanale Blu, bool Monocromatico)
{
   //Non un altro costruttore: con due il file delle impostazioni non si rileggerebbe
   public static PredefinitoMiscela Di(string nome, MiscelatoreCanale v) => new(nome, v.Rosso, v.Verde, v.Blu, v.Monocromatico);

   /// <summary>I valori dentro i limiti: il file delle impostazioni si può scrivere a mano</summary>
   public MiscelatoreCanale Valori() => new MiscelatoreCanale(Rosso, Verde, Blu, Monocromatico).NeiLimiti();
}
