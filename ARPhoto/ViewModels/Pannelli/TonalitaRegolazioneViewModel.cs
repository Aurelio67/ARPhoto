using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using ARPhoto.ViewModels.Documenti;
using SkiaSharp;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// La parte delle Proprietà che si vede con Tonalità/saturazione: la fascia di tinte che si regola, i suoi tre valori, i suoi limiti sulla ruota dei colori (<c>BarraTinte</c>), i colori di prima e
/// di dopo, e gli strumenti che lavorano sull'immagine. I valori pronti e i file sono di <see cref="ParteRegolazioneViewModel"/>
/// </summary>
public sealed partial class TonalitaRegolazioneViewModel : ParteRegolazioneViewModel
{
   //Le tinte della barra e dei cursori: una ogni tanti gradi
   private const int PassoTinte = 15;

   private readonly ProprietaRegolazioneViewModel _regolazione;
   private readonly Func<DocumentoViewModel?> _documento;

   //I limiti che si stanno provando: si vedono sul quadro e nella barra, ma non sono ancora del documento
   private IntervalloTinte? _prova;

   public TonalitaRegolazioneViewModel(ProprietaRegolazioneViewModel regolazione, Func<DocumentoViewModel?> documento) : base(regolazione, documento, conContagocce: false)
   {
      _regolazione = regolazione;
      _documento = documento;
      Tonalita = Campo("tonalita", v => v.Tonalita, (v, n) => v with { Tonalita = n }, colora => colora ? (0, ValoriTinta.Giro) : (-ValoriTinta.TonalitaMassima, ValoriTinta.TonalitaMassima), StrisciaTinte);
      Saturazione = Campo("saturazione", v => v.Saturazione, (v, n) => v with { Saturazione = n }, colora => (colora ? 0 : -ValoriTinta.Massimo, ValoriTinta.Massimo), StrisciaSaturazione);
      Luminosita = Campo("luminosita", v => v.Luminosita, (v, n) => v with { Luminosita = n }, _ => (-ValoriTinta.Massimo, ValoriTinta.Massimo), StrisciaLuminosita);
      Campi = [Tonalita, Saturazione, Luminosita];
      foreach (CampoRegolazione campo in Campi)
      {
         //Mentre si prova un valore i colori lo seguono
         campo.PropertyChanged += (_, e) =>
         {
            if (e.PropertyName == nameof(CampoNumerico.Cursore) && !_inAggiornamento)
            {
               AggiornaColori();
            }
         };
      }

      Fasce = [.. Enum.GetValues<FasciaTinte>().Select(f => new VoceFascia(f, ScegliFascia, Descrivi))];

      CampoRegolazione Campo(string chiave, Func<ValoriTinta, int> valore, Func<ValoriTinta, int, ValoriTinta> con, Func<bool, (double, double)> limiti, Func<IBrush?> striscia) =>
         new(regolazione, Chiave + "." + chiave, r => r is TonalitaColori t ? valore(t.Valori(Fascia)) : null, (r, v) => r is TonalitaColori t ? t.Con(Fascia, con(t.Valori(Fascia), (int)v)) : r,
            r => limiti(r is TonalitaColori { Colora: true }))
         {
            //A metà del cursore: lo zero o, se si parte da lì, il mezzo della scala
            NeutroDi = () => limiti(Colora) is (0, double massimo) ? massimo / 2 : 0,
            Striscia = striscia
         };
   }

   /// <summary>Selezionando una di queste regolazioni si accende subito lo strumento sull'immagine; lo sa chi ha le impostazioni</summary>
   public Func<bool>? SubitoSullImmagine { get; set; }

   /// <summary>Chiede un colore, partendo da uno e con quel titolo; a ogni prova lo dice</summary>
   public Func<Color, string, Action<Color>, Task<Color?>>? ChiediColore { get; set; }

   #region Regolazione

   public TonalitaColori? Valori => Attuali as TonalitaColori;

   public override string Chiave => "regolazione.tonalita";

   protected override RegolazioneLivello Neutri => TonalitaColori.Neutri;

   //I valori che adesso non servono, cioè quelli di Colora o quelli delle fasce, non contano
   protected override bool Stessi(RegolazioneLivello uno, RegolazioneLivello altro) => uno is TonalitaColori a && altro is TonalitaColori b && a.InUso.Equals(b.InUso);

   protected override IEnumerable<(string Chiave, RegolazioneLivello Valori)> Pronti => TonalitaColori.Predefiniti.Select(p => (p.Chiave, (RegolazioneLivello)p.Valori));

   protected override bool Sua(RegolazioneLivello regolazione) => regolazione is TonalitaColori;

   public override string Estensione => FileTonalita.Estensione;

   public override IReadOnlyList<string> Estensioni => [FileTonalita.Estensione];

   public override RegolazioneLivello Leggi(string percorso) => FileTonalita.Leggi(percorso);

   public override void Scrivi(string percorso, RegolazioneLivello valori) => FileTonalita.Scrivi(percorso, (TonalitaColori)valori);

   public CampoRegolazione Tonalita { get; }

   public CampoRegolazione Saturazione { get; }

   public CampoRegolazione Luminosita { get; }

   internal override IReadOnlyList<CampoRegolazione> Campi { get; }

   /// <summary>Tutta l'immagine prende una tinta sola. Con livelli diversi, com'è il più alto</summary>
   public bool Colora
   {
      get => Valori?.Colora == true;
      set
      {
         //Cambiando livello la casella rimanda il valore che mostra: non è una scelta
         if (Puo && value != Colora)
         {
            _regolazione.ConfermaInSospeso();
            LasciaContagocce();
            _regolazione.Cambia(r => r is TonalitaColori t ? t with { Colora = value } : r);
         }
      }
   }

   public bool AFasce => Ha && !Colora;

   #endregion

   #region Fasce

   /// <summary>Quali tinte si regolano</summary>
   public FasciaTinte Fascia { get; private set; }

   public IReadOnlyList<VoceFascia> Fasce { get; }

   /// <summary>Si regola una fascia, che ha i suoi limiti</summary>
   public bool ConLimiti => AFasce && Fascia != FasciaTinte.Tutte;

   public bool PuoLimiti => Puo && ConLimiti;

   public bool FasciaModificata => Puo && AFasce && Valori?.Modificata(Fascia) == true;

   /// <summary>Il nome della fascia, con il suo centro se non sta più intorno a quel colore</summary>
   public string NomeFascia => Limiti is IntervalloTinte limiti && (int)limiti.Centro != TonalitaColori.BandeDiPartenza[(int)Fascia - 1].Prima.Tinta ? $"{Nome(Fascia)} · {(int)limiti.Centro}°" : Nome(Fascia);

   /// <summary>Passa a un'altra fascia: quello che si stava scrivendo vale per quella di prima</summary>
   public void ScegliFascia(FasciaTinte fascia)
   {
      if (fascia != Fascia && !Colora)
      {
         _regolazione.ConfermaInSospeso();
         Fascia = fascia;
         _regolazione.AltroValore();
         if (fascia == FasciaTinte.Tutte && Strumento is StrumentoTinte.Scegli or StrumentoTinte.Aggiungi or StrumentoTinte.Togli)
         {
            LasciaContagocce();
         }

         _regolazione.Aggiorna();
      }
   }

   /// <summary>La fascia che si vede torna com'era all'inizio, limiti compresi; le altre restano</summary>
   public void RipristinaFascia()
   {
      if (!FasciaModificata)
      {
         return;
      }

      _regolazione.ConfermaInSospeso();
      _regolazione.Cambia(r => r is not TonalitaColori t ? r : Fascia == FasciaTinte.Tutte ? t with { Tutte = default } : t.Con(Fascia, TonalitaColori.BandeDiPartenza[(int)Fascia - 1]));
   }

   /// <summary>Le fasce si mettono intorno alle tinte più presenti sotto il livello</summary>
   [RelayCommand]
   public void UsaPrevalenti()
   {
      if (!Puo || _documento()?.Documento.Stato is not StatoDocumento stato || Posto(stato) is not int indice)
      {
         return;
      }

      _regolazione.ConfermaInSospeso();
      using SKBitmap sotto = RegolazioneLivelli.ImmagineSotto(stato, indice);
      if (TintePrevalenti.Di(sotto) is not IReadOnlyList<BandaTinte> bande)
      {
         _regolazione.Avvisa(Lingua.Istanza.T("regolazione.tonalita.prevalenti.niente", "Sotto il livello non ci sono colori: le fasce restano come sono"));
         return;
      }

      //I valori già dati alle fasce restano: cambia solo dove stanno
      _regolazione.Cambia(r => r is TonalitaColori t ? t with { Colora = false, Bande = [.. bande.Select((b, i) => b with { Valori = t.Bande[i].Valori })] } : r);
      _regolazione.Avvisa(Lingua.Istanza.F("regolazione.tonalita.prevalenti.fatto", string.Join(", ", bande.Select(b => b.Prima.Tinta + "°"))));
   }

   public static string Nome(FasciaTinte fascia) => fascia switch
   {
      FasciaTinte.Rossi => Lingua.Istanza.T("regolazione.tonalita.fascia.rossi", "Rossi"),
      FasciaTinte.Gialli => Lingua.Istanza.T("regolazione.tonalita.fascia.gialli", "Gialli"),
      FasciaTinte.Verdi => Lingua.Istanza.T("regolazione.tonalita.fascia.verdi", "Verdi"),
      FasciaTinte.Cianici => Lingua.Istanza.T("regolazione.tonalita.fascia.cianici", "Cianici"),
      FasciaTinte.Blu => Lingua.Istanza.T("regolazione.tonalita.fascia.blu", "Blu"),
      FasciaTinte.Magenta => Lingua.Istanza.T("regolazione.tonalita.fascia.magenta", "Magenta"),
      _ => Lingua.Istanza.T("regolazione.tonalita.fascia.tutte", "Tutte le tinte")
   };

   private static string Descrivi(FasciaTinte fascia) => fascia == FasciaTinte.Tutte ? Lingua.Istanza.F("regolazione.tonalita.fascia.tutte.suggerimento", Nome(fascia), "Alt+2")
      : Lingua.Istanza.F("regolazione.tonalita.fascia.suggerimento", Nome(fascia), "Alt+" + (2 + (int)fascia));

   #endregion

   #region Colori di prima e di dopo

   /// <summary>Sceglie il colore da cui parte la fascia: si sposta sulla sua tinta</summary>
   public Task ScegliPrima(FasciaTinte fascia) => ScegliColore(fascia, b => b.Prima.Colore, Lingua.Istanza.F("regolazione.tonalita.prima", Nome(fascia)),
      (t, colore) => TintaHsl.TintaDi(colore) is int tinta && t.Banda(fascia) is BandaTinte banda ? t.Con(fascia, banda with { Tinte = banda.Tinte.ConCentro(tinta), Prima = TintaHsl.Di(colore) }) : t);

   /// <summary>Sceglie che cosa deve diventare quel colore: tonalità, saturazione e luminosità della fascia si trovano da sole</summary>
   public Task ScegliDopo(FasciaTinte fascia) => ScegliColore(fascia, b => Valori is TonalitaColori t ? Cambiati(t, [b.Prima.Colore])[0] : b.Prima.Colore, Lingua.Istanza.F("regolazione.tonalita.dopo", Nome(fascia)),
      (t, colore) => t.ConDopo(fascia, colore));

   private async Task ScegliColore(FasciaTinte fascia, Func<BandaTinte, SKColor> adesso, string titolo, Func<TonalitaColori, SKColor, TonalitaColori> con)
   {
      if (!Puo || Colora || ChiediColore is null)
      {
         return;
      }

      ScegliFascia(fascia);
      if (Valori?.Banda(fascia) is BandaTinte banda)
      {
         await Chiedi(adesso(banda), titolo, (r, colore) => r is TonalitaColori t ? con(t, colore) : r);
      }
   }

   /// <summary>Sceglie da un colore la tinta e la saturazione che prende tutta l'immagine</summary>
   [RelayCommand]
   private async Task ScegliUnica()
   {
      if (Puo && Colora && ChiediColore is not null && Valori is TonalitaColori valori)
      {
         ConfermaInSospeso();
         await Chiedi(new TintaHsl(valori.Unica.Tonalita, valori.Unica.Saturazione, TintaHsl.Massimo / 2).Colore, Lingua.Istanza.T("regolazione.tonalita.unica", "Colore dell'immagine"), Con);
      }

      static RegolazioneLivello Con(RegolazioneLivello r, SKColor colore)
      {
         TintaHsl scelto = TintaHsl.Di(colore);
         return r is not TonalitaColori t ? r : t with { Unica = t.Unica with { Tonalita = TintaHsl.TintaDi(colore) ?? t.Unica.Tonalita, Saturazione = scelto.Saturazione } };
      }
   }

   private async Task Chiedi(SKColor prima, string titolo, Func<RegolazioneLivello, SKColor, RegolazioneLivello> con)
   {
      LasciaContagocce();
      Color? scelto = null;
      try
      {
         scelto = await ChiediColore!(Color.FromRgb(prima.Red, prima.Green, prima.Blue), titolo, colore => _regolazione.Prova(r => con(r, new SKColor(colore.R, colore.G, colore.B))));
         if (scelto is Color c && new SKColor(c.R, c.G, c.B) is SKColor nuovo && nuovo != prima)
         {
            _regolazione.Cambia(r => con(r, nuovo));
         }
      }
      finally
      {
         _regolazione.Prova(null);
      }
   }

   //Che cosa diventano dei colori con la regolazione intera
   private static SKColor[] Cambiati(TonalitaColori valori, IReadOnlyList<SKColor> colori)
   {
      using SKBitmap prima = new(new SKImageInfo(colori.Count, 1, SKColorType.Bgra8888, SKAlphaType.Premul)), dopo = new(prima.Info);
      for (int i = 0; i < colori.Count; i++)
      {
         prima.SetPixel(i, 0, colori[i]);
      }

      using SKCanvas tela = new(dopo);
      using SKColorFilter filtro = valori.Filtro();
      using SKPaint pennello = new() { ColorFilter = filtro, BlendMode = SKBlendMode.Src };
      tela.DrawBitmap(prima, 0, 0, pennello);
      return dopo.Pixels;
   }

   #endregion

   #region Cursori e barra colorati

   private static readonly SKColor[] _ruota = [.. Enumerable.Range(0, (ValoriTinta.Giro / PassoTinte) + 1).Select(i => SKColor.FromHsl(i * PassoTinte % ValoriTinta.Giro, 100, 50))];

   private static Color AColore(SKColor c) => Color.FromRgb(c.Red, c.Green, c.Blue);

   private static IBrush Pennello(SKColor c) => new ImmutableSolidColorBrush(AColore(c));

   private static IBrush Striscia(IReadOnlyList<SKColor> colori) => new ImmutableLinearGradientBrush([.. colori.Select((c, i) => new ImmutableGradientStop(i / (double)(colori.Count - 1), AColore(c)))],
      startPoint: RelativePoint.TopLeft, endPoint: new RelativePoint(1, 0, RelativeUnit.Relative));

   private static IBrush Giostra(IReadOnlyList<SKColor> colori) => new ImmutableConicGradientBrush([.. colori.Select((c, i) => new ImmutableGradientStop(i / (double)(colori.Count - 1), AColore(c)))]);

   /// <summary>La tinta di mezzo della fascia, o quella che prende tutta l'immagine</summary>
   private int Mezza => Colora ? Valori!.Unica.Tonalita : Limiti?.Centro is double centro ? (int)centro : 0;

   //La tinta della fascia dopo la rotazione: su lei si vede che cosa fanno gli altri due valori
   private int Girata => Colora ? Mezza : IntervalloTinte.Gradi(Mezza + (int)Tonalita.Valore);

   private IBrush? StrisciaTinte() => !Ha ? null : Striscia([.. Tinte(Colora ? 0 : Mezza - ValoriTinta.TonalitaMassima)]);

   private IBrush? StrisciaSaturazione() => !Ha ? null : !Colora && Fascia == FasciaTinte.Tutte
      ? Striscia([SKColor.FromHsl(0, 0, 50), SKColor.FromHsl(0, 60, 50), SKColor.FromHsl(60, 75, 50), SKColor.FromHsl(120, 90, 45), SKColor.FromHsl(215, 100, 50)])
      : Striscia([SKColor.FromHsl(0, 0, 50), SKColor.FromHsl(Girata, 100, 50)]);

   private IBrush? StrisciaLuminosita() => !Ha ? null : Striscia([SKColors.Black, Fascia == FasciaTinte.Tutte && !Colora ? new SKColor(128, 128, 128) : SKColor.FromHsl(Girata, 100, 50), SKColors.White]);

   private static IEnumerable<SKColor> Tinte(int da) => Enumerable.Range(0, (ValoriTinta.Giro / PassoTinte) + 1).Select(i => SKColor.FromHsl(IntervalloTinte.Gradi(da + (i * PassoTinte)), 100, 50));

   /// <summary>I colori della ruota da quel grado in poi, come sono e come diventano</summary>
   internal (IBrush Prima, IBrush Dopo) Barra(int da)
   {
      const int Passo = 3;
      SKColor[] prima = [.. Enumerable.Range(0, (ValoriTinta.Giro / Passo) + 1).Select(i => SKColor.FromHsl(IntervalloTinte.Gradi(da + (i * Passo)), 100, 50))];
      return (Striscia(prima), Striscia(Mostrati is TonalitaColori valori ? Cambiati(valori, prima) : prima));
   }

   /// <summary>Il colore che prende tutta l'immagine, sul campione da premere</summary>
   public IBrush? CampioneUnica => Colora && Mostrati is TonalitaColori valori ? Pennello(Cambiati(valori, [new SKColor(128, 128, 128)])[0]) : null;

   //I valori con quello che si sta provando nei campi o nella barra
   private TonalitaColori? Mostrati => Valori is not TonalitaColori valori ? null
      : (_prova is IntervalloTinte tinte && valori.Banda(Fascia) is BandaTinte banda ? valori.Con(Fascia, banda.Con(tinte)) : valori)
         .Con(Fascia, new ValoriTinta((int)Tonalita.Valore, (int)Saturazione.Valore, (int)Luminosita.Valore));

   //Il pannello aggiorna un campo dopo l'altro: i colori si rifanno una volta sola, alla fine
   private bool _inAggiornamento;

   private void AggiornaColori()
   {
      foreach (CampoRegolazione campo in Campi)
      {
         campo.AggiornaColori();
      }

      if (Mostrati is not TonalitaColori valori)
      {
         return;
      }

      SKColor[] prima = [.. valori.Bande.Select(b => b.Prima.Colore)], dopo = Cambiati(valori with { Colora = false }, [.. prima, .. _ruota]);
      foreach (VoceFascia voce in Fasce)
      {
         voce.Acceso = voce.Fascia == Fascia;
         voce.Modificato = valori.Modificata(voce.Fascia);
         voce.Prima = voce.Fascia == FasciaTinte.Tutte ? Giostra(_ruota) : Pennello(prima[(int)voce.Fascia - 1]);
         voce.Dopo = voce.Fascia == FasciaTinte.Tutte ? Giostra(dopo[prima.Length..]) : Pennello(dopo[(int)voce.Fascia - 1]);
      }

      OnPropertyChanged(nameof(CampioneUnica));
      Ridisegna?.Invoke();
   }

   /// <summary>I colori della barra sono cambiati</summary>
   public event Action? Ridisegna;

   #endregion

   #region Limiti della fascia

   /// <summary>I limiti della fascia, anche quelli che si stanno provando; null con tutte le tinte</summary>
   public IntervalloTinte? Limiti => !ConLimiti ? null : _prova ?? Valori?.Banda(Fascia)?.Tinte;

   /// <summary>I limiti a sinistra della barra: dove comincia a salire e dove è piena</summary>
   public string LimitiSinistra => Limiti is IntervalloTinte t ? $"{t.Inizio}° / {t.Pieno}°" : string.Empty;

   /// <summary>I limiti a destra: dove finisce di essere piena e dove l'effetto è finito</summary>
   public string LimitiDestra => Limiti is IntervalloTinte t ? $"{t.FinePieno}° \\ {t.Fine}°" : string.Empty;

   /// <summary>Fa vedere quei limiti sul quadro; valgono con <see cref="ConfermaLimiti"/></summary>
   public void ProvaLimiti(IntervalloTinte limiti)
   {
      if (PuoLimiti)
      {
         _prova = limiti;
         _regolazione.Prova(r => ConTinte(r, limiti));
         AggiornaLimiti();
      }
   }

   public void ConfermaLimiti()
   {
      if (_prova is IntervalloTinte limiti)
      {
         _prova = null;
         if (limiti != Valori?.Banda(Fascia)?.Tinte)
         {
            _regolazione.Cambia(r => ConTinte(r, limiti));
         }

         _regolazione.Prova(null);
         AggiornaLimiti();
      }
   }

   public void AnnullaLimiti()
   {
      if (_prova is not null)
      {
         _prova = null;
         _regolazione.Prova(null);
         AggiornaLimiti();
      }
   }

   /// <summary>Con le frecce: più volte di seguito è una modifica sola</summary>
   public void GiraLimiti(int gradi)
   {
      if (PuoLimiti && _prova is null)
      {
         _regolazione.Cambia(r => r is TonalitaColori t && t.Banda(Fascia) is BandaTinte banda ? t.Con(Fascia, banda.Con(banda.Tinte.Sposta(gradi))) : r, _frecce);
      }
   }

   private static readonly object _frecce = new();

   /// <summary>La fascia prende le tinte che non aveva</summary>
   [RelayCommand]
   public void InvertiFascia()
   {
      if (PuoLimiti)
      {
         _regolazione.ConfermaInSospeso();
         _regolazione.Cambia(r => r is TonalitaColori t && t.Banda(Fascia) is BandaTinte banda ? t.Con(Fascia, banda.Con(banda.Tinte.Inversi())) : r);
      }
   }

   internal void InTrascinamento(bool si) => _regolazione.InTrascinamento(si);

   private RegolazioneLivello ConTinte(RegolazioneLivello r, IntervalloTinte tinte) =>
      r is TonalitaColori t && t.Banda(Fascia) is BandaTinte banda ? t.Con(Fascia, banda.Con(tinte)) : r;

   private void AggiornaLimiti()
   {
      OnPropertyChanged(nameof(Limiti));
      OnPropertyChanged(nameof(NomeFascia));
      OnPropertyChanged(nameof(LimitiSinistra));
      OnPropertyChanged(nameof(LimitiDestra));
      AggiornaColori();
   }

   #endregion

   #region Sull'immagine

   //Quanti punti dello schermo servono per cambiare di uno
   private const double PuntiPerUnita = 4;

   private (double Valore, CampoRegolazione Campo)? _trascinato;
   private (IntervalloTinte Limiti, StrumentoTinte Come)? _preso;

   /// <summary>Che cosa fa il mouse sul quadro</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(SullImmagine), nameof(Scegliendo), nameof(Aggiungendo), nameof(Togliendo))]
   public partial StrumentoTinte Strumento { get; private set; }

   public bool SullImmagine => Strumento == StrumentoTinte.SullImmagine;

   public bool Scegliendo => Strumento == StrumentoTinte.Scegli;

   public bool Aggiungendo => Strumento == StrumentoTinte.Aggiungi;

   public bool Togliendo => Strumento == StrumentoTinte.Togli;

   public override StandardCursorType? Puntatore => SullImmagine ? StandardCursorType.SizeWestEast : StandardCursorType.Cross;

   /// <summary>Accende uno strumento, o lo spegne se è già acceso</summary>
   [RelayCommand]
   public void UsaStrumento(StrumentoTinte strumento)
   {
      bool accende = (strumento == StrumentoTinte.SullImmagine ? Puo : PuoLimiti) && Strumento != strumento;
      LasciaContagocce();
      if (accende && Prende(strumento == StrumentoTinte.SullImmagine
             ? Lingua.Istanza.T("regolazione.tonalita.sullImmagine.acceso", "Trascina a destra o a sinistra un colore dell'immagine: più o meno saturo · Con Ctrl cambia la tonalità · Esc: spegne lo strumento")
             : Lingua.Istanza.T("regolazione.tonalita.contagocce.acceso", "Clicca sull'immagine una tinta: trascinando si prova · Shift: aggiunge · Alt: toglie · Esc: spegne il contagocce")))
      {
         Strumento = strumento;
      }
   }

   //I contagocce del nero, del grigio e del bianco sono di altre regolazioni
   public override void UsaContagocce(PuntoToni punto) => _regolazione.Avvisa(Lingua.Istanza.T("regolazione.tonalita.contagocce.altri", "Tonalità/saturazione ha i suoi contagocce, che scelgono le tinte di una fascia"));

   public override void LasciaContagocce()
   {
      _ = FermaProva();
      Strumento = StrumentoTinte.Nessuno;
      base.LasciaContagocce();
   }

   public override bool AnnullaContagocce() => FermaProva() || base.AnnullaContagocce();

   private bool FermaProva()
   {
      if (_trascinato is null && _preso is null)
      {
         return false;
      }

      _trascinato?.Campo.Annulla();
      _trascinato = null;
      _preso = null;
      AnnullaLimiti();
      return true;
   }

   public override bool PremiQuadro(Point punto, KeyModifiers tasti)
   {
      if (Strumento == StrumentoTinte.Nessuno || !Guarda() || ColoreIn(punto) is not SKColor colore)
      {
         return false;
      }

      ConfermaInSospeso();
      int? tinta = TintaHsl.TintaDi(colore);
      if (tinta is null && !(SullImmagine && Colora))
      {
         _regolazione.Avvisa(Lingua.Istanza.T("regolazione.tonalita.grigio", "Questo punto è un grigio: non ha una tinta"));
         return false;
      }

      if (SullImmagine)
      {
         if (!Colora && Valori is TonalitaColori valori)
         {
            ScegliFascia(valori.FasciaDi(tinta!.Value));
         }

         _regolazione.AltroValore();
         CampoRegolazione campo = tasti.HasFlag(KeyModifiers.Control) ? Tonalita : Saturazione;
         _trascinato = (campo.Valore, campo);
         return true;
      }

      if (Limiti is not IntervalloTinte limiti)
      {
         return false;
      }

      _preso = (limiti, tasti.HasFlag(KeyModifiers.Shift) ? StrumentoTinte.Aggiungi : tasti.HasFlag(KeyModifiers.Alt) ? StrumentoTinte.Togli : Strumento);
      ProvaTinta(tinta!.Value);
      return true;
   }

   public override void TrascinaQuadro(Point punto, Vector spostamento)
   {
      if (_trascinato is (double valore, CampoRegolazione campo) && _documento() is DocumentoViewModel documento)
      {
         campo.Prova(valore + (spostamento.X * documento.Fattore / PuntiPerUnita));
      }
      else if (_preso is not null && ColoreIn(punto) is SKColor colore && TintaHsl.TintaDi(colore) is int tinta)
      {
         ProvaTinta(tinta);
      }
   }

   public override void RilasciaQuadro()
   {
      _trascinato?.Campo.Conferma();
      _trascinato = null;
      if (_preso is not null)
      {
         _preso = null;
         ConfermaLimiti();
      }
   }

   private void ProvaTinta(int tinta)
   {
      if (_preso is (IntervalloTinte limiti, StrumentoTinte come))
      {
         ProvaLimiti(come switch
         {
            StrumentoTinte.Aggiungi => limiti.Con(tinta),
            StrumentoTinte.Togli => limiti.Senza(tinta),
            _ => limiti.ConCentro(tinta)
         });
      }
   }

   #endregion

   #region Menu

   /// <summary>Le voci di Tonalità/saturazione nel menu ☰</summary>
   public IReadOnlyList<VoceMenu> VociMenu(Func<string, bool, VoceMenu> voce)
   {
      VoceMenu subito = voce("layer.adjustment.hue.autoOnImage", true);
      subito.Spuntata = SubitoSullImmagine?.Invoke() == true;
      return [voce("layer.adjustment.hue.resetRange", FasciaModificata), voce("layer.adjustment.hue.invertRange", PuoLimiti), voce("layer.adjustment.hue.prominent", Puo && !Colora), subito, VoceMenu.Separatore];
   }

   #endregion

   #region Dal pannello

   protected override void AltriLivelli() => Fascia = FasciaTinte.Tutte;

   protected override void AltriValori() => _prova = null;

   protected override void LivelloScelto()
   {
      if (SubitoSullImmagine?.Invoke() == true)
      {
         UsaStrumento(StrumentoTinte.SullImmagine);
      }
   }

   internal override void ConfermaInSospeso()
   {
      base.ConfermaInSospeso();
      ConfermaLimiti();
   }

   internal override void Lascia()
   {
      base.Lascia();
      _prova = null;
      _trascinato = null;
      _preso = null;
   }

   internal override void Annulla()
   {
      base.Annulla();
      AnnullaLimiti();
   }

   internal override void Aggiorna()
   {
      _inAggiornamento = true;
      base.Aggiorna();
      _inAggiornamento = false;
      AggiornaColori();
   }

   internal override void AggiornaTesti()
   {
      base.AggiornaTesti();
      foreach (VoceFascia voce in Fasce)
      {
         voce.AggiornaTesti();
      }
   }

   #endregion

   #region Non servono

   //I tre contagocce dei toni qui non ci sono
   protected override RegolazioneLivello DalColore(RegolazioneLivello valori, PuntoToni punto, SKColor colore) => valori;

   protected override string Descrivi(PuntoToni punto) => string.Empty;

   protected override IBrush TintaDi(PuntoToni punto) => Brushes.Transparent;

   #endregion
}
