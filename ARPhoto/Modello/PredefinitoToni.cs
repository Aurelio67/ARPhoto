namespace ARPhoto.Modello;

/// <summary>I valori dei livelli tonali salvati dall'utente con un nome: tutti i canali, poi rosso, verde e blu</summary>
public sealed record PredefinitoToni(string Nome, IReadOnlyList<ToniCanale> Canali)
{
   private const int Quanti = 4;

   //Non un altro costruttore: con due il file delle impostazioni non si rileggerebbe
   public static PredefinitoToni Di(string nome, LivelliTonali valori) => new(nome, valori.Canali);

   /// <summary>I valori dentro i limiti; null se mancano dei canali: il file delle impostazioni si può scrivere a mano</summary>
   public LivelliTonali? Valori() => Canali is { Count: Quanti } && Canali.All(c => c is not null) ? LivelliTonali.DaCanali([.. Canali.Select(c => c.NeiLimiti())]) : null;
}
