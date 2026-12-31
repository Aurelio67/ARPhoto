using Avalonia.Media;
using CommunityToolkit.Mvvm.Input;
using ARPhoto.Enums;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using ARPhoto.ViewModels.Documenti;
using SkiaSharp;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>La parte delle Proprietà che si vede con Grana: i suoi tre valori e quale disegno hanno i punti. Valori pronti e file sono di <see cref="ParteRegolazioneViewModel"/>; contagocce non ne ha</summary>
public sealed partial class GranaRegolazioneViewModel : ParteRegolazioneViewModel
{
   private const double Meta = GranaImmagine.Massimo / 2.0;

   private readonly ProprietaRegolazioneViewModel _regolazione;

   public GranaRegolazioneViewModel(ProprietaRegolazioneViewModel regolazione, Func<DocumentoViewModel?> documento) : base(regolazione, documento, contagocce: [])
   {
      _regolazione = regolazione;
      Quantita = Campo("quantita", g => g.Quantita, (g, v) => g with { Quantita = v });
      Dimensione = Campo("dimensione", g => g.Dimensione, (g, v) => g with { Dimensione = v });
      Ruvidita = Campo("ruvidita", g => g.Ruvidita, (g, v) => g with { Ruvidita = v });
      Disegno = new(regolazione, Chiave + ".disegno", r => r is GranaImmagine g ? g.Seme : null, (r, v) => r is GranaImmagine g ? (g with { Seme = (int)v }).NeiLimiti() : r, _ => (1, GranaImmagine.SemeMassimo))
      {
         ConCursore = false, Largo = 66
      };
      Campi = [Quantita, Dimensione, Ruvidita, Disegno];

      CampoRegolazione Campo(string nome, Func<GranaImmagine, int> valore, Func<GranaImmagine, int, GranaImmagine> con) =>
         new(regolazione, Chiave + "." + nome, r => r is GranaImmagine g ? valore(g) : null, (r, v) => r is GranaImmagine g ? con(g, (int)v).NeiLimiti() : r, _ => (0, GranaImmagine.Massimo)) { Neutro = Meta };
   }

   public override string Chiave => "regolazione.grana";

   protected override RegolazioneLivello Neutri => GranaImmagine.Neutri;

   protected override IEnumerable<(string Chiave, RegolazioneLivello Valori)> Pronti => GranaImmagine.Predefiniti.Select(p => (p.Chiave, (RegolazioneLivello)p.Valori));

   //Il disegno è del livello, non dei valori: chi sceglie dei valori pronti, salvati o di un file tiene i suoi punti
   protected override bool Stessi(RegolazioneLivello uno, RegolazioneLivello altro) => uno is GranaImmagine a && altro is GranaImmagine b && a with { Seme = b.Seme } == b;

   protected override RegolazioneLivello DaPronto(RegolazioneLivello adesso, RegolazioneLivello pronto) => (GranaImmagine)pronto with { Seme = ((GranaImmagine)adesso).Seme };

   protected override RegolazioneLivello DaSalvato(RegolazioneLivello adesso, RegolazioneLivello salvato) => DaPronto(adesso, salvato);

   protected override bool Sua(RegolazioneLivello regolazione) => regolazione is GranaImmagine;

   public override string Estensione => FileGrana.Estensione;

   public override IReadOnlyList<string> Estensioni => [FileGrana.Estensione];

   public override RegolazioneLivello Leggi(string percorso) => FileGrana.Leggi(percorso);

   public override void Scrivi(string percorso, RegolazioneLivello valori) => FileGrana.Scrivi(percorso, (GranaImmagine)valori);

   /// <summary>Quanto si vede la grana</summary>
   public CampoRegolazione Quantita { get; }

   /// <summary>Quanto sono grandi i punti</summary>
   public CampoRegolazione Dimensione { get; }

   /// <summary>Quanto sono irregolari</summary>
   public CampoRegolazione Ruvidita { get; }

   /// <summary>Quale disegno hanno i punti</summary>
   public CampoRegolazione Disegno { get; }

   internal override IReadOnlyList<CampoRegolazione> Campi { get; }

   /// <summary>I punti vanno in altri posti; con più livelli ognuno ha un disegno suo</summary>
   [RelayCommand]
   private void AltroDisegno() => _regolazione.Esegui("layer.adjustment.grain.newPattern");

   internal void CambiaDisegno()
   {
      _regolazione.ConfermaInSospeso();
      _regolazione.Cambia(r => r is GranaImmagine g ? g.ConAltroDisegno() : r);
   }

   protected override RegolazioneLivello DalColore(RegolazioneLivello valori, PuntoToni punto, SKColor colore) => valori;

   protected override string Descrivi(PuntoToni punto) => string.Empty;

   protected override IBrush TintaDi(PuntoToni punto) => Brushes.Transparent;
}
