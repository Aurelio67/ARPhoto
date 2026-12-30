using System.Runtime.CompilerServices;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;
using SkiaSharp;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// Pannello Proprietà del documento attivo. Con un livello di riempimento: il suo colore, la sua sfumatura o il suo pattern; con uno di regolazione: i suoi valori. Con una maschera di livello: densità e sfumatura, che si provano sul quadro, e i comandi per migliorarla, applicarla,
/// disattivarla ed eliminarla. Con più livelli selezionati vale per tutte le loro maschere. Le proprietà del livello e del documento arrivano con le loro funzioni
/// </summary>
public sealed partial class ProprietaViewModel : PannelloViewModel
{
   //Il doppio del riquadro, per gli schermi ad alta densità
   private const int LatoMiniatura = 80;

   private readonly ConditionalWeakTable<MascheraLivello, Bitmap> _miniature = [];
   private readonly PulsanteLivelli[] _pulsanti;

   //La prova da mostrare appena c'è tempo e se la richiesta è già in coda
   private Func<StatoDocumento, StatoDocumento>? _daMostrare;
   private bool _provaInCoda;

   //Le bitmap fatte per la prova che si vede: non sono del documento, le libera il pannello
   private List<SKBitmap> _bitmapDellaProva = [];

   public ProprietaViewModel()
   {
      Densita = new(this, sfumatura: false);
      Sfumatura = new(this, sfumatura: true);
      Gradiente = new(this);
      Pattern = new(this);
      Regolazione = new(this);
      Scegli = new("layer.layerMask.edit", MaterialIconKind.CircleBoxOutline, _ => ScegliMaschera(), TestoScegli, () => HaMaschera ? Unica : PuoAggiungere, () => Attiva);
      Vettoriale = new("layer.vectorMask.add", MaterialIconKind.VectorSquarePlus, Esegui);
      Migliora =
      [
         new("select.selectAndMask", MaterialIconKind.SelectionEllipse, Esegui),
         new("layer.layerMask.enhanceEdge", MaterialIconKind.AutoFix, Esegui),
         new("select.colorRange", MaterialIconKind.Eyedropper, Esegui),
         new("layer.layerMask.invert", MaterialIconKind.InvertColors, Esegui,
            () => Motivo ?? Lingua.Istanza.T("proprieta.inverti.suggerimento", "Rovescia i grigi: si vede quello che era nascosto. Densità e sfumatura restano"), () => Motivo is null)
      ];
      Comandi =
      [
         new("select.loadLayerMask", MaterialIconKind.SelectionDrag, Esegui),
         new("layer.layerMask.applica", MaterialIconKind.ArrowCollapseDown, Esegui,
            () => Motivo ?? (Applicabile ? Lingua.Istanza.T("proprieta.applica", "Applica la maschera ai pixel, con la sua densità e la sua sfumatura") : MainWindowViewModel.MotivoNoTogliMaschera(Stato!, applica: true)), () => Applicabile),
         new("layer.layerMask.disattiva", MaterialIconKind.EyeOutline, Esegui, () => LivelliViewModel.TitoloMaschera(Stato, "layer.layerMask.disattiva", intero: true)!,
            () => HaMaschera, () => !Disattivata, MaterialIconKind.EyeOffOutline),
         new("layer.layerMask.elimina", MaterialIconKind.DeleteOutline, Esegui, () => Motivo ?? Lingua.Istanza.T("cronologia.maschera.elimina", "Elimina maschera di livello"), () => Motivo is null)
      ];
      _pulsanti = [Scegli, Vettoriale, .. Migliora, .. Comandi];
   }

   #region Stato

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

         //Quello che si stava scrivendo è del documento di prima
         ConfermaInSospeso();
         if (field is not null)
         {
            _daMostrare = null;
            MostraProva(field);
            field.Documento.Cambiato -= Cambiato;
            field.Documento.AttivoCambiato -= SelezioneCambiata;
            field.MascheraCambiata -= Aggiorna;
            field.VistoCambiato -= Aggiorna;
         }

         field = value;
         if (value is not null)
         {
            value.Documento.Cambiato += Cambiato;
            value.Documento.AttivoCambiato += SelezioneCambiata;
            value.MascheraCambiata += Aggiorna;
            value.VistoCambiato += Aggiorna;
         }

         Aggiorna();
      }
   }

   /// <summary>Un messaggio per la barra di stato</summary>
   public Action<string>? Avvisa { get; set; }

   private StatoDocumento? Stato => Documento?.Visto;

   private IReadOnlyList<int> Posti => Stato is StatoDocumento s ? ProprietaMaschera.Mostrate(s) : [];

   /// <summary>La maschera del più alto dei livelli selezionati che ne hanno una</summary>
   private MascheraLivello? Maschera => Posti is { Count: > 0 } posti ? Stato!.Livelli[posti[^1]].Maschera : null;

   public bool HaMaschera => Maschera is not null;

   public bool SenzaMaschera => !HaMaschera;

   /// <summary>Si lavora sulla maschera: la miniatura ha il bordo evidenziato</summary>
   public bool Attiva => Documento?.MascheraAttiva == true;

   public bool Disattivata => Stato is StatoDocumento s && HaMaschera && !MascheraLivelli.DaDisattivare(s);

   private bool Unica => Documento?.MascheraSelezionata is not null;

   public bool PuoAggiungere => Stato is StatoDocumento s && MascheraLivelli.Aggiungibili(s, Enums.TipoMaschera.MostraTutto).Count > 0;

   private bool Applicabile => Stato is StatoDocumento s && MascheraLivelli.Applicabili(s).Count > 0;

   //Perché le maschere non si possono cambiare; null se almeno una può
   private string? Motivo => Stato is not StatoDocumento s ? string.Empty
      : ProprietaMaschera.Modificabili(s).Count == 0 ? MainWindowViewModel.MotivoNoTogliMaschera(s, applica: false) : null;

   #endregion

   #region Riempimento

   /// <summary>Dà quel colore ai livelli di riempimento selezionati</summary>
   public Action<SKColor>? UsaTinta { get; set; }

   /// <summary>Gli ultimi colori scelti: li tiene chi ha le impostazioni</summary>
   public Func<IReadOnlyList<ColoreRecente>>? ColoriRecenti { get; set; }

   //Il più alto dei livelli di riempimento selezionati: quello di cui si vede il colore
   private Livello? Riempimento => Stato is StatoDocumento s && s.Selezionati.LastOrDefault(i => s.Livelli[i].Contenuto is TintaUnita, -1) is >= 0 and int posto ? s.Livelli[posto] : null;

   public bool HaTinta => Riempimento is not null;

   /// <summary>Sopra la maschera c'è il contenuto di un livello di riempimento o di regolazione</summary>
   public bool HaContenuto => HaTinta || Gradiente.Ha || Pattern.Ha || Regolazione.Ha;

   public IBrush? Tinta => Riempimento?.Contenuto is TintaUnita tinta ? new SolidColorBrush(Color.FromRgb(tinta.Colore.Red, tinta.Colore.Green, tinta.Colore.Blue)) : null;

   public string CodiceTinta => Riempimento?.Contenuto is TintaUnita tinta ? ColoreRecente.CodiceDi(tinta.Colore) : string.Empty;

   public string TitoloTinta => Lingua.Istanza.T("riempimento.tinta", "Tinta unita");

   /// <summary>Di quale livello è il colore, o quanti sono</summary>
   public string DiChiTinta => Stato?.Selezionati.Count(i => Stato.Livelli[i].Contenuto is TintaUnita) is > 1 and int quanti
      ? Lingua.Istanza.F("riempimento.quanti", quanti) : Riempimento?.Nome ?? string.Empty;

   public bool PuoTinta => Stato is StatoDocumento s && RiempimentoLivelli.Di<TintaUnita>(s).Count > 0;

   public string SuggerimentoTinta => PuoTinta || Stato is not StatoDocumento s ? Lingua.Istanza.T("riempimento.tinta.cambia", "Il colore del livello · Clic: scegline un altro, vedendolo subito sul quadro") : MainWindowViewModel.MotivoNoContenuto(s);

   public IReadOnlyList<ColoreRecente> RecentiTinta => ColoriRecenti?.Invoke() ?? [];

   public bool ConRecentiTinta => RecentiTinta.Count > 0;

   public string TestoRecenti => Lingua.Istanza.T("effetti.recenti", "Colori recenti");

   [RelayCommand]
   private void CambiaTinta() => Esegui("layer.contentOptions");

   [RelayCommand]
   private void UsaRecente(ColoreRecente recente) => UsaTinta?.Invoke(new SKColor(recente.Colore.R, recente.Colore.G, recente.Colore.B));

   /// <summary>Un colore nuovo è entrato fra i recenti</summary>
   public void AggiornaTinta()
   {
      OnPropertyChanged(nameof(HaTinta));
      OnPropertyChanged(nameof(HaContenuto));
      OnPropertyChanged(nameof(Tinta));
      OnPropertyChanged(nameof(CodiceTinta));
      OnPropertyChanged(nameof(TitoloTinta));
      OnPropertyChanged(nameof(DiChiTinta));
      OnPropertyChanged(nameof(PuoTinta));
      OnPropertyChanged(nameof(SuggerimentoTinta));
      OnPropertyChanged(nameof(RecentiTinta));
      OnPropertyChanged(nameof(ConRecentiTinta));
      OnPropertyChanged(nameof(TestoRecenti));
   }

   #endregion

   #region Contenuto

   /// <summary>La sfumatura di un livello di riempimento</summary>
   public ProprietaSfumaturaViewModel Gradiente { get; }

   /// <summary>Il pattern di un livello di riempimento</summary>
   public ProprietaPatternViewModel Pattern { get; }

   /// <summary>I valori di un livello di regolazione</summary>
   public ProprietaRegolazioneViewModel Regolazione { get; }

   public CampoMaschera Densita { get; }

   public CampoMaschera Sfumatura { get; }

   /// <summary>Il cerchio accanto al nome: lavora sulla maschera o, se non c'è, la aggiunge</summary>
   public PulsanteLivelli Scegli { get; }

   public PulsanteLivelli Vettoriale { get; }

   /// <summary>I pulsanti con il nome, sotto i campi</summary>
   public IReadOnlyList<PulsanteLivelli> Migliora { get; }

   /// <summary>I pulsanti in fondo</summary>
   public IReadOnlyList<PulsanteLivelli> Comandi { get; }

   public string Titolo => Disattivata ? Lingua.Istanza.T("livelli.maschera.disattivata", "Maschera di livello, disattivata") : Lingua.Istanza.T("livelli.maschera", "Maschera di livello");

   /// <summary>Di quale livello è la maschera, o quante sono</summary>
   public string DiChi => Posti is { Count: > 0 } posti
      ? posti.Count == 1 ? Stato!.Livelli[posti[0]].Nome : Lingua.Istanza.F("proprieta.maschere", posti.Count) : string.Empty;

   public Bitmap? Miniatura
   {
      get
      {
         if (Maschera is not MascheraLivello maschera)
         {
            return null;
         }

         if (!_miniature.TryGetValue(maschera, out Bitmap? pronta))
         {
            using SKBitmap piccola = MiniaturaLivello.Crea(maschera, LatoMiniatura);
            using SKData png = piccola.Encode(SKEncodedImageFormat.Png, 100);
            using MemoryStream flusso = new(png.ToArray());
            pronta = new Bitmap(flusso);
            _miniature.Add(maschera, pronta);
         }

         return pronta;
      }
   }

   public string SuggerimentoMiniatura => Unica
      ? Lingua.Istanza.T("proprieta.miniatura", "Clic: si lavora sulla maschera")
      : Lingua.Istanza.T("proprieta.miniatura.piu", "La maschera del più alto dei livelli selezionati");

   public string TestoMigliora => Lingua.Istanza.T("proprieta.migliora", "Migliora");

   public string TestoSenzaMaschera => Stato is not StatoDocumento s ? Lingua.Istanza.T("proprieta.nessunDocumento", "Apri o crea un documento: qui compaiono le proprietà della maschera del livello selezionato.")
      : s.Selezionati.Count == 0 ? Lingua.Istanza.T("livelli.nessunoSelezionato", "Nessun livello è selezionato")
      : s.Selezionati.Count > 1 ? Lingua.Istanza.T("proprieta.senzaMaschera.piu", "Nessuno dei livelli selezionati ha una maschera.")
      : Lingua.Istanza.T("proprieta.senzaMaschera", "Il livello selezionato non ha una maschera.");

   public string TestoAggiungi => Lingua.Istanza.T("cronologia.maschera.aggiungi", "Aggiungi maschera di livello");

   public string TestoInArrivo => Lingua.Istanza.T("proprieta.inArrivo", "Le altre proprietà arrivano con le loro funzioni:");

   public string TitoloMenu => Lingua.Istanza.T("cronologia.menu", "Menu del pannello");

   private string TestoScegli() => HaMaschera
      ? Unica ? Lingua.Istanza.T("proprieta.scegli", "Lavora sulla maschera di livello") : Lingua.Istanza.T("livelli.maschera.unoSolo", "Per lavorare su una maschera va selezionato un solo livello")
      : Stato is StatoDocumento s && !PuoAggiungere ? MainWindowViewModel.MotivoNoMaschera(s, Enums.TipoMaschera.MostraTutto) : TestoAggiungi;

   private void Esegui(string id) => Comando?.Invoke(id);

   /// <summary>Clic sulla miniatura o sul cerchio</summary>
   public void ScegliMaschera() => Esegui(HaMaschera ? "layer.layerMask.edit" : "layer.layerMask.mostraTutto");

   /// <summary>Menu ☰ dei valori di una regolazione</summary>
   public IReadOnlyList<VoceMenu> VociRegolazione() => Regolazione.VociMenu((id, attiva) => Voce(id, attiva));

   /// <summary>L'elenco dei valori pronti dei livelli tonali o delle curve</summary>
   public IReadOnlyList<VoceMenu> VociToniPronti() => Regolazione.ACanali?.VociPredefiniti((id, attiva) => Voce(id, attiva)) ?? [];

   /// <summary>Menu ☰ del pannello</summary>
   public IReadOnlyList<VoceMenu> VociMenu() =>
   [
      Voce("layer.layerMask.options"),
      VoceMenu.Separatore,
      Voce("select.addLayerMask"),
      Voce("select.subtractLayerMask"),
      Voce("select.intersectLayerMask"),
      VoceMenu.Separatore,
      Voce("layer.layerMask.resetProperties", Stato is StatoDocumento s && ProprietaMaschera.Modificabili(s).Any(i => ProprietaMaschera.Regolata(s.Livelli[i].Maschera!))),
      Voce("layer.layerMask.scollega", HaMaschera, LivelliViewModel.TitoloMaschera(Stato, "layer.layerMask.scollega", intero: true))
   ];

   public override void AggiornaTesti()
   {
      base.AggiornaTesti();
      Densita.AggiornaTesti();
      Sfumatura.AggiornaTesti();
      Gradiente.AggiornaTesti();
      Pattern.AggiornaTesti();
      Regolazione.AggiornaTesti();
      foreach (PulsanteLivelli pulsante in _pulsanti)
      {
         pulsante.AggiornaTesti();
      }

      OnPropertyChanged(nameof(TestoMigliora));
      OnPropertyChanged(nameof(TestoAggiungi));
      OnPropertyChanged(nameof(TestoInArrivo));
      OnPropertyChanged(nameof(TitoloMenu));
      Aggiorna();
   }

   //Il documento ha già lasciato la prova: le sue bitmap non servono più
   private void Cambiato()
   {
      _daMostrare = null;
      Densita.Lascia();
      Sfumatura.Lascia();
      Gradiente.Lascia();
      Pattern.Lascia();
      Regolazione.Lascia();
      LiberaProva([]);
      Aggiorna();
   }

   //Un valore in prova era per i livelli di prima
   private void SelezioneCambiata()
   {
      Densita.Annulla();
      Sfumatura.Annulla();
      Gradiente.Annulla();
      Pattern.Annulla();
      Regolazione.Annulla();
      Aggiorna();
   }

   private void Aggiorna()
   {
      Densita.Aggiorna();
      Sfumatura.Aggiorna();
      Gradiente.Aggiorna();
      Pattern.Aggiorna();
      Regolazione.Aggiorna();
      foreach (PulsanteLivelli pulsante in _pulsanti)
      {
         pulsante.AggiornaAttivo();
      }

      AggiornaTinta();
      OnPropertyChanged(nameof(HaMaschera));
      OnPropertyChanged(nameof(SenzaMaschera));
      OnPropertyChanged(nameof(Attiva));
      OnPropertyChanged(nameof(Disattivata));
      OnPropertyChanged(nameof(PuoAggiungere));
      OnPropertyChanged(nameof(Titolo));
      OnPropertyChanged(nameof(DiChi));
      OnPropertyChanged(nameof(Miniatura));
      OnPropertyChanged(nameof(SuggerimentoMiniatura));
      OnPropertyChanged(nameof(TestoSenzaMaschera));
   }

   #endregion

   #region Prova sul quadro

   /// <summary>Si sta trascinando un'etichetta o un cursore: Esc lo annulla e non esce dallo schermo intero</summary>
   public bool InTrascinamento { get; set; }

   /// <summary>Si è cliccato altrove o parte un altro comando: i valori che si stavano scrivendo o provando valgono</summary>
   public void ConfermaInSospeso()
   {
      Densita.Conferma();
      Sfumatura.Conferma();
      Gradiente.ConfermaInSospeso();
      Pattern.ConfermaInSospeso();
      Regolazione.ConfermaInSospeso();
   }

   //Sfumare e comporre un'immagine grande richiede tempo: prima si muove il cursore, poi si mostra solo l'ultimo valore chiesto
   internal void Anteprima(Func<StatoDocumento, StatoDocumento>? prova)
   {
      _daMostrare = prova;
      if (_provaInCoda)
      {
         return;
      }

      _provaInCoda = true;
      Dispatcher.UIThread.Post(() =>
      {
         _provaInCoda = false;
         if (Documento is DocumentoViewModel documento)
         {
            MostraProva(documento);
         }
      }, DispatcherPriority.Background);
   }

   private void MostraProva(DocumentoViewModel documento)
   {
      try
      {
         StatoDocumento stato = documento.Documento.Stato;
         StatoDocumento? prova = _daMostrare?.Invoke(stato);
         HashSet<SKBitmap> sue = [.. stato.Bitmap];
         documento.MostraAnteprima(prova == stato ? null : prova);
         LiberaProva([.. prova?.Bitmap.Where(b => !sue.Contains(b)) ?? []]);
      }
      catch (Exception ex) when (ex is OutOfMemoryException || (ex is AggregateException a && a.InnerExceptions.All(e => e is OutOfMemoryException)))
      {
         Log.Warning(ex, "Prova del pannello Proprietà non mostrata");
      }
   }

   private void LiberaProva(List<SKBitmap> nuove)
   {
      foreach (SKBitmap bitmap in _bitmapDellaProva)
      {
         bitmap.Dispose();
      }

      _bitmapDellaProva = nuove;
   }

   #endregion
}
