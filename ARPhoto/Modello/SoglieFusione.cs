namespace ARPhoto.Modello;

/// <summary>
/// Le quattro soglie di una barra di Fondi se, da 0 a 255: sotto <paramref name="NeroDa"/> e sopra <paramref name="BiancoA"/> il livello sparisce,
/// fra <paramref name="NeroA"/> e <paramref name="BiancoDa"/> si vede per intero, e fra le due metà di un cursore diviso passa piano da una cosa all'altra.
/// Se il nero supera il bianco succede il contrario: spariscono i colori in mezzo ai due
/// </summary>
public sealed record SoglieFusione(byte NeroDa, byte NeroA, byte BiancoDa, byte BiancoA)
{
   /// <summary>Si vede sempre tutto</summary>
   public static SoglieFusione Piene { get; } = new(0, 0, 255, 255);

   /// <summary>
   /// Il cursore del nero o del bianco va in un altro posto, intero o diviso nelle sue due metà, che restano in ordine. L'altro cursore non si muove
   /// </summary>
   public SoglieFusione Con(bool nero, int da, int a)
   {
      byte basso = (byte)Math.Clamp(Math.Min(da, a), 0, 255), alto = (byte)Math.Clamp(Math.Max(da, a), 0, 255);
      return nero
         ? this with { NeroDa = basso, NeroA = alto }
         : this with { BiancoDa = basso, BiancoA = alto };
   }
}
