using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using ARPhoto.ViewModels.Documenti;
using SkiaSharp;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// La parte delle Proprietà che si vede con le curve: il grafico dove si muovono i punti o si disegna a mano (<c>GraficoCurve</c>), i valori del punto scelto e lo strumento che regola la curva
/// trascinando sull'immagine. Il resto lo ha in comune con i livelli tonali (<see cref="CanaliRegolazioneViewModel"/>)
/// </summary>
public sealed partial class CurveRegolazioneViewModel : CanaliRegolazioneViewModel
{
   //Modifiche dello stesso tipo, una dopo l'altra, restano una riga sola della cronologia
   private static readonly object _tasti = new(), _ammorbidisci = new();

   private readonly ProprietaRegolazioneViewModel _regolazione;
   private readonly Func<DocumentoViewModel?> _documento;

   //La curva che si sta provando: si vede sul quadro e nel grafico, ma non è ancora del documento
   private CurvaCanale? _prova;
   private bool _matita;
   private int[] _scelti = [];
   //La curva del documento com'era l'ultima volta: se la cambia altro (Auto, un contagocce, Annulla) i punti scelti possono non essere più quelli
   private CurvaCanale? _ultima;

   public CurveRegolazioneViewModel(ProprietaRegolazioneViewModel regolazione, Func<DocumentoViewModel?> documento) : base(regolazione, documento)
   {
      _regolazione = regolazione;
      _documento = documento;
      Ingresso = Campo("ingresso", p => p.Ingresso, (p, v) => p with { Ingresso = v }, posto => Curva.Limiti(posto));
      Uscita = Campo("uscita", p => p.Uscita, (p, v) => p with { Uscita = v }, _ => (0, ToniCanale.Massimo));
      Campi = [Ingresso, Uscita];
      foreach (CampoRegolazione campo in Campi)
      {
         //Con la rotella, o trascinando l'etichetta, il grafico segue il campo
         campo.PropertyChanged += (_, e) =>
         {
            if (e.PropertyName == nameof(CampoNumerico.Cursore))
            {
               OnPropertyChanged(nameof(Mostrata));
            }
         };
      }
   }

   /// <summary>Come si vede il grafico; lo sa chi ha le impostazioni</summary>
   public Func<OpzioniCurve> Vista { get; set; } = () => new OpzioniCurve();

   /// <summary>Un comando del catalogo, dal suo ID</summary>
   internal void Esegui(string idFunzione) => _regolazione.Esegui(idFunzione);

   /// <summary>Si sta trascinando nel grafico: Esc annulla quello e non fa altro</summary>
   internal void InTrascinamento(bool si) => _regolazione.InTrascinamento(si);

   #region Regolazione

   public CurveTonali? Valori => Attuali as CurveTonali;

   public override string Chiave => "regolazione.curve";

   protected override RegolazioneLivello Neutri => CurveTonali.Neutre;

   protected override IEnumerable<(string Chiave, RegolazioneLivello Valori)> Pronti => CurveTonali.Predefiniti.Select(p => (p.Chiave, (RegolazioneLivello)p.Valori));

   protected override bool Sua(RegolazioneLivello regolazione) => regolazione is CurveTonali;

   protected override bool Modificato(RegolazioneLivello valori, CanaleToni canale) => !((CurveTonali)valori).Di(canale).Equals(CurvaCanale.Neutra);

   protected override IReadOnlyList<byte[]> Tabelle(RegolazioneLivello valori) => [.. ((CurveTonali)valori).Canali.Skip(1).Select(c => c.Tabella())];

   protected override RegolazioneLivello DalColore(RegolazioneLivello valori, PuntoToni punto, SKColor colore, OpzioniToni opzioni) => ((CurveTonali)valori).DalColore(punto, colore, opzioni);

   protected override RegolazioneLivello SenzaCanale(RegolazioneLivello valori, CanaleToni canale) => ((CurveTonali)valori).Con(canale, CurvaCanale.Neutra);

   public override string Estensione => Valori is CurveTonali curve ? FileCurve.EstensioneDi(curve) : FileCurve.Estensione;

   public override IReadOnlyList<string> Estensioni => [FileCurve.Estensione, FileCurve.EstensioneAMano];

   public override RegolazioneLivello Leggi(string percorso) => FileCurve.Leggi(percorso);

   public override void Scrivi(string percorso, RegolazioneLivello valori) => FileCurve.Scrivi(percorso, (CurveTonali)valori);

   #endregion

   #region Curva

   private CurvaCanale DelDocumento => Valori?.Di(Canale) ?? CurvaCanale.Neutra;

   /// <summary>La curva del canale: quella che si sta provando o quella del più alto dei livelli</summary>
   public CurvaCanale Curva => _prova ?? DelDocumento;

   /// <summary>La curva da disegnare, anche con il valore che si sta provando in un campo</summary>
   public CurvaCanale Mostrata => Unico is int posto && (Ingresso.SiProva || Uscita.SiProva)
      ? ConValori(posto, new(DaMostrato(Ingresso.Valore), DaMostrato(Uscita.Valore))) : Curva;

   /// <summary>Con tutti i canali insieme, le curve cambiate di ogni canale e il loro colore</summary>
   public IReadOnlyList<(IBrush Tinta, CurvaCanale Curva)> Altre => Canale != CanaleToni.Rgb || Valori is not CurveTonali curve ? []
      : [.. Canali.Where(c => c.Canale != CanaleToni.Rgb && Modificato(curve, c.Canale)).Select(c => (c.Tinta, curve.Di(c.Canale)))];

   /// <summary>I posti dei punti scelti, in ordine</summary>
   public IReadOnlyList<int> Scelti => _scelti;

   /// <summary>Il posto del punto scelto, se è uno solo</summary>
   private int? Unico => _scelti is [int posto] && posto < Curva.Punti.Count ? posto : null;

   public CampoRegolazione Ingresso { get; }

   public CampoRegolazione Uscita { get; }

   internal override IReadOnlyList<CampoRegolazione> Campi { get; }

   /// <summary>Sceglie i punti in quei posti</summary>
   public void Scegli(IEnumerable<int> posti)
   {
      int[] nuovi = [.. posti.Where(i => i >= 0 && i < Curva.Punti.Count).Distinct().Order()];
      if (!nuovi.SequenceEqual(_scelti))
      {
         foreach (CampoRegolazione campo in Campi)
         {
            campo.Conferma();
         }

         _scelti = nuovi;
         _regolazione.AltroValore();
         AggiornaCurva();
      }
   }

   /// <summary>Fa vedere una curva sul quadro e nel grafico; vale con <see cref="Conferma"/></summary>
   /// <param name="posti">I punti scelti in quella curva; null = gli stessi</param>
   /// <param name="taglio">Il nero o il bianco che si sta muovendo, quando si guardano i punti tagliati</param>
   public void Prova(CurvaCanale curva, IReadOnlyCollection<int>? posti = null, PuntoToni? taglio = null)
   {
      if (!Puo)
      {
         return;
      }

      _prova = curva;
      _scelti = posti is null ? _scelti : [.. posti.Order()];
      CanaleToni canale = Canale;
      _regolazione.Prova(r => r is CurveTonali c ? c.Con(canale, curva) with { Taglio = taglio is PuntoToni punto ? (canale, punto) : null } : r);
      AggiornaCurva();
   }

   /// <summary>La curva che si stava provando diventa del documento</summary>
   public void Conferma()
   {
      if (_prova is CurvaCanale nuova)
      {
         _prova = null;
         Cambia(nuova);
         //Dopo l'operazione: così il quadro non torna un attimo com'era
         _regolazione.Prova(null);
         AggiornaCurva();
      }
   }

   /// <summary>La curva torna quella del documento</summary>
   public void AnnullaProva(IReadOnlyCollection<int>? posti = null)
   {
      if (_prova is not null)
      {
         _prova = null;
         _scelti = posti is null ? _scelti : [.. posti.Order()];
         _regolazione.Prova(null);
         AggiornaCurva();
      }
   }

   /// <summary>I punti scelti si muovono di tanto: più volte di seguito è una modifica sola</summary>
   public void SpostaScelti(int ingresso, int uscita)
   {
      if (Puo && _scelti.Length > 0)
      {
         Cambia(DelDocumento.Sposta(_scelti, ingresso, uscita), _tasti);
      }
   }

   /// <summary>Toglie i punti scelti; due restano sempre</summary>
   public void TogliScelti() => Togli(_scelti);

   public void Togli(IReadOnlyCollection<int> posti)
   {
      if (!Puo || posti.Count == 0)
      {
         return;
      }

      CurvaCanale senza = DelDocumento.Senza(posti);
      if (senza.Equals(DelDocumento))
      {
         _regolazione.Avvisa(Lingua.Istanza.T("regolazione.curve.pochiPunti", "Due punti devono restare: sono i capi della curva"));
         return;
      }

      _scelti = [];
      Cambia(senza);
   }

   /// <summary>Quel punto non ci sta: la curva ne ha già quanti può averne</summary>
   public void TroppiPunti() => _regolazione.Avvisa(Lingua.Istanza.F("regolazione.curve.troppiPunti", CurvaCanale.PuntiMassimi));

   private void Cambia(CurvaCanale nuova, object? gesto = null)
   {
      if (!nuova.Equals(DelDocumento))
      {
         CanaleToni canale = Canale;
         _ultima = nuova;
         _regolazione.Cambia(r => r is CurveTonali c ? c.Con(canale, nuova) : r, gesto);
      }
   }

   private CurvaCanale ConValori(int posto, PuntoCurva punto) => new([.. Curva.Punti.Select((p, i) => i == posto ? punto : p)], null);

   private CampoRegolazione Campo(string chiave, Func<PuntoCurva, int> valore, Func<PuntoCurva, int, PuntoCurva> con, Func<int, (int Minimo, int Massimo)> limiti) =>
      new(_regolazione, Chiave + "." + chiave, r => r is CurveTonali && Unico is int posto ? AMostrato(valore(Curva.Punti[posto])) : null,
         (r, v) => r is CurveTonali c && Unico is int posto ? c.Con(Canale, ConValori(posto, con(Curva.Punti[posto], DaMostrato(v)))) : r,
         _ =>
         {
            (int minimo, int massimo) = limiti(Unico ?? 0);
            double uno = AMostrato(minimo), altro = AMostrato(massimo);
            return (Math.Min(uno, altro), Math.Max(uno, altro));
         })
      {
         ConCursore = false, Attivo = () => Unico is not null,
         Spento = () => Lingua.Istanza.T("regolazione.curve.campoSpento", "Prima scegli un punto della curva")
      };

   #endregion

   #region Luce o inchiostro

   /// <summary>Il numero che si legge: il tono, o la percentuale d'inchiostro</summary>
   public int AMostrato(int tono) => Vista().Inchiostro ? (int)Math.Round((ToniCanale.Massimo - tono) * 100.0 / ToniCanale.Massimo) : tono;

   private int DaMostrato(double valore) => Vista().Inchiostro ? (int)Math.Round(ToniCanale.Massimo - (valore * ToniCanale.Massimo / 100)) : (int)valore;

   /// <summary>"128 → 140": un tono e quello che diventa</summary>
   public string Descrivi(PuntoCurva punto) => $"{AMostrato(punto.Ingresso)}{Unita} → {AMostrato(punto.Uscita)}{Unita}";

   private string Unita => Vista().Inchiostro ? "%" : string.Empty;

   #endregion

   #region Punti, matita e gli altri pulsanti

   /// <summary>Si disegna a mano: lo è già la curva, o si è scelta la matita</summary>
   public bool Matita => Ha && (_matita || Curva.AMano);

   public bool APunti => Ha && !Matita;

   public bool PuoAmmorbidire => Puo && Curva.AMano;

   public bool PuoRiflettere => Puo && !Curva.AMano && !Curva.Equals(CurvaCanale.Neutra);

   public string SuggerimentoAmmorbidisci => PuoAmmorbidire || !Puo
      ? Lingua.Istanza.T("regolazione.curve.ammorbidisci", "Ammorbidisce la curva disegnata a mano: i capi restano fermi. Più clic, più morbida")
      : Lingua.Istanza.T("regolazione.curve.ammorbidisci.spento", "Ammorbidisce una curva disegnata a mano: prima usa la matita");

   public string SuggerimentoRifletti => PuoRiflettere || !Puo
      ? Lingua.Istanza.T("regolazione.curve.rifletti", "Riflette la curva sulla diagonale: chiaro e scuro si scambiano, e l'effetto si rovescia")
      : Curva.AMano ? Lingua.Istanza.T("regolazione.curve.rifletti.aMano", "Si riflettono solo le curve a punti: prima torna ai punti")
      : Lingua.Istanza.T("regolazione.curve.rifletti.neutra", "La curva è la diagonale: riflessa resta uguale");

   /// <summary>Si torna a muovere i punti: una curva disegnata a mano diventa quella a punti più vicina</summary>
   [RelayCommand]
   public void UsaPunti()
   {
      if (!Puo)
      {
         return;
      }

      ConfermaInSospeso();
      _matita = false;
      if (DelDocumento.AMano)
      {
         _scelti = [];
         Cambia(DelDocumento.InPunti());
      }

      AggiornaCurva();
   }

   /// <summary>Si disegna la curva a mano; finché non si comincia, resta a punti</summary>
   [RelayCommand]
   public void UsaMatita()
   {
      if (Puo)
      {
         ConfermaInSospeso();
         _matita = true;
         _scelti = [];
         AggiornaCurva();
      }
   }

   [RelayCommand]
   public void Ammorbidisci()
   {
      if (PuoAmmorbidire)
      {
         ConfermaInSospeso();
         Cambia(DelDocumento.Ammorbidita(), _ammorbidisci);
      }
   }

   [RelayCommand]
   public void Rifletti()
   {
      if (!PuoRiflettere)
      {
         return;
      }

      ConfermaInSospeso();
      CurvaCanale riflessa = DelDocumento.Riflessa(out bool spostati);
      _scelti = [];
      Cambia(riflessa);
      if (spostati)
      {
         _regolazione.Avvisa(Lingua.Istanza.T("regolazione.curve.rifletti.spostati", "Curva riflessa. Due punti sarebbero finiti uno sull'altro: sono stati allontanati un po'"));
      }
   }

   #endregion

   #region Menu

   /// <summary>Le voci delle curve nel menu ☰: strumenti e come si vede il grafico</summary>
   public IReadOnlyList<VoceMenu> VociMenu(Func<string, bool, VoceMenu> voce)
   {
      OpzioniCurve vista = Vista();
      return
      [
         voce("layer.adjustment.curve.smooth", PuoAmmorbidire), voce("layer.adjustment.curve.reflect", PuoRiflettere),
         Scelta("layer.adjustment.curve.autoOnImage", vista.SubitoSullImmagine),
         new VoceMenu
         {
            Titolo = Lingua.Istanza.T("regolazione.curve.vista", "Vista del grafico"), Icona = MaterialIconKind.ChartBellCurveCumulative,
            Voci =
            [
               Scelta("layer.adjustment.curve.light", !vista.Inchiostro), Scelta("layer.adjustment.curve.ink", vista.Inchiostro), VoceMenu.Separatore,
               Scelta("layer.adjustment.curve.quarterGrid", !vista.GrigliaFitta), Scelta("layer.adjustment.curve.tenthGrid", vista.GrigliaFitta), VoceMenu.Separatore,
               Scelta("layer.adjustment.curve.overlays", vista.AltriCanali), Scelta("layer.adjustment.curve.histogram", vista.Istogramma), Scelta("layer.adjustment.curve.baseline", vista.Diagonale),
               Scelta("layer.adjustment.curve.intersection", vista.Incrocio), Scelta("layer.adjustment.curve.channelBackground", vista.SfondoCanale)
            ]
         },
         VoceMenu.Separatore
      ];

      VoceMenu Scelta(string id, bool accesa)
      {
         VoceMenu una = voce(id, true);
         una.Spuntata = accesa;
         return una;
      }
   }

   #endregion

   #region Sull'immagine

   //Quanto può essere lontano un punto perché si prenda lui, invece di aggiungerne un altro
   private const int PresaTono = 4;

   private (CurvaCanale Curva, int Posto)? _preso;

   /// <summary>È acceso lo strumento che regola la curva trascinando sull'immagine</summary>
   [ObservableProperty]
   public partial bool SullImmagine { get; private set; }

   public override StandardCursorType? Puntatore => SullImmagine ? StandardCursorType.SizeNorthSouth : base.Puntatore;

   /// <summary>Accende lo strumento sull'immagine, o lo spegne</summary>
   [RelayCommand]
   public void UsaSullImmagine()
   {
      bool accende = Puo && !SullImmagine;
      LasciaContagocce();
      SullImmagine = accende && Prende(Lingua.Istanza.T("regolazione.curve.sullImmagine.acceso",
         "Trascina in su o in giù un punto dell'immagine: il suo tono diventa più chiaro o più scuro · Ctrl+clic: un punto su ogni canale · Esc: spegne lo strumento"));
   }

   public override void LasciaContagocce()
   {
      if (_preso is not null)
      {
         _preso = null;
         AnnullaProva([]);
      }

      SullImmagine = false;
      base.LasciaContagocce();
   }

   public override bool AnnullaContagocce()
   {
      if (_preso is null)
      {
         return base.AnnullaContagocce();
      }

      _preso = null;
      AnnullaProva([]);
      return true;
   }

   public override bool PremiQuadro(Point punto, KeyModifiers tasti)
   {
      if (!SullImmagine)
      {
         return base.PremiQuadro(punto, tasti);
      }

      if (!Guarda() || Valori is not CurveTonali curve || ColoreIn(punto) is not SKColor colore)
      {
         return false;
      }

      ConfermaInSospeso();
      if (tasti.HasFlag(KeyModifiers.Control))
      {
         PuntoPerCanale(colore);
         return false;
      }

      if (DelDocumento.AMano)
      {
         _regolazione.Avvisa(Lingua.Istanza.T("regolazione.curve.sullImmagine.aMano", "La curva di questo canale è disegnata a mano: prima torna ai punti"));
         return false;
      }

      int tono = Tono(curve, colore);
      CurvaCanale curva = DelDocumento;
      int vicino = Enumerable.Range(0, curva.Punti.Count).MinBy(i => Math.Abs(curva.Punti[i].Ingresso - tono));
      if (Math.Abs(curva.Punti[vicino].Ingresso - tono) > PresaTono)
      {
         if (curva.ConPunto(new(tono, curva.Tabella()[tono])) is not (CurvaCanale piu, int posto))
         {
            TroppiPunti();
            return false;
         }

         (curva, vicino) = (piu, posto);
      }

      _preso = (curva, vicino);
      _matita = false;
      _regolazione.AltroValore();
      Prova(curva, [vicino]);
      return true;
   }

   public override void TrascinaQuadro(Point punto, Vector spostamento)
   {
      if (!SullImmagine)
      {
         base.TrascinaQuadro(punto, spostamento);
      }
      else if (_preso is (CurvaCanale curva, int posto) && _documento() is DocumentoViewModel documento)
      {
         //Un tono per ogni punto dello schermo, qualunque sia lo zoom
         Prova(curva.Sposta([posto], 0, (int)Math.Round(-spostamento.Y * documento.Fattore)), [posto]);
      }
   }

   public override void RilasciaQuadro()
   {
      if (!SullImmagine)
      {
         base.RilasciaQuadro();
      }
      else if (_preso is not null)
      {
         _preso = null;
         Conferma();
      }
   }

   //Il tono di un colore che arriva alla curva del canale: con tutti insieme, quanto è chiaro dopo le curve di ognuno
   private int Tono(CurveTonali curve, SKColor c) => Canale switch
   {
      CanaleToni.Rosso => c.Red,
      CanaleToni.Verde => c.Green,
      CanaleToni.Blu => c.Blue,
      _ => (int)Math.Round((0.3 * curve.Rosso.Tabella()[c.Red]) + (0.59 * curve.Verde.Tabella()[c.Green]) + (0.11 * curve.Blu.Tabella()[c.Blue]))
   };

   //Un punto nella curva di ognuno dei tre canali, dove sta il suo tono: poi si possono muovere uno per uno
   private void PuntoPerCanale(SKColor colore)
   {
      _regolazione.Cambia(r => r is not CurveTonali c ? r : CurveTonali.DaCanali([c.Rgb, Con(c.Rosso, colore.Red), Con(c.Verde, colore.Green), Con(c.Blu, colore.Blue)]));

      static CurvaCanale Con(CurvaCanale curva, byte tono) =>
         curva.Punti.Any(p => Math.Abs(p.Ingresso - tono) <= PresaTono) ? curva : curva.ConPunto(new(tono, curva.Tabella()[tono]))?.Curva ?? curva;
   }

   #endregion

   #region Dal pannello

   /// <summary>I valori vanno scritti da tastiera: il fuoco va nel grafico</summary>
   public event Action? DaUsare;

   public void VaiAlGrafico() => DaUsare?.Invoke();

   protected override void AltriValori()
   {
      _prova = null;
      _preso = null;
      _matita = false;
      _scelti = [];
   }

   protected override void LivelloScelto()
   {
      if (Vista().SubitoSullImmagine)
      {
         UsaSullImmagine();
      }
   }

   internal override void ConfermaInSospeso()
   {
      base.ConfermaInSospeso();
      Conferma();
   }

   internal override void Lascia()
   {
      base.Lascia();
      _prova = null;
      _preso = null;
   }

   internal override void Annulla()
   {
      base.Annulla();
      AnnullaProva();
   }

   internal override void Aggiorna()
   {
      base.Aggiorna();
      if (_prova is null)
      {
         CurvaCanale adesso = DelDocumento;
         IReadOnlyList<PuntoCurva> prima = _ultima?.Punti ?? [];
         if (adesso.AMano || prima.Count != adesso.Punti.Count || prima.Where((p, i) => p != adesso.Punti[i] && !_scelti.Contains(i)).Any())
         {
            _scelti = [];
         }

         _ultima = adesso;
      }

      AggiornaCurva();
   }

   internal void AggiornaCurva()
   {
      Ingresso.Aggiorna();
      Uscita.Aggiorna();
      OnPropertyChanged(string.Empty);
   }

   #endregion
}
