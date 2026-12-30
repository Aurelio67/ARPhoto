using System.Globalization;
using ARPhoto.Catalogo;
using ARPhoto.Enums;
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
      LivelliTonali => _icone["livelli"],
      _ => MaterialIconKind.Tune
   };

   public static string Nome(RegolazioneLivello regolazione) => regolazione switch
   {
      LuminositaContrasto => Lingua.Istanza.T("regolazione.luminosita", "Luminosità/contrasto"),
      LivelliTonali => Lingua.Istanza.T("regolazione.livelli", "Livelli"),
      _ => string.Empty
   };

   /// <summary>La regolazione che aggiunge quella funzione, con i valori di partenza; null se non è ancora realizzata</summary>
   public static RegolazioneLivello? Neutra(string idFunzione) => idFunzione switch
   {
      "layer.newAdjustmentLayer.luminositaContrasto" => new LuminositaContrasto(0, 0),
      "layer.newAdjustmentLayer.livelli" => LivelliTonali.Neutri,
      _ => null
   };

   /// <summary>Sostituisci regolazione, con una voce per ogni tipo: spunta su quello di tutte le regolazioni selezionate, trattino se è solo di alcune. Quelle non ancora realizzate si vedono spente</summary>
   /// <param name="scegli">Riceve l'ID della funzione che aggiunge la regolazione scelta</param>
   public static VoceMenu VoceSostituisci(StatoDocumento? stato, Action<string> scegli)
   {
      Funzione? comando = CatalogoFunzioni.Trova("layer.replaceAdjustment");
      Type[] adesso = stato is null ? [] : [.. RegolazioneLivelli.Sostituibili(stato).Select(i => stato.Livelli[i].Contenuto!.GetType())];
      return new VoceMenu
      {
         Titolo = comando?.Titolo ?? string.Empty,
         Icona = comando?.Icona,
         Attiva = adesso.Length > 0,
         Voci = [.. CatalogoFunzioni.IdRegolazioni.Append(null).Concat(RegolazioniViewModel.Altre).Select(id => id is null ? VoceMenu.Separatore : Una(id))]
      };

      VoceMenu Una(string id)
      {
         RegolazioneLivello? neutra = Neutra(id);
         int uguali = adesso.Count(t => t == neutra?.GetType());
         return new VoceMenu
         {
            Titolo = VoceRegolazione.NomeDi(id),
            Icona = Icona(id),
            Attiva = neutra is not null,
            Suggerimento = neutra is null && CatalogoFunzioni.Trova(id) is Funzione f ? Lingua.Istanza.F("menu.suggerimentoFase", f.FaseRoadmap.TitoloCompleto) : null,
            Comando = new RelayCommand(() => scegli(id)),
            Spuntata = uguali > 0 && uguali == adesso.Length,
            Parziale = uguali > 0 && uguali < adesso.Length
         };
      }
   }

   /// <summary>Il nome è quello dato da ARPhoto a quella regolazione, nella lingua di adesso, in italiano o in inglese</summary>
   public static bool Automatico(RegolazioneLivello regolazione, string nome) => regolazione is LivelliTonali
      ? NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Livelli {0}", "Levels {0}")
      : NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Luminosità/contrasto {0}", "Brightness/Contrast {0}");

   /// <summary>Il nome con i valori, per i suggerimenti</summary>
   public static string Descrizione(RegolazioneLivello regolazione) => regolazione switch
   {
      LuminositaContrasto valori => Lingua.Istanza.F("regolazione.luminosita.valori", valori.Luminosita, valori.Contrasto)
         + (valori.ModoPrecedente ? " · " + Lingua.Istanza.T("regolazione.luminosita.precedente.nome", "modo precedente") : string.Empty),
      LivelliTonali { Neutra: true } => Lingua.Istanza.T("regolazione.livelli.neutri", "Livelli: valori di partenza"),
      LivelliTonali livelli => string.Join(" · ", Enum.GetValues<CanaleToni>().Where(c => livelli.Di(c) != ToniCanale.Neutro).Select(c => Valori(c, livelli.Di(c)))),
      _ => Nome(regolazione)
   };

   /// <summary>Il nome dato a un livello nuovo, con il posto per il numero</summary>
   public static string NomeLivello(RegolazioneLivello regolazione) => regolazione is LivelliTonali
      ? Lingua.Istanza.T("regolazione.livelli.nome", "Livelli {0}") : Lingua.Istanza.T("regolazione.luminosita.nome", "Luminosità/contrasto {0}");

   /// <summary>La riga della cronologia quando nasce</summary>
   public static string Nuova(RegolazioneLivello regolazione) => regolazione is LivelliTonali
      ? Lingua.Istanza.T("cronologia.nuoviLivelli", "Nuovi livelli") : Lingua.Istanza.T("cronologia.nuovaLuminosita", "Nuova luminosità/contrasto");

   /// <summary>La riga della cronologia quando cambia</summary>
   public static string Modifica(RegolazioneLivello regolazione) => regolazione is LivelliTonali
      ? Lingua.Istanza.T("cronologia.modificaLivelli", "Modifica livelli") : Lingua.Istanza.T("cronologia.modificaLuminosita", "Modifica luminosità/contrasto");

   /// <summary>Il nome di un canale: RGB sono tutti insieme</summary>
   public static string Canale(CanaleToni canale) => canale switch
   {
      CanaleToni.Rosso => Lingua.Istanza.T("stileLivello.rosso", "Rosso"),
      CanaleToni.Verde => Lingua.Istanza.T("stileLivello.verde", "Verde"),
      CanaleToni.Blu => Lingua.Istanza.T("stileLivello.blu", "Blu"),
      _ => "RGB"
   };

   //"RGB 15–255, gamma 1,20 → 0–255": l'uscita solo se non è quella di partenza
   private static string Valori(CanaleToni canale, ToniCanale toni) => Lingua.Istanza.F("regolazione.livelli.valori", Canale(canale), toni.Nero, toni.Bianco, toni.Gamma.ToString("0.00", CultureInfo.CurrentCulture))
      + (toni is { UscitaNero: 0, UscitaBianco: ToniCanale.Massimo } ? string.Empty : $" → {toni.UscitaNero}–{toni.UscitaBianco}");
}
