namespace ARPhoto.Modello;

/// <summary>Le curve salvate dall'utente con un nome: tutti i canali, poi rosso, verde e blu</summary>
public sealed record PredefinitoCurve(string Nome, IReadOnlyList<CurvaCanale> Canali)
{
   private const int Quanti = 4;

   /// <summary>Le curve; null se mancano dei canali: il file delle impostazioni si può scrivere a mano</summary>
   public CurveTonali? Valori() => Canali is { Count: Quanti } && Canali.All(c => c is not null) ? CurveTonali.DaCanali(Canali) : null;
}
