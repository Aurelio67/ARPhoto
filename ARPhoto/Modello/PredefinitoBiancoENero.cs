namespace ARPhoto.Modello;

/// <summary>I valori di Bianco e nero salvati dall'utente con un nome, tinta compresa</summary>
public sealed record PredefinitoBiancoENero(string Nome, int Rossi, int Gialli, int Verdi, int Cianici, int Blu, int Magenta, bool ConTinta, double Tonalita, double Saturazione, double Luminosita)
{
   //Non un altro costruttore: con due il file delle impostazioni non si rileggerebbe
   public static PredefinitoBiancoENero Di(string nome, BiancoENero v) => new(nome, v.Rossi, v.Gialli, v.Verdi, v.Cianici, v.Blu, v.Magenta, v.ConTinta, v.Tonalita, v.Saturazione, v.Luminosita);

   /// <summary>I valori dentro i limiti: il file delle impostazioni si può scrivere a mano</summary>
   public BiancoENero Valori() => new BiancoENero(Rossi, Gialli, Verdi, Cianici, Blu, Magenta) { ConTinta = ConTinta, Tonalita = Tonalita, Saturazione = Saturazione, Luminosita = Luminosita }.NeiLimiti();
}
