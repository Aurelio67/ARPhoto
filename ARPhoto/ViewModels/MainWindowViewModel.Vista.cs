using Avalonia.Input;
using ARPhoto.Catalogo;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.ViewModels;

/// <summary>Zoom e spostamento della vista del documento attivo: comandi del menu Vista, barra spaziatrice, campo dello zoom</summary>
public sealed partial class MainWindowViewModel
{
   //Documento di cui si segue lo zoom per la barra di stato
   private DocumentoViewModel? _documentoSeguito;

   /// <summary>Barra spaziatrice tenuta premuta: la mano al posto dello strumento scelto</summary>
   [ObservableProperty]
   public partial bool ManoTemporanea { get; set; }

   /// <summary>Ctrl, Alt e Shift tenuti premuti: con la barra spaziatrice decidono fra mano, ingrandisci e riduci</summary>
   [ObservableProperty]
   public partial KeyModifiers ModificatoriVista { get; set; }

   /// <summary>Comandi della vista sul documento attivo; false se la funzione non è di questa parte</summary>
   private bool EseguiVista(Funzione funzione)
   {
      DocumentoViewModel? documento = _factory.DocumentoAttivo;
      Action<DocumentoViewModel>? azione = funzione.Id switch
      {
         "view.zoomIn" or "view.zoomInKeypad" => d => d.PassoZoom(true),
         "view.zoomOut" or "view.zoomOutKeypad" => d => d.PassoZoom(false),
         "view.fitOnScreen" => d => d.AdattaAlloSchermo(),
         "view.fillScreen" => d => d.RiempiLoSchermo(),
         "view.actualPixels" => d => d.ImpostaZoom(1),
         "view.zoom200" => d => d.ImpostaZoom(2),
         "view.printSize" => d => d.DimensioniDiStampa(),
         _ => null
      };

      if (azione is null)
      {
         //Gesti del mouse e della tastiera: da un comando si ricorda solo come si fanno
         if (funzione.Id is "view.panTemporary" or "view.panMiddleButton" or "view.zoomWheel" or "view.setZoom")
         {
            Messaggio = funzione.Titolo;
            return true;
         }

         return false;
      }

      //Senza documento (o sulla Home) i comandi della vista non hanno niente su cui lavorare
      if (documento is not null && !HomeVisibile)
      {
         azione(documento);
      }

      return true;
   }

   /// <summary>Zoom scritto nella barra di stato: si applica se è un numero, altrimenti torna quello di prima</summary>
   public void ImpostaZoomDaTesto(string? testo)
   {
      if (_factory.DocumentoAttivo is DocumentoViewModel documento && DocumentoViewModel.LeggiZoom(testo) is double zoom)
      {
         documento.ImpostaZoom(zoom);
      }

      AggiornaTestoZoom();
   }

   /// <summary>Zoom pronti del menu accanto al campo della barra di stato</summary>
   [RelayCommand]
   private void ZoomPronto(double zoom) => _factory.DocumentoAttivo?.ImpostaZoom(zoom);

   /// <summary>Voci del menu dello zoom nella barra di stato: adatta, riempi, dimensioni di stampa e le percentuali più usate</summary>
   public IReadOnlyList<VoceMenu> VociZoom()
   {
      List<VoceMenu> voci =
      [
         .. ((string[])["view.fitOnScreen", "view.fillScreen", "view.printSize"])
            .Select(CatalogoFunzioni.Trova).OfType<Funzione>()
            .Select(f => Voce(new VoceFunzione(f))),
         new() { Titolo = "-" }
      ];

      double attuale = _factory.DocumentoAttivo?.Zoom ?? 0;
      foreach (double zoom in (double[])[0.125, 0.25, 1.0 / 3, 0.5, 2.0 / 3, 1, 2, 3, 4, 8, 16])
      {
         voci.Add(new VoceMenu
         {
            Titolo = DocumentoViewModel.FormattaZoom(zoom),
            Comando = ZoomProntoCommand,
            Parametro = zoom,
            Spuntata = Math.Abs(attuale - zoom) < 0.0001
         });
      }

      return voci;
   }

   //Il documento attivo cambia: si segue il suo zoom
   private void SeguiDocumentoAttivo()
   {
      DocumentoViewModel? attivo = _factory.DocumentoAttivo;
      if (attivo == _documentoSeguito)
      {
         return;
      }

      if (_documentoSeguito is not null)
      {
         _documentoSeguito.VistaCambiata -= DocumentoSeguito_VistaCambiata;
         _documentoSeguito.ContenutoCambiato -= DocumentoSeguito_ContenutoCambiato;
      }

      _documentoSeguito = attivo;
      if (attivo is not null)
      {
         attivo.VistaCambiata += DocumentoSeguito_VistaCambiata;
         attivo.ContenutoCambiato += DocumentoSeguito_ContenutoCambiato;
      }
   }

   //Rotazione, annulla...: le dimensioni nella barra di stato e l'asterisco nel titolo della finestra
   private void DocumentoSeguito_ContenutoCambiato()
   {
      TestoDimensioni = _documentoSeguito?.TestoDimensioni ?? string.Empty;
      OnPropertyChanged(nameof(TitoloFinestra));
   }

   private void DocumentoSeguito_VistaCambiata()
   {
      AggiornaTestoZoom();
      OnPropertyChanged(nameof(TitoloFinestra));
   }

   private void AggiornaTestoZoom()
   {
      string testo = _factory.DocumentoAttivo?.TestoZoom ?? string.Empty;

      //Lo stesso testo di prima non avviserebbe il campo, che intanto può contenere quello scritto dall'utente
      if (testo == TestoZoom)
      {
         TestoZoom = string.Empty;
      }

      TestoZoom = testo;
   }
}
