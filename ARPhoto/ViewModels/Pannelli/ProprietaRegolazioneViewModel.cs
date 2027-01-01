using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// La parte del pannello Proprietà che si vede con un livello di regolazione: i suoi valori, che si provano sul quadro, e i pulsanti che valgono per ogni regolazione. Con più livelli
/// dello stesso tipo mostra i valori del più alto, e ogni voce cambia solo quella in tutti
/// </summary>
public sealed partial class ProprietaRegolazioneViewModel : ObservableObject
{
   private readonly ProprietaViewModel _pannello;
   private readonly ToniMisurati _toniSoglia;

   //Com'era ogni regolazione quando si è selezionato il livello: è lo stato precedente, da rivedere o a cui tornare
   private Dictionary<(long, int), RegolazioneLivello> _prima = [];

   /// <param name="pannello">Il pannello che dà il documento e mostra la prova</param>
   public ProprietaRegolazioneViewModel(ProprietaViewModel pannello)
   {
      _pannello = pannello;
      Luminosita = new(this, "regolazione.luminosita.campo", r => (r as LuminositaContrasto)?.Luminosita,
         (r, v) => r is LuminositaContrasto l ? (l with { Luminosita = (int)v }).NeiLimiti() : r, r => LuminositaContrasto.LimitiLuminosita(((LuminositaContrasto)r).ModoPrecedente));
      Contrasto = new(this, "regolazione.contrasto.campo", r => (r as LuminositaContrasto)?.Contrasto,
         (r, v) => r is LuminositaContrasto l ? (l with { Contrasto = (int)v }).NeiLimiti() : r, r => LuminositaContrasto.LimitiContrasto(((LuminositaContrasto)r).ModoPrecedente));
      Vividezza = new(this, "regolazione.vividezza.campo", r => (r as VividezzaColori)?.Vividezza,
         (r, v) => r is VividezzaColori c ? (c with { Vividezza = (int)v }).NeiLimiti() : r, _ => (-VividezzaColori.Massimo, VividezzaColori.Massimo));
      Saturazione = new(this, "regolazione.saturazione.campo", r => (r as VividezzaColori)?.Saturazione,
         (r, v) => r is VividezzaColori c ? (c with { Saturazione = (int)v }).NeiLimiti() : r, _ => (-VividezzaColori.Massimo, VividezzaColori.Massimo));
      LuceEsposizione = new(this, "regolazione.luce.esposizione", r => (r as LuceImmagine)?.Esposizione,
         (r, v) => r is LuceImmagine l ? (l with { Esposizione = v }).NeiLimiti() : r, _ => (-LuceImmagine.EsposizioneMassima, LuceImmagine.EsposizioneMassima)) { Decimali = LuceImmagine.DecimaliEsposizione };
      LuceContrasto = DiLuce("contrasto", l => l.Contrasto, (l, v) => l with { Contrasto = v });
      LuceLuci = DiLuce("luci", l => l.Luci, (l, v) => l with { Luci = v });
      LuceOmbre = DiLuce("ombre", l => l.Ombre, (l, v) => l with { Ombre = v });
      LuceBianchi = DiLuce("bianchi", l => l.Bianchi, (l, v) => l with { Bianchi = v });
      LuceNeri = DiLuce("neri", l => l.Neri, (l, v) => l with { Neri = v });
      Gradini = new(this, "regolazione.posterizza.gradini", r => (r as PosterizzaColori)?.Gradini,
         (r, v) => r is PosterizzaColori p ? (p with { Gradini = (int)v }).NeiLimiti() : r, _ => (PosterizzaColori.GradiniMinimi, PosterizzaColori.GradiniMassimi))
      {
         Neutro = PosterizzaColori.GradiniIniziali, InProporzione = true
      };
      Morbidezza = new(this, "regolazione.posterizza.morbidezza", r => (r as PosterizzaColori)?.Morbidezza,
         (r, v) => r is PosterizzaColori p ? (p with { Morbidezza = (int)v }).NeiLimiti() : r, _ => (0, PosterizzaColori.MorbidezzaMassima))
      {
         Unita = "%", Neutro = PosterizzaColori.MorbidezzaMassima / 2
      };
      //La scala di grigi segue anche i valori che si stanno provando
      Gradini.PropertyChanged += AggiornaScala;
      Morbidezza.PropertyChanged += AggiornaScala;
      Soglia = new(this, "regolazione.soglia.campo", r => (r as SogliaColori)?.Soglia,
         (r, v) => r is SogliaColori s ? (s with { Soglia = (int)v }).NeiLimiti() : r, _ => (SogliaColori.Minima, SogliaColori.Massima))
      {
         ConCursore = false, Neutro = SogliaColori.Meta
      };
      //Quanto diventa nero e quanto bianco segue anche il valore che si sta provando
      Soglia.PropertyChanged += (_, _) => OnPropertyChanged(nameof(NeroEBianco));
      _toniSoglia = new(() => _pannello.Documento, () => ConSoglia, () => { OnPropertyChanged(nameof(IstogrammaSoglia)); OnPropertyChanged(nameof(NeroEBianco)); });
      Toni = new(this, () => _pannello.Documento);
      Curve = new(this, () => _pannello.Documento);
      Esposizione = new(this, () => _pannello.Documento);
      Tonalita = new(this, () => _pannello.Documento);
      Bilanciamento = new(this, () => _pannello.Documento);
      BiancoENero = new(this, () => _pannello.Documento);
      Filtro = new(this, () => _pannello.Documento);
      Miscelatore = new(this, () => _pannello.Documento);
      Ricerca = new(this, () => _pannello.Documento);
      Selettivo = new(this, () => _pannello.Documento);
      Mappa = new(this, () => _pannello.Documento);
      Colore = new(this, () => _pannello.Documento);
      Chiarezza = new(this, () => _pannello.Documento);
      Grana = new(this, () => _pannello.Documento);
      Ocio = new(this, () => _pannello.Documento);
      Comandi =
      [
         new("layer.createClippingMask", MaterialIconKind.ArrowDownLeft, Esegui, () => Ritagliata
               ? Lingua.Istanza.T("regolazione.ritaglio.acceso", "La regolazione cambia solo il livello sotto · Clic: cambia tutti quelli che ha sotto")
               : PuoRitagliare ? Lingua.Istanza.T("regolazione.ritaglio.spento", "La regolazione cambia tutti i livelli che ha sotto · Clic: solo il primo (maschera di ritaglio)")
               : Lingua.Istanza.T("regolazione.ritaglio.niente", "Sotto non c'è un livello su cui ritagliare la regolazione"),
            () => PuoRitagliare, () => Ritagliata),
         new("layer.adjustment.reset", MaterialIconKind.Restore, Esegui, () => !Puo ? Motivo : Cambiata
               ? Lingua.Istanza.T("regolazione.ripristina.precedente", "Torna allo stato precedente: i valori che c'erano quando hai selezionato il livello")
               : BiancoENero.Ha ? Lingua.Istanza.T("regolazione.biancoNero.ripristina", "Riporta la regolazione ai valori di partenza, senza tinta")
               : Filtro.Ha ? Lingua.Istanza.T("regolazione.filtro.ripristina", "Riporta il filtro a quello di partenza: caldo (85), densità 25%")
               : Ricerca.Ha ? Lingua.Istanza.T("regolazione.ricerca.ripristina", "Toglie la tabella: i colori tornano com'erano")
               : ConInversione ? Lingua.Istanza.T("regolazione.inverti.ripristina", "Torna a invertire tutto: colori e luminosità")
               : ConPosterizza ? Lingua.Istanza.T("regolazione.posterizza.ripristina", "Riporta la regolazione ai valori di partenza: 4 livelli, con i passaggi netti")
               : ConSoglia ? Lingua.Istanza.T("regolazione.soglia.ripristina", "Riporta la soglia al valore di partenza: 128, a metà fra il nero e il bianco")
               : Mappa.Ha ? Lingua.Istanza.T("regolazione.mappa.ripristina", "Riporta la mappa a quella di partenza: dal nero al bianco, senza invertire e senza dithering")
               : Selettivo.Ha ? Lingua.Istanza.T("regolazione.selettivo.ripristina", "Riporta a zero gli inchiostri di tutti i colori, con il metodo relativo")
               : Colore.Ha ? Lingua.Istanza.T("regolazione.colore.ripristina", "Riporta a zero temperatura, tinta, vividezza e saturazione")
               : Chiarezza.Ha ? Lingua.Istanza.T("regolazione.chiarezza.ripristina", "Riporta a zero chiarezza e rimozione foschia")
               : Grana.Ha ? Lingua.Istanza.T("regolazione.grana.ripristina", "Toglie la grana e riporta dimensione e ruvidità ai valori di partenza; il disegno dei punti resta lo stesso")
               : Ocio.Ha ? Lingua.Istanza.T("regolazione.ocio.ripristina", "Toglie tutte le scelte: i colori tornano com'erano; la configurazione resta")
               : Lingua.Istanza.T("regolazione.ripristina", "Riporta la regolazione ai valori di partenza, che non cambiano niente"),
            () => Cambiata || Ripristinabile),
         new("layer.hideLayers", MaterialIconKind.EyeOutline, Esegui, () => Lingua.Istanza.T("regolazione.visibile", "Mostra o nasconde la regolazione"),
            () => Ha, () => Stato is StatoDocumento s && s.Selezionati.Any(i => s.Livelli[i].Visibile), MaterialIconKind.EyeOffOutline),
         new("layer.deleteQuick", MaterialIconKind.DeleteOutline, Esegui, () => Lingua.Istanza.T("regolazione.elimina", "Elimina il livello di regolazione"),
            () => Stato is StatoDocumento s && EliminaLivelli.PossibileInParte(s, s.Selezionati))
      ];

      CampoRegolazione DiLuce(string nome, Func<LuceImmagine, int> valore, Func<LuceImmagine, int, LuceImmagine> con) => new(this, "regolazione.luce." + nome, r => r is LuceImmagine l ? valore(l) : null,
         (r, v) => r is LuceImmagine l ? con(l, (int)v).NeiLimiti() : r, _ => (-LuceImmagine.Massimo, LuceImmagine.Massimo));
   }

   /// <summary>Cambia le regolazioni modificabili di un documento, in una sola operazione; vero alla fine se è lo stesso valore di prima che cambia ancora: resta una riga sola della cronologia</summary>
   public Action<DocumentoViewModel, Func<StatoDocumento, IReadOnlyList<int>, StatoDocumento>, bool>? Usa { get; set; }

   /// <summary>Se aprendo una regolazione si scrive subito nel primo campo; lo sa chi ha le impostazioni</summary>
   public Func<bool>? SelezionaParametro { get; set; }

   /// <summary>Le regolazioni selezionate diventano quella aggiunta dalla funzione con quell'ID</summary>
   public Action<string>? Sostituisci { get; set; }

   //L'ultimo campo che ha cambiato un valore
   private object? _ultimo;

   public CampoRegolazione Luminosita { get; }

   public CampoRegolazione Contrasto { get; }

   /// <summary>Quanto si accendono i colori spenti</summary>
   public CampoRegolazione Vividezza { get; }

   /// <summary>Quanto si accendono tutti i colori allo stesso modo</summary>
   public CampoRegolazione Saturazione { get; }

   /// <summary>Quanta luce c'è in tutta l'immagine, in stop</summary>
   public CampoRegolazione LuceEsposizione { get; }

   /// <summary>Quanto i toni si allontanano da quello medio dell'immagine</summary>
   public CampoRegolazione LuceContrasto { get; }

   /// <summary>Quanto si schiariscono le zone chiare; sotto zero si recuperano</summary>
   public CampoRegolazione LuceLuci { get; }

   /// <summary>Quanto si schiariscono le zone scure</summary>
   public CampoRegolazione LuceOmbre { get; }

   /// <summary>Quanto sono chiari i toni più chiari</summary>
   public CampoRegolazione LuceBianchi { get; }

   /// <summary>Quanto sono chiari i toni più scuri</summary>
   public CampoRegolazione LuceNeri { get; }

   /// <summary>Quanti toni restano in ogni canale posterizzando</summary>
   public CampoRegolazione Gradini { get; }

   /// <summary>Quanto è largo il passaggio da un tono al successivo</summary>
   public CampoRegolazione Morbidezza { get; }

   /// <summary>Il tono da cui si diventa bianchi</summary>
   public CampoRegolazione Soglia { get; }

   /// <summary>I valori dei livelli tonali</summary>
   public ToniRegolazioneViewModel Toni { get; }

   /// <summary>Le curve</summary>
   public CurveRegolazioneViewModel Curve { get; }

   /// <summary>I tre valori dell'esposizione</summary>
   public EsposizioneRegolazioneViewModel Esposizione { get; }

   /// <summary>Le fasce di tinte, con i loro valori</summary>
   public TonalitaRegolazioneViewModel Tonalita { get; }

   /// <summary>Le fasce di toni, con i loro valori</summary>
   public BilanciamentoRegolazioneViewModel Bilanciamento { get; }

   /// <summary>Quanto sono chiari i sei colori, e la tinta dei grigi</summary>
   public BiancoENeroRegolazioneViewModel BiancoENero { get; }

   /// <summary>Il colore di un filtro fotografico e quanto è forte</summary>
   public FiltroRegolazioneViewModel Filtro { get; }

   /// <summary>Di che cosa è fatto ogni canale</summary>
   public MiscelatoreRegolazioneViewModel Miscelatore { get; }

   /// <summary>La tabella che dice che cosa diventa ogni colore</summary>
   public RicercaRegolazioneViewModel Ricerca { get; }

   /// <summary>Gli inchiostri di ogni gruppo di colori</summary>
   public SelettivoRegolazioneViewModel Selettivo { get; }

   /// <summary>Temperatura, tinta, vividezza e saturazione</summary>
   public ColoreRegolazioneViewModel Colore { get; }

   /// <summary>Chiarezza e rimozione foschia</summary>
   public ChiarezzaRegolazioneViewModel Chiarezza { get; }

   /// <summary>I punti di una pellicola</summary>
   public GranaRegolazioneViewModel Grana { get; }

   /// <summary>Le trasformazioni di una configurazione OpenColorIO</summary>
   public OcioRegolazioneViewModel Ocio { get; }

   /// <summary>La sfumatura che dà il colore a ogni tono</summary>
   public MappaRegolazioneViewModel Mappa { get; }

   /// <summary>Le parti delle regolazioni che hanno valori pronti, file e contagocce</summary>
   public IReadOnlyList<ParteRegolazioneViewModel> Parti => [Toni, Curve, Esposizione, Tonalita, Bilanciamento, BiancoENero, Filtro, Miscelatore, Ricerca, Selettivo, Colore, Chiarezza, Grana, Ocio];

   /// <summary>Quella che si vede; null se la regolazione è un'altra</summary>
   public ParteRegolazioneViewModel? Parte => Parti.FirstOrDefault(p => p.Ha);

   /// <summary>Quella che si vede, se cambia un canale alla volta</summary>
   public CanaliRegolazioneViewModel? ACanali => Parte as CanaliRegolazioneViewModel;

   private IReadOnlyList<CampoRegolazione> Campi => [Luminosita, Contrasto, LuceEsposizione, LuceContrasto, LuceLuci, LuceOmbre, LuceBianchi, LuceNeri, Vividezza, Saturazione, Gradini, Morbidezza, Soglia];

   /// <summary>Si comincia a regolare: il fuoco va nel primo campo o, con le curve, nel grafico</summary>
   public void Scrivi()
   {
      if (Curve.Ha)
      {
         Curve.VaiAlGrafico();
      }
      else if (!Ricerca.Ha && !ConInversione && !Mappa.Ha)
      {
         //Una ricerca colore, un'inversione e una mappa sfumatura non hanno campi da scrivere
         (Toni.Ha ? Toni.Nero : Esposizione.Ha ? Esposizione.Esposizione : Tonalita.Ha ? Tonalita.Tonalita : Bilanciamento.Ha ? Bilanciamento.Rosso : BiancoENero.Ha ? BiancoENero.Colori[0] : Filtro.Ha ? Filtro.Densita : Miscelatore.Ha ? Miscelatore.Rosso : Selettivo.Ha ? Selettivo.Ciano : Colore.Ha ? Colore.Temperatura : Chiarezza.Ha ? Chiarezza.Chiarezza : Grana.Ha ? Grana.Quantita : Ocio.Ha ? Ocio.Pendenza : ConVividezza ? Vividezza : ConLuce ? LuceEsposizione : ConPosterizza ? Gradini : ConSoglia ? Soglia : Luminosita).Scrivi();
      }
   }

   /// <summary>I pulsanti in fondo; quello dello stato precedente è a parte, perché vale finché resta premuto</summary>
   public IReadOnlyList<PulsanteLivelli> Comandi { get; }

   #region Che cosa c'è

   private StatoDocumento? Stato => _pannello.Documento?.Visto;

   private IReadOnlyList<int> Modificabili => Stato is StatoDocumento s ? RegolazioneLivelli.Modificabili(s) : [];

   //Le regolazioni che si possono cambiare o, se sono tutte bloccate, loro
   private IReadOnlyList<int> Posti => Stato is not StatoDocumento s ? [] : Modificabili is { Count: > 0 } liberi ? liberi : RegolazioneLivelli.Selezionate(s);

   private IReadOnlyList<Livello> Livelli => Stato is StatoDocumento s ? [.. Posti.Select(i => s.Livelli[i])] : [];

   internal IReadOnlyList<RegolazioneLivello> Regolazioni => [.. Livelli.Select(l => (RegolazioneLivello)l.Contenuto!)];

   public bool Ha => Livelli.Count > 0;

   public bool Puo => Modificabili.Count > 0;

   internal string Motivo => Stato is StatoDocumento s ? MainWindowViewModel.MotivoNoRegolazione(s) : string.Empty;

   public MaterialIconKind Icona => Regolazioni is { Count: > 0 } r ? NomiRegolazioni.Icona(r[^1]) : MaterialIconKind.Tune;

   public string Titolo => Regolazioni is { Count: > 0 } r ? NomiRegolazioni.Nome(r[^1]) : string.Empty;

   /// <summary>Di quale livello sono i valori, o quanti sono</summary>
   public string DiChi => Livelli is { Count: > 0 } livelli ? livelli.Count == 1 ? livelli[0].Nome : Lingua.Istanza.F("regolazione.quante", livelli.Count) : string.Empty;

   /// <summary>Sono Luminosità/contrasto: si vedono i loro campi</summary>
   public bool ConLuminosita => Regolazioni is { Count: > 0 } r && r[^1] is LuminositaContrasto;

   /// <summary>Sono Luce: si vedono i loro sei campi</summary>
   public bool ConLuce => Regolazioni is { Count: > 0 } r && r[^1] is LuceImmagine;

   /// <summary>Sono Vividezza: si vedono i loro campi</summary>
   public bool ConVividezza => Regolazioni is { Count: > 0 } r && r[^1] is VividezzaColori;

   /// <summary>Sono Inverti: si vede che cosa rovesciano</summary>
   public bool ConInversione => Regolazioni is { Count: > 0 } r && r[^1] is InversioneColori;

   /// <summary>Sono Posterizza: si vedono i loro campi e la scala di grigi</summary>
   public bool ConPosterizza => Regolazioni is { Count: > 0 } r && r[^1] is PosterizzaColori;

   //I valori dei campi, anche mentre si provano
   private PosterizzaColori? Mostrata => ConPosterizza ? new PosterizzaColori((int)Gradini.Valore, (int)Morbidezza.Valore).NeiLimiti() : null;

   /// <summary>Che cosa diventa una scala di grigi dal nero al bianco</summary>
   public IBrush? Scala => Mostrata is not PosterizzaColori valori ? null
      : new ImmutableLinearGradientBrush([.. Tratti(valori.Tabella).SelectMany(t => new[] { Fermo(t.Da, t.Tono), Fermo(t.A, t.Tono) })], startPoint: RelativePoint.TopLeft, endPoint: new RelativePoint(1, 0, RelativeUnit.Relative));

   /// <summary>Quanti colori possono restare</summary>
   public string QuantiColori => Mostrata is not PosterizzaColori valori ? string.Empty
      : valori.ColoriMassimi is int colori ? Lingua.Istanza.F("regolazione.posterizza.colori", colori.ToString("N0", System.Globalization.CultureInfo.CurrentCulture)) : Lingua.Istanza.T("regolazione.posterizza.colori.morbidi", "Con altri colori nei passaggi");

   private static ImmutableGradientStop Fermo(int posto, byte tono) => new(posto / 256.0, Color.FromRgb(tono, tono, tono));

   //I toni vicini che diventano lo stesso
   private static IEnumerable<(int Da, int A, byte Tono)> Tratti(IReadOnlyList<byte> tabella)
   {
      for (int da = 0, a; da < tabella.Count; da = a)
      {
         a = da + 1;
         while (a < tabella.Count && tabella[a] == tabella[da])
         {
            a++;
         }

         yield return (da, a, tabella[da]);
      }
   }

   private void AggiornaScala(object? campo, System.ComponentModel.PropertyChangedEventArgs cambiato)
   {
      if (cambiato.PropertyName == nameof(CampoNumerico.Cursore))
      {
         OnPropertyChanged(nameof(Scala));
         OnPropertyChanged(nameof(QuantiColori));
      }
   }

   /// <summary>Sono Soglia: si vedono l'istogramma e il loro campo</summary>
   public bool ConSoglia => Regolazioni is { Count: > 0 } r && r[^1] is SogliaColori;

   /// <summary>Quanti punti ci sono sotto la soglia per ogni luminosità; null finché non si è misurato</summary>
   public IReadOnlyList<double>? IstogrammaSoglia => ConSoglia ? _toniSoglia.Adesso()?.Grigi : null;

   /// <summary>Quanta parte dell'immagine diventa nera e quanta bianca</summary>
   public string NeroEBianco => IstogrammaSoglia is IReadOnlyList<double> toni && toni.Sum() is > 0 and double tutti && toni.Skip((int)Soglia.Valore).Sum() / tutti is double bianco
      ? Lingua.Istanza.F("regolazione.soglia.parti", Percento(1 - bianco), Percento(bianco)) : string.Empty;

   private static string Percento(double parte) => (parte * 100).ToString("F1", System.Globalization.CultureInfo.CurrentCulture);

   //Con scelte diverse nessuna è accesa, così ognuna si può dare a tutte
   private ParteInvertita? Invertita => ConInversione && Regolazioni.OfType<InversioneColori>().Select(i => i.Parte).Distinct().ToArray() is [ParteInvertita una] ? una : null;

   /// <summary>Sono livelli tonali o curve: i valori automatici si scelgono con le stesse opzioni, e ci sono quelli pronti</summary>
   public bool ConToni => ACanali is not null;

   /// <summary>I valori si possono scegliere da soli: una tabella, un'inversione, una posterizza, una grana e una trasformazione OpenColorIO no</summary>
   public bool PuoAuto => Puo && !Ricerca.Ha && !ConInversione && !ConPosterizza && !Grana.Ha && !Ocio.Ha;

   public string SuggerimentoAuto => Puo && Ricerca.Ha ? Lingua.Istanza.T("regolazione.ricerca.auto", "Ricerca colore non ha valori automatici: i colori li dice la tabella")
      : Puo && ConInversione ? Lingua.Istanza.T("regolazione.inverti.auto", "Inverti non ha valori da scegliere: per invertire di meno abbassa l'opacità del livello")
      : Puo && Ocio.Ha ? Lingua.Istanza.T("regolazione.ocio.auto", "Trasformazione OpenColorIO non ha valori automatici: i colori li dice la configurazione")
      : Puo && Grana.Ha ? Lingua.Istanza.T("regolazione.grana.auto", "Grana non ha valori automatici: quanta metterne è una scelta tua. Per cominciare ci sono i valori pronti")
      : Puo && ConPosterizza ? Lingua.Istanza.T("regolazione.posterizza.auto", "Posterizza non ha valori automatici: quanti livelli lasciare è una scelta tua") : Puo && ConSoglia
      ? Lingua.Istanza.T("regolazione.soglia.auto", "Trova la soglia che separa meglio le parti scure da quelle chiare, guardando quello che c'è sotto il livello dove la maschera lo lascia vedere") : Puo && ConLuce
      ? Lingua.Istanza.T("regolazione.luce.auto", "Sceglie tutti e sei i valori guardando quello che c'è sotto il livello, dove la maschera lo lascia vedere: prima l'esposizione, poi luci, ombre e contrasto, e alla fine i due estremi") : Puo && Mappa.Ha
      ? Lingua.Istanza.T("regolazione.mappa.auto", "Stende la sfumatura sui toni che ci sono sotto il livello, dove la maschera li lascia vedere: il primo colore va al più scuro e l'ultimo al più chiaro") : Puo && Selettivo.Ha
      ? Lingua.Istanza.T("regolazione.selettivo.auto", "Toglie la dominante di colore da neri, neutri e bianchi, guardando quello che c'è sotto il livello dove la maschera lo lascia vedere; le tinte restano come le hai messe") : Puo && Colore.Ha
      ? Lingua.Istanza.T("regolazione.colore.auto", "Sceglie temperatura, tinta e vividezza guardando quello che c'è sotto il livello, dove la maschera lo lascia vedere: toglie gran parte della dominante e accende o smorza i colori; la saturazione torna a zero") : Puo && Chiarezza.Ha
      ? Lingua.Istanza.T("regolazione.chiarezza.auto", "Sceglie quanta foschia togliere e quanta chiarezza dare guardando quello che c'è sotto il livello, dove la maschera lo lascia vedere: più i toni scuri sono lontani dal nero più foschia toglie, e più i toni sono vicini fra loro più chiarezza dà") : Puo && ConToni
      ? Lingua.Istanza.T("regolazione.livelli.auto.suggerimento", "Sceglie i valori guardando quello che c'è sotto il livello, dove la maschera lo lascia vedere\nAlt+clic: come si scelgono") : Puo ? Lingua.Istanza.T("regolazione.auto.suggerimento", "Sceglie i valori guardando quello che c'è sotto il livello, dove la maschera lo lascia vedere") : Motivo;

   private bool Ritagliata => Stato is StatoDocumento s && Ha && RitaglioLivelli.Rilascia(s);

   private bool PuoRitagliare => Stato is StatoDocumento s && LivelliViewModel.PuoRitagliare(s);

   private bool Ripristinabile => Puo && Regolazioni.Any(r => r != r.Ripristinata);

   /// <summary>Almeno una non è più com'era quando si è selezionata</summary>
   public bool Cambiata => Puo && Stato is StatoDocumento s && Posti.Any(i => _prima.TryGetValue(RegolazioneLivelli.Chiave(s, i), out RegolazioneLivello? prima) && prima != s.Livelli[i].Contenuto);

   public string SuggerimentoPrecedente => Cambiata
      ? Lingua.Istanza.T("regolazione.precedente", "Tieni premuto: rivedi l'immagine con i valori che c'erano quando hai selezionato il livello")
      : Lingua.Istanza.T("regolazione.precedente.niente", "Da quando hai selezionato il livello i valori non sono cambiati");

   #endregion

   #region Che cosa si cambia

   /// <summary>I conti sono quelli di una volta: Luminosità/contrasto somma i toni invece di curvarli, Colore e vividezza tratta i colori come Vividezza. Con livelli diversi, com'è il più alto</summary>
   public bool ModoPrecedente
   {
      get => Regolazioni is { Count: > 0 } r && r[^1] is LuminositaContrasto { ModoPrecedente: true } or ColoreVividezza { ModoPrecedente: true };
      set
      {
         //Cambiando livello la casella rimanda il valore che mostra: non è una scelta
         if (Puo && value != ModoPrecedente)
         {
            ConfermaInSospeso();
            Cambia(r => r switch
            {
               LuminositaContrasto l => (l with { ModoPrecedente = value }).NeiLimiti(),
               ColoreVividezza c => c with { ModoPrecedente = value },
               _ => r
            });
         }
      }
   }

   /// <summary>Si rovescia tutto, come in un negativo. Con livelli diversi non è accesa nessuna scelta</summary>
   public bool InvertiTutto { get => Invertita == ParteInvertita.Tutto; set => Scegli(value, ParteInvertita.Tutto); }

   /// <summary>Si rovesciano solo chiaro e scuro</summary>
   public bool InvertiLuminosita { get => Invertita == ParteInvertita.Luminosita; set => Scegli(value, ParteInvertita.Luminosita); }

   /// <summary>Si rovesciano solo le tinte</summary>
   public bool InvertiColori { get => Invertita == ParteInvertita.Colori; set => Scegli(value, ParteInvertita.Colori); }

   //Una scelta che si spegne non dice niente: conta quella che si accende
   private void Scegli(bool accesa, ParteInvertita parte)
   {
      if (accesa && Puo)
      {
         Inverti(parte);
      }
   }

   /// <summary>Sceglie che cosa rovesciano le regolazioni Inverti selezionate</summary>
   internal void Inverti(ParteInvertita parte)
   {
      if (Regolazioni.Any(r => r is InversioneColori i && i.Parte != parte))
      {
         Cambia(r => r is InversioneColori ? new InversioneColori(parte) : r);
      }
   }

   private IReadOnlyList<VoceMenu> VociInverti(Func<string, bool, VoceMenu> voce)
   {
      return [VoceMenu.Separatore, Una("all", InvertiTutto), Una("lightness", InvertiLuminosita), Una("colors", InvertiColori)];

      VoceMenu Una(string id, bool accesa)
      {
         VoceMenu una = voce("layer.adjustment.invert." + id, Puo);
         una.Spuntata = accesa;
         return una;
      }
   }

   //La luce si può regolare in tre modi, dal più nuovo al più vecchio: passando dall'uno all'altro resta quello che hanno in comune
   private VoceMenu VociVersione(Func<string, bool, VoceMenu> voce)
   {
      return new VoceMenu
      {
         Titolo = Lingua.Istanza.T("regolazione.luce.versione", "Versione della luce"), Attiva = Puo,
         Voci =
         [
            Una("latest", Lingua.Istanza.T("regolazione.luce.versione.luce", "Luce (consigliata)"), ConLuce),
            Una("brightness", Lingua.Istanza.T("regolazione.luminosita", "Luminosità/contrasto"), ConLuminosita && !ModoPrecedente),
            Una("legacy", Lingua.Istanza.T("regolazione.luce.versione.precedente", "Luminosità/contrasto, modo precedente"), ModoPrecedente)
         ]
      };

      VoceMenu Una(string id, string titolo, bool adesso)
      {
         VoceMenu comando = voce("layer.adjustment.light." + id, Puo);
         return new VoceMenu { Titolo = titolo, Icona = comando.Icona, Attiva = Puo, Comando = comando.Comando, Spuntata = adesso };
      }
   }

   //Lo stesso per il colore: la Vividezza da sola è la versione più vecchia, e il modo precedente la tiene com'è
   private VoceMenu VociVersioneColore(Func<string, bool, VoceMenu> voce)
   {
      return new VoceMenu
      {
         Titolo = Lingua.Istanza.T("regolazione.colore.versione", "Versione del colore"), Attiva = Puo,
         Voci =
         [
            Una("latest", Lingua.Istanza.T("regolazione.colore.versione.nuova", "Colore e vividezza (consigliata)"), Colore.Ha && !ModoPrecedente),
            Una("legacy", Lingua.Istanza.T("regolazione.colore.versione.precedente", "Colore e vividezza, modo precedente"), Colore.Ha && ModoPrecedente),
            Una("vibrance", Lingua.Istanza.T("regolazione.vividezza", "Vividezza"), ConVividezza)
         ]
      };

      VoceMenu Una(string id, string titolo, bool adesso)
      {
         VoceMenu comando = voce("layer.adjustment.color." + id, Puo);
         return new VoceMenu { Titolo = titolo, Icona = comando.Icona, Attiva = Puo, Comando = comando.Comando, Spuntata = adesso };
      }
   }

   /// <summary>I valori automatici o, se si vogliono scegliere, prima la finestra che dice come</summary>
   public void Auto(bool conOpzioni) => Esegui(conOpzioni && ConToni ? "layer.adjustment.autoOptions" : "layer.adjustment.auto");

   /// <summary>La prossima modifica non continua quella di prima, anche se è dello stesso campo</summary>
   internal void AltroValore() => _ultimo = null;

   /// <summary>Quali livelli si stanno regolando</summary>
   internal IReadOnlyList<(long, int)> Chiavi => Stato is StatoDocumento s ? [.. Posti.Select(i => RegolazioneLivelli.Chiave(s, i))] : [];

   /// <param name="campo">Il campo che cambia; null se è un'altra voce</param>
   internal void Cambia(Func<RegolazioneLivello, RegolazioneLivello> come, object? campo = null)
   {
      bool continua = campo is not null && _ultimo == campo;
      _ultimo = campo;
      if (_pannello.Documento is DocumentoViewModel documento)
      {
         Usa?.Invoke(documento, (s, indici) => RiempimentoLivelli.Cambia(s, indici, c => c is RegolazioneLivello r ? come(r) : c), continua);
      }
   }

   /// <summary>Torna allo stato precedente o, se è già quello, ai valori di partenza</summary>
   public StatoDocumento Ripristina(StatoDocumento stato, IReadOnlyList<int> indici) => Cambiata ? Precedente(stato, indici)
      : RiempimentoLivelli.Cambia(stato, indici, c => c is RegolazioneLivello r ? r.Ripristinata : c);

   private StatoDocumento Precedente(StatoDocumento stato, IReadOnlyList<int> indici) =>
      indici.Aggregate(stato, (s, i) => _prima.TryGetValue(RegolazioneLivelli.Chiave(s, i), out RegolazioneLivello? prima) ? RiempimentoLivelli.Cambia(s, [i], prima) : s);

   /// <summary>Finché si tiene premuto il pulsante si vede lo stato precedente</summary>
   public void MostraPrecedente(bool si)
   {
      if (si && Cambiata)
      {
         _pannello.Anteprima(s => Precedente(s, RegolazioneLivelli.Modificabili(s)));
      }
      else if (!si)
      {
         _pannello.Anteprima(null);
      }
   }

   /// <summary>Le voci della regolazione nel menu ☰</summary>
   public IReadOnlyList<VoceMenu> VociMenu(Func<string, bool, VoceMenu> voce)
   {
      VoceMenu modo = voce("layer.adjustment.legacy", Puo && (ConLuminosita || Colore.Ha)), scrivi = voce("layer.adjustment.autoSelect", true);
      modo.Spuntata = ModoPrecedente;
      scrivi.Spuntata = SelezionaParametro?.Invoke() == true;
      VoceMenu taglio = voce("layer.adjustment.showClipping", true);
      taglio.Spuntata = Toni.TaglioSempre;
      IReadOnlyList<VoceMenu> aCanali = ACanali is not CanaliRegolazioneViewModel canali ? [] :
      [
         voce("layer.adjustment.autoOptions", Puo), voce("layer.adjustment.channel.reset", Puo && canali.CanaleModificato), taglio, VoceMenu.Separatore,
         .. Curve.Ha ? Curve.VociMenu(voce) : []
      ];
      IReadOnlyList<VoceMenu> sue = Parte is not ParteRegolazioneViewModel parte ? ConVividezza ? [VociVersioneColore(voce)] : ConPosterizza || ConSoglia ? [] : ConInversione ? VociInverti(voce) : Mappa.Ha ? Mappa.VociMenu(voce) : ConLuce ? [VociVersione(voce)] : [modo, VociVersione(voce)] :
      [
         .. aCanali.Count > 0 ? aCanali : [VoceMenu.Separatore],
         .. Tonalita.Ha ? Tonalita.VociMenu(voce) : [],
         .. Bilanciamento.Ha ? [voce("layer.adjustment.balance.resetRange", Bilanciamento.FasciaModificata), VoceMenu.Separatore] : Array.Empty<VoceMenu>(),
         .. BiancoENero.Ha ? BiancoENero.VociMenu(voce) : [],
         .. Filtro.Ha ? Filtro.VociMenu(voce) : [],
         .. Miscelatore.Ha ? Miscelatore.VociMenu(voce) : [],
         .. Ricerca.Ha ? Ricerca.VociMenu(voce) : [],
         .. Selettivo.Ha ? Selettivo.VociMenu(voce) : [],
         .. Colore.Ha ? [voce("layer.adjustment.color.whiteBalance", Puo), modo, VociVersioneColore(voce), VoceMenu.Separatore] : Array.Empty<VoceMenu>(),
         .. Grana.Ha ? [voce("layer.adjustment.grain.newPattern", Puo), VoceMenu.Separatore] : Array.Empty<VoceMenu>(),
         .. Ocio.Ha ? Ocio.VociMenu(voce) : [],
         voce("layer.adjustment.preset.save", true), voce("layer.adjustment.preset.delete", parte.Salvato is not null), voce("layer.adjustment.preset.load", Puo), voce("layer.adjustment.preset.export", true)
      ];
      return [voce("layer.adjustment.auto", PuoAuto), voce("layer.adjustment.reset", Cambiata || Ripristinabile), .. sue, VoceMenu.Separatore, scrivi, NomiRegolazioni.VoceSostituisci(Stato, id => Sostituisci?.Invoke(id))];
   }

   internal void Prova(Func<RegolazioneLivello, RegolazioneLivello>? come) => _pannello.Anteprima(come is null ? null
      : s => RiempimentoLivelli.Cambia(s, RegolazioneLivelli.Modificabili(s), c => c is RegolazioneLivello r ? come(r) : c));

   internal void Esegui(string idFunzione) => _pannello.Comando?.Invoke(idFunzione);

   internal void Avvisa(string messaggio) => _pannello.Avvisa?.Invoke(messaggio);

   internal void InTrascinamento(bool si) => _pannello.InTrascinamento = si;

   #endregion

   #region Dal pannello

   internal void ConfermaInSospeso()
   {
      foreach (CampoRegolazione campo in Campi)
      {
         campo.Conferma();
      }

      foreach (ParteRegolazioneViewModel parte in Parti)
      {
         parte.ConfermaInSospeso();
      }
   }

   internal void Lascia()
   {
      foreach (CampoRegolazione campo in Campi)
      {
         campo.Lascia();
      }

      foreach (ParteRegolazioneViewModel parte in Parti)
      {
         parte.Lascia();
      }
   }

   internal void Annulla()
   {
      foreach (CampoRegolazione campo in Campi)
      {
         campo.Annulla();
      }

      foreach (ParteRegolazioneViewModel parte in Parti)
      {
         parte.Annulla();
      }
   }

   internal void Aggiorna()
   {
      Ricorda();
      if (!ConSoglia)
      {
         _toniSoglia.Dimentica();
      }

      foreach (CampoRegolazione campo in Campi)
      {
         campo.Aggiorna();
      }

      foreach (ParteRegolazioneViewModel parte in Parti)
      {
         parte.Aggiorna();
      }

      Mappa.Aggiorna();

      foreach (PulsanteLivelli pulsante in Comandi)
      {
         pulsante.AggiornaAttivo();
      }

      OnPropertyChanged(string.Empty);
   }

   internal void AggiornaTesti()
   {
      foreach (CampoRegolazione campo in Campi)
      {
         campo.AggiornaTesti();
      }

      foreach (ParteRegolazioneViewModel parte in Parti)
      {
         parte.AggiornaTesti();
      }

      Mappa.AggiornaTesti();

      foreach (PulsanteLivelli pulsante in Comandi)
      {
         pulsante.AggiornaTesti();
      }
   }

   //Un livello appena selezionato entra com'è, uno non più selezionato si dimentica
   private void Ricorda()
   {
      Dictionary<(long, int), RegolazioneLivello> adesso = [];
      if (Stato is StatoDocumento s)
      {
         foreach (int i in RegolazioneLivelli.Selezionate(s))
         {
            (long, int) chiave = RegolazioneLivelli.Chiave(s, i);
            RegolazioneLivello valori = (RegolazioneLivello)s.Livelli[i].Contenuto!;
            //Sostituita con un altro tipo riparte da com'è adesso: i valori di prima non sono più i suoi
            adesso[chiave] = _prima.TryGetValue(chiave, out RegolazioneLivello? prima) && prima.GetType() == valori.GetType() ? prima : valori;
         }
      }

      _prima = adesso;
   }

   #endregion
}
