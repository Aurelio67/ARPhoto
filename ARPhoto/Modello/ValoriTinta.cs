namespace ARPhoto.Modello;

/// <summary>I tre valori di una parte di <see cref="TonalitaColori"/></summary>
/// <param name="Tonalita">Di quanti gradi gira la tinta; con Colora è la tinta stessa</param>
/// <param name="Saturazione">Quanto si accende o si spegne il colore, da -100 a 100; con Colora è la saturazione stessa, da 0</param>
/// <param name="Luminosita">Quanto si va verso il bianco o verso il nero, da -100 a 100</param>
public readonly record struct ValoriTinta(int Tonalita, int Saturazione, int Luminosita)
{
   public const int TonalitaMassima = 180, Massimo = 100, Giro = 360;

   public bool Neutri => this == default;

   public ValoriTinta NeiLimiti() => new(Math.Clamp(Tonalita, -TonalitaMassima, TonalitaMassima), Math.Clamp(Saturazione, -Massimo, Massimo), Math.Clamp(Luminosita, -Massimo, Massimo));

   /// <summary>Gli stessi valori con i limiti di Colora</summary>
   public ValoriTinta PerColora() => new(Math.Clamp(Tonalita, 0, Giro), Math.Clamp(Saturazione, 0, Massimo), Math.Clamp(Luminosita, -Massimo, Massimo));
}
