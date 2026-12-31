namespace ARPhoto.Modello;

/// <summary>I valori di Grana salvati dall'utente con un nome. Il disegno dei punti non c'è: ogni livello tiene il suo</summary>
public sealed record PredefinitoGrana(string Nome, int Quantita, int Dimensione, int Ruvidita)
{
   //Non un altro costruttore: con due il file delle impostazioni non si rileggerebbe
   public static PredefinitoGrana Di(string nome, GranaImmagine v) => new(nome, v.Quantita, v.Dimensione, v.Ruvidita);

   /// <summary>I valori dentro i limiti: il file delle impostazioni si può scrivere a mano</summary>
   public GranaImmagine Valori() => new GranaImmagine(Quantita, Dimensione, Ruvidita).NeiLimiti();
}
