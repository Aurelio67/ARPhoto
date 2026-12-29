using ARPhoto.Localizzazione;
using ARPhoto.Modello;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>La parte del pannello Proprietà che si vede con un livello di riempimento pattern</summary>
/// <param name="pannello">Il pannello che dà il documento e mostra la prova</param>
public sealed partial class ProprietaPatternViewModel(ProprietaViewModel pannello)
   : ProprietaRiempimentoViewModel(pannello, 0, "proprieta.angolo.pattern", "proprieta.scala.pattern")
{
   /// <summary>I pattern pronti e quelli dell'utente: l'elenco si rifà ogni volta che si apre, perché può essere cambiato altrove</summary>
   public Func<ElencoPatternViewModel>? Elenco { get; set; }

   #region Che cosa c'è

   protected override bool Suo(RiempimentoLivello? contenuto) => contenuto is RiempimentoPattern;

   protected override int Valore(RiempimentoLivello contenuto, bool scala) => scala ? Di(contenuto).Scala : Di(contenuto).Angolo;

   internal override RiempimentoLivello Con(RiempimentoLivello contenuto, bool scala, int valore) =>
      new RiempimentoPattern(scala ? Di(contenuto) with { Scala = valore } : Di(contenuto) with { Angolo = valore });

   private static StesuraPattern Di(RiempimentoLivello contenuto) => ((RiempimentoPattern)contenuto).Stesura;

   private StesuraPattern Stesura => Livelli is { Count: > 0 } livelli ? Di(livelli[^1].Contenuto!) : new();

   public string Titolo => Lingua.Istanza.T("riempimento.pattern", "Pattern");

   public Pattern Pattern => Stesura.Pattern;

   public string Nome => new VocePattern(Pattern).Suggerimento;

   public string Suggerimento => Puo ? Nome + Environment.NewLine + Lingua.Istanza.T("riempimento.pattern.cambia", "Clic: apre tutte le opzioni del pattern, che si vedono subito sul quadro") : Motivo;

   #endregion

   #region Che cosa si cambia

   public bool Collegato
   {
      get => Stesura.Collegato;
      set => Scegli(value, Collegato, c => new RiempimentoPattern(Di(c) with { Collegato = value }));
   }

   /// <summary>Almeno uno non comincia dalla sua origine</summary>
   public bool Spostato => Puo && Livelli.Any(l => Di(l.Contenuto!) != RiempimentoPattern.AllOrigine(Di(l.Contenuto!), l.Maschera));

   public string SuggerimentoOrigine => SceltaPatternViewModel.DescrizioneOrigine;

   /// <summary>Un pattern dell'elenco</summary>
   public void UsaPattern(Pattern pattern) => Cambia(c => new RiempimentoPattern(Di(c) with { Pattern = pattern }));

   [RelayCommand]
   private void AllOrigine() => Cambia(RiempimentoLivelli.AllOrigine);

   #endregion
}
