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

/// <summary>Una riga del pannello Livelli: occhio, miniatura, nome e, se il livello è bloccato, il lucchetto</summary>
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
         OnPropertyChanged(nameof(Etichetta));
         OnPropertyChanged(nameof(ConEtichetta));
         OnPropertyChanged(nameof(Bloccato));
         OnPropertyChanged(nameof(Lucchetto));
         OnPropertyChanged(nameof(SuggerimentoLucchetto));
      }
   }

   public string Nome => Livello.Nome;

   /// <summary>È lo Sfondo: resta in fondo e non ha trasparenza</summary>
   public bool Sfondo => Livello.Sfondo;

   /// <summary>Ha almeno un blocco (lo Sfondo ha sempre i suoi): la riga ha il lucchetto</summary>
   public bool Bloccato => BlocchiLivelli.Di(Livello) != BlocchiLivello.Nessuno;

   /// <summary>Lucchetto pieno se è bloccato tutto, vuoto se solo in parte</summary>
   public MaterialIconKind Lucchetto => BlocchiLivelli.Vale(Livello, BlocchiLivello.Tutto) ? MaterialIconKind.Lock : MaterialIconKind.LockOutline;

   public string SuggerimentoLucchetto => Sfondo
      ? Lingua.Istanza.T("livelli.bloccato", "Lo Sfondo è bloccato: resta in fondo alla pila e non ha trasparenza · Clic: diventa subito un livello")
      : Lingua.Istanza.F("livelli.blocchi.riga", NomiLivelli.Blocchi(Livello.Blocchi));

   /// <summary>Si vede solo dov'è il livello che lo ritaglia: la riga è rientrata, con la freccia</summary>
   public bool Ritagliato => Livello.Ritaglio && Indice > 0;

   /// <summary>Ritaglia i livelli sopra di lui: il nome è sottolineato</summary>
   public bool Fondo { get; init; }

   public TextDecorationCollection? Sottolineatura => Fondo ? TextDecorations.Underline : null;

   /// <summary>Etichetta: tinge la colonna dell'occhio</summary>
   public IBrush Etichetta => NomiLivelli.Pennello(Livello.Colore) ?? Brushes.Transparent;

   /// <summary>L'occhio resta leggibile anche sulle tinte chiare</summary>
   public bool ConEtichetta => Livello.Colore != ColoreLivello.Nessuno;

   public Bitmap? Miniatura { get; init; }

   /// <summary>Lato del riquadro della miniatura (0 = senza miniature)</summary>
   public int Lato { get; init; }

   public bool HaMiniatura => Lato > 0;

   public double Altezza => Math.Max(30, Lato + 8);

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
public sealed partial class PulsanteLivelli(string id, MaterialIconKind icona, Action<string> esegui, Func<string>? suggerimento = null, Func<bool>? possibile = null, Func<bool?>? valore = null) : ObservableObject
{
   private Funzione? Funzione => CatalogoFunzioni.Trova(id);

   public MaterialIconKind Icona { get; } = icona;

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

   public void AggiornaTesti() => OnPropertyChanged(nameof(Suggerimento));

   /// <summary>Il documento è cambiato: il pulsante può accendersi o spegnersi</summary>
   public void AggiornaAttivo()
   {
      OnPropertyChanged(nameof(Attivo));
      OnPropertyChanged(nameof(Acceso));
      OnPropertyChanged(nameof(Misto));
      OnPropertyChanged(nameof(Suggerimento));
   }
}

/// <summary>
/// Pannello Livelli del documento attivo: i livelli dall'alto verso il basso, con l'occhio e la miniatura.
/// Clic su una riga: è il livello su cui si lavora; con Ctrl si aggiunge o si toglie, con Shift si prendono tutti quelli in mezzo. Clic sull'occhio: mostra o nasconde (trascinando, più livelli insieme; con Alt, solo quello).
/// Doppio clic sul nome: si scrive quello nuovo.
/// Una riga trascinata (o tutte quelle selezionate) fra le altre cambia posto, con Alt ci va una copia; sul cestino si elimina, sul pulsante Nuovo livello si duplica.
/// L'opacità dei livelli selezionati si scrive nel campo, si cambia con le frecce o la rotella, trascinando l'etichetta o con il cursore: finché non si conferma si vede solo sul quadro.
/// I pulsanti Blocca valgono per tutti i livelli selezionati; il lucchetto di una riga sblocca quel livello.
/// Il filtro in alto sceglie quali righe si vedono. Metodo di fusione e pulsanti in basso si vedono già, spenti finché la loro funzione non è realizzata.
/// </summary>
public sealed partial class LivelliViewModel : PannelloViewModel
{
   //Miniature già fatte, per i pixel del livello: valgono anche cambiando scheda o annullando, e spariscono con i pixel
   private ConditionalWeakTable<SKBitmap, Bitmap> _miniature = [];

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
         () => Stato is StatoDocumento s && BlocchiLivelli.Possibile(s) && Compreso(blocco) is null,
         () => Stato is StatoDocumento s ? BlocchiLivelli.Comune(s, blocco) : false);
      Pulsanti =
      [
         Pulizia = new("layer.cleanup", MaterialIconKind.Broom, Esegui,
            () => PuoPulire || !HaDocumento
               ? Lingua.Istanza.T("livelli.pulizia.pulsante", "Pulizia livelli: elimina quelli vuoti e dà un nome agli altri")
               : MainWindowViewModel.MotivoNoPulizia,
            () => PuoPulire),
         new("layer.linkLayers", MaterialIconKind.LinkVariant, Esegui),
         new("layer.layerStyle.opzioniDiFusione", MaterialIconKind.AutoFix, Esegui),
         new("layer.layerMask.mostraTutto", MaterialIconKind.CircleBoxOutline, Esegui),
         new("layer.newAdjustmentLayer.curve", MaterialIconKind.CircleHalfFull, Esegui),
         new("layer.new.group", MaterialIconKind.FolderOutline, Esegui),
         Nuovo = new("layer.new.layer", MaterialIconKind.PlusBoxOutline, _ => NuovoLivelloDalPulsante?.Invoke(ConAlt, ConCtrl),
            () => Lingua.Istanza.T("livelli.nuovoLivello.pulsante", "Nuovo livello · Alt+clic: con la finestra delle opzioni · Ctrl+clic: sotto i livelli selezionati · trascina qui i livelli per duplicarli (con Alt: scegliendo nome e documento)")),
         Cestino = new("layer.delete", MaterialIconKind.DeleteOutline, id =>
            {
               if (ConAlt)
               {
                  EliminaSubito?.Invoke(null);
               }
               else
               {
                  Esegui(id);
               }
            },
            () => PuoEliminare || !HaDocumento
               ? Lingua.Istanza.T("livelli.elimina.pulsante", "Elimina i livelli selezionati · Alt+clic o Canc: senza chiedere · trascina qui i livelli per eliminarli")
               : MainWindowViewModel.MotivoNoElimina(Stato!),
            () => PuoEliminare)
      ];
      Metodo = new("layer.setBlendMode", MaterialIconKind.LayersOutline, Esegui);
      Riempimento = new("layer.setFill", MaterialIconKind.FormatColorFill, Esegui);
   }

   /// <summary>Mostra o nasconde i livelli indicati (posti nella pila): lo fa la finestra principale</summary>
   public Action<IReadOnlyCollection<int>, bool>? ImpostaVisibilita { get; set; }

   /// <summary>Pulsante +: livello nuovo con la finestra (Alt) e sotto quello attivo (Ctrl)</summary>
   public Action<bool, bool>? NuovoLivelloDalPulsante { get; set; }

   /// <summary>Lo Sfondo diventa un livello: con la finestra (doppio clic) o subito (lucchetto, Alt+doppio clic)</summary>
   public Action<bool>? LivelloDaSfondo { get; set; }

   /// <summary>Dà il colore dell'etichetta ai livelli selezionati</summary>
   public Action<ColoreLivello>? ImpostaColore { get; set; }

   /// <summary>Righe trascinate sul pulsante +: le duplica subito o, con Alt, con la finestra</summary>
   public Action<IReadOnlyList<int>, bool>? DuplicaTrascinato { get; set; }

   /// <summary>Righe trascinate fra le altre: i livelli vanno nello spazio indicato (contato dal basso) o, con true, ci vanno delle copie</summary>
   public Action<IReadOnlyList<int>, int, bool>? Riordina { get; set; }

   /// <summary>I nomi che avrebbero le copie dei livelli indicati</summary>
   public Func<IReadOnlyList<int>, IReadOnlyList<string>>? NomiCopie { get; set; }

   /// <summary>Elimina senza chiedere i livelli indicati (null = quelli selezionati): Alt+clic sul cestino, righe trascinate sul cestino</summary>
   public Action<IReadOnlyList<int>?>? EliminaSubito { get; set; }

   /// <summary>Dà un altro nome al livello indicato di un documento</summary>
   public Action<DocumentoViewModel, int, string>? Rinomina { get; set; }

   /// <summary>Clic sul lucchetto di una riga: toglie tutti i blocchi ai livelli indicati</summary>
   public Action<IReadOnlyList<int>>? Sblocca { get; set; }

   /// <summary>I livelli selezionati si possono eliminare: ce n'è almeno uno, non sono tutti e nessuno è bloccato del tutto</summary>
   public bool PuoEliminare => PuoEliminareQuesti(Selezionati);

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

   /// <summary>Elimina livello: è anche dove si trascinano le righe</summary>
   public PulsanteLivelli Cestino { get; }

   /// <summary>La scopa: si spegne con il solo Sfondo</summary>
   public PulsanteLivelli Pulizia { get; }

   public PulsanteLivelli Metodo { get; }

   public PulsanteLivelli Riempimento { get; }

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
            field.Documento.AttivoCambiato -= AggiornaAttivo;
         }

         field = value;
         if (value is not null)
         {
            value.Documento.Cambiato += Aggiorna;
            value.Documento.AttivoCambiato += AggiornaAttivo;
         }

         _ancora = -1;
         Righe.Clear();
         Aggiorna();
      }
   }

   private StatoDocumento? Stato => Documento?.Documento.Stato;

   public bool HaDocumento => Documento is not null;

   public string TestoNessunDocumento => Lingua.Istanza.T("livelli.nessunDocumento", "Apri o crea un documento: qui compaiono i suoi livelli.");

   //Con più livelli diversi fra loro non c'è un valore da mostrare: un trattino
   private const string Diversi = "—";

   public string TestoMetodo => Comune(l => l.Metodo, MetodoFusione.Normale) is MetodoFusione metodo ? NomiLivelli.Metodo(metodo) : Diversi;

   //Il valore dei livelli selezionati se è lo stesso per tutti (null = diversi); senza selezione, quello indicato
   private T? Comune<T>(Func<Livello, T> valore, T senza) where T : struct
   {
      T[] valori = Stato is StatoDocumento s ? [.. s.Selezionati.Select(i => valore(s.Livelli[i])).Distinct()] : [];
      return valori.Length switch { 0 => senza, 1 => valori[0], _ => null };
   }

   public string TestoRiempimento => Lingua.Istanza.F("livelli.riempimento", Percento(1));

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
         : Compreso(blocco) is BlocchiLivello altro ? testo + Environment.NewLine + Lingua.Istanza.F("livelli.blocchi.compreso", NomiLivelli.Blocco(altro))
         : BlocchiLivelli.Comune(s, blocco) is null ? testo + Environment.NewLine + Lingua.Istanza.T("livelli.blocchi.misto", "Ora vale solo per alcuni dei livelli selezionati · Clic: vale per tutti")
         : testo;
   }

   public string TitoloMenu => Lingua.Istanza.T("cronologia.menu", "Menu del pannello");

   /// <summary>Quanti livelli, quanti visibili e, se non è uno solo, quanti selezionati</summary>
   public string Riepilogo => Stato is StatoDocumento s
      ? (FiltroAttivo ? Lingua.Istanza.F("filtro.riepilogo", Righe.Count, s.Livelli.Count) : Lingua.Istanza.F("livelli.riepilogo", s.Livelli.Count, s.Livelli.Count(l => l.Visibile)))
         + (s.Selezionati.Count == 1 ? string.Empty : " · " + Lingua.Istanza.F("livelli.riepilogo.selezionati", s.Selezionati.Count))
      : string.Empty;

   public override void AggiornaTesti()
   {
      base.AggiornaTesti();
      foreach (PulsanteLivelli pulsante in Blocchi.Concat(Pulsanti).Append(Metodo).Append(Riempimento))
      {
         pulsante.AggiornaTesti();
      }

      OnPropertyChanged(nameof(TestoNessunDocumento));
      OnPropertyChanged(nameof(TestoNessunRisultato));
      OnPropertyChanged(nameof(TestoMostraTutti));
      OnPropertyChanged(nameof(TestoCercaNome));
      //Gli elenchi si rifanno nella lingua nuova
      Criteri = [];
      OnPropertyChanged(nameof(TestoMetodo));
      OnPropertyChanged(nameof(EtichettaOpacita));
      OnPropertyChanged(nameof(TestoRiempimento));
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
      Righe.Clear();
      Aggiorna();
   }

   /// <summary>
   /// Riallinea le righe al documento. Se i livelli sono gli stessi (occhio, nome, blocchi, etichetta, livello attivo) le righe restano quelle:
   /// così non sfarfallano e non si perde il punto in cui si è
   /// </summary>
   public void Aggiorna()
   {
      _occhiVisibili = null;
      _occhiToccati.Clear();
      _daMostrare = null;
      _provaOpacita = null;
      TogliNascosti();
      IReadOnlyList<Livello> livelli = Stato?.Livelli ?? [];
      IReadOnlyList<int> mostrati = Documento?.Mostrati ?? [];
      bool stesse = Righe.Select(r => r.Indice).SequenceEqual(mostrati.Reverse())
         && Righe.All(r => r.Livello with { Nome = string.Empty, Visibile = true, Opacita = 1, Metodo = MetodoFusione.Normale, Blocchi = BlocchiLivello.Nessuno, Colore = ColoreLivello.Nessuno }
            == livelli[r.Indice] with { Nome = string.Empty, Visibile = true, Opacita = 1, Metodo = MetodoFusione.Normale, Blocchi = BlocchiLivello.Nessuno, Colore = ColoreLivello.Nessuno }
            && r.Fondo == Ritaglia(livelli, r.Indice));
      if (!stesse)
      {
         _ancora = -1;
         Righe.Clear();
         foreach (int i in mostrati.Reverse())
         {
            Righe.Add(new RigaLivello { Indice = i, Livello = livelli[i], Lato = Opzioni.Lato, Fondo = Ritaglia(livelli, i), Miniatura = MiniaturaDi(livelli[i]) });
         }
      }

      foreach (RigaLivello riga in Righe)
      {
         riga.Livello = livelli[riga.Indice];
         riga.Visibile = riga.Livello.Visibile;
         riga.Suggerimento = Lingua.Istanza.F("livelli.suggerimento", riga.Nome, NomiLivelli.Metodo(riga.Livello.Metodo), Percento(riga.Livello.Opacita),
            MainWindowViewModel.FormattaMemoria((long)riga.Livello.Pixel.RowBytes * riga.Livello.Pixel.Height));
         if (riga.Ritagliato && Stato is StatoDocumento stato)
         {
            riga.Suggerimento += Environment.NewLine + Lingua.Istanza.F("livelli.ritagliatoSu", livelli[VisibilitaLivelli.Fondo(stato, riga.Indice)].Nome);
         }

         if (riga.ConEtichetta)
         {
            riga.Suggerimento += Environment.NewLine + Lingua.Istanza.F("livelli.colore.elenco", NomiLivelli.Colore(riga.Livello.Colore));
         }

         if (!riga.Sfondo)
         {
            if (riga.Bloccato)
            {
               riga.Suggerimento += Environment.NewLine + Lingua.Istanza.F("livelli.blocchi.elenco", NomiLivelli.Blocchi(riga.Livello.Blocchi));
            }

            riga.Suggerimento += Environment.NewLine + Lingua.Istanza.T("livelli.rinomina.suggerimento", "Doppio clic sul nome o F2: rinomina")
               + Environment.NewLine + Lingua.Istanza.T("livelli.riordina.suggerimento", "Trascina: cambia posto nella pila · con Alt: ci va una copia");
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

   private void AggiornaAttivo()
   {
      IReadOnlyList<int> selezionati = Selezionati;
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
      }

      //Con più righe insieme (Tutti i livelli, Shift) il pannello resta dov'è
      if (nuove.Count == 1)
      {
         AttivoDaMostrare?.Invoke(nuove[0]);
      }

      Cestino.AggiornaAttivo();
      Pulizia.AggiornaAttivo();
      foreach (PulsanteLivelli blocco in Blocchi)
      {
         blocco.AggiornaAttivo();
      }

      OnPropertyChanged(nameof(Riepilogo));
      AggiornaOpacita();
      OnPropertyChanged(nameof(TestoMetodo));
   }

   //Il livello non è ritagliato e quello sopra sì
   private static bool Ritaglia(IReadOnlyList<Livello> livelli, int indice) =>
      indice + 1 < livelli.Count && livelli[indice + 1].Ritaglio && (indice == 0 || !livelli[indice].Ritaglio);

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
   /// Dice se i livelli ci entrerebbero ritagliati; null se non cambierebbe niente (o se c'è lo Sfondo, che non si sposta)
   /// </summary>
   public bool? ProvaPosto(IReadOnlyList<int> indici, int posto, bool copia)
   {
      if (Stato is not StatoDocumento stato)
      {
         return null;
      }

      StatoDocumento prova = copia
         ? DisponiLivelli.Copia(stato, indici, posto, NomiCopie?.Invoke(indici) ?? [.. indici.Select(i => stato.Livelli[i].Nome)])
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

      return prova.Livelli[prova.Selezionati[0]].Ritaglio;
   }

   /// <summary>Il quadro torna a mostrare il documento com'è</summary>
   public void FermaAnteprima() => Anteprima(null);

   //Comporre un'immagine grande richiede tempo: prima si muove la riga, poi si mostra solo l'ultimo stato chiesto
   private void Anteprima(StatoDocumento? stato)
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

   /// <summary>Si è cliccato altrove o parte un altro comando: il nome e l'opacità che si stavano scrivendo valgono</summary>
   public void ConfermaInSospeso()
   {
      ConfermaRinomina();
      ConfermaOpacita();
   }

   #region Opacità

   //L'opacità che si sta provando (cursore, frecce, rotella, etichetta): si vede sul quadro ma non è ancora del documento
   private int? _provaOpacita;

   /// <summary>Dà l'opacità ai livelli selezionati di un documento, in una sola operazione</summary>
   public Action<DocumentoViewModel, int>? ImpostaOpacita { get; set; }

   /// <summary>Un messaggio per la barra di stato</summary>
   public Action<string>? Avvisa { get; set; }

   /// <summary>Il comando Opacità: il fuoco va nel campo</summary>
   public event Action? OpacitaDaScrivere;

   public string EtichettaOpacita => Lingua.Istanza.T("nuovoLivello.opacita", "Opacità:");

   public bool PuoOpacita => Stato is StatoDocumento s && OpacitaLivelli.Possibile(s);

   /// <summary>Come si usa il campo o, se è spento, perché</summary>
   public string SuggerimentoOpacita => Stato is StatoDocumento s && !PuoOpacita
      ? MainWindowViewModel.MotivoNoOpacita(s)
      : Lingua.Istanza.T("livelli.opacita.suggerimento",
         "Opacità dei livelli selezionati, da 0 a 100\nFrecce e rotella nel campo: 1 alla volta, con Shift 10\nTrascina l'etichetta: di più o di meno (Shift veloce, Alt fine)\nTasti numerici fuori dai campi: 5 = 50%, 25 = 25%, 0 = 100%");

   /// <summary>Il testo del campo: lo scrive l'utente, e il pannello quando il valore cambia altrove</summary>
   [ObservableProperty]
   public partial string CampoOpacita { get; set; } = string.Empty;

   /// <summary>L'opacità da cui si parte: quella in prova o quella del più alto dei livelli selezionati</summary>
   public int ValoreOpacita => _provaOpacita ?? (Stato is StatoDocumento s ? OpacitaLivelli.Valore(s) : null) ?? 100;

   /// <summary>Il cursore della tendina: muovendolo si prova</summary>
   public double CursoreOpacita
   {
      get => ValoreOpacita;
      set
      {
         if ((int)Math.Round(value) != ValoreOpacita)
         {
            ProvaOpacita(value);
         }
      }
   }

   //Con lo Sfondo o senza livelli selezionati il campo, spento, mostra 100%; con livelli bloccati, la loro
   private string TestoOpacita => _provaOpacita is int prova ? $"{prova}%"
      : Stato is not StatoDocumento s || OpacitaLivelli.Valore(s) is null ? "100%"
      : OpacitaLivelli.Comune(s) is int comune ? $"{comune}%" : Diversi;

   /// <summary>C'è un valore scritto o in prova che non è ancora del documento</summary>
   public bool OpacitaInSospeso => _provaOpacita is not null || CampoOpacita != TestoOpacita;

   private void AggiornaOpacita()
   {
      CampoOpacita = TestoOpacita;
      OnPropertyChanged(nameof(CursoreOpacita));
      OnPropertyChanged(nameof(PuoOpacita));
      OnPropertyChanged(nameof(SuggerimentoOpacita));
   }

   public void ScriviOpacita() => OpacitaDaScrivere?.Invoke();

   /// <summary>Fa vedere sul quadro i livelli selezionati con quest'opacità; il documento cambia con <see cref="ConfermaOpacita"/></summary>
   public void ProvaOpacita(double percento)
   {
      if (Stato is StatoDocumento stato && PuoOpacita)
      {
         int valore = (int)Math.Round(Math.Clamp(percento, 0, 100), MidpointRounding.AwayFromZero);
         _provaOpacita = valore;
         Anteprima(OpacitaLivelli.Imposta(stato, valore));
         AggiornaOpacita();
      }
   }

   /// <summary>Freccia o rotella: parte da quello che è scritto nel campo, se è un numero</summary>
   public void PassoOpacita(int passo) => ProvaOpacita((OpacitaLivelli.Leggi(CampoOpacita) ?? ValoreOpacita) + passo);

   /// <summary>Invio, clic altrove, cursore chiuso: vale quello che è scritto o in prova. Fuori da 0–100 si usa il limite, un testo che non è un numero non cambia niente</summary>
   public void ConfermaOpacita()
   {
      bool scritto = CampoOpacita != TestoOpacita;
      int? valore = scritto ? OpacitaLivelli.Leggi(CampoOpacita) : _provaOpacita;
      if (Documento is not DocumentoViewModel documento || !PuoOpacita || (!scritto && valore is null))
      {
         return;
      }

      bool inProva = _provaOpacita is not null;
      _provaOpacita = null;
      if (valore is int percento)
      {
         ImpostaOpacita?.Invoke(documento, percento);
      }

      //Dopo l'operazione: così il quadro non torna un attimo com'era
      if (inProva)
      {
         FermaAnteprima();
      }

      AggiornaOpacita();
      if (valore is null or < 0 or > 100)
      {
         Avvisa?.Invoke(valore is int limite
            ? Lingua.Istanza.F("livelli.opacita.limite", Math.Clamp(limite, 0, 100))
            : Lingua.Istanza.T("livelli.opacita.nonValida", "L'opacità è un numero da 0 a 100: è rimasta com'era"));
      }
   }

   /// <summary>Esc: l'opacità resta quella del documento</summary>
   public void AnnullaOpacita()
   {
      if (_provaOpacita is not null)
      {
         _provaOpacita = null;
         FermaAnteprima();
      }

      AggiornaOpacita();
   }

   #endregion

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

   /// <summary>Menu ☰ del pannello</summary>
   public IReadOnlyList<VoceMenu> VociMenu() =>
   [
      .. VociLivello(),
      VoceMenu.Separatore,
      VociOpzioniFiltro(),
      Voce("layer.panelOptions")
   ];

   /// <summary>Le voci che lavorano sui livelli selezionati: menu ☰ e tasto destro su una riga</summary>
   public IReadOnlyList<VoceMenu> VociLivello()
   {
      bool scelti = Selezionati.Count > 0;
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
         Voce("layer.delete", PuoEliminare, Selezionati.Count > 1 ? Lingua.Istanza.T("livelli.eliminaPiu", "Elimina livelli") : Lingua.Istanza.T("livelli.elimina", "Elimina livello")),
         Voce("layer.deleteHidden", Stato is StatoDocumento s && EliminaLivelli.PossibileNascosti(s), Lingua.Istanza.T("livelli.eliminaNascosti", "Elimina livelli nascosti")),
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
         Voce("layer.lockLayers", Stato is StatoDocumento b && BlocchiLivelli.Possibile(b)),
         Voce("layer.rename", Stato is StatoDocumento a && RinominaLivelli.Possibile(a, a.IndiceAttivo)),
         Voce(visibile ? "layer.hideLayers" : "layer.showLayers", scelti),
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
         Voce("layer.layerStyle.opzioniDiFusione", HaDocumento),
         Voce("layer.new.groupFromLayers", HaDocumento),
         Voce("layer.new.frameFromLayers", HaDocumento),
         Voce("layer.new.artboard", HaDocumento),
         Voce("layer.new.artboardFromLayers", HaDocumento),
         VoceMenu.Separatore,
         Voce("layer.smartObjects.convertiInOggettoAvanzato", HaDocumento),
         Voce("layer.maskAllObjects", HaDocumento),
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

   /// <summary>"Duplica livello…" o, con più livelli selezionati, "Duplica livelli…"</summary>
   public static string TitoloDuplica(StatoDocumento? stato) => stato?.Selezionati.Count > 1
      ? Lingua.Istanza.T("livelli.menuDuplica", "Duplica livelli…")
      : CatalogoFunzioni.Trova("layer.duplicate")?.Titolo ?? string.Empty;

   /// <summary>"Mostra solo questo livello" o, con più livelli selezionati, "Mostra solo questi livelli"</summary>
   public static string TitoloMostraSolo(StatoDocumento? stato) => stato?.Selezionati.Count > 1
      ? Lingua.Istanza.T("livelli.menuMostraSolo", "Mostra solo questi livelli")
      : CatalogoFunzioni.Trova("layer.showOnly")?.Titolo ?? string.Empty;

   /// <summary>"Unisci sotto" o, secondo i livelli selezionati, "Unisci livelli" o "Unisci maschera di ritaglio"</summary>
   public static string TitoloUnisci(StatoDocumento? stato) =>
      stato?.Selezionati.Count > 1 ? CatalogoFunzioni.Trova("layer.mergeLayers")?.Titolo ?? string.Empty
      : stato is not null && UnisciLivelli.Tipo(stato) == TipoUnione.Ritaglio ? Lingua.Istanza.T("livelli.unisci.ritaglio", "Unisci maschera di ritaglio")
      : CatalogoFunzioni.Trova("layer.mergeDown")?.Titolo ?? string.Empty;

   /// <summary>"Timbra sotto" o, secondo i livelli selezionati, "Timbra livelli" o "Timbra maschera di ritaglio"</summary>
   public static string TitoloTimbra(StatoDocumento? stato) =>
      stato?.Selezionati.Count > 1 ? Lingua.Istanza.T("livelli.timbra.livelli", "Timbra livelli")
      : stato is not null && UnisciLivelli.Tipo(stato) == TipoUnione.Ritaglio ? Lingua.Istanza.T("livelli.timbra.ritaglio", "Timbra maschera di ritaglio")
      : CatalogoFunzioni.Trova("layer.stampDown")?.Titolo ?? string.Empty;

   //Nel menu Livello › Nuovo la voce è solo "Livello…": qui serve intera
   private static string TitoloNuovo(string id) =>
      id == "layer.new.layer" ? Lingua.Istanza.T("livelli.nuovoLivello", "Nuovo livello…") : Lingua.Istanza.T("livelli.nuovoGruppo", "Nuovo gruppo…");

   #endregion

   private static string Percento(double valore) => (valore * 100).ToString("0", CultureInfo.CurrentCulture) + "%";

   //Il doppio dei pixel, per gli schermi ad alta densità
   private Bitmap? MiniaturaDi(Livello livello)
   {
      if (Opzioni.Lato == 0)
      {
         return null;
      }

      if (_miniature.TryGetValue(livello.Pixel, out Bitmap? pronta))
      {
         return pronta;
      }

      try
      {
         using SKBitmap piccola = MiniaturaLivello.Crea(livello, Opzioni.Lato * 2, Opzioni.Contenuto == ContenutoMiniatura.LimitiLivello);
         using SKData png = piccola.Encode(SKEncodedImageFormat.Png, 100);
         using MemoryStream flusso = new(png.ToArray());
         Bitmap miniatura = new(flusso);
         _miniature.Add(livello.Pixel, miniatura);
         return miniatura;
      }
      catch (Exception ex) when (ex is OutOfMemoryException or ObjectDisposedException)
      {
         Log.Warning(ex, "Miniatura del livello non creata");
         return null;
      }
   }
}
