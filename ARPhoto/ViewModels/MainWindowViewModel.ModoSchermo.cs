using Avalonia.Media;
using Avalonia.Threading;
using ARPhoto.Catalogo;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.ViewModels;

/// <summary>Modo schermo, pannelli nascosti (Tab) e colore del tavolo: cosa si vede attorno al documento</summary>
public sealed partial class MainWindowViewModel
{
   //Ordine dei modi per il tasto F (Shift+F all'indietro) e Id delle funzioni del catalogo
   private static readonly (ModoSchermo Modo, string Id)[] _modi =
   [
      (ModoSchermo.Standard, "view.screenMode.standard"),
      (ModoSchermo.InteroConMenu, "view.screenMode.fullWithMenu"),
      (ModoSchermo.Intero, "view.screenMode.full")
   ];

   //Colori fissi del tavolo (Predefinito e Personale si calcolano a parte)
   private static readonly (ColoreTavolo Colore, string Id, Color? Valore)[] _coloriTavolo =
   [
      (ColoreTavolo.Predefinito, "view.pasteboard.default", null),
      (ColoreTavolo.Nero, "view.pasteboard.black", Colors.Black),
      (ColoreTavolo.GrigioScuro, "view.pasteboard.darkGray", Color.FromRgb(0x28, 0x28, 0x28)),
      (ColoreTavolo.GrigioMedio, "view.pasteboard.mediumGray", Color.FromRgb(0x6E, 0x6E, 0x6E)),
      (ColoreTavolo.GrigioChiaro, "view.pasteboard.lightGray", Color.FromRgb(0xB4, 0xB4, 0xB4)),
      (ColoreTavolo.Personale, "view.pasteboard.custom", null)
   ];

   private const string IdScegliColorePersonale = "view.pasteboard.selectCustom";

   //Colore proposto la prima volta che si sceglie un colore personale
   private static readonly Color _colorePersonaleIniziale = Color.FromRgb(0x5E, 0x8B, 0xC0);

   //Tiene a video l'avviso del modo per qualche secondo
   private readonly DispatcherTimer _timerAvvisoModo = new() { Interval = TimeSpan.FromSeconds(3) };

   /// <summary>Modo schermo in uso: la finestra lo applica (schermo intero o no) e lo ricorda fra una sessione e l'altra</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(BarraTitoloVisibile), nameof(SoloDocumento), nameof(BarraOpzioniMostrata),
      nameof(BarraStrumentiMostrata), nameof(BarraStatoMostrata), nameof(SchedeNascoste), nameof(ColoreTavoloAttuale))]
   public partial ModoSchermo ModoSchermo { get; set; }

   /// <summary>
   /// Tasto Tab: inverte quello che il modo mostra. Nei modi con i menu nasconde barre e pannelli (resta il documento),
   /// nel modo a schermo intero li fa ricomparire. Cambiando modo si riparte da quello che il modo prevede.
   /// </summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(SoloDocumento), nameof(BarraOpzioniMostrata), nameof(BarraStrumentiMostrata), nameof(BarraStatoMostrata))]
   public partial bool PannelliInvertiti { get; set; }

   /// <summary>Riga con il menu: sparisce solo nel modo a schermo intero, e mai sulla Home (da lì si deve poter andare ovunque)</summary>
   public bool BarraTitoloVisibile => ModoSchermo != ModoSchermo.Intero || HomeVisibile;

   /// <summary>
   /// Riga delle schede dei documenti nascosta: nel modo a schermo intero con il menu, quando c'è un documento solo
   /// (la scheda non serve e si guadagna spazio; con due o più documenti torna, per passare dall'uno all'altro)
   /// </summary>
   public bool SchedeNascoste => ModoSchermo == ModoSchermo.InteroConMenu && _factory.NumeroDocumenti == 1;

   /// <summary>Si vede solo il documento attivo, sopra i pannelli: schermo intero o pannelli nascosti col Tab</summary>
   public bool SoloDocumento => (ModoSchermo == ModoSchermo.Intero) != PannelliInvertiti;

   public bool BarraOpzioniMostrata => OpzioniVisibili && !SoloDocumento;

   public bool BarraStrumentiMostrata => StrumentiVisibili && !SoloDocumento;

   public bool BarraStatoMostrata => !SoloDocumento;

   /// <summary>
   /// Colore del tavolo nel modo in uso; null = quello del tema (la finestra lo applica sostituendo la risorsa SfondoTavolo)
   /// </summary>
   public Color? ColoreTavoloAttuale => ScelteTavolo(ModoSchermo).Colore switch
   {
      ColoreTavolo.Predefinito => ModoSchermo == ModoSchermo.Intero ? Colors.Black : null,
      ColoreTavolo.Personale => ColorePersonale(ModoSchermo),
      ColoreTavolo scelto => _coloriTavolo.First(c => c.Colore == scelto).Valore
   };

   /// <summary>Documento mostrato da solo quando i pannelli sono nascosti</summary>
   public DocumentoViewModel? DocumentoAttivo => _factory.DocumentoAttivo;

   /// <summary>Avviso al centro in alto quando si cambia modo: dice dove si è e come uscire</summary>
   [ObservableProperty]
   public partial bool AvvisoModoVisibile { get; set; }

   [ObservableProperty]
   public partial string TestoAvvisoModo { get; set; } = string.Empty;

   /// <summary>Menu del pulsante del modo schermo (fondo degli strumenti): le voci di Vista › Modo schermo più Tab ed Esc</summary>
   public ObservableCollection<VoceMenu> VociModoSchermo { get; } = [];

   /// <summary>La finestra apre la scelta del colore e restituisce quello scelto (null = annullato)</summary>
   public event Func<Color, Task<Color?>>? RichiestaColore;

   /// <summary>Costruisce il menu del pulsante dal catalogo (all'avvio e quando cambia la lingua)</summary>
   private void CostruisciVociModoSchermo()
   {
      VociModoSchermo.Clear();
      foreach (VoceMenu voce in VociDelGruppo("menu.vista.modoSchermo").Concat(VociTabEsc()))
      {
         VociModoSchermo.Add(voce);
      }

      AggiornaSpunte();
   }

   /// <summary>
   /// Menu del tasto destro sul tavolo, in tutti i modi: colori del tavolo, modi, Tab ed Esc.
   /// Quando si vede solo il documento ci sono anche tutti i menu dell'app (a schermo intero la barra dei menu non c'è).
   /// Si costruisce a ogni apertura, con le spunte di quel momento.
   /// </summary>
   public IReadOnlyList<VoceMenu> VociTavolo()
   {
      List<VoceMenu> voci = [.. VociDelGruppo("menu.vista.modoSchermo.coloreDelTavolo"), Separatore()];
      voci.AddRange(_modi.Select(m => CatalogoFunzioni.Trova(m.Id)).OfType<Funzione>().Select(f => Voce(new VoceFunzione(f))));
      voci.AddRange(VociTabEsc());
      if (SoloDocumento)
      {
         voci.Add(Separatore());
         voci.AddRange(Menu);
      }

      foreach (VoceMenu voce in voci.SelectMany(Tutte))
      {
         if (voce.Funzione is Funzione f && SpuntaModoSchermo(f.Id) is bool spuntata)
         {
            voce.Spuntata = spuntata;
         }
      }

      return voci;
   }

   private IEnumerable<VoceMenu> VociDelGruppo(string id) =>
      TrovaGruppo(CatalogoFunzioni.Menu, id) is GruppoCatalogo gruppo ? gruppo.Voci.Select(Voce) : [];

   private IEnumerable<VoceMenu> VociTabEsc() =>
      ((string[])["view.togglePanels", "view.screenMode.exit"])
         .Select(CatalogoFunzioni.Trova).OfType<Funzione>()
         .Select(f => Voce(new VoceFunzione(f)))
         .Prepend(Separatore());

   //Ogni separatore è un oggetto nuovo: lo stesso oggetto due volte nello stesso menu confonde i contenitori
   private static VoceMenu Separatore() => new() { Titolo = "-" };

   private static GruppoCatalogo? TrovaGruppo(IEnumerable<VoceCatalogo> voci, string id)
   {
      foreach (GruppoCatalogo gruppo in voci.OfType<GruppoCatalogo>())
      {
         if (gruppo.Id == id)
         {
            return gruppo;
         }

         if (TrovaGruppo(gruppo.Voci, id) is GruppoCatalogo trovato)
         {
            return trovato;
         }
      }

      return null;
   }

   private void InizializzaModoSchermo()
   {
      _timerAvvisoModo.Tick += (_, _) =>
      {
         _timerAvvisoModo.Stop();
         AvvisoModoVisibile = false;
      };

      //Si riparte nel modo dell'ultima volta (l'avviso lo dà la finestra quando si apre)
      if (Enum.TryParse(_impostazioni.Impostazioni.ModoSchermo, out ModoSchermo modo))
      {
         ModoSchermo = modo;
      }

      CostruisciVociModoSchermo();
   }

   /// <summary>All'apertura della finestra: se si riparte a schermo intero, si ricorda come uscirne</summary>
   public void AvvisaModoAllAvvio()
   {
      if (ModoSchermo != ModoSchermo.Standard)
      {
         MostraAvvisoModo();
      }
   }

   /// <summary>Funzioni del modo schermo e del tavolo; false se la funzione non è di quest'area</summary>
   private bool EseguiModoSchermo(Funzione funzione)
   {
      switch (funzione.Id)
      {
         case "view.screenMode.next":
            CambiaModo(_modi[(Indice(ModoSchermo) + 1) % _modi.Length].Modo);
            return true;
         case "view.screenMode.previous":
            CambiaModo(_modi[(Indice(ModoSchermo) + _modi.Length - 1) % _modi.Length].Modo);
            return true;
         case "view.screenMode.exit":
            CambiaModo(ModoSchermo.Standard);
            return true;
         case "view.togglePanels":
            PannelliInvertiti = !PannelliInvertiti;
            AggiornaSpunte();
            return true;
         case IdScegliColorePersonale:
            _ = ScegliColorePersonale();
            return true;
      }

      foreach ((ModoSchermo modo, string id) in _modi)
      {
         if (funzione.Id == id)
         {
            CambiaModo(modo);
            return true;
         }
      }

      foreach ((ColoreTavolo colore, string id, _) in _coloriTavolo)
      {
         if (funzione.Id == id)
         {
            ImpostaColoreTavolo(colore, null);
            return true;
         }
      }

      return false;
   }

   /// <summary>Esc: esce dallo schermo intero o rimostra i pannelli; false se non c'è niente da cui uscire</summary>
   public bool PuoUscireDaSchermoIntero => (ModoSchermo != ModoSchermo.Standard || PannelliInvertiti) && !_factory.Livelli.InTrascinamento && !_factory.Proprieta.InTrascinamento;

   /// <summary>
   /// La finestra è entrata o uscita dallo schermo intero senza passare dai modi (pulsante della barra del titolo
   /// disegnato da Avalonia, tasti di Windows): il modo si allinea, così menu, avviso ed Esc restano coerenti
   /// </summary>
   public void FinestraASchermoIntero(bool intero)
   {
      if (intero && ModoSchermo == ModoSchermo.Standard)
      {
         CambiaModo(ModoSchermo.InteroConMenu);
      }
      else if (!intero && ModoSchermo != ModoSchermo.Standard)
      {
         CambiaModo(ModoSchermo.Standard);
      }
   }

   private void CambiaModo(ModoSchermo modo)
   {
      PannelliInvertiti = false;
      ModoSchermo = modo;
      _impostazioni.Impostazioni.ModoSchermo = modo.ToString();
      _impostazioni.Salva();
      AggiornaSpunte();
      MostraAvvisoModo();
   }

   #region Colore del tavolo

   /// <summary>Colore del tavolo scelto per un modo e il suo colore personale (dalle impostazioni)</summary>
   private (ColoreTavolo Colore, string? Personale) ScelteTavolo(ModoSchermo modo)
   {
      ColoreTavolo colore = _impostazioni.Impostazioni.ColoriTavolo.TryGetValue(modo.ToString(), out string? testo)
         && Enum.TryParse(testo, out ColoreTavolo letto) ? letto : ColoreTavolo.Predefinito;
      _ = _impostazioni.Impostazioni.ColoriTavoloPersonali.TryGetValue(modo.ToString(), out string? personale);
      return (colore, personale);
   }

   private Color ColorePersonale(ModoSchermo modo) =>
      Color.TryParse(ScelteTavolo(modo).Personale, out Color colore) ? colore : _colorePersonaleIniziale;

   /// <summary>Cambia il colore del tavolo del modo in uso (e, se dato, il suo colore personale) e lo salva</summary>
   private void ImpostaColoreTavolo(ColoreTavolo colore, Color? personale)
   {
      string chiave = ModoSchermo.ToString();
      _impostazioni.Impostazioni.ColoriTavolo[chiave] = colore.ToString();
      if (personale is Color nuovo)
      {
         _impostazioni.Impostazioni.ColoriTavoloPersonali[chiave] = nuovo.ToString();
      }

      _impostazioni.Salva();
      OnPropertyChanged(nameof(ColoreTavoloAttuale));
      AggiornaSpunte();
   }

   /// <summary>Scegli colore personale…: si parte dal colore personale del modo e, se confermato, diventa il tavolo</summary>
   private async Task ScegliColorePersonale()
   {
      if (RichiestaColore is not null && await RichiestaColore(ColorePersonale(ModoSchermo)) is Color scelto)
      {
         ImpostaColoreTavolo(ColoreTavolo.Personale, scelto);
      }
   }

   #endregion

   private void MostraAvvisoModo()
   {
      string titolo = CatalogoFunzioni.Trova(_modi[Indice(ModoSchermo)].Id)?.Titolo ?? ModoSchermo.ToString();
      TestoAvvisoModo = ModoSchermo == ModoSchermo.Standard
         ? titolo
         : Lingua.Istanza.F("avviso.modoSchermo", titolo);
      AvvisoModoVisibile = true;
      _timerAvvisoModo.Stop();
      _timerAvvisoModo.Start();
   }

   private static int Indice(ModoSchermo modo) => Array.FindIndex(_modi, m => m.Modo == modo);

   /// <summary>Spunte del modo schermo: modo in uso, colore del tavolo di questo modo, pannelli visibili</summary>
   private bool? SpuntaModoSchermo(string id)
   {
      foreach ((ModoSchermo modo, string idModo) in _modi)
      {
         if (id == idModo)
         {
            return ModoSchermo == modo;
         }
      }

      foreach ((ColoreTavolo colore, string idColore, _) in _coloriTavolo)
      {
         if (id == idColore)
         {
            return ScelteTavolo(ModoSchermo).Colore == colore;
         }
      }

      return id == "view.togglePanels" ? !SoloDocumento : null;
   }
}
