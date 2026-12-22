using System.Globalization;
using Avalonia.Media;
using Avalonia.Threading;
using ARPhoto.Catalogo;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;

namespace ARPhoto.ViewModels;

/// <summary>Una voce di un elenco a discesa della finestra Nuovo: quelle non ancora realizzate si vedono spente, con la fase in cui arrivano</summary>
public sealed class OpzioneElenco(string testo, string? idFunzione = null)
{
   public string Testo { get; } = testo;

   /// <summary>Si può scegliere (le voci con una funzione del catalogo arrivano con la sua fase)</summary>
   public bool Disponibile { get; } = idFunzione is null;

   /// <summary>"Non ancora realizzata: arriva con la fase N"</summary>
   public string? Suggerimento { get; } = NonRealizzata(idFunzione);

   public override string ToString() => Testo;

   /// <summary>Il testo dell'avviso per una funzione del catalogo non ancora realizzata (null se non ce n'è bisogno)</summary>
   public static string? NonRealizzata(string? idFunzione) =>
      idFunzione is not null && CatalogoFunzioni.Trova(idFunzione) is Funzione funzione && funzione.Stato != StatoFunzione.Completata
         ? Lingua.Istanza.F("avviso.daRealizzare", funzione.FaseRoadmap.TitoloCompleto)
         : null;
}

/// <summary>
/// Finestra File › Nuovo. A sinistra: Avvio rapido, i propri predefiniti (recenti, personali, preferiti, documenti aperti)
/// e i formati documento per categoria. Al centro: nell'avvio rapido si parte da un'immagine (trascinata o scelta) o dai recenti;
/// nelle categorie le schede con la ricerca. A destra le impostazioni del documento (nome, unità, misure con le proporzioni vincolate,
/// orientamento, risoluzione, metodo colore, contenuto dello sfondo, opzioni avanzate) e il riepilogo di quello che ne viene.
/// </summary>
public sealed partial class NuovoDocumentoViewModel : ObservableObject
{
   /// <summary>Quanti formati recenti si ricordano</summary>
   public const int MassimoRecenti = 14;

   private static readonly UnitaMisura[] Unita_ = Enum.GetValues<UnitaMisura>();

   //Voci del contenuto dello sfondo, nell'ordine dell'elenco: null è il colore di sfondo, che arriva con i colori
   private static readonly ContenutoSfondo?[] Sfondi = [ContenutoSfondo.Bianco, ContenutoSfondo.Nero, null, ContenutoSfondo.Trasparente, ContenutoSfondo.Personale];

   private readonly CategoriaPredefiniti _avvio;
   private readonly CategoriaPredefiniti _recenti;
   private readonly CategoriaPredefiniti _personali;
   private readonly CategoriaPredefiniti _preferiti;

   //Mentre si scrivono più valori insieme (predefinito, cambio di unità, scambio dei lati) gli avvisi dei singoli campi si ignorano
   private bool _aggiornando;

   //Altezza / larghezza quando si sono vincolate le proporzioni
   private double _rapporto = 1;

   //Predefinito personale da rinominare (null: il riquadro del nome salva un predefinito nuovo)
   private PredefinitoDocumento? _daRinominare;

   public NuovoDocumentoViewModel(FormatoDocumento iniziale, string nomeProposto, IEnumerable<FormatoDocumento> recenti,
      IEnumerable<FormatoDocumento> personali, IEnumerable<FormatoDocumento> preferiti, IEnumerable<(string Nome, FormatoDocumento Formato)> aperti)
   {
      Nome = nomeProposto;
      NomeProposto = nomeProposto;
      Unita = [.. Unita_.Select(NomeUnita)];
      UnitaRisoluzioni = [Lingua.Istanza.T("nuovo.ppi", "Pixel/pollice"), Lingua.Istanza.T("nuovo.ppcm", "Pixel/centimetro")];
      ContenutiSfondo =
      [
         new(PredefinitoDocumento.NomeSfondo(ContenutoSfondo.Bianco)),
         new(PredefinitoDocumento.NomeSfondo(ContenutoSfondo.Nero)),
         new(Lingua.Istanza.T("nuovo.sfondo.coloreSfondo", "Colore di sfondo"), "edit.fillBackground"),
         new(PredefinitoDocumento.NomeSfondo(ContenutoSfondo.Trasparente)),
         new(PredefinitoDocumento.NomeSfondo(ContenutoSfondo.Personale))
      ];
      MetodiColore =
      [
         new(Lingua.Istanza.T("nuovo.metodo.bitmap", "Bitmap"), "image.mode.bitmap"),
         new(Lingua.Istanza.T("nuovo.metodo.grigi", "Scala di grigio"), "image.mode.scalaDiGrigi"),
         new(Lingua.Istanza.T("nuovo.metodo.rgb", "Colore RGB")),
         new(Lingua.Istanza.T("nuovo.metodo.cmyk", "Colore CMYK"), "image.mode.coloreCmyk"),
         new(Lingua.Istanza.T("nuovo.metodo.lab", "Colore Lab"), "image.mode.coloreLab")
      ];
      ProfonditaColore =
      [
         new(Lingua.Istanza.T("nuovo.bit.8", "8 bit")),
         new(Lingua.Istanza.T("nuovo.bit.16", "16 bit"), "image.mode.16BitCanale"),
         new(Lingua.Istanza.T("nuovo.bit.32", "32 bit"), "image.mode.32BitCanale")
      ];
      ProfiliColore =
      [
         new(Lingua.Istanza.T("nuovo.profilo.nessuno", "Non gestire il colore")),
         new("sRGB IEC61966-2.1", "edit.assignProfile"),
         new("Display P3", "edit.assignProfile")
      ];
      ProporzioniPixel =
      [
         new(Lingua.Istanza.T("nuovo.pixel.quadrati", "Pixel quadrati")),
         new(Lingua.Istanza.F("nuovo.pixel.ntsc", "0,91"), "view.pixelAspectRatioCorrection"),
         new(Lingua.Istanza.F("nuovo.pixel.pal", "1,09"), "view.pixelAspectRatioCorrection"),
         new(Lingua.Istanza.F("nuovo.pixel.ntscPanoramico", "1,21"), "view.pixelAspectRatioCorrection"),
         new(Lingua.Istanza.F("nuovo.pixel.hdv", "1,33"), "view.pixelAspectRatioCorrection"),
         new(Lingua.Istanza.F("nuovo.pixel.palPanoramico", "1,46"), "view.pixelAspectRatioCorrection"),
         new(Lingua.Istanza.F("nuovo.pixel.hd1080", "1,5"), "view.pixelAspectRatioCorrection"),
         new(Lingua.Istanza.F("nuovo.pixel.anamorfico", "2"), "view.pixelAspectRatioCorrection")
      ];
      SuggerimentoTavole = OpzioneElenco.NonRealizzata("layer.new.artboard");

      _avvio = new CategoriaPredefiniti("avvio", "Avvio rapido", MaterialIconKind.RocketLaunchOutline, [], rientro: false);
      _recenti = new CategoriaPredefiniti("recenti", "Recenti", MaterialIconKind.History,
         recenti.Select(f => PredefinitoDocumento.Da(f, TipoPredefinito.Recente)));
      _personali = new CategoriaPredefiniti("personali", "Personali", MaterialIconKind.BookmarkOutline,
         personali.Select(f => PredefinitoDocumento.Da(f, TipoPredefinito.Personale)));
      _preferiti = new CategoriaPredefiniti("preferiti", "Preferiti", MaterialIconKind.StarOutline,
         preferiti.Select(f => PredefinitoDocumento.Da(f, TipoPredefinito.Preferito)));
      List<PredefinitoDocumento> documentiAperti = [.. aperti.Select(a => PredefinitoDocumento.Da(a.Formato, TipoPredefinito.Aperto, a.Nome))];

      List<CategoriaPredefiniti> categorie = [_avvio, new("tuoi", "I tuoi predefiniti"), _recenti, _personali, _preferiti];

      //Le misure dei documenti aperti, per farne uno uguale
      if (documentiAperti.Count > 0)
      {
         categorie.Add(new CategoriaPredefiniti("aperti", "Documenti aperti", MaterialIconKind.FileMultipleOutline, documentiAperti));
      }

      categorie.AddRange(
      [
         new("formati", "Formati documento"),
         new("tutti", "Tutti i formati", MaterialIconKind.ViewGridOutline, PredefinitiDocumento.TuttiIFormati),
         new("stampa", "Stampa", MaterialIconKind.Printer, PredefinitiDocumento.Stampa),
         new("social", "Social", MaterialIconKind.ShareVariantOutline, PredefinitiDocumento.Social),
         new("web", "Web e dispositivi", MaterialIconKind.Monitor, PredefinitiDocumento.Web),
         new("arte", "Arte digitale", MaterialIconKind.Palette, PredefinitiDocumento.ArteDigitale),
         new("video", "Video", MaterialIconKind.VideoOutline, PredefinitiDocumento.Video)
      ]);
      Categorie = categorie;
      AggiornaStelle();

      Applica(iniziale);
      CategoriaScelta = _avvio;
      PredefinitoScelto = VociMostrate.FirstOrDefault(v => v.Formato.StessoDocumento(Formato));
   }

   /// <summary>Si è scelto Personale come sfondo, o si è cliccato il campione: la finestra mostra la scelta del colore</summary>
   public event Func<Color, Task<Color?>>? RichiestaColore;

   /// <summary>La finestra si chiude: con il formato da creare, o null se si chiude senza crearlo</summary>
   public event Action<FormatoDocumento?>? Chiusura;

   /// <summary>Mostra la scelta dei file da aprire (Parti da un'immagine); la imposta chi apre la finestra</summary>
   public Func<Task<IReadOnlyList<string>>>? ScegliImmagini { get; set; }

   /// <summary>File da aprire alla chiusura (trascinati o scelti in Parti da un'immagine)</summary>
   public IReadOnlyList<string> ImmaginiDaAprire { get; private set; } = [];

   #region Elenco dei formati pronti

   public IReadOnlyList<CategoriaPredefiniti> Categorie { get; }

   /// <summary>I formati recenti rimasti (si possono togliere dall'elenco), da ricordare dopo la chiusura</summary>
   public IReadOnlyList<FormatoDocumento> Recenti => [.. _recenti.Voci.Select(v => v.Formato)];

   /// <summary>I predefiniti personali (salvati, rinominati o eliminati qui), da ricordare dopo la chiusura</summary>
   public IReadOnlyList<FormatoDocumento> Personali => [.. _personali.Voci.Select(v => v.Formato)];

   /// <summary>I formati segnati con la stella, da ricordare dopo la chiusura</summary>
   public IReadOnlyList<FormatoDocumento> Preferiti => [.. _preferiti.Voci.Select(v => v.Formato)];

   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(VociMostrate), nameof(TitoloElenco), nameof(ElencoVuoto), nameof(TestoElencoVuoto), nameof(InAvvio),
      nameof(InCategoria), nameof(TestoCerca), nameof(TitoloAvvio), nameof(MostraTutto))]
   public partial CategoriaPredefiniti? CategoriaScelta { get; set; }

   /// <summary>Avvio rapido: si parte da un'immagine o dai recenti</summary>
   public bool InAvvio => CategoriaScelta == _avvio;

   public bool InCategoria => !InAvvio;

   /// <summary>Testo da cercare fra i formati della categoria (nome o misure)</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(VociMostrate), nameof(TitoloElenco), nameof(ElencoVuoto), nameof(TestoElencoVuoto), nameof(InRicerca))]
   public partial string Ricerca { get; set; } = string.Empty;

   public bool InRicerca => !string.IsNullOrWhiteSpace(Ricerca) && InCategoria;

   /// <summary>"Cerca in Stampa"</summary>
   public string TestoCerca => Lingua.Istanza.F("nuovo.cercaIn", CategoriaScelta?.Nome ?? string.Empty);

   /// <summary>Le schede al centro: i recenti (o i più usati) nell'avvio rapido, quelle della categoria, o i risultati della ricerca</summary>
   public IReadOnlyList<PredefinitoDocumento> VociMostrate
   {
      get
      {
         if (InAvvio)
         {
            return _recenti.Voci.Count > 0 ? _recenti.Voci : PredefinitiDocumento.Rapidi;
         }

         IReadOnlyList<PredefinitoDocumento> voci = CategoriaScelta?.Voci ?? (IReadOnlyList<PredefinitoDocumento>)[];
         return InRicerca
            ? [.. voci.Where(v => v.Corrisponde(Ricerca.Trim())).DistinctBy(v => (v.Nome, v.Larghezza, v.Altezza, v.Risoluzione, v.Formato.Sfondo))]
            : voci;
      }
   }

   public string TitoloElenco => CategoriaScelta?.Nome ?? string.Empty;

   /// <summary>Sopra le schede dell'avvio rapido: Recenti, o Più usati quando non se n'è ancora creato nessuno</summary>
   public string TitoloAvvio => _recenti.Voci.Count > 0
      ? Lingua.Istanza.T("nuovo.categoria.recenti", "Recenti")
      : Lingua.Istanza.T("nuovo.categoria.rapidi", "Più usati");

   /// <summary>"Mostra tutto ›" accanto ai recenti dell'avvio rapido</summary>
   public bool MostraTutto => InAvvio && _recenti.Voci.Count > 0;

   public bool ElencoVuoto => VociMostrate.Count == 0;

   public string TestoElencoVuoto => InRicerca
      ? Lingua.Istanza.T("nuovo.nessunRisultato", "Nessun formato corrisponde alla ricerca.")
      : CategoriaScelta == _personali
         ? Lingua.Istanza.T("nuovo.nessunPersonale", "Nessun predefinito salvato: imposta il documento a destra e salvalo con il pulsante in basso.")
         : CategoriaScelta == _preferiti
            ? Lingua.Istanza.T("nuovo.nessunPreferito", "Nessun preferito: passa sopra una scheda e clicca la stella.")
            : Lingua.Istanza.T("nuovo.nessunRecente", "Qui compariranno i formati dei documenti che crei.");

   /// <summary>Scheda scelta: le sue impostazioni passano a destra</summary>
   [ObservableProperty]
   public partial PredefinitoDocumento? PredefinitoScelto { get; set; }

   partial void OnPredefinitoSceltoChanged(PredefinitoDocumento? value)
   {
      if (value is not null && !_aggiornando)
      {
         Applica(value.Formato);
      }
   }

   partial void OnCategoriaSceltaChanging(CategoriaPredefiniti? oldValue, CategoriaPredefiniti? newValue)
   {
      Ricerca = string.Empty;
   }

   //Le intestazioni non si scelgono (con le frecce della tastiera ci si arriva): si passa alla voce vicina, nel verso in cui si andava
   partial void OnCategoriaSceltaChanged(CategoriaPredefiniti? oldValue, CategoriaPredefiniti? newValue)
   {
      if (newValue is not { Intestazione: true })
      {
         return;
      }

      List<CategoriaPredefiniti> elenco = [.. Categorie];
      int indice = elenco.IndexOf(newValue);
      bool versoSu = oldValue is not null && elenco.IndexOf(oldValue) > indice;
      CategoriaPredefiniti? vicina = versoSu
         ? elenco.Take(indice).LastOrDefault(c => c.Selezionabile)
         : elenco.Skip(indice + 1).FirstOrDefault(c => c.Selezionabile);
      Dispatcher.UIThread.Post(() => CategoriaScelta = vicina ?? oldValue);
   }

   /// <summary>"Mostra tutto ›": dall'avvio rapido a tutti i recenti</summary>
   [RelayCommand]
   private void MostraRecenti() => CategoriaScelta = _recenti;

   [RelayCommand]
   private void RimuoviPredefinito(PredefinitoDocumento? voce)
   {
      if (voce is null)
      {
         return;
      }

      _ = _recenti.Voci.Remove(voce) || _personali.Voci.Remove(voce);
      Aggiorna(nameof(VociMostrate), nameof(ElencoVuoto), nameof(TestoElencoVuoto), nameof(TitoloAvvio), nameof(MostraTutto));
   }

   /// <summary>La stella della scheda: il formato entra (o esce) dai Preferiti, con il nome della scheda</summary>
   [RelayCommand]
   private void CambiaPreferito(PredefinitoDocumento? voce)
   {
      if (voce is null)
      {
         return;
      }

      List<PredefinitoDocumento> uguali = [.. _preferiti.Voci.Where(p => voce.Uguale(p.Formato))];
      if (uguali.Count > 0 || voce.Tipo == TipoPredefinito.Preferito)
      {
         foreach (PredefinitoDocumento preferito in uguali.Append(voce).Distinct())
         {
            _ = _preferiti.Voci.Remove(preferito);
         }
      }
      else
      {
         _preferiti.Voci.Add(PredefinitoDocumento.Da(voce.Formato with { Nome = voce.Nome }, TipoPredefinito.Preferito));
      }

      AggiornaStelle();
      Aggiorna(nameof(VociMostrate), nameof(ElencoVuoto), nameof(TestoElencoVuoto));
   }

   //Le stelle accese sulle schede che sono fra i Preferiti
   private void AggiornaStelle()
   {
      foreach (PredefinitoDocumento voce in Categorie.SelectMany(c => c.Voci).Concat(PredefinitiDocumento.Rapidi))
      {
         voce.Preferito = voce.Tipo == TipoPredefinito.Preferito || _preferiti.Voci.Any(p => voce.Uguale(p.Formato));
      }
   }

   #endregion

   #region Riquadro del nome (salva o rinomina un predefinito)

   /// <summary>Il riquadro del nome è aperto sopra la finestra</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(RiquadroChiuso))]
   public partial bool RiquadroNomeAperto { get; set; }

   public bool RiquadroChiuso => !RiquadroNomeAperto;

   /// <summary>"Salva predefinito documento" o "Rinomina predefinito"</summary>
   [ObservableProperty]
   public partial string TitoloRiquadroNome { get; set; } = string.Empty;

   /// <summary>Nome del predefinito da salvare o rinominare</summary>
   [ObservableProperty]
   [NotifyCanExecuteChangedFor(nameof(ConfermaNomeCommand))]
   public partial string NomePredefinito { get; set; } = string.Empty;

   /// <summary>Pulsante in basso: salva le impostazioni come predefinito personale ("Personale 1", "Personale 2"...)</summary>
   [RelayCommand(CanExecute = nameof(PuoCreare))]
   private void SalvaPredefinito()
   {
      int numero = 1;
      while (_personali.Voci.Any(v => string.Equals(v.Nome, Lingua.Istanza.F("nuovo.nomePersonale", numero), StringComparison.CurrentCultureIgnoreCase)))
      {
         numero++;
      }

      _daRinominare = null;
      TitoloRiquadroNome = Lingua.Istanza.T("nuovo.salvaPredefinito", "Salva predefinito documento");
      NomePredefinito = Lingua.Istanza.F("nuovo.nomePersonale", numero);
      RiquadroNomeAperto = true;
   }

   /// <summary>Menu "…" della scheda: Rinomina</summary>
   [RelayCommand]
   private void RinominaPredefinito(PredefinitoDocumento? voce)
   {
      if (voce is not { Rinominabile: true })
      {
         return;
      }

      _daRinominare = voce;
      TitoloRiquadroNome = Lingua.Istanza.T("nuovo.rinominaPredefinito", "Rinomina predefinito");
      NomePredefinito = voce.Nome;
      RiquadroNomeAperto = true;
   }

   private bool PuoConfermareNome => !string.IsNullOrWhiteSpace(NomePredefinito);

   /// <summary>Salva del riquadro: un predefinito nuovo (lo stesso nome lo sostituisce) o il nome nuovo di quello da rinominare</summary>
   [RelayCommand(CanExecute = nameof(PuoConfermareNome))]
   private void ConfermaNome()
   {
      string nome = NomePredefinito.Trim();
      FormatoDocumento formato = _daRinominare?.Formato ?? Formato;
      PredefinitoDocumento voce = PredefinitoDocumento.Da(formato with { Nome = nome }, TipoPredefinito.Personale);
      int indice = _daRinominare is not null
         ? _personali.Voci.IndexOf(_daRinominare)
         : _personali.Voci.ToList().FindIndex(v => string.Equals(v.Formato.Nome, nome, StringComparison.CurrentCultureIgnoreCase));
      if (indice >= 0)
      {
         _personali.Voci[indice] = voce;
      }
      else
      {
         _personali.Voci.Add(voce);
      }

      RiquadroNomeAperto = false;
      _daRinominare = null;
      _aggiornando = true;
      CategoriaScelta = _personali;
      PredefinitoScelto = voce;
      _aggiornando = false;
      AggiornaStelle();
      Aggiorna(nameof(VociMostrate), nameof(ElencoVuoto), nameof(TestoElencoVuoto));
   }

   /// <summary>Annulla del riquadro (anche Esc)</summary>
   [RelayCommand]
   private void AnnullaNome()
   {
      RiquadroNomeAperto = false;
      _daRinominare = null;
   }

   #endregion

   #region Parti da un'immagine

   /// <summary>Clic sulla zona Parti da un'immagine: si scelgono i file, che si aprono alla chiusura della finestra</summary>
   [RelayCommand]
   private async Task ScegliImmagine()
   {
      if (ScegliImmagini is not null)
      {
         ApriImmagini(await ScegliImmagini());
      }
   }

   /// <summary>File trascinati sulla zona (o scelti): la finestra si chiude e si aprono</summary>
   public void ApriImmagini(IReadOnlyList<string> percorsi)
   {
      if (percorsi.Count == 0)
      {
         return;
      }

      ImmaginiDaAprire = percorsi;
      Chiusura?.Invoke(null);
   }

   #endregion

   #region Impostazioni del documento

   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(PuoCreare), nameof(Errore))]
   [NotifyCanExecuteChangedFor(nameof(CreaCommand))]
   public partial string Nome { get; set; }

   /// <summary>Il "Senza titolo" proposto: se il nome resta questo, il numero va avanti</summary>
   public string NomeProposto { get; }

   public IReadOnlyList<string> Unita { get; }

   public IReadOnlyList<string> UnitaRisoluzioni { get; }

   public IReadOnlyList<OpzioneElenco> ContenutiSfondo { get; }

   /// <summary>Metodo colore: per ora solo Colore RGB, gli altri arrivano con la loro fase</summary>
   public IReadOnlyList<OpzioneElenco> MetodiColore { get; }

   public int IndiceMetodoColore { get; set; } = 2;

   /// <summary>Bit per canale: per ora 8</summary>
   public IReadOnlyList<OpzioneElenco> ProfonditaColore { get; }

   public int IndiceProfondita { get; set; }

   /// <summary>Opzioni avanzate: profilo colore (per ora il colore non si gestisce)</summary>
   public IReadOnlyList<OpzioneElenco> ProfiliColore { get; }

   public int IndiceProfilo { get; set; }

   /// <summary>Opzioni avanzate: proporzioni dei pixel (per ora quadrati)</summary>
   public IReadOnlyList<OpzioneElenco> ProporzioniPixel { get; }

   public int IndiceProporzioniPixel { get; set; }

   /// <summary>Tavole da disegno: arrivano con i livelli</summary>
   public string? SuggerimentoTavole { get; }

   /// <summary>Opzioni avanzate aperte</summary>
   [ObservableProperty]
   public partial bool AvanzateAperte { get; set; }

   /// <summary>Suggerimento del lucchetto</summary>
   public string TestoVincola => Lingua.Istanza.T("nuovo.vincola", "Vincola proporzioni");

   [ObservableProperty]
   public partial decimal? Larghezza { get; set; }

   [ObservableProperty]
   public partial decimal? Altezza { get; set; }

   /// <summary>Unità di larghezza e altezza (indice nell'elenco Unita)</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(FormatoNumero), nameof(Passo), nameof(Minimo))]
   public partial int IndiceUnita { get; set; }

   public UnitaMisura UnitaScelta => Unita_[Math.Clamp(IndiceUnita, 0, Unita_.Length - 1)];

   /// <summary>Cifre mostrate nei campi: i pixel sono interi</summary>
   public string FormatoNumero => Misure.Decimali(UnitaScelta) switch
   {
      0 => "0",
      1 => "0.#",
      _ => "0.##"
   };

   public decimal Passo => UnitaScelta == UnitaMisura.Pixel ? 1 : UnitaScelta == UnitaMisura.Millimetri ? 1 : 0.1m;

   public decimal Minimo => UnitaScelta == UnitaMisura.Pixel ? 1 : 0.01m;

   [ObservableProperty]
   public partial decimal? Risoluzione { get; set; }

   [ObservableProperty]
   public partial int IndiceUnitaRisoluzione { get; set; }

   public UnitaRisoluzione UnitaRisoluzioneScelta => IndiceUnitaRisoluzione == 1 ? UnitaRisoluzione.PixelPerCentimetro : UnitaRisoluzione.PixelPerPollice;

   /// <summary>Lucchetto chiuso: larghezza e altezza cambiano insieme, nelle proporzioni che avevano quando si è chiuso</summary>
   [ObservableProperty]
   public partial bool ProporzioniBloccate { get; set; }

   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(SfondoPersonale))]
   public partial int IndiceSfondo { get; set; }

   public ContenutoSfondo SfondoScelto => Sfondi[Math.Clamp(IndiceSfondo, 0, Sfondi.Length - 1)] ?? ContenutoSfondo.Bianco;

   public bool SfondoPersonale => SfondoScelto == ContenutoSfondo.Personale;

   [ObservableProperty]
   public partial Color ColorePersonale { get; set; } = Colors.White;

   /// <summary>Documento più alto che largo</summary>
   public bool Verticale => Altezza > Larghezza;

   /// <summary>Documento più largo che alto</summary>
   public bool Orizzontale => Larghezza > Altezza;

   partial void OnLarghezzaChanged(decimal? value)
   {
      if (!_aggiornando && ProporzioniBloccate && value is decimal larghezza)
      {
         Scrivi(() => Altezza = Arrotonda((double)larghezza * _rapporto));
      }

      ModificaManuale();
   }

   partial void OnAltezzaChanged(decimal? value)
   {
      if (!_aggiornando && ProporzioniBloccate && value is decimal altezza && _rapporto > 0)
      {
         Scrivi(() => Larghezza = Arrotonda((double)altezza / _rapporto));
      }

      ModificaManuale();
   }

   partial void OnProporzioniBloccateChanged(bool value)
   {
      if (value && Larghezza is decimal larghezza && Altezza is decimal altezza && larghezza > 0)
      {
         _rapporto = (double)(altezza / larghezza);
      }
   }

   //Cambio di unità: le misure restano le stesse, scritte nella nuova unità
   partial void OnIndiceUnitaChanging(int oldValue, int newValue)
   {
      if (_aggiornando || Larghezza is not decimal larghezza || Altezza is not decimal altezza)
      {
         return;
      }

      UnitaMisura da = Unita_[Math.Clamp(oldValue, 0, Unita_.Length - 1)];
      UnitaMisura a = Unita_[Math.Clamp(newValue, 0, Unita_.Length - 1)];
      double ppi = Ppi;
      int decimali = Misure.Decimali(a);
      Scrivi(() =>
      {
         Larghezza = (decimal)Math.Round(Misure.Converti((double)larghezza, da, a, ppi), decimali);
         Altezza = (decimal)Math.Round(Misure.Converti((double)altezza, da, a, ppi), decimali);
      });
   }

   partial void OnIndiceUnitaChanged(int value) => ModificaManuale();

   //Con le misure in pixel la risoluzione non cambia i pixel; con le unità di stampa le misure restano e i pixel cambiano
   partial void OnRisoluzioneChanged(decimal? value) => ModificaManuale();

   //Cambio di unità della risoluzione: è la stessa risoluzione, scritta nell'altra unità
   partial void OnIndiceUnitaRisoluzioneChanging(int oldValue, int newValue)
   {
      if (_aggiornando || Risoluzione is not decimal risoluzione)
      {
         return;
      }

      double ppi = Misure.InPpi((double)risoluzione, oldValue == 1 ? UnitaRisoluzione.PixelPerCentimetro : UnitaRisoluzione.PixelPerPollice);
      Scrivi(() => Risoluzione = (decimal)Math.Round(Misure.DaPpi(ppi, newValue == 1 ? UnitaRisoluzione.PixelPerCentimetro : UnitaRisoluzione.PixelPerPollice), 2));
   }

   partial void OnIndiceSfondoChanged(int oldValue, int newValue)
   {
      ModificaManuale();
      if (!_aggiornando && Sfondi[Math.Clamp(newValue, 0, Sfondi.Length - 1)] == ContenutoSfondo.Personale)
      {
         _ = ScegliColore();
      }
   }

   partial void OnColorePersonaleChanged(Color value) => ModificaManuale();

   /// <summary>Clic sul campione: si sceglie il colore dello sfondo (e lo sfondo diventa Personale)</summary>
   [RelayCommand]
   private async Task ScegliColore()
   {
      if (RichiestaColore is null || await RichiestaColore(ColorePersonale) is not Color colore)
      {
         return;
      }

      _aggiornando = true;
      ColorePersonale = colore;
      IndiceSfondo = Array.IndexOf(Sfondi, (ContenutoSfondo?)ContenutoSfondo.Personale);
      _aggiornando = false;
      ModificaManuale();
   }

   /// <summary>Orientamento verticale o orizzontale: se il documento è girato dall'altra parte, si scambiano i lati</summary>
   [RelayCommand]
   private void Orienta(string? verso)
   {
      bool verticale = verso == "verticale";
      if (Larghezza is not decimal larghezza || Altezza is not decimal altezza || larghezza == altezza || verticale == altezza > larghezza)
      {
         return;
      }

      Scrivi(() =>
      {
         Larghezza = altezza;
         Altezza = larghezza;
      });
      _rapporto = _rapporto > 0 ? 1 / _rapporto : 1;
      ModificaManuale();
   }

   #endregion

   #region Riepilogo e creazione

   /// <summary>Risoluzione in pixel per pollice (quella scritta, nella sua unità)</summary>
   private double Ppi => Risoluzione is decimal r ? Misure.InPpi((double)r, UnitaRisoluzioneScelta) : 0;

   /// <summary>Il documento come è impostato ora</summary>
   public FormatoDocumento Formato => new()
   {
      Larghezza = (double)(Larghezza ?? 0),
      Altezza = (double)(Altezza ?? 0),
      Unita = UnitaScelta,
      Risoluzione = Ppi,
      UnitaRisoluzione = UnitaRisoluzioneScelta,
      Sfondo = SfondoScelto,
      ColorePersonale = $"#{ColorePersonale.R:X2}{ColorePersonale.G:X2}{ColorePersonale.B:X2}"
   };

   /// <summary>Perché non si può creare (vuoto se si può)</summary>
   public string Errore
   {
      get
      {
         if (Larghezza is not > 0 || Altezza is not > 0)
         {
            return Lingua.Istanza.T("nuovo.erroreMisure", "Scrivi larghezza e altezza.");
         }

         if (Ppi < Misure.RisoluzioneMinima || Ppi > Misure.RisoluzioneMassima)
         {
            return Lingua.Istanza.F("nuovo.erroreRisoluzione", Misure.RisoluzioneMinima, Misure.RisoluzioneMassima);
         }

         FormatoDocumento formato = Formato;
         if (formato.LarghezzaPixel > Misure.LatoMassimo || formato.AltezzaPixel > Misure.LatoMassimo)
         {
            return Lingua.Istanza.F("nuovo.erroreLato", Misure.LatoMassimo.ToString("N0", CultureInfo.CurrentCulture));
         }

         if (Misure.Memoria(formato.LarghezzaPixel, formato.AltezzaPixel) > Misure.MemoriaMassima)
         {
            return Lingua.Istanza.F("nuovo.erroreMemoria", FormattaMemoria(Misure.MemoriaMassima));
         }

         return string.IsNullOrWhiteSpace(Nome) ? Lingua.Istanza.T("nuovo.erroreNome", "Scrivi il nome del documento.") : string.Empty;
      }
   }

   public bool PuoCreare => Errore.Length == 0;

   /// <summary>"1920 × 1080 pixel · 2,1 megapixel · 7,9 MB"</summary>
   public string TestoPixel
   {
      get
      {
         if (Larghezza is not > 0 || Altezza is not > 0 || Ppi <= 0)
         {
            return string.Empty;
         }

         FormatoDocumento f = Formato;
         double megapixel = (double)f.LarghezzaPixel * f.AltezzaPixel / 1_000_000;
         return Lingua.Istanza.F("nuovo.riepilogoPixel", f.LarghezzaPixel.ToString("N0", CultureInfo.CurrentCulture),
            f.AltezzaPixel.ToString("N0", CultureInfo.CurrentCulture),
            megapixel.ToString(megapixel < 10 ? "0.0#" : "0.#", CultureInfo.CurrentCulture), FormattaMemoria(Misure.Memoria(f.LarghezzaPixel, f.AltezzaPixel)));
      }
   }

   /// <summary>"Proporzioni 16:9 · in stampa 67,7 × 38,1 cm (26,7 × 15 in)"</summary>
   public string TestoStampa
   {
      get
      {
         if (Larghezza is not > 0 || Altezza is not > 0 || Ppi <= 0)
         {
            return string.Empty;
         }

         FormatoDocumento f = Formato;
         string Cm(int pixel) => Math.Round(Misure.DaPixel(pixel, UnitaMisura.Centimetri, f.Risoluzione), 1).ToString(CultureInfo.CurrentCulture);
         string In(int pixel) => Math.Round(Misure.DaPixel(pixel, UnitaMisura.Pollici, f.Risoluzione), 2).ToString(CultureInfo.CurrentCulture);
         return Lingua.Istanza.F("nuovo.riepilogoStampa", Proporzioni(f.LarghezzaPixel, f.AltezzaPixel),
            Cm(f.LarghezzaPixel), Cm(f.AltezzaPixel), In(f.LarghezzaPixel), In(f.AltezzaPixel), Math.Round(f.Risoluzione).ToString(CultureInfo.CurrentCulture));
      }
   }

   /// <summary>Anteprima delle proporzioni a destra (lato lungo 120)</summary>
   public double AnteprimaLarghezza => Larghezza is decimal l && Altezza is decimal a && l > 0 && a > 0 ? (l >= a ? 120 : Math.Max(4, (double)(120 * l / a))) : 120;

   public double AnteprimaAltezza => Larghezza is decimal l && Altezza is decimal a && l > 0 && a > 0 ? (a >= l ? 120 : Math.Max(4, (double)(120 * a / l))) : 120;

   public IBrush PennelloAnteprima => PredefinitoDocumento.Pennello(Formato);

   /// <summary>Crea il documento con le impostazioni scritte</summary>
   [RelayCommand(CanExecute = nameof(PuoCreare))]
   private void Crea() => Chiusura?.Invoke(Formato);

   /// <summary>Doppio clic su una scheda: si crea subito con quel formato</summary>
   public void CreaDa(PredefinitoDocumento voce)
   {
      PredefinitoScelto = voce;
      Applica(voce.Formato);
      if (PuoCreare)
      {
         Crea();
      }
   }

   [RelayCommand]
   private void Annulla() => Chiusura?.Invoke(null);

   #endregion

   /// <summary>Le impostazioni di un formato passano nei campi (le proporzioni bloccate prendono quelle nuove)</summary>
   private void Applica(FormatoDocumento formato)
   {
      Scrivi(() =>
      {
         IndiceUnita = Math.Max(0, Array.IndexOf(Unita_, formato.Unita));
         int decimali = Misure.Decimali(formato.Unita);
         Larghezza = (decimal)Math.Round(formato.Larghezza, decimali);
         Altezza = (decimal)Math.Round(formato.Altezza, decimali);
         IndiceUnitaRisoluzione = formato.UnitaRisoluzione == UnitaRisoluzione.PixelPerCentimetro ? 1 : 0;
         Risoluzione = (decimal)Math.Round(Misure.DaPpi(formato.Risoluzione, formato.UnitaRisoluzione), 2);
         IndiceSfondo = Math.Max(0, Array.IndexOf(Sfondi, (ContenutoSfondo?)formato.Sfondo));
         if (Color.TryParse(formato.ColorePersonale, out Color colore))
         {
            ColorePersonale = colore;
         }
      });

      if (formato.Larghezza > 0)
      {
         _rapporto = formato.Altezza / formato.Larghezza;
      }

      AggiornaRiepilogo();
   }

   //Un campo cambiato a mano: la scheda scelta non corrisponde più (se le misure non sono più le sue)
   private void ModificaManuale()
   {
      if (_aggiornando)
      {
         return;
      }

      if (PredefinitoScelto is PredefinitoDocumento scelto && !scelto.Formato.StessoDocumento(Formato))
      {
         _aggiornando = true;
         PredefinitoScelto = null;
         _aggiornando = false;
      }

      AggiornaRiepilogo();
   }

   private void AggiornaRiepilogo()
   {
      Aggiorna(nameof(Verticale), nameof(Orizzontale), nameof(Errore), nameof(PuoCreare), nameof(TestoPixel), nameof(TestoStampa),
         nameof(AnteprimaLarghezza), nameof(AnteprimaAltezza), nameof(PennelloAnteprima), nameof(Formato));
      CreaCommand.NotifyCanExecuteChanged();
      SalvaPredefinitoCommand.NotifyCanExecuteChanged();
   }

   private void Scrivi(Action azione)
   {
      bool prima = _aggiornando;
      _aggiornando = true;
      try
      {
         azione();
      }
      finally
      {
         _aggiornando = prima;
      }
   }

   private void Aggiorna(params string[] proprieta)
   {
      foreach (string nome in proprieta)
      {
         OnPropertyChanged(nome);
      }
   }

   //Valore calcolato (proporzioni bloccate) con le cifre dell'unità
   private decimal Arrotonda(double valore) => (decimal)Math.Max(Misure.Decimali(UnitaScelta) == 0 ? 1 : 0.01, Math.Round(valore, Misure.Decimali(UnitaScelta)));

   private static string NomeUnita(UnitaMisura unita) => unita switch
   {
      UnitaMisura.Pollici => Lingua.Istanza.T("nuovo.unita.pollici", "Pollici"),
      UnitaMisura.Centimetri => Lingua.Istanza.T("nuovo.unita.centimetri", "Centimetri"),
      UnitaMisura.Millimetri => Lingua.Istanza.T("nuovo.unita.millimetri", "Millimetri"),
      UnitaMisura.Punti => Lingua.Istanza.T("nuovo.unita.punti", "Punti"),
      UnitaMisura.Pica => Lingua.Istanza.T("nuovo.unita.pica", "Pica"),
      _ => Lingua.Istanza.T("nuovo.unita.pixel", "Pixel")
   };

   /// <summary>"16:9" se i numeri sono piccoli, altrimenti "1,5:1"</summary>
   public static string Proporzioni(int larghezza, int altezza)
   {
      int a = larghezza, b = altezza;
      while (b != 0)
      {
         (a, b) = (b, a % b);
      }

      int l = larghezza / a, h = altezza / a;
      if (l <= 32 && h <= 32)
      {
         return $"{l}:{h}";
      }

      return larghezza >= altezza
         ? $"{Math.Round((double)larghezza / altezza, 2).ToString(CultureInfo.CurrentCulture)}:1"
         : $"1:{Math.Round((double)altezza / larghezza, 2).ToString(CultureInfo.CurrentCulture)}";
   }

   public static string FormattaMemoria(long byte_) => byte_ >= 1024L * 1024 * 1024
      ? (byte_ / 1024.0 / 1024.0 / 1024.0).ToString("0.0#", CultureInfo.CurrentCulture) + " GB"
      : byte_ >= 1024 * 1024
         ? (byte_ / 1024.0 / 1024.0).ToString("0.0", CultureInfo.CurrentCulture) + " MB"
         : Math.Max(1, byte_ / 1024).ToString(CultureInfo.CurrentCulture) + " KB";
}
