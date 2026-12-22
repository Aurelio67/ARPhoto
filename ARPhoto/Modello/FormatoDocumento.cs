using System.Text.Json.Serialization;
using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>
/// Le impostazioni di un documento nuovo: dimensioni nell'unità scelta, risoluzione, contenuto dello sfondo.
/// È anche quello che si ricorda nelle impostazioni (ultimi formati usati, predefiniti personali).
/// </summary>
public sealed record FormatoDocumento
{
   /// <summary>Nome del predefinito personale (vuoto per gli altri)</summary>
   public string Nome { get; init; } = string.Empty;

   /// <summary>Larghezza nell'unità</summary>
   public double Larghezza { get; init; } = 1920;

   public double Altezza { get; init; } = 1080;

   public UnitaMisura Unita { get; init; } = UnitaMisura.Pixel;

   /// <summary>Pixel per pollice</summary>
   public double Risoluzione { get; init; } = 72;

   public UnitaRisoluzione UnitaRisoluzione { get; init; } = UnitaRisoluzione.PixelPerPollice;

   public ContenutoSfondo Sfondo { get; init; } = ContenutoSfondo.Bianco;

   /// <summary>Colore dello sfondo Personale, in esadecimale (#RRGGBB)</summary>
   public string ColorePersonale { get; init; } = "#FFFFFF";

   [JsonIgnore]
   public int LarghezzaPixel => Misure.PixelInteri(Larghezza, Unita, Risoluzione);

   [JsonIgnore]
   public int AltezzaPixel => Misure.PixelInteri(Altezza, Unita, Risoluzione);

   /// <summary>Stesso documento (dimensioni in pixel, risoluzione, sfondo), anche se scritto in un'altra unità</summary>
   public bool StessoDocumento(FormatoDocumento altro) =>
      LarghezzaPixel == altro.LarghezzaPixel && AltezzaPixel == altro.AltezzaPixel
      && Math.Abs(Risoluzione - altro.Risoluzione) < 0.01 && Sfondo == altro.Sfondo
      && (Sfondo != ContenutoSfondo.Personale || string.Equals(ColorePersonale, altro.ColorePersonale, StringComparison.OrdinalIgnoreCase));
}
