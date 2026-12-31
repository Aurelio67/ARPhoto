using Avalonia.Media;
using ARPhoto.Enums;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using ARPhoto.ViewModels.Documenti;
using SkiaSharp;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>La parte delle Proprietà che si vede con Chiarezza e rimozione foschia: i suoi due valori. Valori pronti e file sono di <see cref="ParteRegolazioneViewModel"/>; contagocce non ne ha</summary>
public sealed class ChiarezzaRegolazioneViewModel : ParteRegolazioneViewModel
{
   public ChiarezzaRegolazioneViewModel(ProprietaRegolazioneViewModel regolazione, Func<DocumentoViewModel?> documento) : base(regolazione, documento, contagocce: [])
   {
      Chiarezza = Campo("quanta", c => c.Chiarezza, (c, v) => c with { Chiarezza = v });
      Foschia = Campo("foschia", c => c.Foschia, (c, v) => c with { Foschia = v });
      Campi = [Chiarezza, Foschia];

      CampoRegolazione Campo(string nome, Func<ChiarezzaFoschia, int> valore, Func<ChiarezzaFoschia, int, ChiarezzaFoschia> con) =>
         new(regolazione, Chiave + "." + nome, r => r is ChiarezzaFoschia c ? valore(c) : null, (r, v) => r is ChiarezzaFoschia c ? con(c, (int)v).NeiLimiti() : r, _ => (-ChiarezzaFoschia.Massimo, ChiarezzaFoschia.Massimo));
   }

   public override string Chiave => "regolazione.chiarezza";

   protected override RegolazioneLivello Neutri => ChiarezzaFoschia.Neutri;

   protected override IEnumerable<(string Chiave, RegolazioneLivello Valori)> Pronti => ChiarezzaFoschia.Predefiniti.Select(p => (p.Chiave, (RegolazioneLivello)p.Valori));

   protected override bool Sua(RegolazioneLivello regolazione) => regolazione is ChiarezzaFoschia;

   public override string Estensione => FileChiarezza.Estensione;

   public override IReadOnlyList<string> Estensioni => [FileChiarezza.Estensione];

   public override RegolazioneLivello Leggi(string percorso) => FileChiarezza.Leggi(percorso);

   public override void Scrivi(string percorso, RegolazioneLivello valori) => FileChiarezza.Scrivi(percorso, (ChiarezzaFoschia)valori);

   /// <summary>Quanto contrasto fra ogni punto e quelli intorno</summary>
   public CampoRegolazione Chiarezza { get; }

   /// <summary>Quanta foschia si toglie o, sotto zero, si aggiunge</summary>
   public CampoRegolazione Foschia { get; }

   internal override IReadOnlyList<CampoRegolazione> Campi { get; }

   protected override RegolazioneLivello DalColore(RegolazioneLivello valori, PuntoToni punto, SKColor colore) => valori;

   protected override string Descrivi(PuntoToni punto) => string.Empty;

   protected override IBrush TintaDi(PuntoToni punto) => Brushes.Transparent;
}
