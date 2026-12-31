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
/// La parte delle Proprietà che si vede con Colore e vividezza: temperatura, tinta, vividezza e saturazione, e il contagocce del bianco, che trova le prime due da un punto che dovrebbe essere grigio.
/// Valori pronti e file sono di <see cref="ParteRegolazioneViewModel"/>
/// </summary>
public sealed class ColoreRegolazioneViewModel : ParteRegolazioneViewModel
{
   private static readonly IBrush _temperature = Striscia(Color.FromRgb(0x2F, 0x6F, 0xE4), Color.FromRgb(0xC8, 0xC8, 0xC4), Color.FromRgb(0xF2, 0xC2, 0x1A)),
      _tinte = Striscia(Color.FromRgb(0x2F, 0xA8, 0x4F), Color.FromRgb(0xC8, 0xC6, 0xC8), Color.FromRgb(0xD8, 0x3F, 0xC4));

   private readonly ProprietaRegolazioneViewModel _regolazione;

   public ColoreRegolazioneViewModel(ProprietaRegolazioneViewModel regolazione, Func<DocumentoViewModel?> documento) : base(regolazione, documento, [PuntoToni.Grigio])
   {
      _regolazione = regolazione;
      Temperatura = Campo("temperatura", c => c.Temperatura, (c, v) => c with { Temperatura = v }, _temperature);
      Tinta = Campo("tinta", c => c.Tinta, (c, v) => c with { Tinta = v }, _tinte);
      Vividezza = Campo("vividezza", c => c.Vividezza, (c, v) => c with { Vividezza = v });
      Saturazione = Campo("saturazione", c => c.Saturazione, (c, v) => c with { Saturazione = v });
      Campi = [Temperatura, Tinta, Vividezza, Saturazione];

      CampoRegolazione Campo(string nome, Func<ColoreVividezza, int> valore, Func<ColoreVividezza, int, ColoreVividezza> con, IBrush? striscia = null) =>
         new(regolazione, Chiave + "." + nome, r => r is ColoreVividezza c ? valore(c) : null, (r, v) => r is ColoreVividezza c ? con(c, (int)v).NeiLimiti() : r,
            _ => (-ColoreVividezza.Massimo, ColoreVividezza.Massimo)) { Striscia = striscia is null ? null : () => striscia };
   }

   private static IBrush Striscia(params Color[] colori) =>
      new ImmutableLinearGradientBrush([.. colori.Select((c, i) => new ImmutableGradientStop(i / (colori.Length - 1.0), c))], startPoint: RelativePoint.TopLeft, endPoint: new RelativePoint(1, 0, RelativeUnit.Relative));

   #region Regolazione

   public ColoreVividezza? Valori => Attuali as ColoreVividezza;

   public override string Chiave => "regolazione.colore";

   protected override RegolazioneLivello Neutri => ColoreVividezza.Neutri;

   protected override IEnumerable<(string Chiave, RegolazioneLivello Valori)> Pronti => ColoreVividezza.Predefiniti.Select(p => (p.Chiave, (RegolazioneLivello)p.Valori));

   //Dei valori pronti contano i quattro numeri: il modo di fare i conti resta quello scelto
   protected override bool StessiPronti(RegolazioneLivello pronto, RegolazioneLivello altro) => pronto is ColoreVividezza a && altro is ColoreVividezza b && a with { ModoPrecedente = b.ModoPrecedente } == b;

   protected override RegolazioneLivello DaPronto(RegolazioneLivello adesso, RegolazioneLivello pronto) => (ColoreVividezza)pronto with { ModoPrecedente = ((ColoreVividezza)adesso).ModoPrecedente };

   protected override bool Sua(RegolazioneLivello regolazione) => regolazione is ColoreVividezza;

   public override string Estensione => FileColore.Estensione;

   public override IReadOnlyList<string> Estensioni => [FileColore.Estensione];

   public override RegolazioneLivello Leggi(string percorso) => FileColore.Leggi(percorso);

   public override void Scrivi(string percorso, RegolazioneLivello valori) => FileColore.Scrivi(percorso, (ColoreVividezza)valori);

   /// <summary>Dal freddo, sotto zero, al caldo</summary>
   public CampoRegolazione Temperatura { get; }

   /// <summary>Dal verde, sotto zero, al magenta</summary>
   public CampoRegolazione Tinta { get; }

   /// <summary>Quanto si accendono i colori spenti</summary>
   public CampoRegolazione Vividezza { get; }

   /// <summary>Quanto si accendono tutti i colori allo stesso modo</summary>
   public CampoRegolazione Saturazione { get; }

   internal override IReadOnlyList<CampoRegolazione> Campi { get; }

   /// <summary>Vividezza e saturazione con i conti di una volta. Con livelli diversi, com'è il più alto</summary>
   public bool ModoPrecedente
   {
      get => Valori?.ModoPrecedente == true;
      set
      {
         //Cambiando livello la casella rimanda il valore che mostra: non è una scelta
         if (Puo && value != ModoPrecedente)
         {
            _regolazione.ModoPrecedente = value;
         }
      }
   }

   #endregion

   #region Contagocce

   /// <summary>Il contagocce del bianco</summary>
   public VoceContagocce Bianco => Contagocce[0];

   public override void UsaContagocce(PuntoToni punto)
   {
      if (punto == PuntoToni.Grigio)
      {
         base.UsaContagocce(punto);
      }
      else
      {
         _regolazione.Avvisa(Lingua.Istanza.T("regolazione.colore.contagocce.solo", "Colore e vividezza ha un contagocce solo: quello del bilanciamento del bianco"));
      }
   }

   protected override RegolazioneLivello DalColore(RegolazioneLivello valori, PuntoToni punto, SKColor colore) => ((ColoreVividezza)valori).ConBianco(colore) ?? valori;

   protected override string? Rifiuta(PuntoToni punto, SKColor colore) => Valori is ColoreVividezza valori && valori.ConBianco(colore) is null
      ? Lingua.Istanza.T("regolazione.colore.contagocce.niente", "Questo punto è nero: non dice di che colore è la luce. Scegline uno grigio o bianco, non bruciato") : null;

   protected override string Descrivi(PuntoToni punto) => Lingua.Istanza.T("regolazione.colore.contagocce.descrizione", "Bilanciamento del bianco: clicca un punto che dovrebbe essere grigio o bianco, e temperatura e tinta si mettono da sole");

   protected override IBrush TintaDi(PuntoToni punto) => Brushes.Gray;

   #endregion
}
