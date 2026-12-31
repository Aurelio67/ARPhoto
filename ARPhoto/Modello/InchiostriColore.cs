namespace ARPhoto.Modello;

/// <summary>Quanto inchiostro si aggiunge o si toglie a un gruppo di colori, in centesimi da −<see cref="Massimo"/> a <see cref="Massimo"/>. Il ciano toglie il rosso, il magenta il verde, il giallo il blu; il nero li toglie tutti e tre</summary>
public readonly record struct InchiostriColore(int Ciano, int Magenta, int Giallo, int Nero)
{
   public const int Massimo = 100;

   public InchiostriColore NeiLimiti() => new(Limita(Ciano), Limita(Magenta), Limita(Giallo), Limita(Nero));

   private static int Limita(int valore) => Math.Clamp(valore, -Massimo, Massimo);

   /// <summary>Quanto si copre un canale (0 rosso, 1 verde, 2 blu) con il suo inchiostro e il nero uno sopra l'altro: da −100, che toglie tutto, a 300</summary>
   internal int Coperto(int canale)
   {
      int colore = canale switch { 0 => Ciano, 1 => Magenta, _ => Giallo };
      return (int)Math.Floor((((100 + colore) * (100 + Nero)) - 10000 + 50) / 100.0);
   }
}
