using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using ARPhoto.ViewModels.Documenti;
using SkiaSharp;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// La parte delle Proprietà che si vede con Bilanciamento colore: la fascia di toni che si regola, i suoi tre valori e se la luminosità resta. I valori pronti, i file e i contagocce, che tolgono
/// la dominante da un punto, sono di <see cref="ParteRegolazioneViewModel"/>
/// </summary>
public sealed class BilanciamentoRegolazioneViewModel : ParteRegolazioneViewModel
{
   private readonly ProprietaRegolazioneViewModel _regolazione;

   public BilanciamentoRegolazioneViewModel(ProprietaRegolazioneViewModel regolazione, Func<DocumentoViewModel?> documento) : base(regolazione, documento)
   {
      _regolazione = regolazione;
      Rosso = Campo("rosso", v => v.Rosso, (v, n) => v with { Rosso = n }, Colors.Cyan, Colors.Red);
      Verde = Campo("verde", v => v.Verde, (v, n) => v with { Verde = n }, Colors.Magenta, Colors.Lime);
      Blu = Campo("blu", v => v.Blu, (v, n) => v with { Blu = n }, Colors.Yellow, Colors.Blue);
      Campi = [Rosso, Verde, Blu];
      Fasce = [.. Enum.GetValues<FasciaToni>().Select(f => new VoceFasciaToni(f, ScegliFascia, Nome, Descrivi))];

      CampoRegolazione Campo(string chiave, Func<SpostamentoColori, int> valore, Func<SpostamentoColori, int, SpostamentoColori> con, Color da, Color a)
      {
         IBrush striscia = new ImmutableLinearGradientBrush([new(0, da), new(0.5, Colors.Gray), new(1, a)], startPoint: RelativePoint.TopLeft, endPoint: new RelativePoint(1, 0, RelativeUnit.Relative));
         return new(regolazione, Chiave + "." + chiave, r => r is BilanciamentoColore b ? valore(b.Di(Fascia)) : null,
            (r, v) => r is BilanciamentoColore b ? b.Con(Fascia, con(b.Di(Fascia), (int)v)) : r, _ => (-SpostamentoColori.Massimo, SpostamentoColori.Massimo)) { Striscia = () => striscia };
      }
   }

   #region Regolazione

   public BilanciamentoColore? Valori => Attuali as BilanciamentoColore;

   public override string Chiave => "regolazione.bilanciamento";

   protected override RegolazioneLivello Neutri => BilanciamentoColore.Neutri;

   protected override IEnumerable<(string Chiave, RegolazioneLivello Valori)> Pronti => BilanciamentoColore.Predefiniti.Select(p => (p.Chiave, (RegolazioneLivello)p.Valori));

   protected override bool Sua(RegolazioneLivello regolazione) => regolazione is BilanciamentoColore;

   public override string Estensione => FileBilanciamento.Estensione;

   public override IReadOnlyList<string> Estensioni => [FileBilanciamento.Estensione];

   public override RegolazioneLivello Leggi(string percorso) => FileBilanciamento.Leggi(percorso);

   public override void Scrivi(string percorso, RegolazioneLivello valori) => FileBilanciamento.Scrivi(percorso, (BilanciamentoColore)valori);

   /// <summary>Dal ciano al rosso</summary>
   public CampoRegolazione Rosso { get; }

   /// <summary>Dal magenta al verde</summary>
   public CampoRegolazione Verde { get; }

   /// <summary>Dal giallo al blu</summary>
   public CampoRegolazione Blu { get; }

   internal override IReadOnlyList<CampoRegolazione> Campi { get; }

   /// <summary>Cambiando i colori la luce resta la stessa. Con livelli diversi, com'è il più alto</summary>
   public bool MantieniLuminosita
   {
      get => Valori?.MantieniLuminosita == true;
      set
      {
         //Cambiando livello la casella rimanda il valore che mostra: non è una scelta
         if (Puo && value != MantieniLuminosita)
         {
            _regolazione.ConfermaInSospeso();
            _regolazione.Cambia(r => r is BilanciamentoColore b ? b with { MantieniLuminosita = value } : r);
         }
      }
   }

   #endregion

   #region Fasce

   /// <summary>Quali toni si regolano</summary>
   public FasciaToni Fascia { get; private set; } = FasciaToni.Mezzitoni;

   public IReadOnlyList<VoceFasciaToni> Fasce { get; }

   public bool FasciaModificata => Puo && Valori?.Di(Fascia).Neutro == false;

   /// <summary>Passa a un'altra fascia: quello che si stava scrivendo vale per quella di prima</summary>
   public void ScegliFascia(FasciaToni fascia)
   {
      if (fascia != Fascia)
      {
         _regolazione.ConfermaInSospeso();
         Fascia = fascia;
         _regolazione.AltroValore();
         _regolazione.Aggiorna();
      }
   }

   /// <summary>La fascia che si vede torna a zero; le altre restano</summary>
   public void RipristinaFascia()
   {
      if (FasciaModificata)
      {
         _regolazione.ConfermaInSospeso();
         _regolazione.Cambia(r => r is BilanciamentoColore b ? b.Con(Fascia, default) : r);
      }
   }

   public static string Nome(FasciaToni fascia) => fascia switch
   {
      FasciaToni.Ombre => Lingua.Istanza.T("regolazione.bilanciamento.fascia.ombre", "Ombre"),
      FasciaToni.Luci => Lingua.Istanza.T("regolazione.bilanciamento.fascia.luci", "Luci"),
      _ => Lingua.Istanza.T("regolazione.bilanciamento.fascia.mezzitoni", "Mezzi toni")
   };

   private static string Descrivi(FasciaToni fascia) => Lingua.Istanza.F("regolazione.bilanciamento.fascia.suggerimento", Nome(fascia), "Alt+" + (3 + (int)fascia));

   protected override void AltriLivelli() => Fascia = FasciaToni.Mezzitoni;

   protected override void AggiornaParte()
   {
      foreach (VoceFasciaToni voce in Fasce)
      {
         voce.Acceso = Ha && voce.Fascia == Fascia;
         voce.Modificato = Valori?.Di(voce.Fascia).Neutro == false;
      }
   }

   internal override void AggiornaTesti()
   {
      base.AggiornaTesti();
      foreach (VoceFasciaToni voce in Fasce)
      {
         voce.AggiornaTesti();
      }
   }

   #endregion

   #region Contagocce

   /// <summary>Il contagocce cambia una fascia: si vede lei</summary>
   public override void UsaContagocce(PuntoToni punto)
   {
      if (Puo && ContagocceAcceso != punto)
      {
         ScegliFascia(BilanciamentoColore.Fascia(punto));
      }

      base.UsaContagocce(punto);
   }

   protected override RegolazioneLivello DalColore(RegolazioneLivello valori, PuntoToni punto, SKColor colore) => ((BilanciamentoColore)valori).SenzaDominante(BilanciamentoColore.Fascia(punto), colore) ?? valori;

   protected override string? Rifiuta(PuntoToni punto, SKColor colore) => Valori is BilanciamentoColore valori && valori.SenzaDominante(BilanciamentoColore.Fascia(punto), colore) is null
      ? Lingua.Istanza.F("regolazione.bilanciamento.contagocce.niente", Nome(BilanciamentoColore.Fascia(punto))) : null;

   protected override string Descrivi(PuntoToni punto) => Lingua.Istanza.F("regolazione.bilanciamento.contagocce.descrizione", Nome(BilanciamentoColore.Fascia(punto)));

   protected override IBrush TintaDi(PuntoToni punto) => punto switch
   {
      PuntoToni.Nero => Brushes.Black,
      PuntoToni.Bianco => Brushes.White,
      _ => Brushes.Gray
   };

   #endregion
}
