using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>La parte del pannello Proprietà che si vede con un livello di riempimento sfumatura</summary>
/// <param name="pannello">Il pannello che dà il documento e mostra la prova</param>
public sealed partial class ProprietaSfumaturaViewModel(ProprietaViewModel pannello)
   : ProprietaRiempimentoViewModel(pannello, 90, "proprieta.angolo.suggerimento", "proprieta.scala.suggerimento")
{
   private IReadOnlyList<string>? _stili, _metodi;

   /// <summary>Le sfumature pronte e quelle dell'utente: l'elenco si rifà ogni volta che si apre, perché può essere cambiato altrove</summary>
   public Func<ElencoSfumatureViewModel>? Elenco { get; set; }

   #region Che cosa c'è

   protected override bool Suo(RiempimentoLivello? contenuto) => contenuto is RiempimentoSfumatura;

   protected override int Valore(RiempimentoLivello contenuto, bool scala) => scala ? Di(contenuto).Scala : Di(contenuto).Angolo;

   internal override RiempimentoLivello Con(RiempimentoLivello contenuto, bool scala, int valore) =>
      new RiempimentoSfumatura(scala ? Di(contenuto) with { Scala = valore } : Di(contenuto) with { Angolo = valore });

   private static StesuraSfumatura Di(RiempimentoLivello contenuto) => ((RiempimentoSfumatura)contenuto).Stesura;

   private StesuraSfumatura Stesura => Livelli is { Count: > 0 } livelli ? Di(livelli[^1].Contenuto!) : new();

   public string Titolo => Lingua.Istanza.T("riempimento.sfumatura", "Sfumatura");

   public Gradiente Gradiente => Stesura.Gradiente;

   public string Nome => VoceSfumatura.NomeDi(Gradiente);

   public string Suggerimento => Puo ? Nome + Environment.NewLine + Lingua.Istanza.T("riempimento.sfumatura.cambia", "Clic: apre tutte le opzioni della sfumatura, che si vedono subito sul quadro") : Motivo;

   #endregion

   #region Che cosa si cambia

   public IReadOnlyList<string> Stili => _stili ??= StileLivelloViewModel.NomiStili(traccia: false);

   public IReadOnlyList<string> Metodi => _metodi ??= StileLivelloViewModel.NomiMetodi();

   public int StileScelto
   {
      get => (int)Stesura.Stile;
      set => Sceglie(value, StileScelto, s => s with { Stile = (StileSfumatura)value });
   }

   public int MetodoScelto
   {
      get => (int)Stesura.Metodo;
      set => Sceglie(value, MetodoScelto, s => s with { Metodo = (MetodoSfumatura)value });
   }

   public MetodoSfumatura Metodo => Stesura.Metodo;

   public bool Inverti
   {
      get => Stesura.Inverti;
      set => Sceglie(value, Inverti, s => s with { Inverti = value });
   }

   public bool Dithering
   {
      get => Stesura.Dithering;
      set => Sceglie(value, Dithering, s => s with { Dithering = value });
   }

   public bool Allinea
   {
      get => Stesura.AllineaLivello;
      set => Sceglie(value, Allinea, s => s with { AllineaLivello = value });
   }

   public string SuggerimentoAllinea => SceltaSfumaturaViewModel.DescrizioneAllinea;

   public bool Spostata => Puo && Livelli.Select(l => Di(l.Contenuto!)).Any(s => s.SpostamentoX != 0 || s.SpostamentoY != 0);

   /// <summary>Una sfumatura dell'elenco</summary>
   public void UsaGradiente(Gradiente gradiente) => Cambia(c => new RiempimentoSfumatura(Di(c) with { Gradiente = gradiente }));

   [RelayCommand]
   private void Rimetti() => Cambia(c => new RiempimentoSfumatura(Di(c).AlCentro()));

   [RelayCommand]
   private void Adatta() => Cambia(RiempimentoLivelli.SulDocumento);

   private void Sceglie<T>(T nuovo, T attuale, Func<StesuraSfumatura, StesuraSfumatura> come) => Scegli(nuovo, attuale, c => new RiempimentoSfumatura(come(Di(c))));

   #endregion

   internal override void AggiornaTesti()
   {
      _stili = _metodi = null;
      base.AggiornaTesti();
   }
}
