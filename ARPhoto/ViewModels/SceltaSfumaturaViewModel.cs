using Avalonia;
using Avalonia.Input;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using SkiaSharp;

namespace ARPhoto.ViewModels;

/// <summary>
/// La scelta della sfumatura di un livello di riempimento: a ogni cambio avvisa chi la mostra sul quadro. Lì si può anche trascinare
/// </summary>
public sealed partial class SceltaSfumaturaViewModel : ObservableObject, ISceltaSfumatura, IScelteSulQuadro
{
   //Metà corsa del cursore arriva al 100%, l'altra metà al massimo
   private const double MetaCorsa = 100;

   private readonly SKSizeI _documento;
   private readonly Func<StesuraSfumatura, SKRectI> _misurato;
   private readonly Action _prova;
   private StesuraSfumatura _stesura, _da;

   /// <param name="iniziale">La sfumatura da cui si parte</param>
   /// <param name="documento">Quanto è grande il documento</param>
   /// <param name="misurato">Su che cosa si misura una sfumatura stesa così, sul più alto dei livelli che cambiano</param>
   /// <param name="elenco">Le sfumature pronte e quelle dell'utente</param>
   /// <param name="prova">La sfumatura è cambiata</param>
   public SceltaSfumaturaViewModel(StesuraSfumatura iniziale, SKSizeI documento, Func<StesuraSfumatura, SKRectI> misurato, ElencoSfumatureViewModel elenco, Action prova)
   {
      _stesura = _da = iniziale;
      _documento = documento;
      _misurato = misurato;
      _prova = prova;
      Sfumature = elenco;
      elenco.Scelta += gradiente => GradienteEffetto = gradiente;
   }

   public string Titolo { get; init; } = Lingua.Istanza.T("riempimento.sfumatura", "Sfumatura");

   public StesuraSfumatura Scelta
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

   public ElencoSfumatureViewModel Sfumature { get; }

   public Gradiente GradienteEffetto
   {
      get => _stesura.Gradiente;
      set
      {
         if (value == _stesura.Gradiente && value.Nome != _stesura.Gradiente.Nome)
         {
            //Gli stessi colori con un altro nome: il quadro non cambia, il nome sì
            _stesura = _stesura with { Gradiente = value };
            OnPropertyChanged(nameof(NomeSfumatura));
         }

         Scelta = _stesura with { Gradiente = value };
      }
   }

   public string NomeSfumatura => Sfumature.Trova(GradienteEffetto)?.Nome ?? VoceSfumatura.NomeDi(GradienteEffetto);

   public IReadOnlyList<string> MetodiColori { get; } = StileLivelloViewModel.NomiMetodi();

   public MetodoSfumatura MetodoColori => _stesura.Metodo;

   public int MetodoColoriScelto
   {
      get => (int)_stesura.Metodo;
      set
      {
         //L'elenco manda -1 mentre si chiude
         if (value >= 0)
         {
            Scelta = _stesura with { Metodo = (MetodoSfumatura)value };
         }
      }
   }

   public bool ConStesura => true;

   public bool InvertiSfumatura
   {
      get => _stesura.Inverti;
      set => Scelta = _stesura with { Inverti = value };
   }

   public bool DitheringSfumatura
   {
      get => _stesura.Dithering;
      set => Scelta = _stesura with { Dithering = value };
   }

   public bool PaginaTraccia => false;

   public IReadOnlyList<string> StiliSfumatura { get; } = StileLivelloViewModel.NomiStili(traccia: false);

   public IReadOnlyList<string> StiliTraccia => StiliSfumatura;

   public int StileSfumaturaScelto
   {
      get => (int)_stesura.Stile;
      set
      {
         if (value >= 0)
         {
            Scelta = _stesura with { Stile = (StileSfumatura)value };
         }
      }
   }

   public bool ConDirezione => true;

   public bool AllineaSfumatura
   {
      get => _stesura.AllineaLivello;
      set => Scelta = _stesura with { AllineaLivello = value };
   }

   public string SuggerimentoAllinea => DescrizioneAllinea;

   public static string DescrizioneAllinea => Lingua.Istanza.T("riempimento.sfumatura.allinea",
      "Accesa: la sfumatura va da un bordo all'altro della parte che la maschera lascia vedere, e la segue. Spenta, o senza una maschera che nasconda: da un bordo all'altro del documento");

   public int AngoloSfumatura
   {
      get => _stesura.Angolo;
      set => Scelta = _stesura with { Angolo = LuceGlobale.Giro(value) };
   }

   public double ScalaMinima => StesuraSfumatura.ScalaMinimaRiempimento;

   public double ScalaMassima => StesuraSfumatura.ScalaMassimaRiempimento;

   public double ScalaSfumatura
   {
      get => _stesura.Scala;
      set => Scelta = _stesura with { Scala = (int)Math.Round(Math.Clamp(value, ScalaMinima, ScalaMassima)) };
   }

   public double CursoreMinimo => ScalaMinima;

   public double CursoreMassimo => MetaCorsa * 2;

   public double CursoreScala
   {
      get => InCursore(_stesura.Scala);
      set
      {
         //Il cursore si muove a scatti di un valore: quello che manda da solo non cambia la scala
         if (Math.Abs(value - CursoreScala) >= 0.5)
         {
            ScalaSfumatura = DaCursore(value);
         }
      }
   }

   /// <summary>Dal posto del cursore, da 0 a 200, alla scala</summary>
   public static double DaCursore(double posto) => posto <= MetaCorsa ? posto : 100 + ((posto - MetaCorsa) * (StesuraSfumatura.ScalaMassimaRiempimento - 100) / MetaCorsa);

   public static double InCursore(double scala) => scala <= 100 ? scala : MetaCorsa + ((scala - 100) * MetaCorsa / (StesuraSfumatura.ScalaMassimaRiempimento - 100));

   public bool SfumaturaSpostata => _stesura.SpostamentoX != 0 || _stesura.SpostamentoY != 0;

   [RelayCommand]
   private void RimettiSfumatura() => Scelta = _stesura.AlCentro();

   public bool ConAdatta => true;

   [RelayCommand]
   private void AdattaSfumatura() => Scelta = _stesura.SulDocumento(_misurato(_stesura), _documento.Width, _documento.Height);

   #region Trascinarla sul quadro

   public bool SfumaturaTrascinabile => true;

   public StandardCursorType? Puntatore => StandardCursorType.SizeAll;

   public bool PremiQuadro(Point punto)
   {
      _da = _stesura;
      return true;
   }

   public void TrascinaQuadro(Point punto, Vector spostamento) => Scelta = _stesura.Spostata(_da, spostamento.X, spostamento.Y, _misurato(_stesura).Size);

   public void RilasciaQuadro()
   {
   }

   #endregion
}
