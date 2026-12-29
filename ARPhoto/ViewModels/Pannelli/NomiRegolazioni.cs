using ARPhoto.Localizzazione;
using ARPhoto.Modello;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Come si mostrano le regolazioni: l'icona, il nome e i valori</summary>
internal static class NomiRegolazioni
{
   private static readonly Dictionary<string, MaterialIconKind> _icone = new()
   {
      ["luminositaContrasto"] = MaterialIconKind.Brightness6,
      ["livelli"] = MaterialIconKind.ChartHistogram,
      ["curve"] = MaterialIconKind.ChartBellCurveCumulative,
      ["esposizione"] = MaterialIconKind.PlusMinusVariant,
      ["vividezza"] = MaterialIconKind.TriangleDownOutline,
      ["tonalitaSaturazione"] = MaterialIconKind.Palette,
      ["bilanciamentoColore"] = MaterialIconKind.ScaleBalance,
      ["biancoENero"] = MaterialIconKind.InvertColors,
      ["filtroFotografico"] = MaterialIconKind.CameraIris,
      ["miscelatoreCanale"] = MaterialIconKind.CircleMultipleOutline,
      ["ricercaColore"] = MaterialIconKind.GridLarge,
      ["inverti"] = MaterialIconKind.CircleOpacity,
      ["posterizza"] = MaterialIconKind.Stairs,
      ["soglia"] = MaterialIconKind.CircleHalfFull,
      ["mappaSfumatura"] = MaterialIconKind.GradientHorizontal,
      ["coloreSelettivo"] = MaterialIconKind.EyedropperVariant,
      ["light"] = MaterialIconKind.WhiteBalanceSunny,
      ["colorVibrance"] = MaterialIconKind.PaletteOutline,
      ["clarityDehaze"] = MaterialIconKind.WeatherFog,
      ["grain"] = MaterialIconKind.Grain,
      ["openColorIO"] = MaterialIconKind.SwapHorizontalVariant
   };

   /// <summary>L'icona della funzione che aggiunge quella regolazione</summary>
   public static MaterialIconKind Icona(string idFunzione) => _icone.GetValueOrDefault(idFunzione[(idFunzione.LastIndexOf('.') + 1)..], MaterialIconKind.Tune);

   public static MaterialIconKind Icona(RegolazioneLivello regolazione) => regolazione switch
   {
      LuminositaContrasto => _icone["luminositaContrasto"],
      _ => MaterialIconKind.Tune
   };

   public static string Nome(RegolazioneLivello regolazione) => regolazione switch
   {
      LuminositaContrasto => Lingua.Istanza.T("regolazione.luminosita", "Luminosità/contrasto"),
      _ => string.Empty
   };

   /// <summary>Il nome con i valori, per i suggerimenti</summary>
   public static string Descrizione(RegolazioneLivello regolazione) => regolazione switch
   {
      LuminositaContrasto valori => Lingua.Istanza.F("regolazione.luminosita.valori", valori.Luminosita, valori.Contrasto)
         + (valori.ModoPrecedente ? " · " + Lingua.Istanza.T("regolazione.luminosita.precedente.nome", "modo precedente") : string.Empty),
      _ => Nome(regolazione)
   };
}
