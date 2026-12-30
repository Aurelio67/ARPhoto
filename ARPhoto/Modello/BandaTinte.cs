namespace ARPhoto.Modello;

/// <summary>Una delle sei fasce di <see cref="TonalitaColori"/>: quali tinte prende e come le cambia</summary>
/// <param name="Prima">Il colore da cui si è partiti: serve a mostrarlo e a scegliere quello che deve diventare, non cambia il risultato</param>
public sealed record BandaTinte(IntervalloTinte Tinte, ValoriTinta Valori, TintaHsl Prima)
{
   /// <summary>Una fascia intorno a una tinta piena, che non cambia ancora niente</summary>
   public static BandaTinte Intorno(int tinta) => new(IntervalloTinte.Intorno(tinta), default, new(tinta, TintaHsl.Massimo, TintaHsl.Massimo / 2));

   /// <summary>La stessa fascia con altri limiti: il colore da cui parte ne segue il centro</summary>
   public BandaTinte Con(IntervalloTinte tinte) => this with { Tinte = tinte, Prima = tinte == Tinte ? Prima : Prima with { Tinta = (int)tinte.Centro } };

   public BandaTinte NeiLimiti() => new(Tinte.NelGiro(), Valori.NeiLimiti(), Prima.NeiLimiti());
}
