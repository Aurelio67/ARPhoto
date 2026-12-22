using System.Globalization;
using Avalonia.Media.Imaging;
using ARPhoto.Catalogo;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;
using SkiaSharp;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Una riga del pannello Cronologia: un'istantanea (con la miniatura) o uno stato (con l'icona dell'operazione)</summary>
public sealed partial class VoceCronologia : ObservableObject
{
   public required object Voce { get; init; }

   public bool Istantanea => Voce is Istantanea;

   public required string Nome { get; init; }

   public MaterialIconKind Icona { get; init; } = MaterialIconKind.FileDocumentOutline;

   /// <summary>Miniatura del documento (solo le istantanee)</summary>
   public Bitmap? Miniatura { get; init; }

   /// <summary>Il documento è com'era qui</summary>
   public bool Corrente { get; init; }

   /// <summary>Stato annullato (dopo quello corrente): si vede in corsivo e attenuato, e la prossima operazione lo cancella</summary>
   public bool Annullato { get; init; }

   /// <summary>Ora, memoria e come si usa la riga</summary>
   public string? Suggerimento { get; init; }

   /// <summary>Si sta scrivendo il nome nuovo dell'istantanea</summary>
   [ObservableProperty]
   public partial bool InModifica { get; set; }

   [ObservableProperty]
   public partial string NomeNuovo { get; set; } = string.Empty;
}

/// <summary>
/// Pannello Cronologia del documento attivo: in cima le istantanee, poi gli stati dal più vecchio.
/// Clic su una riga: il documento torna lì. In basso i pulsanti Nuovo documento dallo stato, Nuova istantanea ed Elimina,
/// e la memoria occupata. I comandi passano dalla finestra principale (<see cref="Comando"/>), come quelli dei menu.
/// </summary>
public sealed partial class CronologiaViewModel : PannelloViewModel
{
   //Miniature delle istantanee: si fanno una volta sola
   private readonly Dictionary<Istantanea, Bitmap> _miniature = [];
   private Cronologia? _cronologia;

   /// <summary>Pulsante Nuova istantanea: con Alt (true) fa il contrario dell'opzione "chiedi il nome"</summary>
   public Action<bool>? IstantaneaDalPulsante { get; set; }

   /// <summary>Nuovo documento dallo stato o dall'istantanea</summary>
   public Action<object>? NuovoDocumento { get; set; }

   public ObservableCollection<VoceCronologia> Istantanee { get; } = [];

   public ObservableCollection<VoceCronologia> Stati { get; } = [];

   /// <summary>Il pannello segue il documento attivo</summary>
   public DocumentoViewModel? Documento
   {
      get;
      set
      {
         if (field == value)
         {
            return;
         }

         if (_cronologia is not null)
         {
            _cronologia.Cambiata -= Aggiorna;
         }

         field = value;
         _cronologia = value?.Documento.Cronologia;
         if (_cronologia is not null)
         {
            _cronologia.Cambiata += Aggiorna;
         }

         Aggiorna();
      }
   }

   public bool HaDocumento => _cronologia is not null;

   /// <summary>Ci sono istantanee: una riga le separa dagli stati</summary>
   public bool HaIstantanee => Istantanee.Count > 0;

   public bool PuoEliminare => _cronologia?.PuoEliminare(_cronologia.Selezionato) == true;

   /// <summary>Stati, limite e memoria occupata, sotto le righe</summary>
   [ObservableProperty]
   public partial string Riepilogo { get; set; } = string.Empty;

   public string TestoNessunDocumento => Lingua.Istanza.T("cronologia.nessunDocumento", "Apri o crea un documento: qui compaiono le operazioni fatte, per tornare indietro con un clic.");

   public string TestoSorgente => Lingua.Istanza.F("cronologia.sorgente", CatalogoFunzioni.Trova("history.setSource")?.FaseRoadmap.TitoloCompleto ?? string.Empty);

   public string TitoloNuovoDocumento => Titolo("history.newDocument");

   public string TitoloNuovaIstantanea => Lingua.Istanza.T("cronologia.pulsanteIstantanea", "Nuova istantanea (Alt+clic: scegli nome e contenuto)");

   public string TitoloElimina => Titolo("history.deleteState");

   public string TitoloMenu => Lingua.Istanza.T("cronologia.menu", "Menu del pannello");

   public override void AggiornaTesti()
   {
      base.AggiornaTesti();
      OnPropertyChanged(nameof(TestoNessunDocumento));
      OnPropertyChanged(nameof(TestoSorgente));
      OnPropertyChanged(nameof(TitoloNuovoDocumento));
      OnPropertyChanged(nameof(TitoloNuovaIstantanea));
      OnPropertyChanged(nameof(TitoloElimina));
      OnPropertyChanged(nameof(TitoloMenu));
      Aggiorna();
   }

   /// <summary>Rifà le righe dalla cronologia</summary>
   public void Aggiorna()
   {
      Istantanee.Clear();
      Stati.Clear();
      OnPropertyChanged(nameof(HaDocumento));
      OnPropertyChanged(nameof(PuoEliminare));
      if (_cronologia is not Cronologia cronologia)
      {
         Riepilogo = string.Empty;
         return;
      }

      foreach (Bitmap tolta in _miniature.Where(m => !cronologia.Istantanee.Contains(m.Key)).Select(m => m.Value).ToList())
      {
         tolta.Dispose();
      }

      foreach (Istantanea tolta in _miniature.Keys.Where(k => !cronologia.Istantanee.Contains(k)).ToList())
      {
         _ = _miniature.Remove(tolta);
      }

      foreach (Istantanea istantanea in cronologia.Istantanee)
      {
         Istantanee.Add(new VoceCronologia
         {
            Voce = istantanea,
            Nome = istantanea.Nome,
            Miniatura = MiniaturaDi(istantanea),
            Corrente = cronologia.Selezionato == istantanea,
            Suggerimento = Lingua.Istanza.F("cronologia.suggerimentoIstantanea", istantanea.Ora.ToString("T", CultureInfo.CurrentCulture))
         });
      }

      int corrente = cronologia.IndiceCorrente;
      bool lineare = !Cronologia.Opzioni.NonLineare;
      for (int i = 0; i < cronologia.Stati.Count; i++)
      {
         StatoCronologia stato = cronologia.Stati[i];
         Stati.Add(new VoceCronologia
         {
            Voce = stato,
            Nome = stato.Nome,
            Icona = (stato.IdFunzione is string id ? CatalogoFunzioni.Trova(id)?.Icona : null) ?? MaterialIconKind.FileDocumentOutline,
            Corrente = i == corrente,
            //Con un'istantanea selezionata, in una cronologia lineare tutti gli stati sono "dopo"
            Annullato = lineare && i > corrente,
            Suggerimento = Lingua.Istanza.F("cronologia.suggerimentoStato", stato.Ora.ToString("T", CultureInfo.CurrentCulture), MainWindowViewModel.FormattaMemoria(stato.Memoria))
         });
      }

      OnPropertyChanged(nameof(HaIstantanee));
      Riepilogo = Lingua.Istanza.F("cronologia.riepilogo", cronologia.Stati.Count, Cronologia.Opzioni.StatiMassimi, MainWindowViewModel.FormattaMemoria(cronologia.Memoria));
   }

   /// <summary>Clic su una riga: il documento torna a quello stato o a quell'istantanea</summary>
   public void Seleziona(VoceCronologia voce) => _cronologia?.VaiA(voce.Voce);

   /// <summary>Doppio clic su un'istantanea, o Rinomina istantanea: il nome diventa un campo</summary>
   public void IniziaRinomina(VoceCronologia voce)
   {
      if (voce.Istantanea)
      {
         voce.NomeNuovo = voce.Nome;
         voce.InModifica = true;
      }
   }

   /// <summary>Rinomina l'istantanea selezionata (comando da menu o da script)</summary>
   public void RinominaSelezionata()
   {
      if (Istantanee.FirstOrDefault(v => v.Corrente) is VoceCronologia voce)
      {
         IniziaRinomina(voce);
      }
   }

   /// <summary>Invio o fuoco perso: il nome scritto diventa quello dell'istantanea; Esc lo lascia com'era</summary>
   public void FinisciRinomina(VoceCronologia voce, bool conferma)
   {
      if (!voce.InModifica)
      {
         return;
      }

      voce.InModifica = false;
      if (conferma && voce.Voce is Istantanea istantanea)
      {
         _cronologia?.RinominaIstantanea(istantanea, voce.NomeNuovo);
      }
   }

   [RelayCommand]
   private void NuovoDocumentoDalloStato()
   {
      if (_cronologia?.Selezionato is object voce)
      {
         NuovoDocumento?.Invoke(voce);
      }
   }

   [RelayCommand]
   private void EliminaSelezionato()
   {
      if (_cronologia?.Selezionato is object voce)
      {
         _cronologia.Elimina(voce);
      }
   }

   /// <summary>Menu ☰ del pannello: passi, istantanea, elimina, cancella, nuovo documento, opzioni</summary>
   public IReadOnlyList<VoceMenu> VociMenu() =>
   [
      Voce("history.stepForward", _cronologia?.PuoRipetere == true),
      Voce("history.stepBackward", _cronologia?.PuoAnnullare == true),
      VoceMenu.Separatore,
      Voce("history.newSnapshot", HaDocumento),
      Voce("history.deleteState", PuoEliminare, TitoloElimina),
      Voce("history.clear", _cronologia?.Stati.Count > 1),
      VoceMenu.Separatore,
      Voce("history.newDocument", HaDocumento),
      VoceMenu.Separatore,
      Voce("history.setSource", false),
      Voce("history.options", true)
   ];

   /// <summary>Tasto destro su una riga (già selezionata dal clic): istantanea, elimina, cancella, nuovo documento; sulle istantanee anche Rinomina</summary>
   public IReadOnlyList<VoceMenu> VociContestuali(VoceCronologia riga)
   {
      List<VoceMenu> voci =
      [
         Voce("history.newSnapshot", true),
         Voce(riga.Istantanea ? "history.deleteSnapshot" : "history.deleteState", PuoEliminare),
         Voce("history.clear", _cronologia?.Stati.Count > 1),
         VoceMenu.Separatore,
         Voce("history.newDocument", true)
      ];
      if (riga.Istantanea)
      {
         voci.Insert(1, new VoceMenu { Titolo = Titolo("history.renameSnapshot"), Comando = new RelayCommand(() => IniziaRinomina(riga)) });
      }

      return voci;
   }

   private static string Titolo(string id) => CatalogoFunzioni.Trova(id)?.Titolo ?? id;

   //Miniatura PNG di 40 punti (80 pixel, per gli schermi ad alta densità)
   private Bitmap? MiniaturaDi(Istantanea istantanea)
   {
      if (_miniature.TryGetValue(istantanea, out Bitmap? pronta))
      {
         return pronta;
      }

      try
      {
         using SKBitmap piccola = istantanea.Documento.Miniatura(80);
         using SKData png = piccola.Encode(SKEncodedImageFormat.Png, 100);
         using MemoryStream flusso = new(png.ToArray());
         Bitmap miniatura = new(flusso);
         _miniature[istantanea] = miniatura;
         return miniatura;
      }
      catch (Exception ex) when (ex is OutOfMemoryException or ObjectDisposedException)
      {
         Log.Warning(ex, "Miniatura dell'istantanea non creata");
         return null;
      }
   }
}
