using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>Conversioni fra pixel e unità di stampa, a una data risoluzione in pixel per pollice</summary>
public static class Misure
{
   /// <summary>Lato massimo di un documento in pixel</summary>
   public const int LatoMassimo = 30000;

   /// <summary>Memoria massima dei pixel di un documento nuovo (BGRA a 8 bit: 4 byte per pixel)</summary>
   public const long MemoriaMassima = 2L * 1024 * 1024 * 1024;

   /// <summary>Risoluzione minima e massima in pixel per pollice</summary>
   public const double RisoluzioneMinima = 1;

   public const double RisoluzioneMassima = 10000;

   /// <summary>Quanti pollici vale un'unità (null per i pixel, che non dipendono dalla risoluzione)</summary>
   public static double? Pollici(UnitaMisura unita) => unita switch
   {
      UnitaMisura.Pollici => 1,
      UnitaMisura.Centimetri => 1 / 2.54,
      UnitaMisura.Millimetri => 1 / 25.4,
      UnitaMisura.Punti => 1 / 72.0,
      UnitaMisura.Pica => 1 / 6.0,
      _ => null
   };

   /// <summary>Un valore nell'unità, in pixel (non arrotondati)</summary>
   public static double InPixel(double valore, UnitaMisura unita, double ppi) =>
      Pollici(unita) is double pollici ? valore * pollici * ppi : valore;

   /// <summary>Pixel nell'unità</summary>
   public static double DaPixel(double pixel, UnitaMisura unita, double ppi) =>
      Pollici(unita) is double pollici ? pixel / (pollici * ppi) : pixel;

   /// <summary>Un valore da un'unità all'altra (fra pixel e unità di stampa passa dalla risoluzione)</summary>
   public static double Converti(double valore, UnitaMisura da, UnitaMisura a, double ppi) => DaPixel(InPixel(valore, da, ppi), a, ppi);

   /// <summary>Pixel interi di un lato: almeno 1</summary>
   public static int PixelInteri(double valore, UnitaMisura unita, double ppi) =>
      (int)Math.Max(1, Math.Round(InPixel(valore, unita, ppi), MidpointRounding.AwayFromZero));

   /// <summary>Risoluzione scritta nella sua unità, in pixel per pollice</summary>
   public static double InPpi(double valore, UnitaRisoluzione unita) => unita == UnitaRisoluzione.PixelPerCentimetro ? valore * 2.54 : valore;

   public static double DaPpi(double ppi, UnitaRisoluzione unita) => unita == UnitaRisoluzione.PixelPerCentimetro ? ppi / 2.54 : ppi;

   /// <summary>Cifre decimali con cui si mostra un valore nell'unità</summary>
   public static int Decimali(UnitaMisura unita) => unita switch
   {
      UnitaMisura.Pixel => 0,
      UnitaMisura.Millimetri or UnitaMisura.Punti => 1,
      _ => 2
   };

   /// <summary>Byte occupati dai pixel di un livello</summary>
   public static long Memoria(int larghezza, int altezza) => 4L * larghezza * altezza;
}
