using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using SkiaSharp;

namespace ARPhoto.ViewModels;

/// <summary>La pagina della Sovrapposizione pattern, e le voci che ha in comune con una traccia riempita con un pattern e con la texture del rilievo: valgono per l'effetto che si vede</summary>
public sealed partial class StileLivelloViewModel : ISceltaPattern
{
   //Il cursore della scala: la prima metà va fino al 100%, la seconda fino al massimo
   private const double MetaCorsa = 100;

   private ElencoPatternViewModel? _patterns;
   private SKPointI? _origineLivello;

   /// <summary>La Sovrapposizione pattern del livello, o i valori che avrebbe accendendola</summary>
   public SovrapposizionePattern Ripetuta
   {
      get => (SovrapposizionePattern)Valori(TipoEffetto.SovrapposizionePattern);
      private set => Cambia(value);
   }

   public bool PaginaPattern => PaginaEffetto == TipoEffetto.SovrapposizionePattern;

   public MetodoFusione MetodoRipetuta
   {
      get => Ripetuta.Metodo;
      set => Ripetuta = Ripetuta with { Metodo = value };
   }

   public double OpacitaPattern
   {
      get => Math.Round(Ripetuta.Opacita * 100);
      set => Ripetuta = Ripetuta with { Opacita = Frazione(value) };
   }

   public bool TracciaConPattern => Traccia.Riempimento == RiempimentoTraccia.Pattern;

   public bool TracciaConColore => Traccia.Riempimento == RiempimentoTraccia.Colore;

   /// <summary>L'elenco dei pattern, lo stesso per tutte le pagine</summary>
   public ElencoPatternViewModel Patterns
   {
      get
      {
         if (_patterns is null)
         {
            _patterns = new ElencoPatternViewModel(_impostazioni, _salva);
            _patterns.Scelta += pattern => PatternEffetto = pattern;
         }

         return _patterns;
      }
   }

   /// <summary>Il pattern dell'effetto della pagina</summary>
   public Pattern PatternEffetto
   {
      get => Disposto.Pattern;
      set
      {
         EffettoLivello nuovo = Con(Disposto with { Pattern = value });
         Cambia(nuovo);
         if (nuovo.Tipo == PaginaEffetto && PatternEffetto.Nome != value.Nome)
         {
            //Lo stesso disegno con un altro nome: il quadro non cambia, il nome sì
            _opzioni = _opzioni with { Effetti = Con(nuovo) };
            OnPropertyChanged(nameof(NomePattern));
         }
      }
   }

   public string NomePattern => (Patterns.Trova(PatternEffetto) ?? new VocePattern(PatternEffetto)).Suggerimento;

   public int AngoloPattern
   {
      get => Disposto.Angolo;
      set => Disposto = Disposto with { Angolo = LuceGlobale.Giro(value) };
   }

   public double ScalaPattern
   {
      get => Disposto.Scala;
      set => Disposto = Disposto with { Scala = (int)Math.Round(Math.Clamp(value, StesuraPattern.ScalaMinima, StesuraPattern.ScalaMassima)) };
   }

   /// <summary>Da 0 a 200: la metà è il 100%</summary>
   public double CursoreScalaPattern
   {
      get => Disposto.Scala <= 100 ? Disposto.Scala : MetaCorsa + ((Disposto.Scala - 100) * MetaCorsa / (StesuraPattern.ScalaMassima - 100));
      set
      {
         //Il cursore che si adegua a un numero scritto nel campo non lo cambia
         if (Math.Abs(value - CursoreScalaPattern) >= 0.5)
         {
            ScalaPattern = value <= MetaCorsa ? value : 100 + ((value - MetaCorsa) * (StesuraPattern.ScalaMassima - 100) / MetaCorsa);
         }
      }
   }

   public bool PatternCollegato
   {
      get => Disposto.Collegato;
      set => Disposto = Disposto with { Collegato = value };
   }

   /// <summary>Il disegno non comincia dalla sua origine</summary>
   public bool PatternSpostato => (Disposto.InizioX, Disposto.InizioY) != (Origine.X, Origine.Y);

   public bool PatternTrascinabile => PaginaPattern || PaginaTrama || (PaginaTraccia && TracciaConPattern);

   /// <summary>La texture di un rilievo non si gira</summary>
   public bool ConAngoloPattern => !PaginaTrama;

   public string SuggerimentoOrigine => Lingua.Istanza.T("effetti.pattern.origine.descrizione");

   private StesuraPattern Disposto
   {
      get => PaginaTrama ? Trama.Stesura : PaginaTraccia ? Traccia.Disegno : Ripetuta.Stesura;
      set => Cambia(Con(value));
   }

   //Se il pattern è collegato, dove cominciano i pixel del livello o, per un riempimento, la parte che la sua maschera lascia vedere; altrimenti l'angolo del documento
   private SKPointI Origine => !Disposto.Collegato || _livello.Gruppo ? default : _origineLivello ??= (_livello.Contenuto is null ? StesaSfumatura.Riquadro(_livello.Pixel, almeno: 1) : MascheraLivelli.Visibile(_livello.Maschera)) is SKRectI pixel ? pixel.Location : default;

   /// <summary>Il disegno comincia dall'origine: quella del livello, se è collegato, o quella del documento</summary>
   [RelayCommand]
   private void AllineaPattern() => Disposto = Disposto with { InizioX = Origine.X, InizioY = Origine.Y };

   private EffettoLivello Con(StesuraPattern stesura) => PaginaTrama ? Smusso with { Trama = Trama with { Stesura = stesura } }
      : PaginaTraccia ? Traccia with { Disegno = stesura }
      : Ripetuta with { Stesura = stesura };

   //Il disegno segue il puntatore, un pixel per volta
   private void TrascinaPattern(double x, double y) => Disposto = Disposto with { InizioX = Math.Round(_daX + x), InizioY = Math.Round(_daY + y) };

   private static SovrapposizionePattern PatternPredefinito(ValoriSovrapposizionePattern? v) =>
      v is null ? SovrapposizionePattern.Iniziale : new() { Metodo = v.Metodo, Opacita = Frazione(v.Opacita), Stesura = (v.Stesura ?? new()).Sana() };
}
