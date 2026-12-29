using Avalonia.Media;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using SkiaSharp;

namespace ARPhoto.ViewModels;

/// <summary>
/// Gli effetti nella finestra Stile livello: le caselle dell'elenco e le pagine. Spegnere una casella tiene i valori finché la finestra è aperta;
/// alla conferma un effetto spento da qui se ne va, uno che era già spento nel pannello resta
/// </summary>
public sealed partial class StileLivelloViewModel
{

   //I valori dell'ultimo effetto di ogni tipo: il prossimo livello parte da qui, finché l'app è aperta
   private static readonly Dictionary<TipoEffetto, EffettoLivello> _ultimi = [];

   /// <summary>Le scelte come valgono per il livello, premendo OK: senza gli effetti spenti da qui. I valori nuovi si ricordano per il prossimo effetto</summary>
   public OpzioniFusione Conferma()
   {
      EffettoLivello[] restano = [.. Voci.Where(v => v.Valore is { } e && (e.Acceso || (v.Iniziale is { } prima && e == _opzioni.Luce.Su(prima)))).Select(v => v.Valore!)];
      //Di più copie si ricorda la più alta
      foreach (EffettoLivello effetto in restano.Reverse().Where(e => e.Acceso && !_iniziali.Effetti.Elenco.Contains(e)))
      {
         _ultimi[effetto.Tipo] = DaRicordare(effetto);
      }

      List<TipoEffetto>? elenco = DaRicordareElenco();
      if (!(elenco ?? []).SequenceEqual(_impostazioni.ElencoEffetti ?? []))
      {
         _impostazioni.ElencoEffetti = elenco;
         _salva?.Invoke();
      }

      return _opzioni with { Effetti = restano.Length == 0 ? EffettiLivello.Nessuno : _opzioni.Effetti with { Elenco = restano } };
   }

   /// <summary>I metodi di un effetto: tutti, tranne Attraversa che è dei gruppi</summary>
   public IReadOnlyList<MetodoFusione> MetodiEffetto { get; } = AspettoLivelli.Metodi;

   /// <summary>La Sovrapposizione colore del livello, o i valori che avrebbe accendendola</summary>
   public SovrapposizioneColore Colore
   {
      get => (SovrapposizioneColore)Valori(TipoEffetto.SovrapposizioneColore);
      private set => Cambia(value);
   }

   public MetodoFusione MetodoColore
   {
      get => Colore.Metodo;
      set => Colore = Colore with { Metodo = value };
   }

   public double OpacitaColore
   {
      get => Math.Round(Colore.Opacita * 100);
      set => Colore = Colore with { Opacita = Frazione(value) };
   }

   #region Traccia

   /// <summary>La Traccia del livello, o i valori che avrebbe accendendola</summary>
   public Traccia Traccia
   {
      get => (Traccia)Valori(TipoEffetto.Traccia);
      private set => Cambia(value);
   }

   public double DimensioneTraccia
   {
      get => Traccia.Dimensione;
      set => Traccia = Traccia with { Dimensione = (int)Math.Round(Math.Clamp(value, 1, Traccia.DimensioneMassima)) };
   }

   /// <summary>Le posizioni, nell'ordine dell'enum</summary>
   public IReadOnlyList<string> PosizioniTraccia { get; } =
   [
      Lingua.Istanza.T("effetti.posizione.esterna", "Esterna"),
      Lingua.Istanza.T("effetti.posizione.interna", "Interna"),
      Lingua.Istanza.T("effetti.posizione.centrata", "Centrata")
   ];

   public int PosizioneScelta
   {
      get => (int)Traccia.Posizione;
      set
      {
         //L'elenco manda -1 mentre si chiude
         if (value >= 0)
         {
            Traccia = Traccia with { Posizione = (PosizioneTraccia)value };
         }
      }
   }

   public MetodoFusione MetodoTraccia
   {
      get => Traccia.Metodo;
      set => Traccia = Traccia with { Metodo = value };
   }

   public double OpacitaTraccia
   {
      get => Math.Round(Traccia.Opacita * 100);
      set => Traccia = Traccia with { Opacita = Frazione(value) };
   }

   public bool Sovrastampa
   {
      get => Traccia.Sovrastampa;
      set => Traccia = Traccia with { Sovrastampa = value };
   }

   /// <summary>Con che cosa si riempie, nell'ordine dell'enum</summary>
   public IReadOnlyList<OpzioneElenco> RiempimentiTraccia { get; } =
   [
      new(Lingua.Istanza.T("effetti.riempimento.colore", "Colore")),
      new(Lingua.Istanza.T("effetti.riempimento.sfumatura", "Sfumatura")),
      new(Lingua.Istanza.T("effetti.riempimento.pattern", "Pattern"))
   ];

   #endregion

   #region Colore dell'effetto

   public IBrush Tinta => new SolidColorBrush(TintaScelta);

   /// <summary>Il colore dell'effetto della pagina, come lo vuole la finestra di scelta</summary>
   public Color TintaScelta
   {
      get => Color.FromRgb(ColoreEffetto.Red, ColoreEffetto.Green, ColoreEffetto.Blue);
      set
      {
         SKColor colore = new(value.R, value.G, value.B);
         Cambia(Sfumato is EffettoSfumato effetto ? effetto with { Colore = colore } : PaginaTraccia ? Traccia with { Colore = colore } : Colore with { Colore = colore });
      }
   }

   public string CodiceTinta => Codice(ColoreEffetto);

   /// <summary>Il titolo della finestra dove si sceglie</summary>
   public string TitoloTinta => PaginaFinitura ? Lingua.Istanza.T("effetti.tinta.finitura", "Colore della finitura") : PaginaBagliore ? Lingua.Istanza.T("effetti.tinta.bagliore", "Colore del bagliore") : PaginaOmbra ? Lingua.Istanza.T("effetti.tinta.ombra", "Colore dell'ombra") : PaginaTraccia ? Lingua.Istanza.T("effetti.tinta.traccia", "Colore della traccia") : Lingua.Istanza.T("effetti.tinta.titolo", "Colore della sovrapposizione");

   public string SuggerimentoTinta => PaginaFinitura
      ? Lingua.Istanza.T("effetti.tinta.finitura.descrizione", "Il colore delle pieghe · Clic: scegline un altro, vedendolo subito sul quadro")
      : PaginaBagliore
      ? Lingua.Istanza.T("effetti.tinta.bagliore.descrizione", "Il colore del bagliore · Clic: scegline un altro, vedendolo subito sul quadro")
      : PaginaOmbra
      ? Lingua.Istanza.T("effetti.tinta.ombra.descrizione", "Il colore dell'ombra · Clic: scegline un altro, vedendolo subito sul quadro")
      : PaginaTraccia
      ? Lingua.Istanza.T("effetti.tinta.traccia.descrizione", "Il colore del bordo · Clic: scegline un altro, vedendolo subito sul quadro")
      : Lingua.Istanza.T("effetti.tinta.descrizione", "Il colore che copre il livello · Clic: scegline un altro, vedendolo subito sul quadro");

   private SKColor ColoreEffetto => Sfumato is EffettoSfumato effetto ? effetto.Colore : PaginaTraccia ? Traccia.Colore : Colore.Colore;

   /// <summary>Gli ultimi colori scelti per un effetto</summary>
   public IReadOnlyList<ColoreRecente> Recenti => ColoreRecente.Elenco(_impostazioni);

   public bool ConRecenti => Recenti.Count > 0;

   public string? SuggerimentoContagocce { get; } = OpzioneElenco.NonRealizzata("tool.eyedropper");

   public string? SuggerimentoCampioni { get; } = OpzioneElenco.NonRealizzata("window.panel.campioni");

   /// <summary>Un colore confermato entra fra i recenti, per primo</summary>
   public void Ricorda(Color colore)
   {
      ColoreRecente.Ricorda(_impostazioni, new SKColor(colore.R, colore.G, colore.B));
      _salva?.Invoke();
      OnPropertyChanged(nameof(Recenti));
      OnPropertyChanged(nameof(ConRecenti));
   }

   [RelayCommand]
   private void UsaRecente(ColoreRecente recente) => TintaScelta = recente.Colore;

   #endregion

   #region Valori predefiniti

   /// <summary>I valori di adesso sono quelli con cui nascono i prossimi effetti dello stesso tipo, anche nelle prossime sessioni</summary>
   [RelayCommand]
   private void ImpostaPredefinito()
   {
      if (PaginaOmbra)
      {
         ImpostaOmbra(new ValoriOmbra
         {
            Metodo = Ombra.Metodo, Colore = Codice(Ombra.Colore), Opacita = (int)OpacitaOmbra, Angolo = Ombra.Angolo, UsaLuceGlobale = Ombra.UsaLuceGlobale,
            Distanza = Ombra.Distanza, Estensione = Ombra.Estensione, Dimensione = Ombra.Dimensione, Disturbo = Ombra.Disturbo, Fora = ForaOmbra,
            Contorno = Ombra.Contorno.SenzaCambiamenti ? null : Ombra.Contorno, AntiAlias = Ombra.AntiAlias
         });
      }
      else if (PaginaBagliore)
      {
         ImpostaBagliore(new ValoriBagliore
         {
            Metodo = Bagliore.Metodo, Colore = Codice(Bagliore.Colore), Opacita = (int)OpacitaBagliore, Disturbo = Bagliore.Disturbo, Tecnica = Bagliore.Tecnica,
            Origine = OrigineCentro ? OrigineBagliore.Centro : OrigineBagliore.Bordo, Estensione = Bagliore.Estensione, Dimensione = Bagliore.Dimensione,
            Contorno = Bagliore.Contorno.SenzaCambiamenti ? null : Bagliore.Contorno, AntiAlias = Bagliore.AntiAlias, Intervallo = Bagliore.Intervallo,
            Variazione = Bagliore.Variazione, ConSfumatura = Bagliore.ConSfumatura, Gradiente = Bagliore.Gradiente, MetodoColori = Bagliore.MetodoColori
         });
      }
      else if (PaginaSmusso)
      {
         _impostazioni.Smusso = SmussoDaRicordare();
      }
      else if (PaginaFinitura)
      {
         _impostazioni.Finitura = new ValoriFinitura
         {
            Metodo = Finitura.Metodo, Colore = Codice(Finitura.Colore), Opacita = (int)OpacitaFinitura, Angolo = Finitura.Angolo, Distanza = Finitura.Distanza, Dimensione = Finitura.Dimensione,
            Contorno = Finitura.Contorno.SenzaCambiamenti ? null : Finitura.Contorno, AntiAlias = Finitura.AntiAlias, Inverti = Finitura.Inverti
         };
      }
      else if (PaginaTraccia)
      {
         _impostazioni.Traccia = new ValoriTraccia
         {
            Dimensione = Traccia.Dimensione, Posizione = Traccia.Posizione, Metodo = Traccia.Metodo, Sovrastampa = Traccia.Sovrastampa, Colore = Codice(Traccia.Colore), Opacita = (int)OpacitaTraccia,
            Riempimento = Traccia.Riempimento, Stesura = Traccia.Stesura.AlCentro(), Disegno = Traccia.Disegno.DaCapo()
         };
      }
      else if (PaginaSfumatura)
      {
         _impostazioni.SovrapposizioneSfumatura = new ValoriSovrapposizioneSfumatura { Metodo = Sovrapposta.Metodo, Opacita = (int)OpacitaSfumatura, Stesura = Sovrapposta.Stesura.AlCentro() };
      }
      else if (PaginaPattern)
      {
         _impostazioni.SovrapposizionePattern = new ValoriSovrapposizionePattern { Metodo = Ripetuta.Metodo, Opacita = (int)OpacitaPattern, Stesura = Ripetuta.Stesura.DaCapo() };
      }
      else
      {
         _impostazioni.SovrapposizioneColore = new ValoriSovrapposizioneColore { Metodo = Colore.Metodo, Colore = Codice(Colore.Colore), Opacita = (int)OpacitaColore };
      }

      _ = _ultimi.Remove(PaginaEffetto ?? TipoEffetto.SovrapposizioneColore);
      _salva?.Invoke();
      Messaggio = Lingua.Istanza.T("effetti.predefinitoSalvato", "Predefinito salvato");
   }

   /// <summary>I valori predefiniti; con <paramref name="originali"/> quelli dell'app, e il predefinito personale si dimentica</summary>
   public void RipristinaPredefinito(bool originali)
   {
      if (PaginaEffetto is not TipoEffetto tipo)
      {
         return;
      }

      bool personale = originali && (PaginaOmbra ? OmbraPersonale(tipo) is not null : PaginaBagliore ? BagliorePersonale(tipo) is not null : PaginaSmusso ? _impostazioni.Smusso is not null : PaginaFinitura ? _impostazioni.Finitura is not null : PaginaTraccia ? _impostazioni.Traccia is not null : PaginaSfumatura ? _impostazioni.SovrapposizioneSfumatura is not null : PaginaPattern ? _impostazioni.SovrapposizionePattern is not null : _impostazioni.SovrapposizioneColore is not null);
      if (personale)
      {
         if (PaginaOmbra)
         {
            ImpostaOmbra(null);
         }
         else if (PaginaBagliore)
         {
            ImpostaBagliore(null);
         }
         else if (PaginaSmusso)
         {
            _impostazioni.Smusso = null;
         }
         else if (PaginaFinitura)
         {
            _impostazioni.Finitura = null;
         }
         else if (PaginaTraccia)
         {
            _impostazioni.Traccia = null;
         }
         else if (PaginaSfumatura)
         {
            _impostazioni.SovrapposizioneSfumatura = null;
         }
         else if (PaginaPattern)
         {
            _impostazioni.SovrapposizionePattern = null;
         }
         else
         {
            _impostazioni.SovrapposizioneColore = null;
         }

         _salva?.Invoke();
      }

      Cambia(Predefinito(tipo) with { Acceso = Valori(tipo).Acceso });
      Messaggio = personale ? Lingua.Istanza.T("effetti.originaliRimessi", "Valori originali rimessi") : null;
   }

   //I valori scelti dall'utente per il suo effetto o, se non ce ne sono, quelli dell'app
   private EffettoLivello Predefinito(TipoEffetto tipo) => tipo switch
   {
      TipoEffetto.Traccia => _impostazioni.Traccia is { } t && SKColor.TryParse(t.Colore, out SKColor tinta)
         ? new Traccia
         {
            Dimensione = Math.Clamp(t.Dimensione, 1, Traccia.DimensioneMassima), Posizione = t.Posizione, Metodo = t.Metodo, Sovrastampa = t.Sovrastampa, Colore = tinta.WithAlpha(255), Opacita = Frazione(t.Opacita),
            Riempimento = t.Riempimento, Stesura = (t.Stesura ?? new()).Sana(), Disegno = (t.Disegno ?? new()).Sana()
         }
         : Traccia.Iniziale,
      TipoEffetto.SovrapposizioneColore => _impostazioni.SovrapposizioneColore is { } v && SKColor.TryParse(v.Colore, out SKColor colore)
         ? new SovrapposizioneColore { Metodo = v.Metodo, Colore = colore.WithAlpha(255), Opacita = Frazione(v.Opacita) }
         : SovrapposizioneColore.Iniziale,
      TipoEffetto.SovrapposizioneSfumatura => SfumaturaPredefinita(_impostazioni.SovrapposizioneSfumatura),
      TipoEffetto.SovrapposizionePattern => PatternPredefinito(_impostazioni.SovrapposizionePattern),
      TipoEffetto.OmbraEsterna or TipoEffetto.OmbraInterna => OmbraPredefinita(tipo),
      TipoEffetto.BaglioreEsterno or TipoEffetto.BaglioreInterno => BagliorePredefinito(tipo),
      TipoEffetto.Finitura => FinituraPredefinita(_impostazioni.Finitura),
      TipoEffetto.SmussoRilievo => SmussoPredefinito(_impostazioni.Smusso),
      _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, null)
   };

   /// <summary>Che cosa è successo premendo i pulsanti dei valori predefiniti; al primo cambio sparisce</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(Nota))]
   public partial string? Messaggio { get; private set; }

   /// <summary>La riga sotto la pagina: quello che è appena successo o quello che manca all'effetto per vedersi</summary>
   public string? Nota => Messaggio ?? (EffettiNascosti && PaginaEffetto is not null ? Pannelli.RigaLivello.MotivoNascosti : NotaSmusso);

   /// <summary>Gli effetti di tutto il documento sono nascosti: quello che si sceglie qui non cambia il quadro, e la pagina lo dice</summary>
   public bool EffettiNascosti { get; init; }

   #endregion

   //L'effetto del livello, o i valori che avrebbe accendendolo
   private EffettoLivello Valori(TipoEffetto tipo) => ValoriDi(RigaDi(tipo), tipo);

   private EffettoLivello ValoriDi(VoceStile? riga, TipoEffetto tipo) => _opzioni.Luce.Su(riga?.Valore ?? _ultimi.GetValueOrDefault(tipo) ?? Predefinito(tipo));

   //Solo l'effetto della pagina che si vede: i campi delle altre non ne accendono uno per conto loro
   private void Cambia(EffettoLivello effetto)
   {
      if (effetto.Tipo == PaginaEffetto)
      {
         Opzioni = _opzioni with { Effetti = Con(_opzioni.Luce.Su(effetto)) };
      }
   }

   private static double Frazione(double percento) => Math.Round(Math.Clamp(percento, 0, 100)) / 100;

   private void Accendi(VoceStile voce, bool acceso)
   {
      if (acceso || voce.Valore is not null)
      {
         //Accendere un effetto quando sono tutti nascosti li mostra: altrimenti non si vedrebbe niente
         voce.Valore = ValoriDi(voce, voce.Tipo!.Value) with { Acceso = acceso };
         Opzioni = _opzioni with { Effetti = DalleRighe(acceso || _opzioni.Effetti.Visibili) };
      }
   }

   private void AggiornaCaselle()
   {
      _aggiornaCaselle = true;
      foreach (VoceStile voce in Voci)
      {
         voce.Accesa = voce.Valore is { Acceso: true } && _opzioni.Effetti.Visibili;
         voce.PuoCopiare = voce is { ConCopie: true, Tipo: TipoEffetto tipo } && PuoAggiungere(tipo);
      }

      //Restano com'erano anche quando si spegne lo smusso: riaccendendolo il suo contorno e la sua texture tornano
      VoceProfilo.Accesa = _opzioni.Effetti.Di(TipoEffetto.SmussoRilievo) is SmussoRilievo { Profilo.Acceso: true };
      VoceTrama.Accesa = _opzioni.Effetti.Di(TipoEffetto.SmussoRilievo) is SmussoRilievo { Trama.Accesa: true };
      _aggiornaCaselle = false;
   }

   private static string Codice(SKColor colore) => ColoreRecente.CodiceDi(colore);
}

/// <summary>Un colore scelto da poco, da riprendere con un clic: l'elenco è uno per tutto il programma, dal più nuovo</summary>
public sealed record ColoreRecente(string Codice, Color Colore)
{
   private const int Massimi = 10;

   public IBrush Pennello { get; } = new SolidColorBrush(Colore);

   public static IReadOnlyList<ColoreRecente> Elenco(Impostazioni impostazioni) =>
      [.. impostazioni.ColoriRecenti.Where(c => Color.TryParse(c, out _)).Select(c => new ColoreRecente(c, Color.Parse(c)))];

   /// <summary>Il colore passa per primo; chi chiama salva le impostazioni</summary>
   public static void Ricorda(Impostazioni impostazioni, SKColor colore)
   {
      string codice = CodiceDi(colore);
      impostazioni.ColoriRecenti = [codice, .. impostazioni.ColoriRecenti.Where(c => !c.Equals(codice, StringComparison.OrdinalIgnoreCase)).Take(Massimi - 1)];
   }

   /// <summary>#RRGGBB</summary>
   public static string CodiceDi(SKColor colore) => $"#{colore.Red:X2}{colore.Green:X2}{colore.Blue:X2}";
}
