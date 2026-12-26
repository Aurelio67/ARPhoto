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

   /// <summary>Il riempimento con una sfumatura di colori e la variazione arrivano con le sfumature</summary>
   public string? SuggerimentoSfumatura { get; } = OpzioneElenco.NonRealizzata("layer.layerStyle.sovrapposizioneSfumatura");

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
      get => Sfumato?.Contorno ?? Contorno.Lineare;
      set
      {
         if (Sfumato is EffettoSfumato effetto)
         {
            Cambia(effetto with { Contorno = value });
            if (Contorno.Nome != value.Nome)
            {
               //La stessa curva con un altro nome: il quadro non cambia, il nome sì
               _opzioni = _opzioni with { Effetti = _opzioni.Effetti.Con(effetto with { Contorno = value }) };
               OnPropertyChanged(nameof(NomeContorno));
            }
         }
      }
   }

   public string NomeContorno => Contorni.Trova(Contorno)?.Nome ?? VoceContorno.NomeDi(Contorno);

   public bool AntiAlias
   {
      get => Sfumato is { AntiAlias: true };
      set
      {
         if (Sfumato is EffettoSfumato effetto)
         {
            Cambia(effetto with { AntiAlias = value });
         }
      }
   }

   private EffettoSfumato? Sfumato => PaginaOmbra ? Ombra : PaginaBagliore ? Bagliore : null;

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
         Contorno = v.Contorno ?? Contorno.Lineare, AntiAlias = v.AntiAlias, Intervallo = Math.Max(Bagliore.IntervalloMinimo, Intero(v.Intervallo, 100))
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
