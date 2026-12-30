using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ARPhoto.Modello;
using ARPhoto.ViewModels;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.Views.Documenti;

/// <summary>
/// Il documento sul tavolo di lavoro: il quadro con l'immagine composta dai livelli.
/// Qui arrivano rotellina e trascinamenti della vista:
/// rotellina = scorre (Shift in orizzontale), Ctrl o Alt + rotellina = zoom sotto il puntatore,
/// barra spaziatrice o tasto centrale o strumento Mano = trascina la vista,
/// strumento Zoom (o barra spaziatrice con Ctrl/Alt) = clic per un passo, trascinamento a destra/sinistra per uno zoom continuo.
/// </summary>
public partial class DocumentoView : UserControl
{
   //Quanto scorre la vista per uno scatto della rotellina
   private const double ScattoRotellina = 60;

   //Oltre questi punti un clic dello zoom diventa un trascinamento continuo
   private const double SogliaTrascinamento = 4;

   private DocumentoViewModel? _documento;
   private MainWindowViewModel? _finestra;
   private Operazione _operazione;
   private Point _inizio, _ultimo;
   private double _zoomIniziale;
   private bool _riduci, _trascinato;

   private enum Operazione
   {
      Nessuna,
      Sposta,
      Zoom,
      Scelta
   }

   public DocumentoView()
   {
      InitializeComponent();
      Tavolo.SizeChanged += (_, _) => ComunicaVista();
      Tavolo.PointerWheelChanged += Tavolo_PointerWheelChanged;
      Tavolo.PointerPressed += Tavolo_PointerPressed;
      Tavolo.PointerMoved += Tavolo_PointerMoved;
      Tavolo.PointerReleased += Tavolo_PointerReleased;
      Tavolo.PointerCaptureLost += (_, _) => FineOperazione();
      DragDrop.SetAllowDrop(Tavolo, true);
      Tavolo.AddHandler(DragDrop.DragOverEvent, Stile_DragOver);
      Tavolo.AddHandler(DragDrop.DropEvent, Stile_Drop);
   }

   protected override void OnDataContextChanged(EventArgs e)
   {
      base.OnDataContextChanged(e);
      if (_documento is not null)
      {
         _documento.PropertyChanged -= Documento_PropertyChanged;
      }

      _documento = DataContext as DocumentoViewModel;
      if (_documento is not null)
      {
         _documento.PropertyChanged += Documento_PropertyChanged;
      }

      AggiornaInterpolazione();
      ComunicaVista();
   }

   protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
   {
      base.OnAttachedToVisualTree(e);
      _finestra = TopLevel.GetTopLevel(this)?.DataContext as MainWindowViewModel
                  ?? (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow?.DataContext as MainWindowViewModel;
      if (_finestra is not null)
      {
         _finestra.PropertyChanged += Finestra_PropertyChanged;
      }

      if (TopLevel.GetTopLevel(this) is TopLevel livello)
      {
         livello.ScalingChanged += Livello_ScalingChanged;
      }

      ComunicaVista();
      AggiornaCursore(KeyModifiers.None);
   }

   protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
   {
      base.OnDetachedFromVisualTree(e);
      if (_finestra is not null)
      {
         _finestra.PropertyChanged -= Finestra_PropertyChanged;
         _finestra = null;
      }

      if (TopLevel.GetTopLevel(this) is TopLevel livello)
      {
         livello.ScalingChanged -= Livello_ScalingChanged;
      }
   }

   /// <summary>Il fuoco sul tavolo, fuori dai campi di testo: valgono la barra spaziatrice e le lettere degli strumenti</summary>
   public bool PrendiFuoco() => Tavolo.Focus();

   private void Livello_ScalingChanged(object? sender, EventArgs e) => ComunicaVista();

   //Lo stesso documento può stare in due viste (area di lavoro e solo documento, che le sta sopra): comanda quella in primo piano
   private void ComunicaVista()
   {
      bool inSoloDocumento = this.GetVisualAncestors().OfType<Control>().Any(c => c.Classes.Contains("soloDocumento"));
      if (_documento is not null && IsEffectivelyVisible && Tavolo.Bounds.Width > 0 && Tavolo.Bounds.Height > 0
          && (_finestra is null || _finestra.SoloDocumento == inSoloDocumento))
      {
         _documento.ImpostaVista(Tavolo.Bounds.Size, TopLevel.GetTopLevel(this)?.RenderScaling ?? 1);
      }
   }

   private void Documento_PropertyChanged(object? sender, PropertyChangedEventArgs e)
   {
      if (e.PropertyName == nameof(DocumentoViewModel.PixelNitidi))
      {
         AggiornaInterpolazione();
      }
      else if (e.PropertyName == nameof(DocumentoViewModel.Immagine))
      {
         //Stessa immagine con i pixel cambiati (annulla, rotazione): il controllo non se ne accorge da solo
         Immagine.InvalidateVisual();
      }
      else if (e.PropertyName == nameof(DocumentoViewModel.Scelte))
      {
         AggiornaCursore(_finestra?.ModificatoriVista ?? KeyModifiers.None);
      }
   }

   private void Finestra_PropertyChanged(object? sender, PropertyChangedEventArgs e)
   {
      if (e.PropertyName is nameof(MainWindowViewModel.ManoTemporanea) or nameof(MainWindowViewModel.StrumentoAttivo)
          or nameof(MainWindowViewModel.ModificatoriVista))
      {
         AggiornaCursore(_finestra?.ModificatoriVista ?? KeyModifiers.None);
      }
      else if (e.PropertyName == nameof(MainWindowViewModel.SoloDocumento))
      {
         //Dopo che la disposizione si è aggiornata: lo spazio giusto è quello nuovo
         Dispatcher.UIThread.Post(ComunicaVista, DispatcherPriority.Background);
      }
   }

   //Rimpicciolita l'immagine si sfuma per non perdere dettagli; oltre il 100% i pixel restano quadretti netti
   //(RenderOptions non è una proprietà che si possa legare o impostare con uno stile)
   private void AggiornaInterpolazione() =>
      RenderOptions.SetBitmapInterpolationMode(Immagine, _documento?.PixelNitidi == true ? BitmapInterpolationMode.None : BitmapInterpolationMode.HighQuality);

   #region Uno stile trascinato dal suo elenco

   private static VociTrascinate? Portate(DragEventArgs e) => e.DataTransfer.TryGetValue(ElencoGruppiView.Portato);

   private void Stile_DragOver(object? sender, DragEventArgs e)
   {
      //I file sono della finestra, che li apre
      if (Portate(e) is not VociTrascinate portate || _documento is null)
      {
         return;
      }

      e.Handled = true;
      Point punto = _documento.PuntoDocumento(e.GetPosition(Tavolo));
      StatoDocumento stato = _documento.Documento.Stato;
      e.DragEffects = portate.Voci is [VoceStilePronto] && GestioneStile.SottoPunto(stato, (int)Math.Floor(punto.X), (int)Math.Floor(punto.Y)) is int indice && GestioneStile.Modificabile(stato, indice)
         ? DragDropEffects.Copy : DragDropEffects.None;
   }

   /// <summary>Lo stile va al livello che si vede in quel punto; con Shift gli effetti si aggiungono ai suoi</summary>
   private void Stile_Drop(object? sender, DragEventArgs e)
   {
      if (Portate(e) is { Voci: [VoceStilePronto voce] } && _documento is not null)
      {
         e.Handled = true;
         Point punto = _documento.PuntoDocumento(e.GetPosition(Tavolo));
         _ = _finestra?.ApplicaStileNelPunto(_documento, voce.Stile, punto.X, punto.Y, e.KeyModifiers.HasFlag(KeyModifiers.Shift));
      }
   }

   #endregion

   #region Rotellina

   /// <summary>La rotellina arrivata a chi sta sopra il quadro</summary>
   internal void Rotellina(PointerWheelEventArgs e) => Tavolo_PointerWheelChanged(Tavolo, e);

   private void Tavolo_PointerWheelChanged(object? sender, PointerWheelEventArgs e)
   {
      if (_documento is null)
      {
         return;
      }

      e.Handled = true;
      Point punto = e.GetPosition(Tavolo);
      if ((e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Alt)) != 0)
      {
         //Scatti interi (mouse): un passo della scala; frazioni (touchpad, pizzico): zoom continuo
         double scatti = e.Delta.Y != 0 ? e.Delta.Y : e.Delta.X;
         if (Math.Abs(scatti - Math.Round(scatti)) < 0.001 && Math.Abs(scatti) >= 1)
         {
            for (int i = 0; i < (int)Math.Abs(scatti); i++)
            {
               _documento.PassoZoom(scatti > 0, punto);
            }
         }
         else
         {
            _documento.ImpostaZoom(_documento.Zoom * Math.Pow(1.25, scatti), punto);
         }

         return;
      }

      //Shift scambia gli assi: la rotellina normale scorre in orizzontale
      Vector delta = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? new Vector(e.Delta.Y, e.Delta.X) : e.Delta;
      _documento.SpostaVista(delta.X * ScattoRotellina, delta.Y * ScattoRotellina);
   }

   #endregion

   #region Mano e zoom col mouse

   private void Tavolo_PointerPressed(object? sender, PointerPressedEventArgs e)
   {
      if (_documento is null)
      {
         return;
      }

      //Un clic sul documento toglie il fuoco dai campi (zoom della barra di stato): così valgono i tasti della vista
      _ = Tavolo.Focus();
      PointerPointProperties tasti = e.GetCurrentPoint(Tavolo).Properties;
      Operazione operazione = tasti.IsMiddleButtonPressed ? Operazione.Sposta
         : tasti.IsLeftButtonPressed ? OperazioneDelTastoSinistro(e.KeyModifiers)
         : Operazione.Nessuna;
      if (operazione == Operazione.Nessuna || (operazione == Operazione.Scelta && _documento.Scelte?.PremiQuadro(_documento.PuntoDocumento(e.GetPosition(Tavolo)), e.KeyModifiers) != true))
      {
         return;
      }

      _operazione = operazione;
      _inizio = _ultimo = e.GetPosition(Tavolo);
      _zoomIniziale = _documento.Zoom;
      _riduci = e.KeyModifiers.HasFlag(KeyModifiers.Alt);
      _trascinato = false;
      e.Pointer.Capture(Tavolo);
      e.Handled = true;
      if (operazione == Operazione.Sposta)
      {
         Tavolo.Cursor = CursoriVista.ManoChiusa;
      }
   }

   private void Tavolo_PointerMoved(object? sender, PointerEventArgs e)
   {
      Point punto = e.GetPosition(Tavolo);
      switch (_operazione)
      {
         case Operazione.Sposta:
            _documento?.SpostaVista(punto.X - _ultimo.X, punto.Y - _ultimo.Y);
            break;
         case Operazione.Zoom when _trascinato || Math.Abs(punto.X - _inizio.X) > SogliaTrascinamento:
            _trascinato = true;
            //A destra ingrandisce, a sinistra riduce, attorno al punto di partenza
            _documento?.ImpostaZoom(_zoomIniziale * Math.Pow(2, (punto.X - _inizio.X) / 150), _inizio);
            break;
         case Operazione.Scelta when _documento is not null:
            _documento.Scelte?.TrascinaQuadro(_documento.PuntoDocumento(punto), (punto - _inizio) / _documento.Fattore);
            break;
         case Operazione.Nessuna:
            AggiornaCursore(e.KeyModifiers);
            break;
      }

      _ultimo = punto;
   }

   private void Tavolo_PointerReleased(object? sender, PointerReleasedEventArgs e)
   {
      if (_operazione == Operazione.Zoom && !_trascinato)
      {
         //Clic senza trascinare: un passo della scala, fermo il punto cliccato
         _documento?.PassoZoom(!_riduci, _inizio);
      }

      if (_operazione != Operazione.Nessuna)
      {
         e.Handled = true;
         e.Pointer.Capture(null);
      }

      FineOperazione();
      AggiornaCursore(e.KeyModifiers);
   }

   private void FineOperazione()
   {
      bool scelta = _operazione == Operazione.Scelta;
      _operazione = Operazione.Nessuna;
      if (scelta)
      {
         _documento?.Scelte?.RilasciaQuadro();
      }
   }

   //Barra spaziatrice: mano, o zoom se si tiene anche Ctrl (ingrandisce) o Alt (riduce); poi lo strumento scelto
   private Operazione OperazioneDelTastoSinistro(KeyModifiers modificatori)
   {
      if (_finestra?.ManoTemporanea == true)
      {
         return (modificatori & (KeyModifiers.Control | KeyModifiers.Alt)) != 0 ? Operazione.Zoom : Operazione.Sposta;
      }

      if (_documento?.Scelte is not null)
      {
         return Operazione.Scelta;
      }

      return _finestra?.StrumentoAttivo.Id switch
      {
         "tool.hand" => Operazione.Sposta,
         "tool.zoom" => Operazione.Zoom,
         _ => Operazione.Nessuna
      };
   }

   private void AggiornaCursore(KeyModifiers modificatori)
   {
      if (_operazione == Operazione.Sposta)
      {
         return;
      }

      Tavolo.Cursor = OperazioneDelTastoSinistro(modificatori) switch
      {
         Operazione.Sposta => CursoriVista.Mano,
         Operazione.Zoom => modificatori.HasFlag(KeyModifiers.Alt) ? CursoriVista.Riduci : CursoriVista.Ingrandisci,
         Operazione.Scelta when _documento?.Scelte?.Puntatore is StandardCursorType puntatore => CursoriVista.Di(puntatore),
         _ => Cursor.Default
      };
   }

   #endregion
}
