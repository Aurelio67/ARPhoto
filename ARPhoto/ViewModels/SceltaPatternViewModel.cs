using Avalonia;
using Avalonia.Input;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;

namespace ARPhoto.ViewModels;

/// <summary>
/// La scelta del pattern di un livello di riempimento: a ogni cambio avvisa chi lo mostra sul quadro. Lì si può anche trascinare
/// </summary>
public sealed partial class SceltaPatternViewModel : ObservableObject, ISceltaPattern, IScelteSulQuadro
{
   private readonly MascheraLivello? _maschera;
   private readonly Action _prova;
   private StesuraPattern _stesura, _da;

   /// <param name="iniziale">Il pattern da cui si parte</param>
   /// <param name="maschera">Quella del più alto dei livelli che cambiano: un pattern collegato può cominciare da lei</param>
   /// <param name="elenco">I pattern pronti e quelli dell'utente</param>
   /// <param name="prova">Il pattern è cambiato</param>
   public SceltaPatternViewModel(StesuraPattern iniziale, MascheraLivello? maschera, ElencoPatternViewModel elenco, Action prova)
   {
      _stesura = _da = iniziale;
      _maschera = maschera;
      _prova = prova;
      Patterns = elenco;
      elenco.Scelta += pattern => PatternEffetto = pattern;
   }

   public string Titolo { get; init; } = Lingua.Istanza.T("riempimento.pattern", "Pattern");

   public StesuraPattern Scelta
   {
      get => _stesura;
      private set
      {
         if (value != _stesura)
         {
            _stesura = value;
            OnPropertyChanged(string.Empty);
            _prova();
         }
      }
   }

   public ElencoPatternViewModel Patterns { get; }

   public Pattern PatternEffetto
   {
      get => _stesura.Pattern;
      set
      {
         if (value.Equals(_stesura.Pattern) && value.Nome != _stesura.Pattern.Nome)
         {
            //Lo stesso disegno con un altro nome: il quadro non cambia, il nome sì
            _stesura = _stesura with { Pattern = value };
            OnPropertyChanged(nameof(NomePattern));
         }

         Scelta = _stesura with { Pattern = value };
      }
   }

   public string NomePattern => (Patterns.Trova(PatternEffetto) ?? new VocePattern(PatternEffetto)).Suggerimento;

   public bool ConAngoloPattern => true;

   public int AngoloPattern
   {
      get => _stesura.Angolo;
      set => Scelta = _stesura with { Angolo = LuceGlobale.Giro(value) };
   }

   public double ScalaPattern
   {
      get => _stesura.Scala;
      set => Scelta = _stesura with { Scala = (int)Math.Round(Math.Clamp(value, StesuraPattern.ScalaMinima, StesuraPattern.ScalaMassima)) };
   }

   public double CursoreScalaPattern
   {
      get => SceltaSfumaturaViewModel.InCursore(_stesura.Scala);
      set
      {
         //Il cursore si muove a scatti di un valore: quello che manda da solo non cambia la scala
         if (Math.Abs(value - CursoreScalaPattern) >= 0.5)
         {
            ScalaPattern = SceltaSfumaturaViewModel.DaCursore(value);
         }
      }
   }

   public bool PatternCollegato
   {
      get => _stesura.Collegato;
      set => Scelta = _stesura with { Collegato = value };
   }

   public bool PatternSpostato => _stesura != RiempimentoPattern.AllOrigine(_stesura, _maschera);

   public string SuggerimentoOrigine => DescrizioneOrigine;

   public static string DescrizioneOrigine => Lingua.Istanza.T("riempimento.pattern.origine",
      "Il pattern comincia dall'angolo in alto a sinistra: quello della parte che la maschera lascia vedere, se è collegato al livello, altrimenti quello del documento");

   [RelayCommand]
   private void AllineaPattern() => Scelta = RiempimentoPattern.AllOrigine(_stesura, _maschera);

   #region Trascinarlo sul quadro

   public StandardCursorType? Puntatore => StandardCursorType.SizeAll;

   public bool PremiQuadro(Point punto)
   {
      _da = _stesura;
      return true;
   }

   //Il disegno segue il puntatore, un pixel per volta
   public void TrascinaQuadro(Point punto, Vector spostamento) => Scelta = _stesura with { InizioX = Math.Round(_da.InizioX + spostamento.X), InizioY = Math.Round(_da.InizioY + spostamento.Y) };

   public void RilasciaQuadro()
   {
   }

   #endregion
}
