using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using SkiaSharp;

namespace ARPhoto.ViewModels;

/// <summary>
/// La pagina della Sovrapposizione sfumatura, e le voci che ha in comune con le tracce e i bagliori riempiti con una sfumatura: valgono per l'effetto che si vede.
/// Un bagliore ha solo i colori e il modo di passare dall'uno all'altro, perché si stende lungo la sua forma
/// </summary>
public sealed partial class StileLivelloViewModel : ISceltaSfumatura
{
   private readonly Livello _livello;
   private readonly SKSizeI _grandezza;
   private ElencoSfumatureViewModel? _sfumature;
   private SKSizeI _misurata;
   private StesuraSfumatura _daStesura = new();

   /// <summary>La Sovrapposizione sfumatura del livello, o i valori che avrebbe accendendola</summary>
   public SovrapposizioneSfumatura Sovrapposta
   {
      get => (SovrapposizioneSfumatura)Valori(TipoEffetto.SovrapposizioneSfumatura);
      private set => Cambia(value);
   }

   public bool PaginaSfumatura => PaginaEffetto == TipoEffetto.SovrapposizioneSfumatura;

   public MetodoFusione MetodoSovrapposta
   {
      get => Sovrapposta.Metodo;
      set => Sovrapposta = Sovrapposta with { Metodo = value };
   }

   public double OpacitaSfumatura
   {
      get => Math.Round(Sovrapposta.Opacita * 100);
      set => Sovrapposta = Sovrapposta with { Opacita = Frazione(value) };
   }

   #region Che cosa riempie una traccia o un bagliore

   public int RiempimentoScelto
   {
      get => (int)Traccia.Riempimento;
      set
      {
         //L'elenco manda -1 mentre si chiude
         if (value >= 0)
         {
            Traccia = Traccia with { Riempimento = (RiempimentoTraccia)value };
         }
      }
   }

   public bool TracciaConSfumatura => Traccia.Riempimento == RiempimentoTraccia.Sfumatura;

   /// <summary>Dei due pulsanti conta quello che si accende</summary>
   public bool BaglioreConColore
   {
      get => !Bagliore.ConSfumatura;
      set
      {
         if (value)
         {
            Bagliore = Bagliore with { ConSfumatura = false };
         }
      }
   }

   public bool BaglioreConSfumatura
   {
      get => Bagliore.ConSfumatura;
      set
      {
         if (value)
         {
            Bagliore = Bagliore with { ConSfumatura = true };
         }
      }
   }

   public double VariazioneBagliore
   {
      get => Bagliore.Variazione;
      set => Bagliore = Bagliore with { Variazione = Intero(value, 100) };
   }

   public string SuggerimentoVariazione => Bagliore.ConSfumatura
      ? Lingua.Istanza.T("effetti.variazione.descrizione", "Quanto si mescolano a caso i colori della sfumatura")
      : Lingua.Istanza.T("effetti.variazione.spenta", "Mescola a caso i colori di una sfumatura: con un colore solo non cambia niente");

   #endregion

   #region Sfumatura dell'effetto

   /// <summary>L'elenco delle sfumature, lo stesso per tutte le pagine</summary>
   public ElencoSfumatureViewModel Sfumature
   {
      get
      {
         if (_sfumature is null)
         {
            _sfumature = new ElencoSfumatureViewModel(_impostazioni, _salva);
            _sfumature.Scelta += gradiente => GradienteEffetto = gradiente;
         }

         return _sfumature;
      }
   }

   /// <summary>La sfumatura dell'effetto della pagina</summary>
   public Gradiente GradienteEffetto
   {
      get => PaginaBagliore ? Bagliore.Gradiente : Stesura.Gradiente;
      set
      {
         EffettoLivello nuovo = PaginaBagliore ? Bagliore with { Gradiente = value } : Con(Stesura with { Gradiente = value });
         Cambia(nuovo);
         if (nuovo.Tipo == PaginaEffetto && GradienteEffetto.Nome != value.Nome)
         {
            //Gli stessi colori con un altro nome: il quadro non cambia, il nome sì
            _opzioni = _opzioni with { Effetti = Con(nuovo) };
            OnPropertyChanged(nameof(NomeSfumatura));
         }
      }
   }

   public string NomeSfumatura => Sfumature.Trova(GradienteEffetto)?.Nome ?? VoceSfumatura.NomeDi(GradienteEffetto);

   /// <summary>I modi di passare da un colore all'altro, nell'ordine dell'enum</summary>
   public IReadOnlyList<string> MetodiColori { get; } = NomiMetodi();

   internal static IReadOnlyList<string> NomiMetodi() =>
   [
      Lingua.Istanza.T("effetti.passaggi.percettivo", "Percettivo"), Lingua.Istanza.T("effetti.passaggi.lineare", "Lineare"), Lingua.Istanza.T("effetti.passaggi.classico", "Classico"),
      Lingua.Istanza.T("effetti.passaggi.uniforme", "Uniforme"), Lingua.Istanza.T("effetti.passaggi.strisce", "Strisce")
   ];

   public MetodoSfumatura MetodoColori => PaginaBagliore ? Bagliore.MetodoColori : Stesura.Metodo;

   public int MetodoColoriScelto
   {
      get => (int)MetodoColori;
      set
      {
         if (value >= 0)
         {
            Cambia(PaginaBagliore ? Bagliore with { MetodoColori = (MetodoSfumatura)value } : Con(Stesura with { Metodo = (MetodoSfumatura)value }));
         }
      }
   }

   /// <summary>L'effetto si stende con uno stile, un angolo e una scala</summary>
   public bool ConStesura => PaginaSfumatura || (PaginaTraccia && TracciaConSfumatura);

   public bool InvertiSfumatura
   {
      get => ConStesura && Stesura.Inverti;
      set => Stesura = Stesura with { Inverti = value };
   }

   public bool DitheringSfumatura
   {
      get => Stesura.Dithering;
      set => Stesura = Stesura with { Dithering = value };
   }

   /// <summary>Gli stili, nell'ordine dell'enum</summary>
   public IReadOnlyList<string> StiliSfumatura { get; } = NomiStili(traccia: false);

   /// <summary>Gli stili di una traccia: Esplosione forma segue il bordo, quindi c'è solo per lei</summary>
   public IReadOnlyList<string> StiliTraccia { get; } = NomiStili(traccia: true);

   internal static IReadOnlyList<string> NomiStili(bool traccia)
   {
      IReadOnlyList<string> nomi =
      [
         Lingua.Istanza.T("effetti.stile.lineare", "Lineare"), Lingua.Istanza.T("effetti.stile.radiale", "Radiale"), Lingua.Istanza.T("effetti.stile.angolo", "Ad angolo"),
         Lingua.Istanza.T("effetti.stile.riflessa", "Riflessa"), Lingua.Istanza.T("effetti.stile.rombo", "A rombo")
      ];
      return traccia ? [.. nomi, Lingua.Istanza.T("effetti.stile.esplosione", "Esplosione forma")] : nomi;
   }

   public int StileSfumaturaScelto
   {
      get => (int)Stesura.Stile;
      set
      {
         if (value >= 0)
         {
            Stesura = Stesura with { Stile = (StileSfumatura)value };
         }
      }
   }

   /// <summary>Esplosione forma segue il bordo del livello: angolo, scala e posto non contano</summary>
   public bool ConDirezione => Stesura.Stile != StileSfumatura.EsplosioneForma;

   public bool AllineaSfumatura
   {
      get => Stesura.AllineaLivello;
      set => Stesura = Stesura with { AllineaLivello = value };
   }

   public string SuggerimentoAllinea => Lingua.Istanza.T("effetti.allinea.descrizione", "Accesa: la sfumatura va da un bordo all'altro del livello. Spenta: da un bordo all'altro del documento, uguale per tutti i livelli");

   public int AngoloSfumatura
   {
      get => Stesura.Angolo;
      set => Stesura = Stesura with { Angolo = LuceGlobale.Giro(value) };
   }

   public double ScalaSfumatura
   {
      get => Stesura.Scala;
      set => Stesura = Stesura with { Scala = Math.Max(StesuraSfumatura.ScalaMinima, Intero(value, StesuraSfumatura.ScalaMassima)) };
   }

   public double ScalaMinima => StesuraSfumatura.ScalaMinima;

   public double ScalaMassima => StesuraSfumatura.ScalaMassima;

   //Il cursore della scala di un effetto è il numero stesso
   public double CursoreScala
   {
      get => ScalaSfumatura;
      set => ScalaSfumatura = value;
   }

   public double CursoreMinimo => ScalaMinima;

   public double CursoreMassimo => ScalaMassima;

   /// <summary>Un effetto segue il suo livello: portarlo sui bordi del documento non serve</summary>
   public bool ConAdatta => false;

   [RelayCommand]
   private static void AdattaSfumatura()
   {
   }

   /// <summary>Trascinandola sul quadro si è mossa dal centro</summary>
   public bool SfumaturaSpostata => ConDirezione && (Stesura.SpostamentoX != 0 || Stesura.SpostamentoY != 0);

   public bool SfumaturaTrascinabile => ConStesura && ConDirezione;

   private StesuraSfumatura Stesura
   {
      get => PaginaTraccia ? Traccia.Stesura : Sovrapposta.Stesura;
      set => Cambia(Con(value));
   }

   /// <summary>La sfumatura torna al centro del livello, o del documento</summary>
   [RelayCommand]
   private void RimettiSfumatura() => Stesura = Stesura.AlCentro();

   private EffettoLivello Con(StesuraSfumatura stesura) => PaginaTraccia ? Traccia with { Stesura = stesura } : Sovrapposta with { Stesura = stesura };

   #endregion

   /// <summary>Sul quadro si può trascinare l'effetto della pagina</summary>
   public bool Trascinabile => PaginaOmbra || SfumaturaTrascinabile || PatternTrascinabile;

   private void InizioSfumatura()
   {
      _daStesura = Stesura;
      _misurata = Fusione.Misurato(_livello, Stesura, _grandezza, PaginaTraccia ? Traccia : null).Size;
   }

   private void TrascinaSfumatura(double x, double y) => Stesura = Stesura.Spostata(_daStesura, x, y, _misurata);

   private static EffettoLivello DaRicordare(EffettoLivello effetto) => effetto switch
   {
      SovrapposizioneSfumatura s => s with { Stesura = s.Stesura.AlCentro() },
      SovrapposizionePattern p => p with { Stesura = p.Stesura.DaCapo() },
      Traccia t => t with { Stesura = t.Stesura.AlCentro(), Disegno = t.Disegno.DaCapo() },
      SmussoRilievo r => r with { Trama = r.Trama with { Stesura = r.Trama.Stesura.DaCapo() } },
      _ => effetto
   };

   private static SovrapposizioneSfumatura SfumaturaPredefinita(ValoriSovrapposizioneSfumatura? v) =>
      v is null ? SovrapposizioneSfumatura.Iniziale : new() { Metodo = v.Metodo, Opacita = Frazione(v.Opacita), Stesura = (v.Stesura ?? new()).Sana() };
}
