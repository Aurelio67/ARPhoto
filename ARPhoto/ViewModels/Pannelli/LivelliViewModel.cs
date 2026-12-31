using System.Globalization;
using System.Runtime.CompilerServices;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using ARPhoto.Catalogo;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;
using SkiaSharp;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Una riga del pannello Livelli: occhio, miniatura (di un gruppo, la freccia e la cartella), miniatura della maschera se ce l'ha, nome, la catena se è collegato a un livello selezionato e, se è bloccato, il lucchetto</summary>
public sealed partial class RigaLivello : ObservableObject
{
   /// <summary>Posto del livello nella pila, dal basso (0 = in fondo)</summary>
   public required int Indice { get; init; }

   public required Livello Livello
   {
      get;
      set
      {
         field = value;
         OnPropertyChanged(nameof(Nome));
         OnPropertyChanged(nameof(Tinta));
         OnPropertyChanged(nameof(IconaRegolazione));
         OnPropertyChanged(nameof(SuggerimentoMiniatura));
         OnPropertyChanged(nameof(Etichetta));
         OnPropertyChanged(nameof(ConEtichetta));
         OnPropertyChanged(nameof(Bloccato));
         OnPropertyChanged(nameof(Lucchetto));
         OnPropertyChanged(nameof(SuggerimentoLucchetto));
         OnPropertyChanged(nameof(Aperto));
         OnPropertyChanged(nameof(IconaFreccia));
         OnPropertyChanged(nameof(IconaCartella));
         OnPropertyChanged(nameof(SuggerimentoFreccia));
         OnPropertyChanged(nameof(IconaCatena));
         OnPropertyChanged(nameof(Scollegato));
         OnPropertyChanged(nameof(MascheraDisattivata));
         OnPropertyChanged(nameof(IconaLegame));
         OnPropertyChanged(nameof(MascheraScollegata));
         OnPropertyChanged(nameof(SuggerimentoLegame));
         OnPropertyChanged(nameof(SuggerimentoMaschera));
         OnPropertyChanged(nameof(Ritagliato));
         OnPropertyChanged(nameof(FusioneAvanzata));
         OnPropertyChanged(nameof(SuggerimentoFusione));
         AggiornaEffetti();
      }
   }

   public string Nome => Livello.Nome;

   /// <summary>È lo Sfondo: resta in fondo e non ha trasparenza</summary>
   public bool Sfondo => Livello.Sfondo;

   /// <summary>Quanto rientra la riga per ogni gruppo che la contiene</summary>
   public const double Passo = 16;

   public bool Gruppo => Livello.Gruppo;

   /// <summary>Il gruppo è aperto: sotto si vedono i livelli che contiene</summary>
   public bool Aperto => Livello.Aperto;

   public MaterialIconKind IconaFreccia => Aperto ? MaterialIconKind.ChevronDown : MaterialIconKind.ChevronRight;

   public MaterialIconKind IconaCartella => Aperto ? MaterialIconKind.FolderOpenOutline : MaterialIconKind.Folder;

   public string SuggerimentoFreccia => (Aperto ? Lingua.Istanza.T("livelli.gruppo.chiudi", "Chiudi il gruppo") : Lingua.Istanza.T("livelli.gruppo.apri", "Apri il gruppo"))
      + Environment.NewLine + Lingua.Istanza.T("livelli.gruppo.freccia", "Alt+clic: anche i gruppi che contiene · Ctrl+clic: tutti i gruppi allo stesso livello");

   /// <summary>Spazio a sinistra: la riga rientra di un passo per ogni gruppo che la contiene</summary>
   public Avalonia.Thickness Rientro => new(Livello.Profondita * Passo, 0, 0, 0);

   /// <summary>Un gruppo chiuso con dentro dei livelli selezionati: la cartella è colorata</summary>
   [ObservableProperty]
   public partial bool ConSelezionati { get; set; }

   /// <summary>Lo si sta trascinando sopra: rilasciando le righe ci vanno dentro</summary>
   [ObservableProperty]
   public partial bool Bersaglio { get; set; }

   /// <summary>Nome del gruppo con il blocco Tutto che lo contiene: vale anche per lui</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(Bloccato), nameof(Lucchetto), nameof(SuggerimentoLucchetto), nameof(BloccatoSoloDalGruppo))]
   public partial string? BloccatoDa { get; set; }

   public bool BloccatoSoloDalGruppo => BloccatoDa is not null && BlocchiLivelli.Di(Livello) == BlocchiLivello.Nessuno;

   /// <summary>Ha almeno un blocco (lo Sfondo ha sempre i suoi), o ce l'ha il suo gruppo: la riga ha il lucchetto</summary>
   public bool Bloccato => BloccatoDa is not null || BlocchiLivelli.Di(Livello) != BlocchiLivello.Nessuno;

   /// <summary>Lucchetto pieno se è bloccato tutto, vuoto se solo in parte</summary>
   public MaterialIconKind Lucchetto => BloccatoSoloDalGruppo || BlocchiLivelli.Vale(Livello, BlocchiLivello.Tutto) ? MaterialIconKind.Lock : MaterialIconKind.LockOutline;

   public string SuggerimentoLucchetto => Sfondo
      ? Lingua.Istanza.T("livelli.bloccato", "Lo Sfondo è bloccato: resta in fondo alla pila e non ha trasparenza · Clic: diventa subito un livello")
      : BloccatoSoloDalGruppo ? Lingua.Istanza.F("livelli.blocchi.gruppo", BloccatoDa)
      : Lingua.Istanza.F("livelli.blocchi.riga", NomiLivelli.Blocchi(Livello.Blocchi));

   /// <summary>È collegato a uno dei livelli selezionati, o lo è il suo gruppo: la riga ha la catena</summary>
   [ObservableProperty]
   public partial bool Catena { get; set; }

   /// <summary>Il collegamento è del gruppo che lo contiene, ed è attivo: la catena è attenuata</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(Scollegato), nameof(IconaCatena))]
   public partial bool CatenaDelGruppo { get; set; }

   /// <summary>A quali livelli è collegato, e che cosa fanno i clic sulla catena</summary>
   [ObservableProperty]
   public partial string SuggerimentoCatena { get; set; } = string.Empty;

   /// <summary>Il collegamento c'è ma è disattivato: catena spezzata, rossa</summary>
   public bool Scollegato => Livello.CollegamentoDisattivato && !CatenaDelGruppo;

   public MaterialIconKind IconaCatena => Scollegato ? MaterialIconKind.LinkVariantOff : MaterialIconKind.LinkVariant;

   /// <summary>Si vede solo dov'è il livello che lo ritaglia: la riga è rientrata, con la freccia</summary>
   public bool Ritagliato => Livello.Ritaglio && Indice > 0;

   /// <summary>Ha delle opzioni di fusione avanzate: la riga ha il loro segno</summary>
   public bool FusioneAvanzata => Livello.Avanzata.Cambiata;

   public string SuggerimentoFusione => Lingua.Istanza.T("livelli.fusioneAvanzata", "Opzioni di fusione avanzate · Doppio clic: cambia") + Environment.NewLine + StileLivelloViewModel.Descrivi(Livello.Avanzata);

   /// <summary>Ritaglia i livelli sopra di lui: il nome è sottolineato</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(Sottolineatura))]
   public partial bool Fondo { get; set; }

   public TextDecorationCollection? Sottolineatura => Fondo ? TextDecorations.Underline : null;

   /// <summary>Etichetta: tinge la colonna dell'occhio</summary>
   public IBrush Etichetta => NomiLivelli.Pennello(Livello.Colore) ?? Brushes.Transparent;

   /// <summary>L'occhio resta leggibile anche sulle tinte chiare</summary>
   public bool ConEtichetta => Livello.Colore != ColoreLivello.Nessuno;

   public Bitmap? Miniatura { get; init; }

   /// <summary>Il contenuto di un livello di riempimento, al posto della miniatura; null per gli altri</summary>
   public IBrush? Tinta => Regolazione is null ? CampioneRiempimento.Di(Livello.Contenuto) : null;

   public bool Riempimento => Livello.Contenuto is not null;

   private RegolazioneLivello? Regolazione => Livello.Contenuto as RegolazioneLivello;

   /// <summary>Un livello di regolazione: al posto della miniatura ha la sua icona</summary>
   public bool ConRegolazione => Regolazione is not null;

   public MaterialIconKind IconaRegolazione => Regolazione is RegolazioneLivello r ? NomiRegolazioni.Icona(r) : MaterialIconKind.Tune;

   public double LatoIcona => Math.Round(Lato * 0.6);

   /// <summary>Lo spazio fra il bordo della miniatura e il colore: così non sembra un livello di pixel</summary>
   public Avalonia.Thickness BordoTinta => new(Math.Round(Lato / 6.0));

   public string? SuggerimentoMiniatura => Livello.Contenuto switch
   {
      TintaUnita tinta => Lingua.Istanza.F("riempimento.tinta.suggerimento", ColoreRecente.CodiceDi(tinta.Colore)),
      RiempimentoSfumatura { Stesura: var s } => Lingua.Istanza.F("riempimento.sfumatura.suggerimento", StileLivelloViewModel.NomiStili(traccia: true)[(int)s.Stile], s.Angolo, s.Scala),
      RiempimentoPattern { Stesura: var p } => Lingua.Istanza.F("riempimento.pattern.suggerimento", VocePattern.NomeDi(p.Pattern), p.Angolo, p.Scala),
      RegolazioneLivello r => Lingua.Istanza.F("regolazione.suggerimento", NomiRegolazioni.Descrizione(r)),
      _ => null
   };

   /// <summary>Lato del riquadro della miniatura (0 = senza miniature)</summary>
   public int Lato { get; init; }

   public bool HaMiniatura => Lato > 0 && !Gruppo;

   /// <summary>Un gruppo non ha miniatura: la sua riga è bassa, se non ha una maschera</summary>
   public double AltezzaRiga => HaMaschera ? Math.Max(30, LatoMaschera + 8) : Gruppo ? 30 : Math.Max(30, Lato + 8);

   /// <summary>La riga con sotto quelle dei suoi effetti</summary>
   public double Altezza => AltezzaRiga + (RigheEffetti.Count * RigaEffetto.Altezza);

   #region Maschera

   public bool HaMaschera => Livello.Maschera is not null;

   public Bitmap? MiniaturaMaschera { get; init; }

   /// <summary>Lato della miniatura della maschera quando il pannello è senza miniature: piccola, ma serve per i clic</summary>
   public const int LatoMinimoMaschera = 20;

   public int LatoMaschera => Math.Max(Lato, LatoMinimoMaschera);

   /// <summary>Si lavora sulla maschera: il bordo evidenziato è suo, non della miniatura dei pixel</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(SuiPixel))]
   public partial bool SuMaschera { get; set; }

   /// <summary>Si lavora sui pixel del livello: è l'unico selezionato e la maschera non è attiva</summary>
   public bool SuiPixel => Unico && !SuMaschera;

   /// <summary>C'è ma per ora non nasconde niente: una croce rossa sulla miniatura</summary>
   public bool MascheraDisattivata => Livello.Maschera is { Disattivata: true };

   public bool MascheraScollegata => Livello.Maschera is { Scollegata: true };

   public MaterialIconKind IconaLegame => MascheraScollegata ? MaterialIconKind.LinkVariantOff : MaterialIconKind.LinkVariant;

   public string SuggerimentoLegame => MascheraScollegata
      ? Lingua.Istanza.T("livelli.maschera.legame.collega", "La maschera resta ferma quando il livello si sposta o si trasforma · Clic: collega")
      : Lingua.Istanza.T("livelli.maschera.legame.scollega", "La maschera segue il livello quando si sposta o si trasforma · Clic: scollega");

   public string SuggerimentoMaschera => (MascheraDisattivata ? Lingua.Istanza.T("livelli.maschera.disattivata", "Maschera di livello, disattivata") : Lingua.Istanza.T("livelli.maschera", "Maschera di livello"))
      + Environment.NewLine + Lingua.Istanza.T("livelli.maschera.suggerimento", "Clic: si lavora sulla maschera · Shift+clic: disattiva o attiva · Alt+clic: il quadro mostra solo la maschera · Alt+Shift+clic: in sovrapposizione\nTrascina su un altro livello: la sposta · con Alt: la copia · con Shift: arriva invertita");

   #endregion

   /// <summary>Si sta scrivendo il nome nuovo</summary>
   [ObservableProperty]
   public partial bool InModifica { get; set; }

   [ObservableProperty]
   public partial string NomeNuovo { get; set; } = string.Empty;

   /// <summary>È selezionato: i comandi lavorano su di lui</summary>
   [ObservableProperty]
   public partial bool Attivo { get; set; }

   /// <summary>È l'unico selezionato: la miniatura ha il bordo evidenziato</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(SuiPixel))]
   public partial bool Unico { get; set; }

   /// <summary>La si sta trascinando, da sola o con le altre selezionate</summary>
   [ObservableProperty]
   public partial bool Trascinata { get; set; }

   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(SuggerimentoOcchio))]
   public partial bool Visibile { get; set; }

   /// <summary>Metodo di fusione, opacità, contenuto e memoria</summary>
   [ObservableProperty]
   public partial string Suggerimento { get; set; } = string.Empty;

   public string SuggerimentoOcchio => Visibile
      ? Lingua.Istanza.T("livelli.occhio.nascondi", "Nascondi il livello · Alt+clic: mostra solo questo · trascina sugli altri occhi per nasconderli insieme")
      : Lingua.Istanza.T("livelli.occhio.mostra", "Mostra il livello · Alt+clic: mostra solo questo · trascina sugli altri occhi per mostrarli insieme");
}

/// <summary>Un comando del pannello che si accende da solo quando la sua funzione del catalogo è realizzata</summary>
public sealed partial class PulsanteLivelli(string id, MaterialIconKind icona, Action<string> esegui, Func<string>? suggerimento = null, Func<bool>? possibile = null, Func<bool?>? valore = null, MaterialIconKind? spento = null) : ObservableObject
{
   private Funzione? Funzione => CatalogoFunzioni.Trova(id);

   /// <summary>L'ID del comando</summary>
   public string Id => id;

   /// <summary>L'icona; se ce n'è una anche per quando non è acceso, cambia con lui</summary>
   public MaterialIconKind Icona => spento is MaterialIconKind altra && !Acceso ? altra : icona;

   /// <summary>Il nome del comando, per i pulsanti con il testo</summary>
   public string Titolo => Funzione?.Titolo ?? id;

   /// <summary>Una riga trascinata è sopra il pulsante: rilasciandola il comando la riguarda</summary>
   [ObservableProperty]
   public partial bool Bersaglio { get; set; }

   /// <summary>È il cestino: come bersaglio diventa rosso</summary>
   public bool Elimina { get; } = id == "layer.delete";

   public bool Attivo => Realizzata && possibile?.Invoke() != false;

   /// <summary>Per i pulsanti che accendono e spengono: vale per tutti i livelli selezionati</summary>
   public bool Acceso => valore?.Invoke() == true;

   /// <summary>Vale solo per alcuni dei livelli selezionati</summary>
   public bool Misto => valore is not null && valore() is null;

   private bool Realizzata => Funzione?.Stato == StatoFunzione.Completata;

   public string Suggerimento => Funzione is not Funzione f ? id
      : Realizzata ? suggerimento?.Invoke() ?? f.Titolo : f.Titolo + " · " + Lingua.Istanza.F("menu.suggerimentoFase", f.FaseRoadmap.TitoloCompleto);

   public IRelayCommand Comando { get; } = new RelayCommand(() => esegui(id));

   public void AggiornaTesti()
   {
      OnPropertyChanged(nameof(Titolo));
      OnPropertyChanged(nameof(Suggerimento));
   }

   /// <summary>Il documento è cambiato: il pulsante può accendersi o spegnersi</summary>
   public void AggiornaAttivo()
   {
      OnPropertyChanged(nameof(Attivo));
      OnPropertyChanged(nameof(Acceso));
      OnPropertyChanged(nameof(Misto));
      OnPropertyChanged(nameof(Icona));
      OnPropertyChanged(nameof(Suggerimento));
   }
}

/// <summary>
/// Pannello Livelli del documento attivo: i livelli dall'alto verso il basso, con l'occhio e la miniatura.
/// Clic su una riga: è il livello su cui si lavora; con Ctrl si aggiunge o si toglie, con Shift si prendono tutti quelli in mezzo. Clic sull'occhio: mostra o nasconde (trascinando, più livelli insieme; con Alt, solo quello).
/// Doppio clic sul nome: si scrive quello nuovo.
/// Una riga trascinata (o tutte quelle selezionate) fra le altre cambia posto, con Alt ci va una copia; sul cestino si elimina, sul pulsante Nuovo livello si duplica.
/// Opacità e riempimento dei livelli selezionati si scrivono nei campi (<see cref="CampoPercento"/>), il metodo di fusione si sceglie nell'elenco: finché non si conferma si vedono solo sul quadro.
/// I pulsanti Blocca valgono per tutti i livelli selezionati; il lucchetto di una riga sblocca quel livello.
/// Alt+clic sul bordo fra due righe ritaglia quella sopra sulla forma di quella sotto, o la libera.
/// I livelli collegati a quelli selezionati hanno la catena: con Shift+clic il collegamento si disattiva, con Alt+clic si selezionano tutti.
/// Un gruppo ha la freccia che lo apre e lo chiude; il suo contenuto sta sotto, rientrato. Una riga trascinata su un gruppo ci va dentro.
/// La maschera ha la sua miniatura e la sua catena: clic per lavorare su di lei, con i tasti si disattiva o si guarda sul quadro.
/// Il filtro in alto sceglie quali righe si vedono. I pulsanti in basso si vedono già, spenti finché la loro funzione non è realizzata.
/// </summary>
public sealed partial class LivelliViewModel : PannelloViewModel
{
   //Miniature già fatte, per i pixel del livello: valgono anche cambiando scheda o annullando, e spariscono con i pixel
   private ConditionalWeakTable<SKBitmap, Bitmap> _miniature = [];

   //Una maschera si vede secondo la densità e la sfumatura, non solo secondo i suoi pixel
   private ConditionalWeakTable<MascheraLivello, Bitmap> _miniatureMaschere = [];

   //Trascinamento sugli occhi: cosa diventano i livelli toccati
   private bool? _occhiVisibili;
   private readonly HashSet<int> _occhiToccati = [];

   //Da dove parte la selezione con Shift: l'ultima riga scelta senza Shift
   private int _ancora = -1;

   public LivelliViewModel()
   {
      void Esegui(string id) => Comando?.Invoke(id);
      Blocchi =
      [
         Blocco("layer.toggleLockTransparency", BlocchiLivello.Trasparenza),
         Blocco("layer.toggleLockImage", BlocchiLivello.Immagine),
         Blocco("layer.toggleLockPosition", BlocchiLivello.Posizione),
         Blocco("layer.toggleLockNesting", BlocchiLivello.Annidamento),
         Blocco("layer.toggleLockAll", BlocchiLivello.Tutto)
      ];
      PulsanteLivelli Blocco(string id, BlocchiLivello blocco) => new(id, NomiLivelli.Icona(blocco), Esegui, () => SuggerimentoBlocco(blocco),
         () => Stato is StatoDocumento s && BlocchiLivelli.Possibile(s, blocco) && Compreso(blocco) is null,
         () => Stato is StatoDocumento s ? BlocchiLivelli.Comune(s, blocco) : false);
      Pulsanti =
      [
         Pulizia = new("layer.cleanup", MaterialIconKind.Broom, Esegui,
            () => PuoPulire || !HaDocumento
               ? Lingua.Istanza.T("livelli.pulizia.pulsante", "Pulizia livelli: elimina quelli vuoti e dà un nome agli altri")
               : MainWindowViewModel.MotivoNoPulizia,
            () => PuoPulire),
         Collega = new("layer.linkLayers", MaterialIconKind.LinkVariant, Esegui,
            () => Stato is not StatoDocumento s ? TitoloCollega(null)
               : CollegaLivelli.Scollegabili(s) ? Lingua.Istanza.T("livelli.scollega.pulsante", "Scollega i livelli selezionati")
               : CollegaLivelli.Collegabili(s) ? Lingua.Istanza.T("livelli.collega.pulsante", "Collega i livelli selezionati: si sposteranno e si trasformeranno insieme")
               : TitoloCollega(s) + Environment.NewLine + MainWindowViewModel.MotivoNoCollega,
            () => Stato is StatoDocumento s && (CollegaLivelli.Collegabili(s) || CollegaLivelli.Scollegabili(s))),
         //Il clic apre il menu degli effetti, che mostra la View
         Stile = new("layer.layerStyle.opzioniDiFusione", MaterialIconKind.AutoFix, _ => { },
            () => Stato is not StatoDocumento s || StileLivello.Possibile(s)
               ? Lingua.Istanza.T("livelli.stile.pulsante", "Stile del livello: opzioni di fusione ed effetti")
               : MainWindowViewModel.MotivoNoStile(s),
            () => Stato is StatoDocumento s && StileLivello.Possibile(s)),
         Maschera = new("layer.layerMask.mostraTutto", MaterialIconKind.CircleBoxOutline, id => Esegui(ConAlt ? "layer.layerMask.nascondiTutto" : id),
            SuggerimentoPulsanteMaschera, () => MascheraPossibile(Documento, "layer.layerMask.mostraTutto") == true),
         //Anche questo apre un menu
         Regolazione = new("layer.newFillLayer.tintaUnita", MaterialIconKind.CircleHalfFull, _ => { },
            () => Lingua.Istanza.T("livelli.regolazione.pulsante", "Nuovo livello di riempimento o di regolazione · Alt+clic su una voce: con la finestra delle opzioni"), () => HaDocumento),
         Gruppo = new("layer.new.group", MaterialIconKind.FolderOutline, _ => NuovoGruppoDalPulsante?.Invoke(ConAlt),
            () => Lingua.Istanza.T("livelli.nuovoGruppo.pulsante", "Nuovo gruppo · Alt+clic: con la finestra delle opzioni · trascina qui i livelli per metterli in un gruppo (con Alt: scegliendo le opzioni)")),
         Nuovo = new("layer.new.layer", MaterialIconKind.PlusBoxOutline, _ => NuovoLivelloDalPulsante?.Invoke(ConAlt, ConCtrl),
            () => Lingua.Istanza.T("livelli.nuovoLivello.pulsante", "Nuovo livello · Alt+clic: con la finestra delle opzioni · Ctrl+clic: sotto i livelli selezionati · trascina qui i livelli per duplicarli (con Alt: scegliendo nome e documento)")),
         Cestino = new("layer.delete", MaterialIconKind.DeleteOutline, id =>
            {
               if (MascheraBersaglio)
               {
                  TogliMaschera?.Invoke(Stato!.IndiceAttivo, !ConAlt);
               }
               else if (ConAlt)
               {
                  EliminaSubito?.Invoke(null);
               }
               else
               {
                  Esegui(id);
               }
            },
            () => MascheraBersaglio ? Lingua.Istanza.T("livelli.maschera.cestino", "Elimina la maschera del livello, o la applica: prima si chiede · Alt+clic o Canc: la elimina senza chiedere")
               : PuoEliminare || !HaDocumento
               ? Lingua.Istanza.T("livelli.elimina.pulsante", "Elimina i livelli selezionati · Alt+clic o Canc: senza chiedere · trascina qui i livelli per eliminarli")
               : MainWindowViewModel.MotivoNoElimina(Stato!),
            () => MascheraBersaglio ? PuoTogliereMaschera(Stato!.IndiceAttivo) : PuoEliminare)
      ];
      Opacita = new(this, PercentualeLivelli.Opacita, "opacita");
      Riempimento = new(this, PercentualeLivelli.Riempimento, "riempimento");
   }

   /// <summary>Mostra o nasconde i livelli indicati (posti nella pila): lo fa la finestra principale</summary>
   public Action<IReadOnlyCollection<int>, bool>? ImpostaVisibilita { get; set; }

   /// <summary>Pulsante +: livello nuovo con la finestra (Alt) e sotto quello attivo (Ctrl)</summary>
   public Action<bool, bool>? NuovoLivelloDalPulsante { get; set; }

   /// <summary>Pulsante della cartella: gruppo nuovo, con la finestra se c'è Alt</summary>
   public Action<bool>? NuovoGruppoDalPulsante { get; set; }

   /// <summary>Righe trascinate sul pulsante della cartella: vanno in un gruppo nuovo, con la finestra se c'è Alt</summary>
   public Action<IReadOnlyList<int>, bool>? RaggruppaTrascinati { get; set; }

   /// <summary>Lo Sfondo diventa un livello: con la finestra (doppio clic) o subito (lucchetto, Alt+doppio clic)</summary>
   public Action<bool>? LivelloDaSfondo { get; set; }

   /// <summary>Alt+clic sul bordo fra due righe: il livello indicato, che sta sopra, si ritaglia o torna libero</summary>
   public Action<int>? CommutaRitaglio { get; set; }

   /// <summary>Dà il colore dell'etichetta ai livelli selezionati</summary>
   public Action<ColoreLivello>? ImpostaColore { get; set; }

   /// <summary>Righe trascinate sul pulsante +: le duplica subito o, con Alt, con la finestra</summary>
   public Action<IReadOnlyList<int>, bool>? DuplicaTrascinato { get; set; }

   /// <summary>Righe trascinate fra le altre: i livelli vanno nello spazio indicato o, con true, ci vanno delle copie</summary>
   public Action<IReadOnlyList<int>, PostoPila, bool>? Riordina { get; set; }

   /// <summary>I nomi che avrebbero le copie dei livelli indicati</summary>
   public Func<IReadOnlyList<int>, IReadOnlyList<string>>? NomiCopie { get; set; }

   /// <summary>Elimina senza chiedere i livelli indicati (null = quelli selezionati): Alt+clic sul cestino, righe trascinate sul cestino</summary>
   public Action<IReadOnlyList<int>?>? EliminaSubito { get; set; }

   /// <summary>Dà un altro nome al livello indicato di un documento</summary>
   public Action<DocumentoViewModel, int, string>? Rinomina { get; set; }

   /// <summary>Clic sul lucchetto di una riga: toglie tutti i blocchi ai livelli indicati</summary>
   public Action<IReadOnlyList<int>>? Sblocca { get; set; }

   /// <summary>Shift+clic sulla catena di una riga: disattiva o riattiva il collegamento dei livelli indicati</summary>
   public Action<IReadOnlyList<int>>? CommutaCollegamento { get; set; }

   /// <summary>Alt+clic sulla catena di una riga: seleziona i livelli indicati e quelli collegati</summary>
   public Action<IReadOnlyList<int>>? SelezionaCollegati { get; set; }

   /// <summary>I livelli selezionati si possono eliminare: ce n'è almeno uno, non sono tutti e nessuno è bloccato del tutto. Di un gruppo, anche solo il gruppo</summary>
   public bool PuoEliminare => Stato is StatoDocumento s && EliminaLivelli.PossibileInParte(s, Selezionati);

   /// <summary>C'è almeno un livello che la pulizia può guardare: non solo lo Sfondo</summary>
   public bool PuoPulire => Stato is StatoDocumento s && PulisciLivelli.Possibile(s);

   public bool PuoEliminareQuesti(IReadOnlyList<int> indici) => Stato is StatoDocumento s && EliminaLivelli.Possibile(s, indici);

   /// <summary>Posti dei livelli selezionati, dal basso</summary>
   public IReadOnlyList<int> Selezionati => Stato?.Selezionati ?? [];

   /// <summary>Tasti tenuti premuti all'ultimo clic nel pannello: li scrive la View, il comando di un pulsante non li dice</summary>
   public bool ConAlt { get; set; }

   public bool ConCtrl { get; set; }

   /// <summary>Mostra solo il livello indicato, o fa tornare gli altri</summary>
   public Action<int>? MostraSolo { get; set; }

   /// <summary>È stato scelto un altro livello: la riga va portata in vista</summary>
   public event Action<RigaLivello>? AttivoDaMostrare;

   /// <summary>Le righe dall'alto (livello in cima) verso il basso</summary>
   public ObservableCollection<RigaLivello> Righe { get; } = [];

   public IReadOnlyList<PulsanteLivelli> Blocchi { get; }

   public IReadOnlyList<PulsanteLivelli> Pulsanti { get; }

   /// <summary>Nuovo livello: trascinandoci una riga la si duplica</summary>
   public PulsanteLivelli Nuovo { get; }

   /// <summary>Maschera di livello: tutta bianca o, con Alt, tutta nera</summary>
   public PulsanteLivelli Maschera { get; }

   /// <summary>Nuovo gruppo: trascinandoci delle righe vanno in un gruppo</summary>
   public PulsanteLivelli Gruppo { get; }

   /// <summary>Elimina livello: è anche dove si trascinano le righe</summary>
   public PulsanteLivelli Cestino { get; }

   /// <summary>La catena: collega i livelli selezionati o, se lo sono già tutti, li scollega</summary>
   public PulsanteLivelli Collega { get; }

   /// <summary>Il pulsante che apre il menu delle opzioni di fusione e degli effetti</summary>
   public PulsanteLivelli Stile { get; }

   /// <summary>Il pulsante che apre il menu dei livelli di riempimento e di regolazione</summary>
   public PulsanteLivelli Regolazione { get; }

   /// <summary>Dal pulsante: un livello di tinta unita, scegliendo subito il colore</summary>
   public Action? NuovaTinta { get; set; }

   /// <summary>Aggiunge subito la regolazione con quell'ID</summary>
   public Action<string>? NuovaRegolazione { get; set; }

   /// <summary>Le regolazioni selezionate diventano quella aggiunta dalla funzione con quell'ID</summary>
   public Action<string>? SostituisciRegolazione { get; set; }

   /// <summary>Dal pulsante: un livello di riempimento sfumatura, scegliendo subito la sfumatura</summary>
   public Action? NuovaSfumatura { get; set; }

   /// <summary>Dal pulsante: un livello di riempimento pattern, scegliendo subito il pattern</summary>
   public Action? NuovoPattern { get; set; }

   /// <summary>La scopa: si spegne con il solo Sfondo</summary>
   public PulsanteLivelli Pulizia { get; }

   public CampoPercento Opacita { get; }

   public CampoPercento Riempimento { get; }

   public OpzioniPannelloLivelli Opzioni { get; private set; } = new();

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
         field?.MostraAnteprima(null);
         _daMostrare = null;
         if (field is not null)
         {
            field.Documento.Cambiato -= Aggiorna;
            field.Documento.AttivoCambiato -= AggiornaRighe;
            field.MascheraCambiata -= MascheraCambiata;
            field.VistoCambiato -= Aggiorna;
         }

         field = value;
         if (value is not null)
         {
            value.Documento.Cambiato += Aggiorna;
            value.Documento.AttivoCambiato += AggiornaRighe;
            value.MascheraCambiata += MascheraCambiata;
            value.VistoCambiato += Aggiorna;
         }

         _ancora = -1;
         Righe.Clear();
         Aggiorna();
      }
   }

   private StatoDocumento? Stato => Documento?.Visto;

   public bool HaDocumento => Documento is not null;

   public string TestoNessunDocumento => Lingua.Istanza.T("livelli.nessunDocumento", "Apri o crea un documento: qui compaiono i suoi livelli.");

   //Con più livelli diversi fra loro non c'è un valore da mostrare: un trattino
   internal const string Diversi = "—";

   public string TestoBlocca => Lingua.Istanza.T("livelli.blocca", "Blocca:");

   //Il blocco più ampio che per tutti i livelli selezionati comprende già quello indicato: finché c'è, il suo pulsante è spento
   private BlocchiLivello? Compreso(BlocchiLivello blocco) =>
      Stato is not StatoDocumento s || blocco == BlocchiLivello.Tutto ? null
      : BlocchiLivelli.ComuneProprio(s, BlocchiLivello.Tutto) == true ? BlocchiLivello.Tutto
      : blocco == BlocchiLivello.Trasparenza && BlocchiLivelli.ComuneProprio(s, BlocchiLivello.Immagine) == true ? BlocchiLivello.Immagine
      : null;

   private string SuggerimentoBlocco(BlocchiLivello blocco)
   {
      string testo = NomiLivelli.SpiegaBlocco(blocco);
      return Stato is not StatoDocumento s ? testo
         : !BlocchiLivelli.Possibile(s) ? testo + Environment.NewLine + MainWindowViewModel.MotivoNoBlocchi(s)
         : !BlocchiLivelli.Possibile(s, blocco) ? testo + Environment.NewLine + (s.HaSelezionato(l => l.Contenuto is not null)
            ? Lingua.Istanza.T("livelli.blocchi.riempimento", "Non serve a un livello di riempimento o di regolazione, che non ha pixel da proteggere") : Lingua.Istanza.T("livelli.blocchi.soloLivelli", "Non vale per i gruppi"))
         : Compreso(blocco) is BlocchiLivello altro ? testo + Environment.NewLine + Lingua.Istanza.F("livelli.blocchi.compreso", NomiLivelli.Blocco(altro))
         : BlocchiLivelli.Comune(s, blocco) is null ? testo + Environment.NewLine + Lingua.Istanza.T("livelli.blocchi.misto", "Ora vale solo per alcuni dei livelli selezionati · Clic: vale per tutti")
         : testo;
   }

   public string TitoloMenu => Lingua.Istanza.T("cronologia.menu", "Menu del pannello");

   /// <summary>Quanti livelli, quanti visibili, quanti gruppi e, se non è uno solo, quanti selezionati</summary>
   public string Riepilogo => Stato is StatoDocumento s
      ? (FiltroAttivo ? Lingua.Istanza.F("filtro.riepilogo", Righe.Count, s.Livelli.Count) : Lingua.Istanza.F("livelli.riepilogo", s.Livelli.Count(l => !l.Gruppo), Enumerable.Range(0, s.Livelli.Count).Count(i => !s.Livelli[i].Gruppo && GruppiLivelli.Visibile(s, i))))
         + (s.Livelli.Any(l => l.Gruppo) && !FiltroAttivo ? " · " + Lingua.Istanza.F("livelli.riepilogo.gruppi", s.Livelli.Count(l => l.Gruppo)) : string.Empty)
         + (s.Selezionati.Count == 1 ? string.Empty : " · " + Lingua.Istanza.F("livelli.riepilogo.selezionati", s.Selezionati.Count))
      : string.Empty;

   public override void AggiornaTesti()
   {
      base.AggiornaTesti();
      foreach (PulsanteLivelli pulsante in Blocchi.Concat(Pulsanti))
      {
         pulsante.AggiornaTesti();
      }

      OnPropertyChanged(nameof(TestoNessunDocumento));
      OnPropertyChanged(nameof(TestoNessunRisultato));
      OnPropertyChanged(nameof(TestoMostraTutti));
      OnPropertyChanged(nameof(TestoCercaNome));
      //Gli elenchi si rifanno nella lingua nuova
      Criteri = [];
      RifaiVociMetodo();
      Opacita.AggiornaTesti();
      Riempimento.AggiornaTesti();
      OnPropertyChanged(nameof(TestoBlocca));
      OnPropertyChanged(nameof(TitoloMenu));
      Righe.Clear();
      Aggiorna();
   }

   /// <summary>Opzioni pannello confermate (o lette dalle impostazioni): le miniature si rifanno</summary>
   public void ImpostaOpzioni(OpzioniPannelloLivelli opzioni)
   {
      Opzioni = opzioni;
      _miniature = [];
      _miniatureMaschere = [];
      Righe.Clear();
      Aggiorna();
   }

   /// <summary>
   /// Riallinea le righe al documento. Se i livelli sono gli stessi (occhio, nome, blocchi, etichetta, collegamento, ritaglio, livello attivo) le righe restano quelle:
   /// così non sfarfallano e non si perde il punto in cui si è
   /// </summary>
   public void Aggiorna()
   {
      _occhiVisibili = null;
      _occhiToccati.Clear();
      _daMostrare = null;
      _provaMetodo = false;
      Opacita.Lascia();
      Riempimento.Lascia();
      TogliNascosti();
      IReadOnlyList<Livello> livelli = Stato?.Livelli ?? [];
      IReadOnlyList<int> mostrati = Documento?.Mostrati ?? [];
      bool stesse = Righe.Select(r => r.Indice).SequenceEqual(mostrati.Reverse())
         && Righe.All(r => PerLaRiga(r.Livello) == PerLaRiga(livelli[r.Indice]));
      if (!stesse)
      {
         _ancora = -1;
         Righe.Clear();
         foreach (int i in mostrati.Reverse())
         {
            Righe.Add(new RigaLivello { Indice = i, Livello = livelli[i], Lato = Opzioni.Lato, Miniatura = livelli[i].Contenuto is null ? MiniaturaDi(livelli[i]) : null, MiniaturaMaschera = MiniaturaDi(livelli[i].Maschera) });
         }
      }

      foreach (RigaLivello riga in Righe)
      {
         riga.Livello = livelli[riga.Indice];
         riga.Fondo = Ritaglia(livelli, riga.Indice);
         riga.Visibile = riga.Livello.Visibile;
         riga.Suggerimento = Lingua.Istanza.F("livelli.suggerimento", riga.Nome, NomiLivelli.Metodo(riga.Livello.Metodo), Percento(riga.Livello.Opacita), Percento(riga.Livello.Riempimento),
            MainWindowViewModel.FormattaMemoria((riga.Gruppo ? GruppiLivelli.Contenuto(Stato!, riga.Indice).Append(riga.Indice) : [riga.Indice]).Sum(i => Memoria(livelli[i]))));
         riga.BloccatoDa = GruppiLivelli.Contenitori(Stato!, riga.Indice).Select(i => livelli[i]).FirstOrDefault(l => BlocchiLivelli.Vale(l, BlocchiLivello.Tutto))?.Nome;
         if (riga.Gruppo)
         {
            riga.Suggerimento += Environment.NewLine + Lingua.Istanza.F("livelli.gruppo.contiene", GruppiLivelli.Contenuto(Stato!, riga.Indice).Count(i => !livelli[i].Gruppo));
         }

         if (riga.Ritagliato && Stato is StatoDocumento stato)
         {
            riga.Suggerimento += Environment.NewLine + Lingua.Istanza.F("livelli.ritagliatoSu", livelli[VisibilitaLivelli.Fondo(stato, riga.Indice)].Nome);
         }

         if (riga.ConEtichetta)
         {
            riga.Suggerimento += Environment.NewLine + Lingua.Istanza.F("livelli.colore.elenco", NomiLivelli.Colore(riga.Livello.Colore));
         }

         if (riga.Livello.Collegamento != 0)
         {
            riga.Suggerimento += Environment.NewLine + NomiCollegati(riga.Indice);
         }

         if (!riga.Sfondo)
         {
            if (riga.Livello.Blocchi != BlocchiLivello.Nessuno)
            {
               riga.Suggerimento += Environment.NewLine + Lingua.Istanza.F("livelli.blocchi.elenco", NomiLivelli.Blocchi(riga.Livello.Blocchi));
            }

            riga.Suggerimento += Environment.NewLine + Lingua.Istanza.T("livelli.rinomina.suggerimento", "Doppio clic sul nome o F2: rinomina")
               + Environment.NewLine + Lingua.Istanza.T("livelli.riordina.suggerimento", "Trascina: cambia posto nella pila · con Alt: ci va una copia");
            if (Stato is StatoDocumento s && RitaglioLivelli.Ritagliabile(s, riga.Indice))
            {
               riga.Suggerimento += Environment.NewLine + (riga.Ritagliato
                  ? Lingua.Istanza.T("livelli.ritaglio.suggerimentoRilascia", "Alt+clic sul bordo con la riga sotto: rilascia la maschera di ritaglio")
                  : Lingua.Istanza.T("livelli.ritaglio.suggerimentoCrea", "Alt+clic sul bordo con la riga sotto: crea una maschera di ritaglio"));
            }
         }
         else
         {
            riga.Suggerimento += Environment.NewLine + Lingua.Istanza.T("livelli.sfondo.suggerimento", "Doppio clic: diventa un livello · con Alt, senza finestra");
         }
      }

      OnPropertyChanged(nameof(HaDocumento));
      AggiornaFiltro();
      AggiornaAttivo();
   }

   //Quello che nella riga non cambia da solo: se è diverso la riga si rifà
   private static Livello PerLaRiga(Livello livello) => livello with
   {
      //Un riempimento cambia senza rifare la riga; se il livello diventa di pixel, o il contrario, no
      Contenuto = livello.Contenuto is null ? null : new TintaUnita(SKColors.Black), Pixel = livello.Contenuto is null ? livello.Pixel : null!,
      Aperto = false, EffettiAperti = true, Effetti = EffettiLivello.Nessuno, Nome = string.Empty, Visibile = true, Opacita = 1, Riempimento = 1, Metodo = MetodoFusione.Normale, Avanzata = FusioneAvanzata.Predefinita, Blocchi = BlocchiLivello.Nessuno, Colore = ColoreLivello.Nessuno,
      Collegamento = 0, CollegamentoDisattivato = false, Ritaglio = false, Maschera = livello.Maschera is MascheraLivello m ? m with { Disattivata = false, Scollegata = false } : null
   };

   //Pixel e maschera
   private static long Memoria(Livello livello) => (livello.Gruppo ? 0 : (long)livello.Pixel.RowBytes * livello.Pixel.Height)
      + (livello.Maschera?.Bitmap.Sum(b => (long)b.RowBytes * b.Height) ?? 0);

   //I livelli selezionati sono cambiati, o si sono aperti o chiusi un gruppo o degli effetti: allora cambiano anche le righe
   private void AggiornaRighe()
   {
      if (Stato is StatoDocumento stato && Documento is DocumentoViewModel documento
          && (!Righe.Select(r => r.Indice).SequenceEqual(documento.Mostrati.Reverse()) || Righe.Any(r => r.Aperto != stato.Livelli[r.Indice].Aperto || r.Livello.EffettiAperti != stato.Livelli[r.Indice].EffettiAperti)))
      {
         ConfermaInSospeso();
         Aggiorna();
      }
      else
      {
         AggiornaAttivo();
      }
   }

   private void AggiornaAttivo()
   {
      IReadOnlyList<int> selezionati = Selezionati;
      HashSet<long> collegamenti = [.. selezionati.Select(i => Stato!.Livelli[i].Collegamento).Where(n => n != 0)];
      List<RigaLivello> nuove = [];
      foreach (RigaLivello riga in Righe)
      {
         bool scelta = selezionati.Contains(riga.Indice);
         if (scelta && !riga.Attivo)
         {
            nuove.Add(riga);
         }

         riga.Attivo = scelta;
         riga.Unico = scelta && selezionati.Count == 1;
         riga.ConSelezionati = riga is { Gruppo: true, Aperto: false } && GruppiLivelli.Contenuto(Stato!, riga.Indice).Any(selezionati.Contains);
         bool sua = collegamenti.Contains(riga.Livello.Collegamento);
         int gruppo = sua || collegamenti.Count == 0 ? -1 : GruppiLivelli.Contenitori(Stato!, riga.Indice).FirstOrDefault(i => collegamenti.Contains(Stato!.Livelli[i].Collegamento) && !Stato!.Livelli[i].CollegamentoDisattivato, -1);
         riga.Catena = sua || gruppo >= 0;
         riga.CatenaDelGruppo = gruppo >= 0;
         riga.SuggerimentoCatena = gruppo >= 0 ? Lingua.Istanza.F("livelli.catena.gruppo", Stato!.Livelli[gruppo].Nome)
            : sua ? NomiCollegati(riga.Indice) + Environment.NewLine + (riga.Scollegato
               ? Lingua.Istanza.T("livelli.catena.riattiva", "Il collegamento è disattivato: il livello non segue gli altri · Shift+clic: riattiva")
               : Lingua.Istanza.T("livelli.catena.disattiva", "Shift+clic: disattiva il collegamento di questo livello · Alt+clic: seleziona i livelli collegati"))
            : string.Empty;
      }

      //Con più righe insieme (Tutti i livelli, Shift) il pannello resta dov'è
      if (nuove.Count == 1)
      {
         AttivoDaMostrare?.Invoke(nuove[0]);
      }

      AggiornaMaschere();
      Cestino.AggiornaAttivo();
      Collega.AggiornaAttivo();
      Stile.AggiornaAttivo();
      Regolazione.AggiornaAttivo();
      Pulizia.AggiornaAttivo();
      foreach (PulsanteLivelli blocco in Blocchi)
      {
         blocco.AggiornaAttivo();
      }

      OnPropertyChanged(nameof(Riepilogo));
      Opacita.Aggiorna();
      Riempimento.Aggiorna();
      AggiornaMetodo();
   }

   //"Collegato a: Monti, Prato": i nomi dall'alto, come nel pannello (i primi cinque)
   private string NomiCollegati(int indice)
   {
      const int massimo = 5;
      IReadOnlyList<int> compagni = CollegaLivelli.Compagni(Stato!, indice);
      string nomi = string.Join(", ", compagni.Reverse().Take(massimo).Select(i => Stato!.Livelli[i].Nome));
      return Lingua.Istanza.F("livelli.collegatoA", nomi + (compagni.Count > massimo ? ", … (+" + (compagni.Count - massimo) + ")" : string.Empty));
   }

   //Il livello o il gruppo non è ritagliato e quello sopra, nello stesso gruppo, sì
   private static bool Ritaglia(IReadOnlyList<Livello> livelli, int indice) =>
      indice + 1 < livelli.Count && livelli[indice + 1].Ritaglio && livelli[indice + 1].Profondita == livelli[indice].Profondita && (indice == 0 || !livelli[indice].Ritaglio);

   #region Maschera di ritaglio

   /// <summary>Che cosa farebbe Alt+clic sul bordo fra due righe: ritaglia quella sopra (true), la libera (false) o niente (null), e allora <paramref name="motivo"/> dice perché</summary>
   public bool? ProvaRitaglio(RigaLivello sopra, RigaLivello sotto, out string motivo)
   {
      motivo = string.Empty;
      if (Stato is not StatoDocumento stato || sopra.Indice >= stato.Livelli.Count)
      {
         return null;
      }

      if (sopra.Ritagliato)
      {
         return false;
      }

      if (!RitaglioLivelli.Ritagliabile(stato, sopra.Indice))
      {
         motivo = MotivoNoRitaglio(stato, [sopra.Indice]);
         return null;
      }

      //Il filtro può nascondere proprio il livello su cui si ritaglierebbe
      if (RitaglioLivelli.Sotto(stato, sopra.Indice) is int fondo && fondo != sotto.Indice && Righe.All(r => r.Indice != fondo))
      {
         motivo = Lingua.Istanza.F("livelli.ritaglio.nascosto", stato.Livelli[fondo].Nome);
         return null;
      }

      return true;
   }

   /// <summary>Crea o Rilascia maschera di ritaglio ha qualcosa da fare sui livelli selezionati</summary>
   public static bool PuoRitagliare(StatoDocumento stato) => RitaglioLivelli.Creabile(stato, stato.Selezionati) || RitaglioLivelli.Rilasciabile(stato, stato.Selezionati);

   /// <summary>"Crea maschera di ritaglio" o, se i livelli selezionati sono già ritagliati, "Rilascia maschera di ritaglio"</summary>
   public static string TitoloRitaglio(StatoDocumento? stato) =>
      CatalogoFunzioni.Trova(stato is not null && RitaglioLivelli.Rilascia(stato) ? "layer.releaseClippingMask" : "layer.createClippingMask")?.Titolo ?? string.Empty;

   /// <summary>Perché nessuno dei livelli indicati si può ritagliare</summary>
   public static string MotivoNoRitaglio(StatoDocumento stato, IReadOnlyList<int> indici) =>
      indici.All(i => stato.Livelli[i].Ritaglio) ? Lingua.Istanza.T("livelli.ritaglio.gia", "I livelli selezionati sono già ritagliati")
      : indici.Any(i => stato.Livelli[i].Gruppo) ? Lingua.Istanza.T("livelli.ritaglio.gruppo", "Un gruppo non si può ritagliare: può solo ritagliare i livelli sopra di lui")
      : Lingua.Istanza.T("livelli.ritaglio.senzaFondo", "Non si può ritagliare: sotto non c'è un altro livello nello stesso gruppo");

   #endregion

   /// <summary>Clic su una riga: è selezionato solo quel livello</summary>
   public void Seleziona(RigaLivello riga)
   {
      _ancora = riga.Indice;
      Documento?.Documento.SelezionaLivello(riga.Indice);
   }

   /// <summary>Ctrl+clic: il livello si aggiunge alla selezione o si toglie</summary>
   public void Alterna(RigaLivello riga)
   {
      if (Stato is StatoDocumento stato)
      {
         _ancora = riga.Indice;
         Documento?.Documento.SelezionaLivelli(SelezioneLivelli.Alterna(stato, riga.Indice));
      }
   }

   /// <summary>Shift+clic: tutti i livelli dall'ultimo scelto fino a questo; con Ctrl si aggiungono a quelli già selezionati</summary>
   public void SelezionaFinoA(RigaLivello riga, bool aggiungi)
   {
      if (Stato is not StatoDocumento stato)
      {
         return;
      }

      //La selezione può essere cambiata dalla tastiera: si parte allora dal livello attivo
      if (!stato.Selezionati.Contains(_ancora))
      {
         _ancora = stato.IndiceAttivo >= 0 ? stato.IndiceAttivo : riga.Indice;
      }

      Documento?.Documento.SelezionaLivelli(SelezioneLivelli.Intervallo(stato, _ancora, riga.Indice, aggiungi, Documento?.Mostrati));
   }

   /// <summary>Clic sulla freccia di un gruppo: lo apre o lo chiude. Con Alt anche quelli che contiene, con Ctrl tutti quelli alla stessa profondità</summary>
   public void ApriChiudi(RigaLivello riga, bool conContenuto, bool tutti)
   {
      if (Stato is not StatoDocumento stato || !riga.Gruppo)
      {
         return;
      }

      IEnumerable<int> gruppi = tutti ? Enumerable.Range(0, stato.Livelli.Count).Where(i => stato.Livelli[i].Profondita == riga.Livello.Profondita) : [riga.Indice];
      if (conContenuto)
      {
         gruppi = gruppi.SelectMany(i => GruppiLivelli.Contenuto(stato, i).Append(i));
      }

      Documento?.Documento.ApriGruppi([.. gruppi.Where(i => stato.Livelli[i].Gruppo)], !riga.Aperto);
   }

   /// <summary>Freccia destra: il gruppo selezionato si apre. Freccia sinistra: si chiude o, se è già chiuso o è un livello, si passa al gruppo che lo contiene</summary>
   public void FrecciaLato(bool destra)
   {
      if (Stato is not StatoDocumento { IndiceAttivo: >= 0 } stato)
      {
         return;
      }

      int[] gruppi = [.. stato.Selezionati.Where(i => stato.Livelli[i].Gruppo && stato.Livelli[i].Aperto != destra)];
      if (gruppi.Length > 0)
      {
         Documento?.Documento.ApriGruppi(gruppi, destra);
      }
      else if (!destra && GruppiLivelli.Padre(stato, stato.IndiceAttivo) is >= 0 and int padre && Filtro.Mostra(stato, padre))
      {
         Documento?.Documento.SelezionaLivello(padre);
      }
   }

   /// <summary>Clic sotto le righe: nessun livello selezionato</summary>
   public void Deseleziona() => RipristinaSelezione([]);

   /// <summary>Riprende la selezione di prima: trascinare una riga non la sceglie</summary>
   public void RipristinaSelezione(IReadOnlyList<int> indici) => Documento?.Documento.SelezionaLivelli(indici);

   /// <summary>Segna le righe che si stanno trascinando (nessuna: trascinamento finito)</summary>
   public void SegnaTrascinate(IReadOnlyList<int> indici)
   {
      foreach (RigaLivello riga in Righe)
      {
         riga.Trascinata = indici.Contains(riga.Indice);
      }
   }

   #region Riordino

   /// <summary>Si stanno trascinando delle righe: Esc annulla il trascinamento e non esce dallo schermo intero</summary>
   public bool InTrascinamento { get; set; }

   //Lo stato da mostrare sul quadro appena c'è tempo, e se la richiesta è già in coda
   private StatoDocumento? _daMostrare;
   private bool _anteprimaInCoda;

   /// <summary>
   /// Le righe trascinate sono sopra uno spazio fra due livelli: il quadro mostra come verrebbe, se l'opzione è accesa.
   /// Dice se i livelli ci entrerebbero ritagliati e in quanti gruppi; null se non cambierebbe niente (o se c'è lo Sfondo, che non si sposta)
   /// </summary>
   public (bool Ritagliati, int Profondita)? ProvaPosto(IReadOnlyList<int> indici, PostoPila posto, bool copia)
   {
      if (Stato is not StatoDocumento stato)
      {
         return null;
      }

      IReadOnlyList<int> principali = GruppiLivelli.Principali(stato, indici);
      StatoDocumento prova = copia
         ? DisponiLivelli.Copia(stato, principali, posto, NomiCopie?.Invoke(principali) ?? [.. principali.Select(i => stato.Livelli[i].Nome)])
         : DisponiLivelli.Sposta(stato, indici, posto);
      if (prova == stato)
      {
         FermaAnteprima();
         return null;
      }

      if (Opzioni.AnteprimaRiordino)
      {
         Anteprima(prova);
      }

      return (prova.Livelli[prova.IndiceAttivo].Ritaglio, prova.Livelli[prova.IndiceAttivo].Profondita);
   }

   /// <summary>Lo spazio della pila fra due righe, con la profondità voluta (si ferma a quelle possibili lì)</summary>
   public PostoPila? PostoFra(RigaLivello? sopra, RigaLivello? sotto, IReadOnlyList<int> trascinati, Func<int, int, int> profondita)
   {
      if (Stato is not StatoDocumento stato)
      {
         return null;
      }

      (int minima, int massima) = DisponiLivelli.Profondita(stato, sopra?.Indice, sotto?.Indice);
      return DisponiLivelli.PostoFraRighe(stato, sopra?.Indice, sotto?.Indice, trascinati, profondita(minima, massima));
   }

   /// <summary>Segna il gruppo in cui andrebbero le righe trascinate (null = nessuno)</summary>
   public void SegnaBersaglio(RigaLivello? gruppo)
   {
      foreach (RigaLivello riga in Righe)
      {
         riga.Bersaglio = riga == gruppo;
      }
   }

   /// <summary>Il quadro torna a mostrare il documento com'è</summary>
   public void FermaAnteprima() => Anteprima(null);

   //Comporre un'immagine grande richiede tempo: prima si muove la riga, poi si mostra solo l'ultimo stato chiesto
   internal void Anteprima(StatoDocumento? stato)
   {
      _daMostrare = stato;
      if (_anteprimaInCoda || Documento is not DocumentoViewModel documento)
      {
         return;
      }

      _anteprimaInCoda = true;
      Dispatcher.UIThread.Post(() =>
      {
         _anteprimaInCoda = false;
         if (Documento != documento)
         {
            return;
         }

         try
         {
            documento.MostraAnteprima(_daMostrare);
         }
         catch (OutOfMemoryException ex)
         {
            Log.Warning(ex, "Anteprima dei livelli non mostrata");
         }
      }, DispatcherPriority.Background);
   }

   #endregion

   /// <summary>Si è cliccato altrove o parte un altro comando: il nome, l'opacità e il riempimento che si stavano scrivendo valgono</summary>
   public void ConfermaInSospeso()
   {
      ConfermaRinomina();
      Opacita.Conferma();
      Riempimento.Conferma();
   }

   /// <summary>Un messaggio per la barra di stato</summary>
   public Action<string>? Avvisa { get; set; }

   #region Rinomina

   /// <summary>Doppio clic sul nome, o Rinomina livello: il nome diventa un campo. Lo Sfondo non si rinomina</summary>
   public void IniziaRinomina(RigaLivello riga)
   {
      if (riga.Sfondo)
      {
         return;
      }

      ConfermaRinomina();
      riga.NomeNuovo = riga.Nome;
      riga.InModifica = true;
      AttivoDaMostrare?.Invoke(riga);
   }

   /// <summary>Rinomina il livello attivo, il più alto dei selezionati (menu, F2)</summary>
   public void RinominaAttivo()
   {
      if (Righe.FirstOrDefault(r => r.Attivo) is { Sfondo: false } riga)
      {
         IniziaRinomina(riga);
      }
   }

   /// <summary>Se si sta scrivendo un nome, lo conferma: si è cliccato altrove o parte un altro comando</summary>
   public void ConfermaRinomina()
   {
      if (Righe.FirstOrDefault(r => r.InModifica) is RigaLivello riga)
      {
         FinisciRinomina(riga, conferma: true);
      }
   }

   /// <summary>Invio, Tab o clic altrove: il livello prende il nome scritto (vuoto, tiene il suo); Esc lo lascia com'era</summary>
   public void FinisciRinomina(RigaLivello riga, bool conferma)
   {
      if (!riga.InModifica)
      {
         return;
      }

      riga.InModifica = false;
      if (conferma && Documento is DocumentoViewModel documento)
      {
         Rinomina?.Invoke(documento, riga.Indice, riga.NomeNuovo);
      }
   }

   /// <summary>Tab e Shift+Tab: conferma e passa al nome del livello sotto o sopra, saltando lo Sfondo; dal fondo si ricomincia dalla cima, e viceversa</summary>
   public void RinominaVicino(RigaLivello riga, bool sopra)
   {
      int posto = Righe.IndexOf(riga);
      if (posto < 0)
      {
         return;
      }

      int[] giro = [.. Enumerable.Range(1, Righe.Count).Select(i => Righe[(posto + (sopra ? Righe.Count - i : i)) % Righe.Count].Indice)];
      FinisciRinomina(riga, conferma: true);
      //Con il filtro per nome la riga appena rinominata può essere sparita
      foreach (int indice in giro)
      {
         if (Righe.FirstOrDefault(r => r.Indice == indice) is { Sfondo: false } vicina)
         {
            Seleziona(vicina);
            IniziaRinomina(vicina);
            return;
         }
      }
   }

   #endregion

   #region Occhio

   /// <summary>Premuto l'occhio di una riga: cambia subito nel pannello; il documento cambia al rilascio, in una sola operazione</summary>
   public void PremiOcchio(RigaLivello riga)
   {
      _occhiToccati.Clear();
      _occhiVisibili = !riga.Visibile;
      PassaSuOcchio(riga);
   }

   /// <summary>Trascinando sugli occhi delle altre righe, diventano come il primo</summary>
   public void PassaSuOcchio(RigaLivello riga)
   {
      if (_occhiVisibili is bool visibile && _occhiToccati.Add(riga.Indice))
      {
         riga.Visibile = visibile;
      }
   }

   /// <summary>Rilasciato il pulsante: i livelli toccati cambiano insieme. Se il trascinamento si è interrotto gli occhi tornano com'erano</summary>
   public void RilasciaOcchio(bool conferma)
   {
      if (_occhiVisibili is not bool visibile)
      {
         return;
      }

      int[] toccati = [.. _occhiToccati];
      _occhiVisibili = null;
      _occhiToccati.Clear();
      if (conferma)
      {
         ImpostaVisibilita?.Invoke(toccati, visibile);
      }

      Aggiorna();
   }

   /// <summary>Tasto destro sull'occhio: questo livello, tutti gli altri, e il colore di quelli selezionati</summary>
   public IReadOnlyList<VoceMenu> VociOcchio(RigaLivello riga)
   {
      bool solo = Stato is StatoDocumento s && VisibilitaLivelli.Solo(s, [riga.Indice]);
      return
      [
         new VoceMenu
         {
            Titolo = riga.Visibile ? Lingua.Istanza.T("livelli.nascondiQuesto", "Nascondi questo livello") : Lingua.Istanza.T("livelli.mostraQuesto", "Mostra questo livello"),
            Icona = riga.Visibile ? MaterialIconKind.EyeOffOutline : MaterialIconKind.EyeOutline,
            Comando = new RelayCommand(() => ImpostaVisibilita?.Invoke([riga.Indice], !riga.Visibile))
         },
         new VoceMenu
         {
            Titolo = solo ? Lingua.Istanza.T("livelli.mostraAltri", "Mostra di nuovo gli altri livelli") : Lingua.Istanza.T("livelli.nascondiAltri", "Nascondi tutti gli altri livelli"),
            Comando = new RelayCommand(() => MostraSolo?.Invoke(riga.Indice)),
            Attiva = Stato?.Livelli.Count > 1
         },
         VoceMenu.Separatore,
         .. VociColore(Stato, c => ImpostaColore?.Invoke(c))
      ];
   }

   #endregion

   #region Menu

   /// <summary>È selezionato solo un gruppo: i nomi dei comandi parlano di lui</summary>
   public static bool SoloGruppo(StatoDocumento? stato) => stato is { Selezionati.Count: 1, LivelloAttivo.Gruppo: true };

   /// <summary>Menu ☰ del pannello</summary>
   public IReadOnlyList<VoceMenu> VociMenu() =>
   [
      .. VociLivello(),
      VoceMenu.Separatore,
      Voce("layer.expandAllGroups", Stato is StatoDocumento g && g.Livelli.Any(l => l is { Gruppo: true, Aperto: false })),
      Voce("layer.collapseAllGroups", Stato is StatoDocumento a && a.Livelli.Any(l => l is { Gruppo: true, Aperto: true })),
      VoceMenu.Separatore,
      VociOpzioniFiltro(),
      Voce("layer.panelOptions")
   ];

   /// <summary>Il menu del pulsante dei riempimenti e delle regolazioni: quelle che arrivano dopo si vedono già, e dicono quando</summary>
   public IReadOnlyList<VoceMenu> VociRegolazione()
   {
      return
      [
         Riempimento("layer.newFillLayer.tintaUnita", () => NuovaTinta?.Invoke()),
         Riempimento("layer.newFillLayer.sfumatura", () => NuovaSfumatura?.Invoke()),
         Riempimento("layer.newFillLayer.pattern", () => NuovoPattern?.Invoke()),
         VoceMenu.Separatore,
         .. CatalogoFunzioni.IdRegolazioni.Append(null).Concat(RegolazioniViewModel.Altre).Select(id => id is null ? VoceMenu.Separatore
            : CatalogoFunzioni.Trova(id)?.Stato == StatoFunzione.Completata ? Riempimento(id, () => NuovaRegolazione?.Invoke(id)) : Voce(id, HaDocumento))
      ];

      //Da qui si sceglie subito il contenuto, dal menu Livello prima il nome
      VoceMenu Riempimento(string id, Action nuovo)
      {
         VoceMenu voce = Voce(id, HaDocumento);
         return new VoceMenu { Titolo = voce.Titolo, Icona = voce.Icona, Attiva = voce.Attiva, Comando = new RelayCommand(nuovo) };
      }
   }

   /// <summary>Le voci che lavorano sui livelli selezionati: menu ☰ e tasto destro su una riga</summary>
   public IReadOnlyList<VoceMenu> VociLivello()
   {
      bool scelti = Selezionati.Count > 0;
      bool gruppo = SoloGruppo(Stato);
      bool visibile = !scelti || Selezionati.Any(i => Stato!.Livelli[i].Visibile);
      bool unione = Stato is StatoDocumento u && UnisciLivelli.Tipo(u) != TipoUnione.Nessuna;
      bool visibili = Stato is StatoDocumento v && UnisciLivelli.PossibileVisibili(v);
      //Sullo Sfondo la prima voce lo trasforma in un livello
      IReadOnlyList<VoceMenu> sfondo = Stato?.LivelloAttivo?.Sfondo == true ? [Voce("layer.new.layerFromBackground"), VoceMenu.Separatore] : [];
      return
      [
         .. sfondo,
         Voce("layer.cleanup", PuoPulire),
         VoceMenu.Separatore,
         Voce("layer.new.layer", HaDocumento, TitoloNuovo("layer.new.layer")),
         Voce("layer.new.group", HaDocumento, TitoloNuovo("layer.new.group")),
         Voce("layer.duplicate", scelti, TitoloDuplica(Stato)),
         Voce("layer.copyToDocument", scelti),
         Voce("layer.delete", PuoEliminare, gruppo ? Lingua.Istanza.T("livelli.eliminaGruppo", "Elimina gruppo") : Selezionati.Count > 1 ? Lingua.Istanza.T("livelli.eliminaPiu", "Elimina livelli") : Lingua.Istanza.T("livelli.elimina", "Elimina livello")),
         Voce("layer.deleteHidden", Stato is StatoDocumento s && EliminaLivelli.PossibileNascosti(s), Lingua.Istanza.T("livelli.eliminaNascosti", "Elimina livelli nascosti")),
         Voce("layer.groupLayers", HaDocumento && (!scelti || GruppiLivelli.Raggruppabili(Stato!))),
         Voce("layer.ungroupLayers", scelti && GruppiLivelli.Separabili(Stato!)),
         VoceMenu.Separatore,
         Voce("layer.quickExportAsPng", HaDocumento),
         Voce("layer.exportAs", HaDocumento),
         VoceMenu.Separatore,
         Voce("layer.mergeDown", unione, TitoloUnisci(Stato)),
         Voce("layer.mergeVisible", visibili),
         Voce("layer.flattenImage", Stato is StatoDocumento i && UnisciLivelli.PossibileImmagine(i)),
         Voce("layer.stampDown", unione, TitoloTimbra(Stato)),
         Voce("layer.stampVisible", visibili),
         VoceMenu.Separatore,
         Voce("layer.linkLayers", Stato is StatoDocumento l && (CollegaLivelli.Collegabili(l) || CollegaLivelli.Scollegabili(l)), TitoloCollega(Stato)),
         Voce("layer.selectLinked", Stato is StatoDocumento sc && CollegaLivelli.Selezionabili(sc)),
         Voce("layer.toggleLink", Stato?.HaSelezionato(x => x.Collegamento != 0) == true, TitoloAttivaCollegamento(Stato)),
         Voce("layer.lockLayers", Stato is StatoDocumento b && BlocchiLivelli.Possibile(b), gruppo ? Lingua.Istanza.T("livelli.bloccaGruppo", "Blocca gruppo…") : null),
         Voce("layer.rename", Stato is StatoDocumento a && RinominaLivelli.Possibile(a, a.IndiceAttivo), TitoloRinomina(Stato)),
         Voce(visibile ? "layer.hideLayers" : "layer.showLayers", scelti, !gruppo ? null
            : visibile ? Lingua.Istanza.T("livelli.nascondiGruppo", "Nascondi gruppo") : Lingua.Istanza.T("livelli.mostraGruppo", "Mostra gruppo")),
         Voce("layer.showOnly", scelti && Stato!.Livelli.Count > 1, TitoloMostraSolo(Stato)),
         VoceIsola(),
         new VoceMenu
         {
            Titolo = CatalogoFunzioni.Trova("layer.setLabelColor")?.Titolo ?? string.Empty,
            Icona = CatalogoFunzioni.Trova("layer.setLabelColor")?.Icona,
            Attiva = Stato is StatoDocumento c && ColoreLivelli.Possibile(c),
            Voci = VociColore(Stato, colore => ImpostaColore?.Invoke(colore))
         },
         VoceMenu.Separatore,
         Voce("layer.layerStyle.opzioniDiFusione", Stato is StatoDocumento st && StileLivello.Possibile(st)),
         Voce("layer.new.groupFromLayers", Stato is StatoDocumento r && GruppiLivelli.Raggruppabili(r), Lingua.Istanza.T("livelli.gruppoDaLivelli", "Nuovo gruppo da livelli…")),
         Voce("layer.new.frameFromLayers", HaDocumento),
         Voce("layer.new.artboard", HaDocumento),
         Voce("layer.new.artboardFromLayers", HaDocumento),
         VoceMenu.Separatore,
         Voce("layer.contentOptions", Stato is StatoDocumento co && RiempimentoLivelli.Modificabili(co).Count > 0),
         NomiRegolazioni.VoceSostituisci(Stato, id => SostituisciRegolazione?.Invoke(id)),
         Voce("layer.rasterize.livello", Stato is StatoDocumento ra && RiempimentoLivelli.Rasterizzabili(ra, tutti: false).Count > 0, Selezionati.Count > 1
            ? Lingua.Istanza.T("cronologia.rasterizza.livelli", "Rasterizza livelli") : Lingua.Istanza.T("cronologia.rasterizza.livello", "Rasterizza livello")),
         Voce("layer.smartObjects.convertiInOggettoAvanzato", HaDocumento),
         Voce("layer.maskAllObjects", HaDocumento),
         VoceMenu.Separatore,
         Voce("layer.createClippingMask", Stato is StatoDocumento m && PuoRitagliare(m), TitoloRitaglio(Stato)),
         VoceMenu.Separatore,
         VoceGestione("layer.layerStyle.copiaStileLivello"),
         VoceGestione("layer.layerStyle.incollaStileLivello"),
         VoceGestione("layer.layerStyle.cancellaStileLivello"),
         VoceGestione("layer.layerStyle.clearAllDisabled"),
         VoceMenu.Separatore,
         Voce("layer.copyCss", HaDocumento),
         Voce("layer.copySvg", HaDocumento)
      ];
   }

   private VoceMenu VoceIsola()
   {
      VoceMenu voce = Voce("select.isolateLayers", PuoIsolare);
      voce.Spuntata = Isolati;
      return voce;
   }

   /// <summary>Nessun colore e gli undici colori, ognuno con il suo campione: spunta se è di tutti i livelli selezionati, trattino se è solo di alcuni</summary>
   public static IReadOnlyList<VoceMenu> VociColore(StatoDocumento? stato, Action<ColoreLivello> scegli)
   {
      List<VoceMenu> voci = [];
      foreach (ColoreLivello colore in Enum.GetValues<ColoreLivello>())
      {
         VoceMenu voce = new()
         {
            Titolo = colore == ColoreLivello.Nessuno ? Lingua.Istanza.T("livelli.colore.nessuno", "Nessun colore") : NomiLivelli.Colore(colore),
            Tinta = NomiLivelli.Pennello(colore),
            Icona = colore == ColoreLivello.Nessuno ? MaterialIconKind.CloseBoxOutline : null,
            Comando = new RelayCommand(() => scegli(colore)),
            Parametro = colore
         };
         AggiornaVoceColore(voce, stato);
         voci.Add(voce);
         if (colore == ColoreLivello.Nessuno)
         {
            voci.Add(VoceMenu.Separatore);
         }
      }

      return voci;
   }

   /// <summary>Accende e segna la voce di un colore secondo i livelli selezionati</summary>
   public static void AggiornaVoceColore(VoceMenu voce, StatoDocumento? stato)
   {
      if (voce.Parametro is ColoreLivello colore)
      {
         bool? comune = stato is null ? false : ColoreLivelli.Comune(stato, colore);
         voce.Attiva = stato is not null && ColoreLivelli.Possibile(stato);
         voce.Spuntata = comune == true;
         voce.Parziale = comune is null;
      }
   }

   /// <summary>"Collega livelli" o, se quelli selezionati lo sono già tutti, "Scollega livelli"</summary>
   public static string TitoloCollega(StatoDocumento? stato) => stato is not null && CollegaLivelli.Scollegabili(stato)
      ? Lingua.Istanza.T("livelli.scollega", "Scollega livelli")
      : CatalogoFunzioni.Trova("layer.linkLayers")?.Titolo ?? string.Empty;

   /// <summary>"Disattiva collegamento" o, se fra i livelli selezionati non ce n'è uno attivo, "Riattiva collegamento"</summary>
   public static string TitoloAttivaCollegamento(StatoDocumento? stato) => stato?.HaSelezionato(l => l.Collegamento != 0) == true && !stato.HaSelezionato(l => l is { Collegamento: not 0, CollegamentoDisattivato: false })
      ? Lingua.Istanza.T("livelli.riattivaCollegamento", "Riattiva collegamento")
      : CatalogoFunzioni.Trova("layer.toggleLink")?.Titolo ?? string.Empty;

   /// <summary>"Rinomina livello…" o "Rinomina gruppo…"</summary>
   public static string TitoloRinomina(StatoDocumento? stato) => stato?.LivelloAttivo?.Gruppo == true
      ? Lingua.Istanza.T("livelli.menuRinominaGruppo", "Rinomina gruppo…")
      : CatalogoFunzioni.Trova("layer.rename")?.Titolo ?? string.Empty;

   /// <summary>"Duplica livello…", "Duplica gruppo…" o, con più livelli selezionati, "Duplica livelli…"</summary>
   public static string TitoloDuplica(StatoDocumento? stato) => stato?.Selezionati.Count > 1
      ? Lingua.Istanza.T("livelli.menuDuplica", "Duplica livelli…")
      : SoloGruppo(stato) ? Lingua.Istanza.T("livelli.menuDuplicaGruppo", "Duplica gruppo…")
      : CatalogoFunzioni.Trova("layer.duplicate")?.Titolo ?? string.Empty;

   /// <summary>"Mostra solo questo livello" o, con più livelli selezionati, "Mostra solo questi livelli"</summary>
   public static string TitoloMostraSolo(StatoDocumento? stato) => stato?.Selezionati.Count > 1
      ? Lingua.Istanza.T("livelli.menuMostraSolo", "Mostra solo questi livelli")
      : CatalogoFunzioni.Trova("layer.showOnly")?.Titolo ?? string.Empty;

   /// <summary>"Unisci sotto" o, secondo i livelli selezionati, "Unisci livelli", "Unisci gruppo" o "Unisci maschera di ritaglio"</summary>
   public static string TitoloUnisci(StatoDocumento? stato) =>
      stato?.Selezionati.Count > 1 ? CatalogoFunzioni.Trova("layer.mergeLayers")?.Titolo ?? string.Empty
      : SoloGruppo(stato) ? CatalogoFunzioni.Trova("layer.mergeGroup")?.Titolo ?? string.Empty
      : stato is not null && UnisciLivelli.Tipo(stato) == TipoUnione.Ritaglio ? Lingua.Istanza.T("livelli.unisci.ritaglio", "Unisci maschera di ritaglio")
      : CatalogoFunzioni.Trova("layer.mergeDown")?.Titolo ?? string.Empty;

   /// <summary>"Timbra sotto" o, secondo i livelli selezionati, "Timbra livelli", "Timbra gruppo" o "Timbra maschera di ritaglio"</summary>
   public static string TitoloTimbra(StatoDocumento? stato) =>
      stato?.Selezionati.Count > 1 ? Lingua.Istanza.T("livelli.timbra.livelli", "Timbra livelli")
      : SoloGruppo(stato) ? Lingua.Istanza.T("livelli.timbra.gruppo", "Timbra gruppo")
      : stato is not null && UnisciLivelli.Tipo(stato) == TipoUnione.Ritaglio ? Lingua.Istanza.T("livelli.timbra.ritaglio", "Timbra maschera di ritaglio")
      : CatalogoFunzioni.Trova("layer.stampDown")?.Titolo ?? string.Empty;

   //Nel menu Livello › Nuovo la voce è solo "Livello…": qui serve intera
   private static string TitoloNuovo(string id) =>
      id == "layer.new.layer" ? Lingua.Istanza.T("livelli.nuovoLivello", "Nuovo livello…") : Lingua.Istanza.T("livelli.nuovoGruppo", "Nuovo gruppo…");

   #endregion

   private static string Percento(double valore) => (valore * 100).ToString("0", CultureInfo.CurrentCulture) + "%";

   //Il doppio dei pixel, per gli schermi ad alta densità
   private Bitmap? MiniaturaDi(Livello livello) => Opzioni.Lato == 0 || livello.Gruppo ? null
      : MiniaturaDi(_miniature, livello.Pixel, () => MiniaturaLivello.Crea(livello, Opzioni.Lato * 2, Opzioni.Contenuto == ContenutoMiniatura.LimitiLivello));

   private Bitmap? MiniaturaDi(MascheraLivello? maschera) => maschera is null ? null
      : MiniaturaDi(_miniatureMaschere, maschera, () => MiniaturaLivello.Crea(maschera, Math.Max(Opzioni.Lato, RigaLivello.LatoMinimoMaschera) * 2));

   private static Bitmap? MiniaturaDi<T>(ConditionalWeakTable<T, Bitmap> pronte, T chi, Func<SKBitmap> crea) where T : class
   {
      if (pronte.TryGetValue(chi, out Bitmap? pronta))
      {
         return pronta;
      }

      try
      {
         using SKBitmap piccola = crea();
         using SKData png = piccola.Encode(SKEncodedImageFormat.Png, 100);
         using MemoryStream flusso = new(png.ToArray());
         Bitmap miniatura = new(flusso);
         pronte.Add(chi, miniatura);
         return miniatura;
      }
      catch (Exception ex) when (ex is OutOfMemoryException or ObjectDisposedException)
      {
         Log.Warning(ex, "Miniatura del livello non creata");
         return null;
      }
   }
}
