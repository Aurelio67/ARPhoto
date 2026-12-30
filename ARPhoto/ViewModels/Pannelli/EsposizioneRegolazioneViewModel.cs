using Avalonia.Media;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using ARPhoto.ViewModels.Documenti;
using SkiaSharp;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>La parte delle Proprietà che si vede con un'esposizione: i suoi tre valori, oltre ai valori pronti e ai contagocce (<see cref="ParteRegolazioneViewModel"/>)</summary>
public sealed class EsposizioneRegolazioneViewModel : ParteRegolazioneViewModel
{
   //Vicino allo zero il cursore va piano: gli stop che si usano sono pochi, e i limiti molto lontani
   private const double Piano = 2;

   public EsposizioneRegolazioneViewModel(ProprietaRegolazioneViewModel regolazione, Func<DocumentoViewModel?> documento) : base(regolazione, documento)
   {
      Esposizione = Campo("esposizione", e => e.Esposizione, (e, v) => e with { Esposizione = v }, -EsposizioneLuce.EsposizioneMassima, EsposizioneLuce.EsposizioneMassima, EsposizioneLuce.DecimaliEsposizione);
      Spostamento = Campo("spostamento", e => e.Spostamento, (e, v) => e with { Spostamento = v }, -EsposizioneLuce.SpostamentoMassimo, EsposizioneLuce.SpostamentoMassimo, EsposizioneLuce.DecimaliSpostamento);
      Gamma = Campo("gamma", e => e.Gamma, (e, v) => e with { Gamma = v }, ToniCanale.GammaMinima, ToniCanale.GammaMassima, 2, 1);
      Campi = [Esposizione, Spostamento, Gamma];

      CampoRegolazione Campo(string chiave, Func<EsposizioneLuce, double> valore, Func<EsposizioneLuce, double, EsposizioneLuce> con, double minimo, double massimo, int decimali, double neutro = 0) =>
         new(regolazione, Chiave + "." + chiave, r => r is EsposizioneLuce e ? valore(e) : null, (r, v) => r is EsposizioneLuce e ? con(e, v).NeiLimiti() : r, _ => (minimo, massimo))
         {
            Decimali = decimali, Neutro = neutro, Curva = Piano, Largo = 62
         };
   }

   public CampoRegolazione Esposizione { get; }

   public CampoRegolazione Spostamento { get; }

   public CampoRegolazione Gamma { get; }

   internal override IReadOnlyList<CampoRegolazione> Campi { get; }

   public override string Chiave => "regolazione.esposizione";

   protected override RegolazioneLivello Neutri => EsposizioneLuce.Neutre;

   protected override IEnumerable<(string Chiave, RegolazioneLivello Valori)> Pronti => EsposizioneLuce.Predefiniti.Select(p => (p.Chiave, (RegolazioneLivello)p.Valori));

   protected override bool Sua(RegolazioneLivello regolazione) => regolazione is EsposizioneLuce;

   public override string Estensione => FileEsposizione.Estensione;

   public override IReadOnlyList<string> Estensioni => [FileEsposizione.Estensione];

   public override RegolazioneLivello Leggi(string percorso) => FileEsposizione.Leggi(percorso);

   public override void Scrivi(string percorso, RegolazioneLivello valori) => FileEsposizione.Scrivi(percorso, (EsposizioneLuce)valori);

   protected override RegolazioneLivello DalColore(RegolazioneLivello valori, PuntoToni punto, SKColor colore) => ((EsposizioneLuce)valori).DalColore(punto, colore) ?? valori;

   protected override string? Rifiuta(PuntoToni punto, SKColor colore) => Attuali is EsposizioneLuce valori && valori.DalColore(punto, colore) is null
      ? Lingua.Istanza.T("regolazione.esposizione.contagocce.niente", "Con questo punto l'esposizione non basta: è nero, o lo spostamento è già troppo alto") : null;

   protected override string Descrivi(PuntoToni punto) => punto switch
   {
      PuntoToni.Nero => Lingua.Istanza.T("regolazione.esposizione.contagocce.nero", "Contagocce del nero: cambia lo spostamento finché il punto che clicchi sull'immagine diventa nero"),
      PuntoToni.Bianco => Lingua.Istanza.T("regolazione.esposizione.contagocce.bianco", "Contagocce del bianco: cambia l'esposizione finché il punto che clicchi sull'immagine è il più chiaro possibile, senza perdere il suo colore"),
      _ => Lingua.Istanza.T("regolazione.esposizione.contagocce.grigio", "Contagocce del grigio: cambia l'esposizione finché il punto che clicchi sull'immagine è luminoso come un grigio medio (18%)")
   };

   protected override IBrush TintaDi(PuntoToni punto) => punto switch
   {
      PuntoToni.Nero => Brushes.Black,
      PuntoToni.Bianco => Brushes.White,
      _ => Brushes.Gray
   };
}
