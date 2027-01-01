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
      CurveTonali => _icone["curve"],
      EsposizioneLuce => _icone["esposizione"],
      VividezzaColori => _icone["vividezza"],
      TonalitaColori => _icone["tonalitaSaturazione"],
      BilanciamentoColore => _icone["bilanciamentoColore"],
      BiancoENero => _icone["biancoENero"],
      FiltroFotografico => _icone["filtroFotografico"],
      MiscelatoreCanale => _icone["miscelatoreCanale"],
      RicercaColore => _icone["ricercaColore"],
      InversioneColori => _icone["inverti"],
      PosterizzaColori => _icone["posterizza"],
      SogliaColori => _icone["soglia"],
      MappaSfumatura => _icone["mappaSfumatura"],
      ColoreSelettivo => _icone["coloreSelettivo"],
      LuceImmagine => _icone["light"],
      ColoreVividezza => _icone["colorVibrance"],
      ChiarezzaFoschia => _icone["clarityDehaze"],
      GranaImmagine => _icone["grain"],
      TrasformazioneOcio => _icone["openColorIO"],
      _ => MaterialIconKind.Tune
   };

   public static string Nome(RegolazioneLivello regolazione) => regolazione switch
   {
      LuminositaContrasto => Lingua.Istanza.T("regolazione.luminosita", "Luminosità/contrasto"),
      LivelliTonali => Lingua.Istanza.T("regolazione.livelli", "Livelli"),
      CurveTonali => Lingua.Istanza.T("regolazione.curve", "Curve"),
      EsposizioneLuce => Lingua.Istanza.T("regolazione.esposizione", "Esposizione"),
      VividezzaColori => Lingua.Istanza.T("regolazione.vividezza", "Vividezza"),
      TonalitaColori => Lingua.Istanza.T("regolazione.tonalita", "Tonalità/saturazione"),
      BilanciamentoColore => Lingua.Istanza.T("regolazione.bilanciamento", "Bilanciamento colore"),
      BiancoENero => Lingua.Istanza.T("regolazione.biancoNero", "Bianco e nero"),
      FiltroFotografico => Lingua.Istanza.T("regolazione.filtro", "Filtro fotografico"),
      MiscelatoreCanale => Lingua.Istanza.T("regolazione.miscelatore", "Miscelatore canale"),
      RicercaColore => Lingua.Istanza.T("regolazione.ricerca", "Ricerca colore"),
      InversioneColori => Lingua.Istanza.T("regolazione.inverti", "Inverti"),
      PosterizzaColori => Lingua.Istanza.T("regolazione.posterizza", "Posterizza"),
      SogliaColori => Lingua.Istanza.T("regolazione.soglia", "Soglia"),
      MappaSfumatura => Lingua.Istanza.T("regolazione.mappa", "Mappa sfumatura"),
      ColoreSelettivo => Lingua.Istanza.T("regolazione.selettivo", "Colore selettivo"),
      LuceImmagine => Lingua.Istanza.T("regolazione.luce", "Luce"),
      ColoreVividezza => Lingua.Istanza.T("regolazione.colore", "Colore e vividezza"),
      ChiarezzaFoschia => Lingua.Istanza.T("regolazione.chiarezza", "Chiarezza e rimozione foschia"),
      GranaImmagine => Lingua.Istanza.T("regolazione.grana", "Grana"),
      TrasformazioneOcio => Lingua.Istanza.T("regolazione.ocio", "Trasformazione OpenColorIO"),
      _ => string.Empty
   };

   /// <summary>La regolazione che aggiunge quella funzione, con i valori di partenza; null se non è ancora realizzata</summary>
   public static RegolazioneLivello? Neutra(string idFunzione) => idFunzione switch
   {
      "layer.newAdjustmentLayer.luminositaContrasto" => new LuminositaContrasto(0, 0),
      "layer.newAdjustmentLayer.livelli" => LivelliTonali.Neutri,
      "layer.newAdjustmentLayer.curve" => CurveTonali.Neutre,
      "layer.newAdjustmentLayer.esposizione" => EsposizioneLuce.Neutre,
      "layer.newAdjustmentLayer.vividezza" => VividezzaColori.Neutri,
      "layer.newAdjustmentLayer.tonalitaSaturazione" => TonalitaColori.Neutri,
      "layer.newAdjustmentLayer.bilanciamentoColore" => BilanciamentoColore.Neutri,
      "layer.newAdjustmentLayer.biancoENero" => BiancoENero.Neutri,
      "layer.newAdjustmentLayer.filtroFotografico" => FiltroFotografico.Neutri,
      "layer.newAdjustmentLayer.miscelatoreCanale" => MiscelatoreCanale.Neutri,
      "layer.newAdjustmentLayer.ricercaColore" => RicercaColore.Neutri,
      "layer.newAdjustmentLayer.inverti" => InversioneColori.Tutto,
      "layer.newAdjustmentLayer.posterizza" => PosterizzaColori.Iniziali,
      "layer.newAdjustmentLayer.soglia" => SogliaColori.Iniziale,
      "layer.newAdjustmentLayer.mappaSfumatura" => MappaSfumatura.Iniziale,
      "layer.newAdjustmentLayer.coloreSelettivo" => ColoreSelettivo.Iniziale,
      "layer.newAdjustmentLayer.light" => LuceImmagine.Neutre,
      "layer.newAdjustmentLayer.colorVibrance" => ColoreVividezza.Neutri,
      "layer.newAdjustmentLayer.clarityDehaze" => ChiarezzaFoschia.Neutri,
      "layer.newAdjustmentLayer.grain" => GranaImmagine.Nuova(),
      "layer.newAdjustmentLayer.openColorIO" => TrasformazioneOcio.Nuova(Modello.Ocio.ConfigurazioniIncluse.PerLeNuove),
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
   public static bool Automatico(RegolazioneLivello regolazione, string nome) => regolazione switch
   {
      LivelliTonali => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Livelli {0}", "Levels {0}"),
      CurveTonali => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Curve {0}", "Curves {0}"),
      EsposizioneLuce => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Esposizione {0}", "Exposure {0}"),
      VividezzaColori => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Vividezza {0}", "Vibrance {0}"),
      TonalitaColori => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Tonalità/saturazione {0}", "Hue/Saturation {0}"),
      BilanciamentoColore => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Bilanciamento colore {0}", "Color Balance {0}"),
      BiancoENero => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Bianco e nero {0}", "Black & White {0}"),
      FiltroFotografico => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Filtro fotografico {0}", "Photo Filter {0}"),
      MiscelatoreCanale => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Miscelatore canale {0}", "Channel Mixer {0}"),
      RicercaColore => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Ricerca colore {0}", "Color Lookup {0}"),
      InversioneColori => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Inverti {0}", "Invert {0}"),
      PosterizzaColori => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Posterizza {0}", "Posterize {0}"),
      SogliaColori => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Soglia {0}", "Threshold {0}"),
      MappaSfumatura => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Mappa sfumatura {0}", "Gradient Map {0}"),
      ColoreSelettivo => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Colore selettivo {0}", "Selective Color {0}"),
      LuceImmagine => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Luce {0}", "Light {0}"),
      ColoreVividezza => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Colore e vividezza {0}", "Color and Vibrance {0}"),
      ChiarezzaFoschia => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Chiarezza e rimozione foschia {0}", "Clarity and Dehaze {0}"),
      GranaImmagine => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Grana {0}", "Grain {0}"),
      TrasformazioneOcio => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Trasformazione OpenColorIO {0}", "OpenColorIO Transform {0}"),
      _ => NomiLivelli.Automatico(nome, NomeLivello(regolazione), "Luminosità/contrasto {0}", "Brightness/Contrast {0}")
   };

   /// <summary>Il nome con i valori, per i suggerimenti</summary>
   public static string Descrizione(RegolazioneLivello regolazione) => regolazione switch
   {
      LuminositaContrasto valori => Lingua.Istanza.F("regolazione.luminosita.valori", valori.Luminosita, valori.Contrasto)
         + (valori.ModoPrecedente ? " · " + Lingua.Istanza.T("regolazione.luminosita.precedente.nome", "modo precedente") : string.Empty),
      LivelliTonali { Neutra: true } => Lingua.Istanza.T("regolazione.livelli.neutri", "Livelli: valori di partenza"),
      LivelliTonali livelli => string.Join(" · ", Enum.GetValues<CanaleToni>().Where(c => livelli.Di(c) != ToniCanale.Neutro).Select(c => Valori(c, livelli.Di(c)))),
      CurveTonali { Neutra: true } => Lingua.Istanza.T("regolazione.curve.neutre", "Curve: valori di partenza"),
      CurveTonali curve => string.Join(" · ", Enum.GetValues<CanaleToni>().Where(c => !curve.Di(c).Equals(CurvaCanale.Neutra)).Select(c => Valori(c, curve.Di(c)))),
      EsposizioneLuce luce => Lingua.Istanza.F("regolazione.esposizione.valori", Numero(luce.Esposizione, EsposizioneLuce.DecimaliEsposizione), Numero(luce.Spostamento, EsposizioneLuce.DecimaliSpostamento), Numero(luce.Gamma, 2)),
      VividezzaColori colori => Lingua.Istanza.F("regolazione.vividezza.valori", colori.Vividezza, colori.Saturazione),
      TonalitaColori { Neutra: true } => Lingua.Istanza.T("regolazione.tonalita.neutra", "Tonalità/saturazione: valori di partenza"),
      TonalitaColori { Colora: true } tinta => Valori(Lingua.Istanza.T("regolazione.tonalita.colora.nome", "Colora"), tinta.Unica),
      TonalitaColori tinte => string.Join(" · ", Enum.GetValues<FasciaTinte>().Where(f => !tinte.Valori(f).Neutri).Select(f => Valori(TonalitaRegolazioneViewModel.Nome(f), tinte.Valori(f)))),
      BilanciamentoColore bilanciamento => string.Join(" · ", [.. Enum.GetValues<FasciaToni>().Where(f => !bilanciamento.Di(f).Neutro).Select(f => Valori(f, bilanciamento.Di(f)))
         .DefaultIfEmpty(Lingua.Istanza.T("regolazione.bilanciamento.neutro", "Bilanciamento colore: valori di partenza")),
         .. bilanciamento.MantieniLuminosita ? Array.Empty<string>() : [Lingua.Istanza.T("regolazione.bilanciamento.senzaLuminosita", "senza mantenere la luminosità")]]),
      BiancoENero grigi => Lingua.Istanza.F("regolazione.biancoNero.valori", grigi.Rossi, grigi.Gialli, grigi.Verdi, grigi.Cianici, grigi.Blu, grigi.Magenta)
         + (grigi.ConTinta ? " · " + Lingua.Istanza.F("regolazione.biancoNero.valori.tinta", Math.Round(grigi.Tonalita) % ValoriTinta.Giro, Math.Round(grigi.Saturazione)) : string.Empty),
      FiltroFotografico filtro => Lingua.Istanza.F("regolazione.filtro.valori", FiltroRegolazioneViewModel.Nome(filtro), filtro.Densita)
         + (filtro.MantieniLuminosita ? string.Empty : " · " + Lingua.Istanza.T("regolazione.bilanciamento.senzaLuminosita", "senza mantenere la luminosità")),
      MiscelatoreCanale { Neutra: true } => Lingua.Istanza.T("regolazione.miscelatore.neutro", "Miscelatore canale: valori di partenza"),
      MiscelatoreCanale { Monocromatico: true } grigio => Valori(Lingua.Istanza.T("regolazione.miscelatore.grigio", "Grigio"), grigio.Rosso),
      MiscelatoreCanale miscele => string.Join(" · ", new[] { CanaleToni.Rosso, CanaleToni.Verde, CanaleToni.Blu }.Where(c => miscele.Di(c) != MiscelatoreCanale.Neutri.Di(c)).Select(c => Valori(Canale(c), miscele.Di(c)))),
      RicercaColore { Tabella: null } => Lingua.Istanza.T("regolazione.ricerca.neutra", "Ricerca colore: nessuna tabella"),
      RicercaColore ricerca => string.Join(" · ", new[]
      {
         Lingua.Istanza.F("regolazione.ricerca.valori", RicercaRegolazioneViewModel.NomeDi(ricerca.Tabella)),
         ricerca.Dithering ? null : Lingua.Istanza.T("regolazione.ricerca.valori.senzaDithering", "senza dithering"),
         ricerca.DatiBgr ? Lingua.Istanza.T("regolazione.ricerca.valori.dati", "dati BGR") : null,
         ricerca.TabellaRgb ? Lingua.Istanza.T("regolazione.ricerca.valori.tabella", "tabella RGB") : null
      }.OfType<string>()),
      InversioneColori { Parte: ParteInvertita.Luminosita } => Lingua.Istanza.T("regolazione.inverti.valori.luminosita", "Inverti: solo la luminosità"),
      InversioneColori { Parte: ParteInvertita.Colori } => Lingua.Istanza.T("regolazione.inverti.valori.colori", "Inverti: solo i colori"),
      PosterizzaColori { Morbidezza: 0 } netti => Lingua.Istanza.F("regolazione.posterizza.valori", netti.Gradini),
      PosterizzaColori morbidi => Lingua.Istanza.F("regolazione.posterizza.valori.morbidi", morbidi.Gradini, morbidi.Morbidezza),
      SogliaColori soglia => Lingua.Istanza.F("regolazione.soglia.valori", soglia.Soglia),
      MappaSfumatura mappa => string.Join(" · ", new[]
      {
         Lingua.Istanza.F("regolazione.mappa.valori", VoceSfumatura.NomeDi(mappa.Gradiente)), StileLivelloViewModel.NomiMetodi()[(int)mappa.Metodo],
         mappa.Inverti ? Lingua.Istanza.T("regolazione.mappa.valori.invertita", "invertita") : null, mappa.Dithering ? Lingua.Istanza.T("regolazione.mappa.valori.dithering", "con dithering") : null
      }.OfType<string>()),
      ColoreSelettivo { Neutra: true } => Lingua.Istanza.T("regolazione.selettivo.neutro", "Colore selettivo: valori di partenza"),
      ColoreSelettivo selettivo => string.Join(" · ", [.. Enum.GetValues<GruppoColori>().Where(g => selettivo.Di(g) != default).Select(g => Valori(g, selettivo.Di(g))),
         .. selettivo.Assoluto ? [Lingua.Istanza.T("regolazione.selettivo.valori.assoluto", "metodo assoluto")] : Array.Empty<string>()]),
      LuceImmagine { Neutra: true } => Lingua.Istanza.T("regolazione.luce.neutra", "Luce: valori di partenza"),
      LuceImmagine luce => string.Join(" · ", new[]
      {
         luce.Esposizione == 0 ? null : Lingua.Istanza.F("regolazione.luce.valori.esposizione", Numero(luce.Esposizione, LuceImmagine.DecimaliEsposizione)),
         luce.Contrasto == 0 ? null : Lingua.Istanza.F("regolazione.luce.valori.contrasto", luce.Contrasto),
         luce.Luci == 0 ? null : Lingua.Istanza.F("regolazione.luce.valori.luci", luce.Luci),
         luce.Ombre == 0 ? null : Lingua.Istanza.F("regolazione.luce.valori.ombre", luce.Ombre),
         luce.Bianchi == 0 ? null : Lingua.Istanza.F("regolazione.luce.valori.bianchi", luce.Bianchi),
         luce.Neri == 0 ? null : Lingua.Istanza.F("regolazione.luce.valori.neri", luce.Neri)
      }.OfType<string>()),
      ColoreVividezza { Neutra: true } => Lingua.Istanza.T("regolazione.colore.neutro", "Colore e vividezza: valori di partenza"),
      ColoreVividezza colore => string.Join(" · ", new[]
      {
         colore.Temperatura == 0 ? null : Lingua.Istanza.F("regolazione.colore.valori.temperatura", colore.Temperatura),
         colore.Tinta == 0 ? null : Lingua.Istanza.F("regolazione.colore.valori.tinta", colore.Tinta),
         colore.Vividezza == 0 ? null : Lingua.Istanza.F("regolazione.colore.valori.vividezza", colore.Vividezza),
         colore.Saturazione == 0 ? null : Lingua.Istanza.F("regolazione.colore.valori.saturazione", colore.Saturazione),
         colore.ModoPrecedente ? Lingua.Istanza.T("regolazione.luminosita.precedente.nome", "modo precedente") : null
      }.OfType<string>()),
      ChiarezzaFoschia { Neutra: true } => Lingua.Istanza.T("regolazione.chiarezza.neutra", "Chiarezza e rimozione foschia: valori di partenza"),
      ChiarezzaFoschia chiarezza => string.Join(" · ", new[]
      {
         chiarezza.Chiarezza == 0 ? null : Lingua.Istanza.F("regolazione.chiarezza.valori.chiarezza", chiarezza.Chiarezza),
         chiarezza.Foschia == 0 ? null : Lingua.Istanza.F("regolazione.chiarezza.valori.foschia", chiarezza.Foschia)
      }.OfType<string>()),
      GranaImmagine { Neutra: true } => Lingua.Istanza.T("regolazione.grana.neutra", "Grana: nessuna"),
      GranaImmagine grana => Lingua.Istanza.F("regolazione.grana.valori", grana.Quantita, grana.Dimensione, grana.Ruvidita),
      TrasformazioneOcio { Errore: not null } => Lingua.Istanza.T("regolazione.ocio.inErrore", "Trasformazione OpenColorIO: non si può fare"),
      TrasformazioneOcio { Neutra: true } => Lingua.Istanza.T("regolazione.ocio.neutra", "Trasformazione OpenColorIO: nessuna"),
      TrasformazioneOcio ocio => Valori(ocio),
      _ => Nome(regolazione)
   };

   /// <summary>Il nome dato a un livello nuovo, con il posto per il numero</summary>
   public static string NomeLivello(RegolazioneLivello regolazione) => regolazione switch
   {
      LivelliTonali => Lingua.Istanza.T("regolazione.livelli.nome", "Livelli {0}"),
      CurveTonali => Lingua.Istanza.T("regolazione.curve.nome", "Curve {0}"),
      EsposizioneLuce => Lingua.Istanza.T("regolazione.esposizione.nome", "Esposizione {0}"),
      VividezzaColori => Lingua.Istanza.T("regolazione.vividezza.nome", "Vividezza {0}"),
      TonalitaColori => Lingua.Istanza.T("regolazione.tonalita.nome", "Tonalità/saturazione {0}"),
      BilanciamentoColore => Lingua.Istanza.T("regolazione.bilanciamento.nome", "Bilanciamento colore {0}"),
      BiancoENero => Lingua.Istanza.T("regolazione.biancoNero.nome", "Bianco e nero {0}"),
      FiltroFotografico => Lingua.Istanza.T("regolazione.filtro.nome", "Filtro fotografico {0}"),
      MiscelatoreCanale => Lingua.Istanza.T("regolazione.miscelatore.nome", "Miscelatore canale {0}"),
      RicercaColore => Lingua.Istanza.T("regolazione.ricerca.nome", "Ricerca colore {0}"),
      InversioneColori => Lingua.Istanza.T("regolazione.inverti.nome", "Inverti {0}"),
      PosterizzaColori => Lingua.Istanza.T("regolazione.posterizza.nome", "Posterizza {0}"),
      SogliaColori => Lingua.Istanza.T("regolazione.soglia.nome", "Soglia {0}"),
      MappaSfumatura => Lingua.Istanza.T("regolazione.mappa.nome", "Mappa sfumatura {0}"),
      ColoreSelettivo => Lingua.Istanza.T("regolazione.selettivo.nome", "Colore selettivo {0}"),
      LuceImmagine => Lingua.Istanza.T("regolazione.luce.nome", "Luce {0}"),
      ColoreVividezza => Lingua.Istanza.T("regolazione.colore.nome", "Colore e vividezza {0}"),
      ChiarezzaFoschia => Lingua.Istanza.T("regolazione.chiarezza.nome", "Chiarezza e rimozione foschia {0}"),
      GranaImmagine => Lingua.Istanza.T("regolazione.grana.nome", "Grana {0}"),
      TrasformazioneOcio => Lingua.Istanza.T("regolazione.ocio.nome", "Trasformazione OpenColorIO {0}"),
      _ => Lingua.Istanza.T("regolazione.luminosita.nome", "Luminosità/contrasto {0}")
   };

   /// <summary>La riga della cronologia quando nasce</summary>
   public static string Nuova(RegolazioneLivello regolazione) => regolazione switch
   {
      LivelliTonali => Lingua.Istanza.T("cronologia.nuoviLivelli", "Nuovi livelli"),
      CurveTonali => Lingua.Istanza.T("cronologia.nuoveCurve", "Nuove curve"),
      EsposizioneLuce => Lingua.Istanza.T("cronologia.nuovaEsposizione", "Nuova esposizione"),
      VividezzaColori => Lingua.Istanza.T("cronologia.nuovaVividezza", "Nuova vividezza"),
      TonalitaColori => Lingua.Istanza.T("cronologia.nuovaTonalita", "Nuova tonalità/saturazione"),
      BilanciamentoColore => Lingua.Istanza.T("cronologia.nuovoBilanciamento", "Nuovo bilanciamento colore"),
      BiancoENero => Lingua.Istanza.T("cronologia.nuovoBiancoENero", "Nuovo bianco e nero"),
      FiltroFotografico => Lingua.Istanza.T("cronologia.nuovoFiltroFotografico", "Nuovo filtro fotografico"),
      MiscelatoreCanale => Lingua.Istanza.T("cronologia.nuovoMiscelatore", "Nuovo miscelatore canale"),
      RicercaColore => Lingua.Istanza.T("cronologia.nuovaRicerca", "Nuova ricerca colore"),
      InversioneColori => Lingua.Istanza.T("cronologia.nuovaInversione", "Nuova inversione"),
      PosterizzaColori => Lingua.Istanza.T("cronologia.nuovaPosterizza", "Nuova posterizza"),
      SogliaColori => Lingua.Istanza.T("cronologia.nuovaSoglia", "Nuova soglia"),
      MappaSfumatura => Lingua.Istanza.T("cronologia.nuovaMappa", "Nuova mappa sfumatura"),
      ColoreSelettivo => Lingua.Istanza.T("cronologia.nuovoSelettivo", "Nuovo colore selettivo"),
      LuceImmagine => Lingua.Istanza.T("cronologia.nuovaLuce", "Nuova luce"),
      ColoreVividezza => Lingua.Istanza.T("cronologia.nuovoColoreVividezza", "Nuovo colore e vividezza"),
      ChiarezzaFoschia => Lingua.Istanza.T("cronologia.nuovaChiarezza", "Nuova chiarezza e rimozione foschia"),
      GranaImmagine => Lingua.Istanza.T("cronologia.nuovaGrana", "Nuova grana"),
      TrasformazioneOcio => Lingua.Istanza.T("cronologia.nuovaOcio", "Nuova trasformazione OpenColorIO"),
      _ => Lingua.Istanza.T("cronologia.nuovaLuminosita", "Nuova luminosità/contrasto")
   };

   /// <summary>La riga della cronologia quando cambia</summary>
   public static string Modifica(RegolazioneLivello regolazione) => regolazione switch
   {
      LivelliTonali => Lingua.Istanza.T("cronologia.modificaLivelli", "Modifica livelli"),
      CurveTonali => Lingua.Istanza.T("cronologia.modificaCurve", "Modifica curve"),
      EsposizioneLuce => Lingua.Istanza.T("cronologia.modificaEsposizione", "Modifica esposizione"),
      VividezzaColori => Lingua.Istanza.T("cronologia.modificaVividezza", "Modifica vividezza"),
      TonalitaColori => Lingua.Istanza.T("cronologia.modificaTonalita", "Modifica tonalità/saturazione"),
      BilanciamentoColore => Lingua.Istanza.T("cronologia.modificaBilanciamento", "Modifica bilanciamento colore"),
      BiancoENero => Lingua.Istanza.T("cronologia.modificaBiancoENero", "Modifica bianco e nero"),
      FiltroFotografico => Lingua.Istanza.T("cronologia.modificaFiltroFotografico", "Modifica filtro fotografico"),
      MiscelatoreCanale => Lingua.Istanza.T("cronologia.modificaMiscelatore", "Modifica miscelatore canale"),
      RicercaColore => Lingua.Istanza.T("cronologia.modificaRicerca", "Modifica ricerca colore"),
      InversioneColori => Lingua.Istanza.T("cronologia.modificaInversione", "Modifica inversione"),
      PosterizzaColori => Lingua.Istanza.T("cronologia.modificaPosterizza", "Modifica posterizza"),
      SogliaColori => Lingua.Istanza.T("cronologia.modificaSoglia", "Modifica soglia"),
      MappaSfumatura => Lingua.Istanza.T("cronologia.modificaMappa", "Modifica mappa sfumatura"),
      ColoreSelettivo => Lingua.Istanza.T("cronologia.modificaSelettivo", "Modifica colore selettivo"),
      LuceImmagine => Lingua.Istanza.T("cronologia.modificaLuce", "Modifica luce"),
      ColoreVividezza => Lingua.Istanza.T("cronologia.modificaColoreVividezza", "Modifica colore e vividezza"),
      ChiarezzaFoschia => Lingua.Istanza.T("cronologia.modificaChiarezza", "Modifica chiarezza e rimozione foschia"),
      GranaImmagine => Lingua.Istanza.T("cronologia.modificaGrana", "Modifica grana"),
      TrasformazioneOcio => Lingua.Istanza.T("cronologia.modificaOcio", "Modifica trasformazione OpenColorIO"),
      _ => Lingua.Istanza.T("cronologia.modificaLuminosita", "Modifica luminosità/contrasto")
   };

   /// <summary>Il nome di un canale: RGB sono tutti insieme</summary>
   public static string Canale(CanaleToni canale) => canale switch
   {
      CanaleToni.Rosso => Lingua.Istanza.T("stileLivello.rosso", "Rosso"),
      CanaleToni.Verde => Lingua.Istanza.T("stileLivello.verde", "Verde"),
      CanaleToni.Blu => Lingua.Istanza.T("stileLivello.blu", "Blu"),
      _ => "RGB"
   };

   //"Rossi: tonalità 10, saturazione 20, luminosità 0"
   private static string Valori(string dove, ValoriTinta valori) => Lingua.Istanza.F("regolazione.tonalita.valori", dove, valori.Tonalita, valori.Saturazione, valori.Luminosita);

   //"Rosso: rosso 0%, verde 0%, blu 100%, costante 5%": la costante solo se c'è
   private static string Valori(string dove, MiscelaCanale m) => Lingua.Istanza.F("regolazione.miscelatore.valori", dove, m.Rosso, m.Verde, m.Blu)
      + (m.Costante == 0 ? string.Empty : Lingua.Istanza.F("regolazione.miscelatore.valori.costante", m.Costante));

   //"Ombre: rosso −15, verde 0, blu 15"
   private static string Valori(FasciaToni fascia, SpostamentoColori valori) =>
      Lingua.Istanza.F("regolazione.bilanciamento.valori", BilanciamentoRegolazioneViewModel.Nome(fascia), valori.Rosso, valori.Verde, valori.Blu);

   //"Rossi: ciano −10, magenta 5": gli inchiostri a zero non si dicono
   private static string Valori(GruppoColori gruppo, InchiostriColore i) => Lingua.Istanza.F("regolazione.selettivo.valori", SelettivoRegolazioneViewModel.Nome(gruppo), string.Join(", ", new[]
   {
      ("regolazione.selettivo.valori.ciano", i.Ciano), ("regolazione.selettivo.valori.magenta", i.Magenta), ("regolazione.selettivo.valori.giallo", i.Giallo), ("regolazione.selettivo.valori.nero", i.Nero)
   }.Where(v => v.Item2 != 0).Select(v => Lingua.Istanza.F(v.Item1, v.Item2))));

   //"ACEScct → sRGB", "sRGB - Display, Video, al contrario" o i numeri di una correzione
   private static string Valori(TrasformazioneOcio o)
   {
      string contraria = ", " + Lingua.Istanza.T("regolazione.ocio.valori.contraria", "al contrario");
      return o.Tipo switch
      {
         TipoTrasformazione.Schermo => o.Schermo + ", " + o.Visione + (o.SchermoContrario ? contraria : string.Empty),
         TipoTrasformazione.Nominata => o.Nominata + (o.NominataContraria ? contraria : string.Empty),
         TipoTrasformazione.Cdl => Lingua.Istanza.F("regolazione.ocio.valori.cdl", Tre(o.Cdl.Pendenza), Tre(o.Cdl.Somma), Tre(o.Cdl.Potenza), Numero(o.Cdl.Saturazione, ValoriCdl.Decimali)),
         _ => o.Ingresso + " → " + o.Uscita
      };

      static string Tre(Modello.Ocio.Colore c) => c.R == c.G && c.G == c.B ? Numero(c.R, ValoriCdl.Decimali) : string.Join(" / ", new[] { c.R, c.G, c.B }.Select(v => Numero(v, ValoriCdl.Decimali)));
   }

   private static string Numero(double valore, int decimali) => valore.ToString("F" + decimali, CultureInfo.CurrentCulture);

   //"RGB 0 → 0, 64 → 48, 255 → 255": con tanti punti solo quanti sono
   private static string Valori(CanaleToni canale, CurvaCanale curva)
   {
      const int Leggibili = 5;
      return Canale(canale) + " " + (curva.AMano ? Lingua.Istanza.T("regolazione.curve.aMano", "a mano")
         : curva.Punti.Count > Leggibili ? Lingua.Istanza.F("regolazione.curve.punti", curva.Punti.Count) : string.Join(", ", curva.Punti.Select(p => $"{p.Ingresso} → {p.Uscita}")));
   }

   //"RGB 15–255, gamma 1,20 → 0–255": l'uscita solo se non è quella di partenza
   private static string Valori(CanaleToni canale, ToniCanale toni) => Lingua.Istanza.F("regolazione.livelli.valori", Canale(canale), toni.Nero, toni.Bianco, toni.Gamma.ToString("0.00", CultureInfo.CurrentCulture))
      + (toni is { UscitaNero: 0, UscitaBianco: ToniCanale.Massimo } ? string.Empty : $" → {toni.UscitaNero}–{toni.UscitaBianco}");
}
