using ARPhoto.Enums;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using ARPhoto.ViewModels.Documenti;
using SkiaSharp;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>La parte delle Proprietà che si vede con i livelli tonali: oltre a quello che hanno anche le curve (<see cref="CanaliRegolazioneViewModel"/>), i valori del nero, dei mezzi toni e del bianco</summary>
public sealed class ToniRegolazioneViewModel : CanaliRegolazioneViewModel
{
   private readonly ProprietaRegolazioneViewModel _regolazione;

   public ToniRegolazioneViewModel(ProprietaRegolazioneViewModel regolazione, Func<DocumentoViewModel?> documento) : base(regolazione, documento)
   {
      _regolazione = regolazione;
      Nero = Campo("nero", t => t.Nero, (t, v) => t with { Nero = Math.Min((int)v, t.Bianco - ToniCanale.Distanza) }, t => (0, t.Bianco - ToniCanale.Distanza), taglia: PuntoToni.Nero);
      Gamma = Campo("gamma", t => t.Gamma, (t, v) => t with { Gamma = v }, _ => (ToniCanale.GammaMinima, ToniCanale.GammaMassima), 1, decimali: 2);
      Bianco = Campo("bianco", t => t.Bianco, (t, v) => t with { Bianco = Math.Max((int)v, t.Nero + ToniCanale.Distanza) }, t => (t.Nero + ToniCanale.Distanza, ToniCanale.Massimo), ToniCanale.Massimo, taglia: PuntoToni.Bianco);
      UscitaNero = Campo("uscitaNero", t => t.UscitaNero, (t, v) => t with { UscitaNero = (int)v }, _ => (0, ToniCanale.Massimo));
      UscitaBianco = Campo("uscitaBianco", t => t.UscitaBianco, (t, v) => t with { UscitaBianco = (int)v }, _ => (0, ToniCanale.Massimo), ToniCanale.Massimo);
      Campi = [Nero, Gamma, Bianco, UscitaNero, UscitaBianco];
   }

   public CampoRegolazione Nero { get; }

   public CampoRegolazione Gamma { get; }

   public CampoRegolazione Bianco { get; }

   public CampoRegolazione UscitaNero { get; }

   public CampoRegolazione UscitaBianco { get; }

   internal override IReadOnlyList<CampoRegolazione> Campi { get; }

   public override string Chiave => "regolazione.livelli";

   protected override RegolazioneLivello Neutri => LivelliTonali.Neutri;

   protected override IEnumerable<(string Chiave, RegolazioneLivello Valori)> Pronti => LivelliTonali.Predefiniti.Select(p => (p.Chiave, (RegolazioneLivello)p.Valori));

   protected override bool Sua(RegolazioneLivello regolazione) => regolazione is LivelliTonali;

   protected override bool Modificato(RegolazioneLivello valori, CanaleToni canale) => ((LivelliTonali)valori).Di(canale) != ToniCanale.Neutro;

   protected override IReadOnlyList<byte[]> Tabelle(RegolazioneLivello valori) => [.. ((LivelliTonali)valori).Canali.Skip(1).Select(c => c.Tabella())];

   protected override RegolazioneLivello DalColore(RegolazioneLivello valori, PuntoToni punto, SKColor colore, OpzioniToni opzioni) => ToniAutomatici.DalColore((LivelliTonali)valori, punto, colore, opzioni);

   protected override RegolazioneLivello SenzaCanale(RegolazioneLivello valori, CanaleToni canale) => ((LivelliTonali)valori).Con(canale, _ => ToniCanale.Neutro);

   public override string Estensione => FileToni.Estensione;

   public override IReadOnlyList<string> Estensioni => [FileToni.Estensione];

   public override RegolazioneLivello Leggi(string percorso) => FileToni.Leggi(percorso);

   public override void Scrivi(string percorso, RegolazioneLivello valori) => FileToni.Scrivi(percorso, (LivelliTonali)valori);

   private CampoRegolazione Campo(string chiave, Func<ToniCanale, double> valore, Func<ToniCanale, double, ToniCanale> con, Func<ToniCanale, (double, double)> limiti, double neutro = 0,
      int decimali = 0, PuntoToni? taglia = null) =>
      new(_regolazione, Chiave + "." + chiave, r => r is LivelliTonali l ? valore(l.Di(Canale)) : null, (r, v) => r is LivelliTonali l ? l.Con(Canale, t => con(t, v)) : r,
         r => limiti(((LivelliTonali)r).Di(Canale)))
      {
         ConCursore = false, Decimali = decimali, Neutro = neutro,
         InProva = taglia is PuntoToni punto ? r => Taglio && r is LivelliTonali l ? l with { Taglio = (Canale, punto) } : r : null
      };
}
