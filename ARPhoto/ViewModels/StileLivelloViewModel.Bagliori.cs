using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using SkiaSharp;

namespace ARPhoto.ViewModels;

/// <summary>
/// La pagina del Bagliore esterno e quella del Bagliore interno, che ha in più l'origine. Contorno e anti-alias ci sono anche nelle pagine delle ombre:
/// valgono per l'effetto che si vede
/// </summary>
public sealed partial class StileLivelloViewModel
{
   private ElencoContorniViewModel? _contorni;

   /// <summary>Il bagliore della pagina, o i valori che avrebbe accendendolo</summary>
   public Bagliore Bagliore
   {
      get => (Bagliore)Valori(PaginaEffetto == TipoEffetto.BaglioreInterno ? TipoEffetto.BaglioreInterno : TipoEffetto.BaglioreEsterno);
      private set => Cambia(value);
   }

   public string TitoloBagliore => VoceStile.Nome(Bagliore.Tipo);

   public MetodoFusione MetodoBagliore
   {
      get => Bagliore.Metodo;
      set => Bagliore = Bagliore with { Metodo = value };
   }

   public double OpacitaBagliore
   {
      get => Math.Round(Bagliore.Opacita * 100);
      set => Bagliore = Bagliore with { Opacita = Frazione(value) };
   }

   public double DisturboBagliore
   {
      get => Bagliore.Disturbo;
      set => Bagliore = Bagliore with { Disturbo = Intero(value, 100) };
   }

   /// <summary>Le tecniche, nell'ordine dell'enum</summary>
   public IReadOnlyList<string> TecnicheBagliore { get; } =
   [
      Lingua.Istanza.T("effetti.tecnica.morbida", "Più morbida"),
      Lingua.Istanza.T("effetti.tecnica.precisa", "Precisa")
   ];

   public int TecnicaScelta
   {
      get => (int)Bagliore.Tecnica;
      set
      {
         //L'elenco manda -1 mentre si chiude
         if (value >= 0)
         {
            Bagliore = Bagliore with { Tecnica = (TecnicaBagliore)value };
         }
      }
   }

   /// <summary>Solo per il bagliore interno: la luce viene dai bordi. Dei due pulsanti conta quello che si accende</summary>
   public bool OrigineBordo
   {
      get => !OrigineCentro;
      set
      {
         if (value)
         {
            ConOrigine(OrigineBagliore.Bordo);
         }
      }
   }

   /// <summary>Solo per il bagliore interno: la luce viene dal centro</summary>
   public bool OrigineCentro
   {
      get => Bagliore is BaglioreInterno { Origine: OrigineBagliore.Centro };
      set
      {
         if (value)
         {
            ConOrigine(OrigineBagliore.Centro);
         }
      }
   }

   public double EstensioneBagliore
   {
      get => Bagliore.Estensione;
      set => Bagliore = Bagliore with { Estensione = Intero(value, 100) };
   }

   public string EtichettaEstensioneBagliore => PaginaBaglioreInterno ? Lingua.Istanza.T("effetti.riduzione", "Riduzione:") : Lingua.Istanza.T("effetti.estensione", "Estensione:");

   public string SuggerimentoEstensioneBagliore => PaginaBaglioreInterno
      ? Lingua.Istanza.T("effetti.riduzione.bagliore", "Quanta parte della dimensione fa avanzare il bagliore, invece di sfumarlo: a 100 il bordo è netto")
      : Lingua.Istanza.T("effetti.estensione.descrizione", "Quanta parte della dimensione allarga la forma, invece di sfumarla: a 100 il bordo è netto");

   public double DimensioneBagliore
   {
      get => Bagliore.Dimensione;
      set => Bagliore = Bagliore with { Dimensione = Intero(value, EffettoSfumato.DimensioneMassima) };
   }

   public double IntervalloBagliore
   {
      get => Bagliore.Intervallo;
      set => Bagliore = Bagliore with { Intervallo = Math.Max(Bagliore.IntervalloMinimo, Intero(value, 100)) };
   }

   #region Contorno

   /// <summary>L'elenco dei contorni, lo stesso per tutte le pagine</summary>
   public ElencoContorniViewModel Contorni
   {
      get
      {
         if (_contorni is null)
         {
            _contorni = new ElencoContorniViewModel(_impostazioni, _salva);
            _contorni.Scelto += contorno => Contorno = contorno;
            _contorni.Voci.CollectionChanged += (_, _) => OnPropertyChanged(nameof(NomeContorno));
         }

         return _contorni;
      }
   }

   /// <summary>Il contorno dell'effetto della pagina</summary>
   public Contorno Contorno
   {
      get => PaginaProfilo ? Profilo.Contorno : PaginaSmusso ? Smusso.Contorno : Sfumato?.Contorno ?? Contorno.Lineare;
      set
      {
         EffettoLivello? cambiato = PaginaProfilo ? Smusso with { Profilo = Profilo with { Contorno = value } }
            : PaginaSmusso ? Smusso with { Contorno = value }
            : Sfumato is EffettoSfumato effetto ? effetto with { Contorno = value } : null;
         if (cambiato is EffettoLivello nuovo)
         {
            Cambia(nuovo);
            if (Contorno.Nome != value.Nome)
            {
               //La stessa curva con un altro nome: il quadro non cambia, il nome sì
               _opzioni = _opzioni with { Effetti = _opzioni.Effetti.Con(nuovo) };
               OnPropertyChanged(nameof(NomeContorno));
            }
         }
      }
   }

   public string EtichettaContorno => PaginaSmusso ? Lingua.Istanza.T("effetti.smusso.lucentezza", "Lucentezza:") : Lingua.Istanza.T("effetti.contorno", "Contorno:");

   public string SuggerimentoContorno => PaginaProfilo
      ? Lingua.Istanza.T("effetti.smusso.profilo.descrizione", "La forma dello spigolo, dal bordo alla cima del rilievo: una curva che sale e scende scava gole e gradini · Clic: modifica la curva, vedendo subito il risultato sul quadro")
      : PaginaSmusso
      ? Lingua.Istanza.T("effetti.smusso.lucentezza.descrizione", "Il contorno della lucentezza: quanta luce si vede per ogni inclinazione del rilievo. Con una curva a onde la superficie sembra di metallo · Clic: modifica la curva, vedendo subito il risultato sul quadro")
      : Lingua.Istanza.T("effetti.contorno.descrizione", "Dice quanto si vede in ogni punto della sfumatura, da dove finisce a dove è piena · Clic: modifica la curva, vedendo subito il risultato sul quadro");

   public string NomeContorno => Contorni.Trova(Contorno)?.Nome ?? VoceContorno.NomeDi(Contorno);

   public bool AntiAlias
   {
      get => PaginaProfilo ? Profilo.AntiAlias : PaginaSmusso ? Smusso.AntiAlias : Sfumato is { AntiAlias: true };
      set
      {
         if (PaginaProfilo)
         {
            Profilo = Profilo with { AntiAlias = value };
         }
         else if (PaginaSmusso)
         {
            Smusso = Smusso with { AntiAlias = value };
         }
         else if (Sfumato is EffettoSfumato effetto)
         {
            Cambia(effetto with { AntiAlias = value });
         }
      }
   }

   private EffettoSfumato? Sfumato => PaginaOmbra ? Ombra : PaginaBagliore ? Bagliore : PaginaFinitura ? Finitura : null;

   #endregion

   private ValoriBagliore? BagliorePersonale(TipoEffetto tipo) => tipo == TipoEffetto.BaglioreInterno ? _impostazioni.BaglioreInterno : _impostazioni.BaglioreEsterno;

   private void ImpostaBagliore(ValoriBagliore? valori)
   {
      if (PaginaBaglioreInterno)
      {
         _impostazioni.BaglioreInterno = valori;
      }
      else
      {
         _impostazioni.BaglioreEsterno = valori;
      }
   }

   private Bagliore BagliorePredefinito(TipoEffetto tipo)
   {
      Bagliore bagliore = tipo == TipoEffetto.BaglioreInterno ? BaglioreInterno.Iniziale : BaglioreEsterno.Iniziale;
      if (BagliorePersonale(tipo) is not { } v || !SKColor.TryParse(v.Colore, out SKColor colore))
      {
         return bagliore;
      }

      bagliore = bagliore with
      {
         Metodo = v.Metodo, Colore = colore.WithAlpha(255), Opacita = Frazione(v.Opacita), Disturbo = Intero(v.Disturbo, 100), Tecnica = v.Tecnica,
         Estensione = Intero(v.Estensione, 100), Dimensione = Intero(v.Dimensione, EffettoSfumato.DimensioneMassima),
         Contorno = v.Contorno ?? Contorno.Lineare, AntiAlias = v.AntiAlias, Intervallo = Math.Max(Bagliore.IntervalloMinimo, Intero(v.Intervallo, 100)),
         Variazione = Intero(v.Variazione, 100), ConSfumatura = v.ConSfumatura, Gradiente = v.Gradiente ?? GradientiInclusi.DiBagliore, MetodoColori = v.MetodoColori
      };
      return bagliore is BaglioreInterno interno ? interno with { Origine = v.Origine } : bagliore;
   }

   private void ConOrigine(OrigineBagliore origine)
   {
      if (Bagliore is BaglioreInterno interno)
      {
         Bagliore = interno with { Origine = origine };
      }
   }
}
