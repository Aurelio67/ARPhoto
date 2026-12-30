using System.Globalization;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using Dock.Model.Mvvm.Controls;
using SkiaSharp;

namespace ARPhoto.ViewModels.Documenti;

/// <summary>
/// Scheda di un documento: mostra l'immagine composta dai livelli sul tavolo di lavoro,
/// con zoom e spostamento della vista e il titolo "nome @ zoom (livello, RGB/8)".
/// La vista è descritta dallo zoom e dal punto del documento che sta al centro del tavolo:
/// così non dipende dalle dimensioni della finestra, che la View comunica con <see cref="ImpostaVista"/>.
/// </summary>
public sealed partial class DocumentoViewModel : Document, IDisposable
{
   /// <summary>Passi dello zoom (Ingrandisci, Riduci, clic dello strumento zoom, rotellina)</summary>
   public static readonly double[] PassiZoom =
   [
      0.01, 0.02, 0.03, 0.04, 0.05, 0.0625, 1.0 / 12, 0.125, 1.0 / 6, 0.25, 1.0 / 3, 0.5, 2.0 / 3,
      1, 1.5, 2, 3, 4, 5, 6, 7, 8, 12, 16, 24, 32, 64
   ];

   /// <summary>Zoom minimo e massimo</summary>
   public const double ZoomMinimo = 0.01, ZoomMassimo = 64;

   /// <summary>Del quadro resta sempre in vista almeno questo, anche spingendolo fuori col trascinamento</summary>
   public const double ParteSempreInVista = 100;

   //Spazio del tavolo prima di conoscere quello vero (anteprima dell'IDE)
   private Size _vista = new(1400, 800);
   private double _scala = 1;
   private bool _vistaImpostata;

   //Mentre si avvisano i cambi, le barre di scorrimento adattano il valore al nuovo massimo e lo rimandano indietro: si ignora
   private bool _avvisando;

   //Stato di prova che il quadro mostra al posto del documento
   private StatoDocumento? _anteprima;

   public DocumentoViewModel(Documento documento, string nome)
   {
      Documento = documento;
      Nome = nome;
      Immagine = NuovaImmagine();
      AggiornaImmagine();

      //La cronologia parte qui se chi ha creato il documento non l'ha già fatta partire (Nuovo documento dallo stato)
      documento.AvviaCronologia(
         documento.Percorso is null ? Lingua.Istanza.T("cronologia.nuovo", "Nuovo") : Lingua.Istanza.T("cronologia.apri", "Apri"),
         documento.Percorso is null ? "file.new" : "file.open",
         nome);
      documento.Cambiato += DocumentoCambiato;
      documento.AttivoCambiato += SelezioneCambiata;
      documento.Cronologia.Cambiata += CronologiaCambiata;

      CentroX = documento.Larghezza / 2.0;
      CentroY = documento.Altezza / 2.0;
      Zoom = ZoomAdatto(massimo: 1);
      AggiornaTitolo();
   }

   public Documento Documento { get; }

   /// <summary>Nome della scheda: il nome del file o "Senza titolo-N"</summary>
   public string Nome { get; private set; }

   /// <summary>File da cui viene il documento (null se è nuovo)</summary>
   public string? Percorso => Documento.Percorso;

   /// <summary>Suggerimento della scheda: il percorso completo, per distinguere file con lo stesso nome</summary>
   public string Suggerimento => Percorso ?? Nome;

   public int Larghezza => Documento.Larghezza;

   public int Altezza => Documento.Altezza;

   /// <summary>Pixel per pollice</summary>
   public double Risoluzione => Documento.Risoluzione;

   /// <summary>L'immagine composta da tutti i livelli visibili, quella che si vede sul quadro (cambia se cambiano le dimensioni)</summary>
   [ObservableProperty]
   public partial WriteableBitmap Immagine { get; private set; }

   /// <summary>Chi prende i clic sul quadro al posto dello strumento, per esempio un contagocce del pannello Proprietà; null = nessuno</summary>
   [ObservableProperty]
   public partial IScelteSulQuadro? Scelte { get; set; }

   /// <summary>Il documento o la sua cronologia sono cambiati (operazione, annulla, clic nella cronologia): dimensioni, immagine, titolo</summary>
   public event Action? ContenutoCambiato;

   /// <summary>Lo zoom cambia (titolo, barra di stato)</summary>
   public event Action? VistaCambiata;

   /// <summary>
   /// Si chiede di chiudere la scheda (anche con la crocetta) ma ci sono modifiche non salvate:
   /// la chiusura si ferma e chi ascolta chiede cosa fare
   /// </summary>
   public event Action<DocumentoViewModel>? ChiusuraDaConfermare;

   /// <summary>Com'erano visibili i livelli prima di Mostra solo questo livello, per ritrovarli ripetendo il comando</summary>
   public IReadOnlyList<bool>? VisibilitaPrima { get; set; }

   /// <summary>Quali livelli mostra il pannello Livelli: ogni documento ha il suo filtro, finché è aperto</summary>
   public FiltroLivelli Filtro { get; set; } = new();

   /// <summary>Posti dal basso dei livelli che il pannello mostra: i comandi che scelgono i livelli si muovono fra loro</summary>
   public IReadOnlyList<int> Mostrati => Filtro.Mostrati(Visto);

   /// <summary>La domanda sulle modifiche ha già avuto risposta: la scheda si chiude senza chiedere di nuovo</summary>
   public bool ChiusuraConfermata { get; set; }

   /// <summary>Il documento è stato scritto nel file: prende nome e percorso del file e non è più modificato</summary>
   public void SalvatoIn(string percorso)
   {
      Documento.Percorso = Path.GetFullPath(percorso);
      Documento.Modificato = false;
      if (Cronologia.Opzioni.IstantaneaAlSalvataggio)
      {
         _ = Documento.Cronologia.NuovaIstantanea(DateTime.Now.ToString("T", CultureInfo.CurrentCulture));
      }

      Nome = Path.GetFileName(percorso);
      OnPropertyChanged(nameof(Nome));
      OnPropertyChanged(nameof(Percorso));
      OnPropertyChanged(nameof(Suggerimento));
      AggiornaTitolo();
   }

   /// <summary>Dock chiede se la scheda si può chiudere: con modifiche non salvate prima si chiede</summary>
   public override bool OnClose()
   {
      if (Documento.Modificato && !ChiusuraConfermata && ChiusuraDaConfermare is not null)
      {
         ChiusuraDaConfermare(this);
         return false;
      }

      return base.OnClose();
   }

   #region Vista

   /// <summary>1 = un pixel del documento per un pixel dello schermo</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(TestoZoom), nameof(PixelNitidi))]
   public partial double Zoom { get; private set; }

   /// <summary>Punto del documento (in pixel) che sta al centro del tavolo</summary>
   public double CentroX { get; private set; }

   public double CentroY { get; private set; }

   /// <summary>Punti dello schermo (DIP) per ogni pixel del documento: lo zoom diviso la scala dello schermo</summary>
   public double Fattore => Zoom / _scala;

   /// <summary>Dimensioni del quadro sul tavolo</summary>
   public double LarghezzaVista => Larghezza * Fattore;

   public double AltezzaVista => Altezza * Fattore;

   /// <summary>Angolo in alto a sinistra del quadro sul tavolo, allineato ai pixel dello schermo perché al 100% resti nitido</summary>
   public double SinistraVista => AlPixel(_vista.Width / 2 - CentroX * Fattore);

   public double AltoVista => AlPixel(_vista.Height / 2 - CentroY * Fattore);

   /// <summary>Oltre il 100% i pixel si vedono come quadretti netti, sotto si sfumano per non perdere dettagli</summary>
   public bool PixelNitidi => Zoom > 1;

   public string TestoZoom => FormattaZoom(Zoom);

   public string TestoDimensioni => $"{Larghezza} × {Altezza} px ({Risoluzione.ToString("0.#", CultureInfo.CurrentCulture)} ppi)";

   #region Barre di scorrimento

   //Il quadro scorre da quando ne resta in vista solo ParteSempreInVista a sinistra a quando ne resta solo quella a destra
   public double ScorrimentoMassimoX => Math.Max(0, LarghezzaVista + _vista.Width - 2 * ParteSempreInVista);

   public double ScorrimentoMassimoY => Math.Max(0, AltezzaVista + _vista.Height - 2 * ParteSempreInVista);

   public double LarghezzaTavolo => _vista.Width;

   public double AltezzaTavolo => _vista.Height;

   /// <summary>Posizione della barra orizzontale: 0 con il quadro tutto a destra</summary>
   public double ScorrimentoX
   {
      get => _vista.Width - ParteSempreInVista - (_vista.Width / 2 - CentroX * Fattore);
      set
      {
         if (!_avvisando)
         {
            SpostaVista(ScorrimentoX - value, 0);
         }
      }
   }

   public double ScorrimentoY
   {
      get => _vista.Height - ParteSempreInVista - (_vista.Height / 2 - CentroY * Fattore);
      set
      {
         if (!_avvisando)
         {
            SpostaVista(0, ScorrimentoY - value);
         }
      }
   }

   #endregion

   /// <summary>
   /// La View comunica lo spazio del tavolo e la scala dello schermo. La prima volta il documento si adatta
   /// allo spazio vero, senza superare il 100%
   /// </summary>
   public void ImpostaVista(Size dimensioni, double scala)
   {
      if (dimensioni.Width < 1 || dimensioni.Height < 1 || (dimensioni == _vista && scala == _scala && _vistaImpostata))
      {
         return;
      }

      _vista = dimensioni;
      _scala = scala > 0 ? scala : 1;
      if (!_vistaImpostata)
      {
         _vistaImpostata = true;
         AdattaAlloSchermo(massimo: 1);
         return;
      }

      Limita();
      NotificaVista();
   }

   /// <summary>Zoom al valore dato, tenendo fermo il punto del tavolo indicato (di solito sotto il puntatore; null = il centro)</summary>
   public void ImpostaZoom(double zoom, Point? punto = null)
   {
      zoom = Math.Clamp(zoom, ZoomMinimo, ZoomMassimo);
      Point p = punto ?? new Point(_vista.Width / 2, _vista.Height / 2);

      //Il punto del documento sotto p resta sotto p anche dopo lo zoom
      double fattoreNuovo = zoom / _scala;
      double docX = CentroX + (p.X - _vista.Width / 2) / Fattore;
      double docY = CentroY + (p.Y - _vista.Height / 2) / Fattore;
      CentroX = docX - (p.X - _vista.Width / 2) / fattoreNuovo;
      CentroY = docY - (p.Y - _vista.Height / 2) / fattoreNuovo;
      Zoom = zoom;
      Limita();
      NotificaVista();
   }

   /// <summary>Passo successivo (o precedente) della scala dello zoom</summary>
   public void PassoZoom(bool ingrandisci, Point? punto = null)
   {
      //Margine sui confronti: da 76,92% (adatta) si va a 100%, da 100% a 150%
      double zoom = ingrandisci
         ? PassiZoom.FirstOrDefault(z => z > Zoom * 1.001, ZoomMassimo)
         : PassiZoom.LastOrDefault(z => z < Zoom / 1.001, ZoomMinimo);
      ImpostaZoom(zoom, punto);
   }

   /// <summary>Tutto il documento in vista e al centro (massimo: per l'apertura, al più 100%)</summary>
   public void AdattaAlloSchermo(double massimo = ZoomMassimo)
   {
      CentroX = Larghezza / 2.0;
      CentroY = Altezza / 2.0;
      ImpostaZoom(ZoomAdatto(massimo));
   }

   /// <summary>Il documento riempie il tavolo: il lato corto entra tutto, l'altro può uscire</summary>
   public void RiempiLoSchermo()
   {
      (double spazioX, double spazioY) = SpazioUtile();
      CentroX = Larghezza / 2.0;
      CentroY = Altezza / 2.0;
      ImpostaZoom(Math.Max(spazioX / Larghezza, spazioY / Altezza) * _scala);
   }

   /// <summary>
   /// Dimensioni di stampa: un pollice del documento diventa un pollice dello schermo
   /// (il pollice logico di Windows, 96 punti; la misura vera dipende dal monitor)
   /// </summary>
   public void DimensioniDiStampa() => ImpostaZoom(96.0 / Risoluzione * _scala);

   /// <summary>Sposta la vista di tanti punti dello schermo (trascinamento della mano, rotellina, barre)</summary>
   public void SpostaVista(double dx, double dy)
   {
      if (dx == 0 && dy == 0)
      {
         return;
      }

      CentroX -= dx / Fattore;
      CentroY -= dy / Fattore;
      Limita();
      NotificaVista();
   }

   /// <summary>Dal punto del tavolo al pixel del documento</summary>
   public Point PuntoDocumento(Point tavolo) =>
      new(CentroX + (tavolo.X - _vista.Width / 2) / Fattore, CentroY + (tavolo.Y - _vista.Height / 2) / Fattore);

   /// <summary>Zoom in percentuale per la barra di stato e il titolo: 76,92%, 100%, 6,25%</summary>
   public static string FormattaZoom(double zoom) =>
      (zoom * 100).ToString(zoom * 100 >= 100 ? "0.#" : "0.##", CultureInfo.CurrentCulture) + "%";

   /// <summary>Legge uno zoom scritto dall'utente ("150", "66,7 %", "200%"); null se non è un numero</summary>
   public static double? LeggiZoom(string? testo)
   {
      string pulito = (testo ?? string.Empty).Replace("%", string.Empty).Trim();
      return double.TryParse(pulito, NumberStyles.Float, CultureInfo.CurrentCulture, out double valore)
             || double.TryParse(pulito, NumberStyles.Float, CultureInfo.InvariantCulture, out valore)
         ? valore / 100
         : null;
   }

   //Il lato più vincolante decide; il documento resta un po' staccato dai bordi del tavolo
   private double ZoomAdatto(double massimo)
   {
      (double spazioX, double spazioY) = SpazioUtile();
      return Math.Clamp(Math.Min(spazioX / Larghezza, spazioY / Altezza) * _scala, ZoomMinimo, massimo);
   }

   private (double X, double Y) SpazioUtile() => (Math.Max(1, _vista.Width - 40), Math.Max(1, _vista.Height - 40));

   //Del quadro resta in vista almeno ParteSempreInVista per lato (o tutto, se è più piccolo)
   private void Limita()
   {
      CentroX = LimitaAsse(CentroX, Larghezza, _vista.Width);
      CentroY = LimitaAsse(CentroY, Altezza, _vista.Height);
   }

   private double LimitaAsse(double centro, int lato, double spazio)
   {
      double resta = Math.Min(ParteSempreInVista, lato * Fattore);
      double sinistra = spazio / 2 - centro * Fattore;
      sinistra = Math.Clamp(sinistra, resta - lato * Fattore, spazio - resta);
      return (spazio / 2 - sinistra) / Fattore;
   }

   private double AlPixel(double valore) => Math.Round(valore * _scala) / _scala;

   private void NotificaVista()
   {
      _avvisando = true;
      try
      {
         AvvisaVista();
      }
      finally
      {
         _avvisando = false;
      }
   }

   private void AvvisaVista()
   {
      OnPropertyChanged(nameof(LarghezzaVista));
      OnPropertyChanged(nameof(AltezzaVista));
      OnPropertyChanged(nameof(SinistraVista));
      OnPropertyChanged(nameof(AltoVista));
      //Prima le misure delle barre, poi la posizione: così il valore nuovo entra già nel massimo nuovo
      OnPropertyChanged(nameof(LarghezzaTavolo));
      OnPropertyChanged(nameof(AltezzaTavolo));
      OnPropertyChanged(nameof(ScorrimentoMassimoX));
      OnPropertyChanged(nameof(ScorrimentoMassimoY));
      OnPropertyChanged(nameof(ScorrimentoX));
      OnPropertyChanged(nameof(ScorrimentoY));
   }

   partial void OnZoomChanged(double value)
   {
      AggiornaTitolo();
      VistaCambiata?.Invoke();
   }

   #endregion

   private WriteableBitmap NuovaImmagine() =>
      new(new PixelSize(Documento.Larghezza, Documento.Altezza), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);

   //Stato nuovo del documento: se cambiano le dimensioni (rotazione di 90°) l'immagine si rifà e il documento torna al centro, con lo stesso zoom
   private void DocumentoCambiato()
   {
      _anteprima = null;
      _inCorso = null;
      //L'immagine si ricompone comunque
      _ = LasciaMaschera();
      if (Immagine.PixelSize.Width != Larghezza || Immagine.PixelSize.Height != Altezza)
      {
         WriteableBitmap vecchia = Immagine;
         Immagine = NuovaImmagine();
         vecchia.Dispose();
         CentroX = Larghezza / 2.0;
         CentroY = Altezza / 2.0;
         OnPropertyChanged(nameof(Larghezza));
         OnPropertyChanged(nameof(Altezza));
         OnPropertyChanged(nameof(TestoDimensioni));
         Limita();
         NotificaVista();
      }

      AggiornaImmagine();
      //L'immagine è la stessa con i pixel nuovi: chi la mostra deve ridisegnarla
      OnPropertyChanged(nameof(Immagine));
      AggiornaTitolo();
      ContenutoCambiato?.Invoke();
   }

   //Annullando fino allo stato salvato sparisce l'asterisco; con un altro livello attivo cambia il nome nel titolo
   private void CronologiaCambiata()
   {
      AggiornaTitolo();
      ContenutoCambiato?.Invoke();
   }

   /// <summary>
   /// Il quadro mostra uno stato di prova senza che il documento cambi (righe trascinate nel pannello Livelli); null = torna il documento.
   /// Lo stato deve avere le stesse dimensioni e usare le bitmap del documento
   /// </summary>
   public void MostraAnteprima(StatoDocumento? stato)
   {
      if (stato != _anteprima)
      {
         _anteprima = stato;
         Ridisegna();
      }
   }

   private StatoDocumento? _inCorso;

   /// <summary>Lo stato che mostrano i pannelli: quello del documento o, con la finestra di un livello di riempimento aperta, come diventerebbe</summary>
   public StatoDocumento Visto => _inCorso ?? Documento.Stato;

   /// <summary>È cambiato <see cref="Visto"/> ma non il documento</summary>
   public event Action? VistoCambiato;

   /// <summary>
   /// Un'operazione che si sta ancora scegliendo si vede già sul quadro e nei pannelli, senza che il documento cambi; null = torna il documento.
   /// Finché dura non si possono dare comandi: i pannelli mostrano livelli che il documento può non avere
   /// </summary>
   /// <param name="quadro">Che cosa mostra il quadro, se non la stessa cosa</param>
   public void MostraInCorso(StatoDocumento? stato, StatoDocumento? quadro)
   {
      MostraAnteprima(quadro);
      if (stato != _inCorso)
      {
         _inCorso = stato;
         VistoCambiato?.Invoke();
      }
   }

   /// <summary>Ricompone i livelli e aggiorna l'immagine sul quadro</summary>
   public void AggiornaImmagine()
   {
      //Skia disegna direttamente nella memoria dell'immagine mostrata, senza copie intermedie
      //Mentre i calcoli paralleli lavorano la finestra non deve ridisegnarsi: aspetterebbe questa immagine, che è bloccata finché non hanno finito
      using Dispatcher.DispatcherProcessingDisabled fermo = Dispatcher.UIThread.DisableProcessing();
      using ILockedFramebuffer memoria = Immagine.Lock();
      using SKBitmap destinazione = new();
      _ = destinazione.InstallPixels(new SKImageInfo(Larghezza, Altezza, SKColorType.Bgra8888, SKAlphaType.Premul), memoria.Address, memoria.RowBytes);
      if (VistaMaschera != VistaMaschera.Sola)
      {
         (_anteprima ?? Documento.Stato).ComponiSu(destinazione);
      }

      if (VistaMaschera != VistaMaschera.Nessuna && MascheraDaVedere is MascheraLivello maschera)
      {
         MascheraLivelli.Mostra(destinazione, maschera, VistaMaschera == VistaMaschera.Sovrapposta ? ColoreMaschera : null);
      }
   }

   //Nome @ zoom (il livello selezionato, se è uno solo e non è lo Sfondo, metodo colore/profondità) e * se ci sono modifiche da salvare
   private void AggiornaTitolo()
   {
      Livello? attivo = Documento.Stato.Selezionati.Count == 1 ? Documento.LivelloAttivo : null;
      string livello = attivo is { Sfondo: false } ? attivo.Nome + ", " : string.Empty;
      Title = $"{Nome} @ {TestoZoom} ({livello}{(MascheraAttiva ? Lingua.Istanza.T("livelli.maschera.titolo", "Maschera di livello") : "RGB")}/8){(Documento.Modificato ? " *" : string.Empty)}";
   }

   public void Dispose()
   {
      Documento.Cambiato -= DocumentoCambiato;
      Documento.AttivoCambiato -= SelezioneCambiata;
      Documento.Cronologia.Cambiata -= CronologiaCambiata;
      Immagine.Dispose();
      Documento.Dispose();
   }

   /// <summary>Documento nuovo con lo Sfondo bianco</summary>
   public static DocumentoViewModel Nuovo(string nome, int larghezza, int altezza, double risoluzione) =>
      Nuovo(nome, new FormatoDocumento { Larghezza = larghezza, Altezza = altezza, Risoluzione = risoluzione });

   /// <summary>Documento nuovo nel formato scelto: Sfondo pieno di colore, o "Livello 1" vuoto se lo sfondo è trasparente</summary>
   public static DocumentoViewModel Nuovo(string nome, FormatoDocumento formato)
   {
      SKColor colore = formato.Sfondo switch
      {
         Enums.ContenutoSfondo.Nero => SKColors.Black,
         Enums.ContenutoSfondo.Trasparente => SKColors.Transparent,
         Enums.ContenutoSfondo.Personale when SKColor.TryParse(formato.ColorePersonale, out SKColor letto) => letto.WithAlpha(255),
         _ => SKColors.White
      };
      string livello = colore.Alpha == 255 ? Lingua.Istanza.T("livello.sfondo", "Sfondo") : Lingua.Istanza.F("livello.nome", 1);
      return new(Documento.Nuovo(formato.LarghezzaPixel, formato.AltezzaPixel, formato.Risoluzione, livello, colore), nome);
   }
}
