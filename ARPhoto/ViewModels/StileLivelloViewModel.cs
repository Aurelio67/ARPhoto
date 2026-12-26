using Avalonia;
using Avalonia.Media.Imaging;
using ARPhoto.Catalogo;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using SkiaSharp;

namespace ARPhoto.ViewModels;

/// <summary>Una riga dell'elenco della finestra Stile livello: una pagina, o un effetto che arriva con la sua funzione del catalogo</summary>
/// <param name="idFunzione">La funzione che la realizza</param>
/// <param name="titolo">Se non è il nome della funzione</param>
/// <param name="casella">È un effetto: si accende e si spegne con una casella</param>
/// <param name="rientro">È una parte dell'effetto sopra di lei</param>
/// <param name="tipo">L'effetto che accende</param>
/// <param name="diChi">L'effetto di cui è una parte</param>
public sealed partial class VoceStile(string idFunzione, string? titolo = null, bool casella = true, bool rientro = false, TipoEffetto? tipo = null, TipoEffetto? diChi = null) : ObservableObject
{
   private static readonly Dictionary<TipoEffetto, string> _funzioni = new()
   {
      [TipoEffetto.SmussoRilievo] = "layer.layerStyle.smussoEdEffettoRilievo",
      [TipoEffetto.Traccia] = "layer.layerStyle.traccia",
      [TipoEffetto.OmbraInterna] = "layer.layerStyle.ombraInterna",
      [TipoEffetto.BaglioreInterno] = "layer.layerStyle.baglioreInterno",
      [TipoEffetto.Finitura] = "layer.layerStyle.finituraLucida",
      [TipoEffetto.SovrapposizioneColore] = "layer.layerStyle.sovrapposizioneColore",
      [TipoEffetto.SovrapposizioneSfumatura] = "layer.layerStyle.sovrapposizioneSfumatura",
      [TipoEffetto.SovrapposizionePattern] = "layer.layerStyle.sovrapposizionePattern",
      [TipoEffetto.BaglioreEsterno] = "layer.layerStyle.baglioreEsterno",
      [TipoEffetto.OmbraEsterna] = "layer.layerStyle.ombraEsterna"
   };

   private VoceStile(TipoEffetto tipo) : this(IdFunzione(tipo), tipo: tipo)
   {
   }

   /// <summary>La funzione del catalogo che realizza l'effetto</summary>
   public static string IdFunzione(TipoEffetto tipo) => _funzioni[tipo];

   /// <summary>L'effetto di una funzione del catalogo; null se è un'altra funzione</summary>
   public static TipoEffetto? Effetto(string idFunzione) => _funzioni.Where(f => f.Value == idFunzione).Select(f => (TipoEffetto?)f.Key).FirstOrDefault();

   /// <summary>Il nome dell'effetto, senza i puntini del menu</summary>
   public static string Nome(TipoEffetto tipo) => (CatalogoFunzioni.Trova(IdFunzione(tipo))?.Titolo ?? tipo.ToString()).TrimEnd('…');

   public static VoceStile Di(TipoEffetto tipo) => new(tipo);

   public TipoEffetto? Tipo { get; } = tipo;

   /// <summary>L'effetto che la pagina cambia: il suo o, per una parte, quello sopra di lei</summary>
   public TipoEffetto? Cambia { get; } = tipo ?? diChi;

   /// <summary>L'effetto di questa riga, acceso o spento; null se non è mai stato acceso</summary>
   internal EffettoLivello? Valore { get; set; }

   /// <summary>Com'era nel livello aprendo la finestra</summary>
   internal EffettoLivello? Iniziale { get; set; }

   /// <summary>Un livello può averne più copie: la riga ha il pulsante +</summary>
   public bool ConCopie { get; } = tipo is TipoEffetto suo && EffettiLivello.AmmetteCopie(suo);

   /// <summary>Falso quando le copie sono già tutte quelle possibili</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(SuggerimentoCopia))]
   public partial bool PuoCopiare { get; set; }

   public string SuggerimentoCopia => PuoCopiare
      ? Lingua.Istanza.T("stileLivello.copia.descrizione", "Aggiungi una copia dell'effetto sopra questa, con gli stessi valori")
      : Lingua.Istanza.F("stileLivello.copia.troppe", EffettiLivello.CopieMassime);

   /// <summary>La casella: l'effetto si vede. La cambia l'utente, e la finestra quando le scelte tornano com'erano</summary>
   [ObservableProperty]
   public partial bool Accesa { get; set; }

   public string Testo { get; } = (titolo ?? CatalogoFunzioni.Trova(idFunzione)?.Titolo ?? idFunzione).TrimEnd('…');

   public bool ConCasella { get; } = casella;

   public Thickness Margine { get; } = new(rientro ? 24 : 0, 0, 0, 0);

   public string? Suggerimento { get; } = OpzioneElenco.NonRealizzata(idFunzione);

   public bool Disponibile => Suggerimento is null;
}

/// <summary>
/// La finestra Stile livello: a sinistra l'elenco delle pagine, al centro le opzioni di fusione del livello o quelle di un effetto.
/// Ogni scelta passa da <paramref name="prova"/>, che la mostra sul quadro; il documento cambia solo alla conferma
/// </summary>
public sealed partial class StileLivelloViewModel : ObservableObject
{
   private const int LatoEsempio = 96;

   private readonly OpzioniFusione _iniziali;
   private readonly Action<OpzioniFusione?>? _prova;
   private readonly bool _gruppo;
   private OpzioniFusione _opzioni;
   private bool _anteprima = true;
   private bool _aggiornaCaselle;
   private readonly Impostazioni _impostazioni;
   private readonly Action? _salva;

   /// <param name="livello">Il livello da cambiare</param>
   /// <param name="pagina">L'effetto da accendere e mostrare; null = le opzioni di fusione</param>
   /// <param name="posto">Quale degli effetti del livello, se è una sua copia; -1 = la prima accesa</param>
   /// <param name="impostazioni">I valori predefiniti degli effetti e i colori recenti</param>
   /// <param name="salva">Salva le impostazioni</param>
   /// <param name="prova">Mostra le scelte sul quadro; con null torna com'era</param>
   /// <param name="luce">La luce globale del documento</param>
   /// <param name="grandezza">Quella del documento, se il livello non la dice</param>
   public StileLivelloViewModel(Livello livello, TipoEffetto? pagina = null, Impostazioni? impostazioni = null, Action? salva = null, Action<OpzioniFusione?>? prova = null, LuceGlobale? luce = null, SKSizeI? grandezza = null, int posto = -1)
   {
      _livello = livello;
      _grandezza = grandezza ?? new SKSizeI(livello.Pixel.Width, livello.Pixel.Height);
      _impostazioni = impostazioni ?? new Impostazioni();
      _salva = salva;
      _iniziali = _opzioni = OpzioniFusione.Di(livello, luce ?? LuceGlobale.Predefinita);
      _gruppo = livello.Gruppo;
      _prova = prova;
      Metodi = _gruppo ? AspettoLivelli.MetodiGruppo : AspettoLivelli.Metodi;
      SoglieLivello = new SoglieViewModel(this, sotto: false);
      SoglieSotto = new SoglieViewModel(this, sotto: true);
      Disponi(_impostazioni.ElencoEffetti ?? [], _opzioni.Effetti);
      AggiornaCaselle();

      VoceProfilo.PropertyChanged += (_, e) =>
      {
         if (e.PropertyName == nameof(VoceStile.Accesa) && !_aggiornaCaselle)
         {
            AccendiProfilo(VoceProfilo.Accesa);
         }
      };
      VoceTrama.PropertyChanged += (_, e) =>
      {
         if (e.PropertyName == nameof(VoceStile.Accesa) && !_aggiornaCaselle)
         {
            AccendiTrama(VoceTrama.Accesa);
         }
      };

      AggiornaEsempio();
      if (pagina is TipoEffetto tipo)
      {
         Pagina = Voci.Where(v => v.Valore is not null).ElementAtOrDefault(posto) ?? Effetti.FirstOrDefault(v => v.Tipo == tipo && v.Valore is { Acceso: true }) ?? Rimetti(tipo);
      }
   }

   /// <summary>La riga scelta nell'elenco. Scegliere un effetto lo accende anche</summary>
   public VoceStile? Pagina
   {
      get;
      set
      {
         if (value is null || !SetProperty(ref field, value))
         {
            return;
         }

         Messaggio = null;
         //Cambia tutto quello che dipende dalla pagina, anche il colore dell'effetto
         OnPropertyChanged(string.Empty);
         if (_senzaAccendere)
         {
            return;
         }

         if (value.Tipo is not null)
         {
            Accendi(value, true);
         }
         else if (PaginaProfilo)
         {
            AccendiProfilo(true);
         }
         else if (PaginaTrama)
         {
            AccendiTrama(true);
         }
      }
   }

   public TipoEffetto? PaginaEffetto => Pagina?.Cambia;

   public bool PaginaFusione => PaginaEffetto is null;

   public bool PaginaTraccia => PaginaEffetto == TipoEffetto.Traccia;

   public bool PaginaColore => PaginaEffetto == TipoEffetto.SovrapposizioneColore;

   public bool PaginaOmbraEsterna => PaginaEffetto == TipoEffetto.OmbraEsterna;

   public bool PaginaOmbra => PaginaEffetto is TipoEffetto.OmbraEsterna or TipoEffetto.OmbraInterna;

   public bool PaginaFinitura => PaginaEffetto == TipoEffetto.Finitura;

   public bool PaginaBagliore => PaginaEffetto is TipoEffetto.BaglioreEsterno or TipoEffetto.BaglioreInterno;

   public bool PaginaBaglioreInterno => PaginaEffetto == TipoEffetto.BaglioreInterno;

   public string? SuggerimentoStili { get; } = OpzioneElenco.NonRealizzata("window.panel.stili");

   public string? SuggerimentoVettoriale { get; } = OpzioneElenco.NonRealizzata("layer.vectorMask.add");

   public IReadOnlyList<MetodoFusione> Metodi { get; }

   public bool PerGruppo => _gruppo;

   /// <summary>Quello che si è scelto finora</summary>
   public OpzioniFusione Opzioni
   {
      get => _opzioni;
      private set
      {
         if (value == _opzioni)
         {
            return;
         }

         _opzioni = value;
         RiprendiRighe();
         Messaggio = null;
         OnPropertyChanged(string.Empty);
         SoglieLivello.Aggiorna();
         SoglieSotto.Aggiorna();
         AggiornaCaselle();
         AggiornaEsempio();
         Mostra();
      }
   }

   public string Nome
   {
      get => _opzioni.Nome;
      set => Opzioni = _opzioni with { Nome = value ?? string.Empty };
   }

   public MetodoFusione Metodo
   {
      get => _opzioni.Metodo;
      set => Opzioni = _opzioni with { Metodo = value };
   }

   public double Opacita
   {
      get => Math.Round(_opzioni.Opacita * 100);
      set => Opzioni = _opzioni with { Opacita = Math.Round(Math.Clamp(value, 0, 100)) / 100 };
   }

   public double Riempimento
   {
      get => Math.Round(_opzioni.Riempimento * 100);
      set => Opzioni = _opzioni with { Riempimento = Math.Round(Math.Clamp(value, 0, 100)) / 100 };
   }

   public bool Rosso
   {
      get => _opzioni.Avanzata.Canali.HasFlag(CanaliFusione.Rosso);
      set => ConCanale(CanaliFusione.Rosso, value);
   }

   public bool Verde
   {
      get => _opzioni.Avanzata.Canali.HasFlag(CanaliFusione.Verde);
      set => ConCanale(CanaliFusione.Verde, value);
   }

   public bool Blu
   {
      get => _opzioni.Avanzata.Canali.HasFlag(CanaliFusione.Blu);
      set => ConCanale(CanaliFusione.Blu, value);
   }

   /// <summary>Le tre forature, nell'ordine dell'enum</summary>
   public IReadOnlyList<string> Forature { get; } =
   [
      Lingua.Istanza.T("stileLivello.foratura.nessuna", "Nessuna"),
      Lingua.Istanza.T("stileLivello.foratura.superficiale", "Superficiale"),
      Lingua.Istanza.T("stileLivello.foratura.profonda", "Profonda")
   ];

   public int ForaturaScelta
   {
      get => (int)_opzioni.Avanzata.Foratura;
      set
      {
         //L'elenco manda -1 mentre si chiude
         if (value >= 0)
         {
            Avanzata = Avanzata with { Foratura = (Foratura)value };
         }
      }
   }

   public bool EffettiInsieme
   {
      get => Avanzata.EffettiInsieme;
      set => Avanzata = Avanzata with { EffettiInsieme = value };
   }

   public bool RitagliatiInsieme
   {
      get => Avanzata.RitagliatiInsieme;
      set => Avanzata = Avanzata with { RitagliatiInsieme = value };
   }

   public bool TrasparenzaForma
   {
      get => Avanzata.TrasparenzaForma;
      set => Avanzata = Avanzata with { TrasparenzaForma = value };
   }

   public bool MascheraNascondeEffetti
   {
      get => Avanzata.MascheraNascondeEffetti;
      set => Avanzata = Avanzata with { MascheraNascondeEffetti = value };
   }

   public bool VettorialeNascondeEffetti
   {
      get => Avanzata.VettorialeNascondeEffetti;
      set => Avanzata = Avanzata with { VettorialeNascondeEffetti = value };
   }

   /// <summary>I quattro colori su cui si possono mettere le soglie; accanto a quelli che ne hanno c'è un punto</summary>
   public IReadOnlyList<string> CanaliSoglie =>
      [.. Enum.GetValues<CanaleFondiSe>().Select(c => NomeCanale(c) + (HaSoglie(c) ? " •" : string.Empty))];

   public CanaleFondiSe CanaleSoglie
   {
      get;
      private set
      {
         if (SetProperty(ref field, value))
         {
            OnPropertyChanged(nameof(CanaleScelto));
            SoglieLivello.Aggiorna();
            SoglieSotto.Aggiorna();
         }
      }
   }

   public int CanaleScelto
   {
      get => (int)CanaleSoglie;
      set => CanaleSoglie = value >= 0 ? (CanaleFondiSe)value : CanaleSoglie;
   }

   public SoglieViewModel SoglieLivello { get; }

   public SoglieViewModel SoglieSotto { get; }

   /// <summary>Le scelte si vedono sul quadro mentre si fanno</summary>
   public bool Anteprima
   {
      get => _anteprima;
      set
      {
         if (SetProperty(ref _anteprima, value))
         {
            Mostra();
         }
      }
   }

   /// <summary>Un quadrato grigio con le opzioni scelte sopra una sfumatura: si vede anche quando il livello è nascosto o fuori vista</summary>
   [ObservableProperty]
   public partial Bitmap? Esempio { get; private set; }

   public bool Cambiate => _opzioni != _iniziali;

   public bool NonPredefinite => PaginaFusione && _opzioni != _opzioni.Predefinite(_gruppo);

   internal FusioneAvanzata Avanzata
   {
      get => _opzioni.Avanzata;
      set => Opzioni = _opzioni with { Avanzata = value };
   }

   /// <summary>Tutto torna com'era aprendo la finestra</summary>
   [RelayCommand]
   private void Ripristina()
   {
      TipoEffetto? pagina = Pagina?.Tipo;
      Disponi([.. Effetti.Select(v => v.Tipo!.Value)], _iniziali.Effetti);
      Opzioni = _iniziali;
      if (pagina is TipoEffetto tipo)
      {
         Scegli(Rimetti(tipo));
      }

      AggiornaCaselle();
   }

   /// <summary>Le opzioni di fusione di un livello nuovo; il nome e gli effetti restano</summary>
   [RelayCommand]
   private void Predefinite() => Opzioni = _opzioni.Predefinite(_gruppo);

   public static string NomeCanale(CanaleFondiSe canale) => canale switch
   {
      CanaleFondiSe.Rosso => Lingua.Istanza.T("stileLivello.rosso", "Rosso"),
      CanaleFondiSe.Verde => Lingua.Istanza.T("stileLivello.verde", "Verde"),
      CanaleFondiSe.Blu => Lingua.Istanza.T("stileLivello.blu", "Blu"),
      _ => Lingua.Istanza.T("stileLivello.grigio", "Grigio")
   };

   /// <summary>Le opzioni avanzate diverse da quelle di un livello nuovo, una per riga: le dice il segno sulla riga del pannello</summary>
   public static string Descrivi(FusioneAvanzata avanzata)
   {
      List<string> righe = [];
      if (avanzata.Canali != CanaliFusione.Tutti)
      {
         string[] esclusi =
         [
            .. new[] { (CanaliFusione.Rosso, CanaleFondiSe.Rosso), (CanaliFusione.Verde, CanaleFondiSe.Verde), (CanaliFusione.Blu, CanaleFondiSe.Blu) }
               .Where(c => !avanzata.Canali.HasFlag(c.Item1)).Select(c => NomeCanale(c.Item2))
         ];
         righe.Add(Lingua.Istanza.F("stileLivello.segno.canali", string.Join(", ", esclusi)));
      }

      Aggiungi(avanzata.Foratura == Foratura.Superficiale, "stileLivello.segno.superficiale");
      Aggiungi(avanzata.Foratura == Foratura.Profonda, "stileLivello.segno.profonda");
      Aggiungi(avanzata.EffettiInsieme, "stileLivello.segno.effettiInsieme");
      Aggiungi(!avanzata.RitagliatiInsieme, "stileLivello.segno.ritagliati");
      Aggiungi(!avanzata.TrasparenzaForma, "stileLivello.segno.trasparenza");
      Aggiungi(avanzata.MascheraNascondeEffetti, "stileLivello.segno.maschera");
      Aggiungi(avanzata.VettorialeNascondeEffetti, "stileLivello.segno.vettoriale");
      string[] canali = [.. Enum.GetValues<CanaleFondiSe>().Where(c => HaSoglie(avanzata, c)).Select(NomeCanale)];
      if (canali.Length > 0)
      {
         righe.Add(Lingua.Istanza.F("stileLivello.segno.soglie", string.Join(", ", canali)));
      }

      return string.Join(Environment.NewLine, righe.Select(r => "• " + r));

      void Aggiungi(bool si, string chiave)
      {
         if (si)
         {
            righe.Add(Lingua.Istanza.T(chiave));
         }
      }
   }

   private static bool HaSoglie(FusioneAvanzata avanzata, CanaleFondiSe canale) =>
      avanzata.Soglie(canale, sotto: false) != SoglieFusione.Piene || avanzata.Soglie(canale, sotto: true) != SoglieFusione.Piene;

   private bool HaSoglie(CanaleFondiSe canale) => HaSoglie(Avanzata, canale);

   private void ConCanale(CanaliFusione canale, bool si) => Avanzata = Avanzata with { Canali = si ? Avanzata.Canali | canale : Avanzata.Canali & ~canale };

   private void Mostra() => _prova?.Invoke(_anteprima ? _opzioni : null);

   private void AggiornaEsempio()
   {
      using SKBitmap sfondo = StatoDocumento.NuovaBitmap(LatoEsempio, LatoEsempio), quadrato = StatoDocumento.NuovaBitmap(LatoEsempio, LatoEsempio), risultato = StatoDocumento.NuovaBitmap(LatoEsempio, LatoEsempio);
      using (SKCanvas tela = new(sfondo))
      using (SKShader sfumatura = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(LatoEsempio, LatoEsempio), [new SKColor(20, 40, 90), new SKColor(240, 170, 90), SKColors.White], SKShaderTileMode.Clamp))
      using (SKPaint pennello = new() { Shader = sfumatura })
      {
         tela.DrawPaint(pennello);
      }

      using (SKCanvas tela = new(quadrato))
      using (SKShader sfumatura = SKShader.CreateLinearGradient(new SKPoint(0, 20), new SKPoint(0, 76), [new SKColor(190, 190, 190), new SKColor(90, 90, 90)], SKShaderTileMode.Clamp))
      using (SKPaint pennello = new() { Shader = sfumatura })
      {
         tela.DrawRect(SKRect.Create(20, 20, 56, 56), pennello);
      }

      Livello livello = new("e", quadrato, Sfondo: false)
      {
         Metodo = _opzioni.Metodo == MetodoFusione.Attraversa ? MetodoFusione.Normale : _opzioni.Metodo, Opacita = _opzioni.Opacita, Riempimento = _opzioni.Riempimento, Avanzata = _opzioni.Avanzata, Effetti = _opzioni.Effetti
      };
      Fusione.Componi([new Livello("s", sfondo, Sfondo: true), livello], risultato);
      Bitmap? prima = Esempio;
      Esempio = new Bitmap(Avalonia.Platform.PixelFormat.Bgra8888, Avalonia.Platform.AlphaFormat.Premul, risultato.GetPixels(), new PixelSize(LatoEsempio, LatoEsempio), new Vector(96, 96), risultato.RowBytes);
      prima?.Dispose();
   }
}

/// <summary>
/// Una barra di Fondi se, del livello o di quello che c'è sotto, per il canale scelto: quattro numeri e i due cursori.
/// Finché un cursore è intero le sue due metà si muovono insieme; scrivendo la seconda si divide
/// </summary>
public sealed class SoglieViewModel(StileLivelloViewModel finestra, bool sotto) : ObservableObject
{
   public CanaleFondiSe Canale => finestra.CanaleSoglie;

   public SoglieFusione Soglie
   {
      get => finestra.Avanzata.Soglie(Canale, sotto);
      set
      {
         if (value is not null)
         {
            finestra.Avanzata = finestra.Avanzata.ConSoglia(Canale, sotto, value);
         }
      }
   }

   public decimal? NeroDa
   {
      get => Soglie.NeroDa;
      set => Scrivi(value, v => Soglie.Con(nero: true, v, Soglie.NeroDa == Soglie.NeroA ? v : Math.Max(v, Soglie.NeroA)));
   }

   public decimal? NeroA
   {
      get => Soglie.NeroA;
      set => Scrivi(value, v => Soglie.Con(nero: true, Math.Min(v, Soglie.NeroDa), v));
   }

   public decimal? BiancoDa
   {
      get => Soglie.BiancoDa;
      set => Scrivi(value, v => Soglie.Con(nero: false, v, Math.Max(v, Soglie.BiancoA)));
   }

   public decimal? BiancoA
   {
      get => Soglie.BiancoA;
      set => Scrivi(value, v => Soglie.Con(nero: false, Soglie.BiancoDa == Soglie.BiancoA ? v : Math.Min(v, Soglie.BiancoDa), v));
   }

   public void Aggiorna() => OnPropertyChanged(string.Empty);

   private void Scrivi(decimal? valore, Func<int, SoglieFusione> con)
   {
      if (valore is decimal v)
      {
         Soglie = con((int)Math.Clamp(Math.Round(v), 0, 255));
      }

      //Un campo vuoto riprende il suo valore, e scrivendone uno possono spostarsi anche gli altri
      Aggiorna();
   }
}
