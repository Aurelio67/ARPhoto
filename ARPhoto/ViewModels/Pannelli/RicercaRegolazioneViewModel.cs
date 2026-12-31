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
/// La parte delle Proprietà che si vede con Ricerca colore: la tabella, che si sceglie dall'elenco, da un file o passando alla prossima, il dithering e in che ordine sono scritti i colori di un file cube.
/// L'elenco delle tabelle pronte e salvate e i loro file sono di <see cref="ParteRegolazioneViewModel"/>
/// </summary>
public sealed partial class RicercaRegolazioneViewModel(ProprietaRegolazioneViewModel regolazione, Func<DocumentoViewModel?> documento) : ParteRegolazioneViewModel(regolazione, documento, [])
{
   private readonly ProprietaRegolazioneViewModel _regolazione = regolazione;

   #region Regolazione

   public RicercaColore? Valori => Attuali as RicercaColore;

   public override string Chiave => "regolazione.ricerca";

   protected override RegolazioneLivello Neutri => RicercaColore.Neutri;

   protected override IEnumerable<(string Chiave, RegolazioneLivello Valori)> Pronti => TabelleIncluse.Tutte.Select(t => (t.Nome, (RegolazioneLivello)RicercaColore.Neutri.Con(t)));

   protected override string NomePredefinito => Lingua.Istanza.T("regolazione.ricerca.nessunaTabella", "Nessuna tabella");

   //Una tabella appena caricata ha il nome del suo file
   protected override string NomePersonale => Valori?.Tabella is TabellaColori tabella ? NomeDi(tabella) : NomePredefinito;

   internal override string NomeProposto => Valori?.Tabella is TabellaColori tabella ? NomeDi(tabella) : base.NomeProposto;

   //Il dithering è a parte: una tabella è la stessa con e senza
   protected override bool Stessi(RegolazioneLivello uno, RegolazioneLivello altro) => uno is RicercaColore a && altro is RicercaColore b && a with { Dithering = b.Dithering } == b;

   protected override RegolazioneLivello DaPronto(RegolazioneLivello adesso, RegolazioneLivello pronto) => ((RicercaColore)adesso).Con(((RicercaColore)pronto).Tabella);

   protected override bool Sua(RegolazioneLivello regolazione) => regolazione is RicercaColore;

   public override string Estensione => FileTabelle.Estensione;

   public override IReadOnlyList<string> Estensioni => [FileTabelle.Estensione];

   public override IReadOnlyList<(string Testo, IReadOnlyList<string> Estensioni)> TipiDaLeggere =>
   [
      (Lingua.Istanza.T("regolazione.ricerca.file.tutti", "Tabelle e profili colore"), [.. FileTabelle.Tabelle, .. FileTabelle.Profili]),
      (Lingua.Istanza.T("regolazione.ricerca.file", "Tabelle di ricerca colore"), FileTabelle.Tabelle),
      (Lingua.Istanza.T("regolazione.ricerca.file.profili", "Profili astratti e device link"), FileTabelle.Profili)
   ];

   public override RegolazioneLivello Leggi(string percorso) => new RicercaColore(FileTabelle.Leggi(percorso), Valori?.Dithering ?? true);

   public override void Scrivi(string percorso, RegolazioneLivello valori) => FileTabelle.Scrivi(percorso, (RicercaColore)valori);

   internal override IReadOnlyList<CampoRegolazione> Campi => [];

   /// <summary>Il nome di una tabella: di quelle incluse, quello nella lingua di adesso</summary>
   public static string NomeDi(TabellaColori tabella) => Equals(TabelleIncluse.Trova(tabella.Nome), tabella) ? Lingua.Istanza.T("regolazione.ricerca.pronti." + tabella.Nome) : tabella.Nome;

   //Che cosa diventano cinque colori di una fotografia, dalle ombre alle luci: ombra, cielo, foglie, pelle e nuvole
   protected override IBrush? CampioneDi(RegolazioneLivello valori)
   {
      SKColor[] colori = [new(26, 26, 38), new(56, 98, 158), new(92, 138, 74), new(216, 152, 118), new(244, 242, 232)];
      return valori is not RicercaColore { Tabella: not null } r ? null
         : new ImmutableLinearGradientBrush([.. colori.Select((c, i) => new ImmutableGradientStop(i / (colori.Length - 1.0), Cambiato(r, c)))], startPoint: RelativePoint.TopLeft, endPoint: RelativePoint.BottomRight);

      static Color Cambiato(RicercaColore r, SKColor c)
      {
         (double rosso, double verde, double blu) = r.Cambiato(c.Red / 255.0, c.Green / 255.0, c.Blue / 255.0);
         return Color.FromRgb(Tondo(rosso), Tondo(verde), Tondo(blu));
      }

      static byte Tondo(double v) => (byte)Math.Round(v * 255);
   }

   #endregion

   #region Tabella

   /// <summary>Che tipo di tabella è, da che file viene e quanto è grande</summary>
   public string Descrizione => Valori is not RicercaColore valori ? string.Empty : valori.Tabella is not TabellaColori tabella
      ? Lingua.Istanza.T("regolazione.ricerca.descrizione.niente", "I colori restano come sono: scegli una tabella")
      : tabella.Formato switch
      {
         FormatoTabella.Astratto => Lingua.Istanza.T("regolazione.ricerca.descrizione.astratto", "Profilo astratto"),
         FormatoTabella.DeviceLink => Lingua.Istanza.T("regolazione.ricerca.descrizione.deviceLink", "Profilo device link"),
         _ => tabella.Contenuto is { Lato: 0 } curve ? Lingua.Istanza.F("regolazione.ricerca.descrizione.curve", NomeFormato(tabella.Formato), curve.Punti)
            : Lingua.Istanza.F("regolazione.ricerca.descrizione.tabella", NomeFormato(tabella.Formato), tabella.Contenuto.Lato)
      };

   private static string NomeFormato(FormatoTabella formato) => formato switch
   {
      FormatoTabella.Tridielle => "3DL",
      FormatoTabella.Csp => "CSP",
      FormatoTabella.Look => "LOOK",
      FormatoTabella.Curve => "1DLS",
      FormatoTabella.Testo => "3DLS",
      _ => "CUBE"
   };

   /// <summary>Sceglie il file di una tabella o di un profilo</summary>
   [RelayCommand]
   public void Carica() => _regolazione.Esegui("layer.adjustment.preset.load");

   [RelayCommand]
   public void Prima() => Scorri(-1);

   [RelayCommand]
   public void Dopo() => Scorri(1);

   /// <summary>La tabella prima o dopo di quella di adesso, nell'ordine dell'elenco: per provarle una dopo l'altra. Dopo l'ultima si torna a nessuna</summary>
   public void Scorri(int passo)
   {
      if (!Puo || Valori is not RicercaColore adesso)
      {
         return;
      }

      RicercaColore[] tutte = [RicercaColore.Neutri, .. Pronti.Select(p => (RicercaColore)p.Valori), .. Salvati().Select(p => p.Valori).OfType<RicercaColore>()];
      int qui = Array.FindIndex(tutte, t => Stessi(t, adesso));
      //Una appena caricata non è nell'elenco: si comincia da uno dei due capi
      int nuova = qui < 0 ? passo > 0 ? 1 : tutte.Length - 1 : (qui + passo + tutte.Length) % tutte.Length;
      _regolazione.Cambia(r => r is RicercaColore c ? tutte[nuova] with { Dithering = c.Dithering } : r, this);
      _regolazione.Avvisa(Predefinito);
   }

   /// <summary>L'arrotondamento cambia da un punto all'altro. Con livelli diversi, com'è il più alto</summary>
   public bool Dithering
   {
      get => Valori?.Dithering == true;
      set => Metti(value, Dithering, r => r with { Dithering = value });
   }

   #endregion

   #region Ordine

   /// <summary>L'ordine si può scegliere: solo in un file cube</summary>
   public bool PuoOrdine => Puo && Valori?.Tabella?.ConOrdine == true;

   public string SuggerimentoDati => PuoOrdine
      ? Lingua.Istanza.T("regolazione.ricerca.dati.suggerimento", "In che ordine sono scritti i tre numeri di ogni colore\nSe con la tabella il rosso e il blu si scambiano, prova l'altro")
      : Lingua.Istanza.T("regolazione.ricerca.ordine.spento", "Si sceglie solo con le tabelle CUBE a tre dimensioni: negli altri file l'ordine è uno solo");

   public string SuggerimentoTabella => PuoOrdine
      ? Lingua.Istanza.T("regolazione.ricerca.tabella.suggerimento", "In che ordine sono scritti i colori della griglia: BGR = cambia per primo il rosso, come in quasi tutti i file; RGB = il blu\nSe i colori sono del tutto sbagliati, prova l'altro")
      : SuggerimentoDati;

   public bool DatiRgb
   {
      get => Valori?.DatiBgr == false;
      set => DatiBgr = !value;
   }

   /// <summary>I colori sono scritti con il blu per primo</summary>
   public bool DatiBgr
   {
      get => Valori?.DatiBgr == true;
      set => Metti(value, DatiBgr, r => r.Tabella?.ConOrdine == true ? r with { DatiBgr = value } : r);
   }

   /// <summary>Nella griglia cambia per primo il blu</summary>
   public bool TabellaRgb
   {
      get => Valori?.TabellaRgb == true;
      set => Metti(value, TabellaRgb, r => r.Tabella?.ConOrdine == true ? r with { TabellaRgb = value } : r);
   }

   public bool TabellaBgr
   {
      get => Valori?.TabellaRgb == false;
      set => TabellaRgb = !value;
   }

   //Cambiando livello un controllo rimanda il valore che mostra: non è una scelta
   private void Metti(bool nuovo, bool adesso, Func<RicercaColore, RicercaColore> come)
   {
      if (Puo && nuovo != adesso)
      {
         _regolazione.Cambia(r => r is RicercaColore c ? come(c) : r);
      }
   }

   #endregion

   #region Contagocce

   //Una tabella non si ricava da un punto dell'immagine: di contagocce non ce ne sono
   protected override RegolazioneLivello DalColore(RegolazioneLivello valori, PuntoToni punto, SKColor colore) => valori;

   protected override string Descrivi(PuntoToni punto) => string.Empty;

   protected override IBrush TintaDi(PuntoToni punto) => Brushes.Gray;

   public override void UsaContagocce(PuntoToni punto) => _regolazione.Avvisa(Lingua.Istanza.T("regolazione.ricerca.contagocce.nessuno", "Ricerca colore non ha contagocce: i colori li dice la tabella"));

   #endregion

   /// <summary>Le voci di Ricerca colore nel menu ☰</summary>
   public IReadOnlyList<VoceMenu> VociMenu(Func<string, bool, VoceMenu> voce)
   {
      VoceMenu dithering = voce("layer.adjustment.lookup.dither", Puo), dati = voce("layer.adjustment.lookup.dataOrder", PuoOrdine), tabella = voce("layer.adjustment.lookup.tableOrder", PuoOrdine);
      dithering.Spuntata = Dithering;
      dati.Spuntata = DatiBgr;
      tabella.Spuntata = TabellaRgb;
      return [voce("layer.adjustment.lookup.previous", Puo), voce("layer.adjustment.lookup.next", Puo), dithering, dati, tabella, VoceMenu.Separatore];
   }
}
