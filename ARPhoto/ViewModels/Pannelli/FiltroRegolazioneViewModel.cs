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
/// La parte delle Proprietà che si vede con un filtro fotografico: il colore del filtro, la densità e se la luminosità resta. L'elenco dei filtri pronti, i file e il contagocce, che trova il filtro
/// che toglie la dominante da un punto, sono di <see cref="ParteRegolazioneViewModel"/>
/// </summary>
public sealed partial class FiltroRegolazioneViewModel : ParteRegolazioneViewModel
{
   private readonly ProprietaRegolazioneViewModel _regolazione;

   public FiltroRegolazioneViewModel(ProprietaRegolazioneViewModel regolazione, Func<DocumentoViewModel?> documento) : base(regolazione, documento, [PuntoToni.Grigio])
   {
      _regolazione = regolazione;
      Densita = new(regolazione, Chiave + ".densita", r => (r as FiltroFotografico)?.Densita, (r, v) => r is FiltroFotografico f ? f with { Densita = (int)v } : r, _ => (0, FiltroFotografico.Pieno))
      {
         //A metà del cursore il valore di partenza: nella prima metà ci sono le densità che si usano di più
         Unita = "%", Neutro = FiltroFotografico.DensitaIniziale, Striscia = StrisciaDensita
      };
      Campi = [Densita];
   }

   /// <summary>Chiede un colore, partendo da uno e con quel titolo; a ogni prova lo dice</summary>
   public Func<Color, string, Action<Color>, Task<Color?>>? ChiediColore { get; set; }

   #region Regolazione

   public FiltroFotografico? Valori => Attuali as FiltroFotografico;

   public override string Chiave => "regolazione.filtro";

   protected override RegolazioneLivello Neutri => FiltroFotografico.Neutri;

   protected override IEnumerable<(string Chiave, RegolazioneLivello Valori)> Pronti => FiltroFotografico.Predefiniti.Select(p => (p.Chiave, (RegolazioneLivello)p.Valori));

   //I valori di partenza sono il primo dei filtri pronti
   protected override bool ConPredefinito => false;

   //Un filtro pronto è solo un colore: densità e luminosità restano quelle che ci sono
   protected override bool StessiPronti(RegolazioneLivello pronto, RegolazioneLivello altro) => pronto is FiltroFotografico a && altro is FiltroFotografico b && a.StessoColore(b);

   protected override RegolazioneLivello DaPronto(RegolazioneLivello adesso, RegolazioneLivello pronto) => ((FiltroFotografico)adesso).ConColoreDi((FiltroFotografico)pronto);

   /// <summary>Il nome del filtro pronto con quel colore o, se è un altro, il colore in cifre</summary>
   public static string Nome(FiltroFotografico filtro) => FiltroFotografico.Predefiniti.FirstOrDefault(p => p.Valori.StessoColore(filtro)) is { Chiave: string chiave }
      ? Lingua.Istanza.T("regolazione.filtro.pronti." + chiave) : Lingua.Istanza.F("regolazione.filtro.valori.colore", $"#{filtro.Colore.Red:X2}{filtro.Colore.Green:X2}{filtro.Colore.Blue:X2}");

   protected override IBrush? CampioneDi(RegolazioneLivello valori) => valori is FiltroFotografico f ? new ImmutableSolidColorBrush(AColore(f.Colore)) : null;

   protected override bool Sua(RegolazioneLivello regolazione) => regolazione is FiltroFotografico;

   public override string Estensione => FileFiltro.Estensione;

   public override IReadOnlyList<string> Estensioni => [FileFiltro.Estensione];

   public override RegolazioneLivello Leggi(string percorso) => FileFiltro.Leggi(percorso);

   public override void Scrivi(string percorso, RegolazioneLivello valori) => FileFiltro.Scrivi(percorso, (FiltroFotografico)valori);

   /// <summary>Quanto è forte il filtro</summary>
   public CampoRegolazione Densita { get; }

   internal override IReadOnlyList<CampoRegolazione> Campi { get; }

   /// <summary>Ogni punto tiene la luce che aveva. Con livelli diversi, com'è il più alto</summary>
   public bool MantieniLuminosita
   {
      get => Valori?.MantieniLuminosita == true;
      set
      {
         //Cambiando livello la casella rimanda il valore che mostra: non è una scelta
         if (Puo && value != MantieniLuminosita)
         {
            _regolazione.ConfermaInSospeso();
            _regolazione.Cambia(r => r is FiltroFotografico f ? f with { MantieniLuminosita = value } : r);
         }
      }
   }

   #endregion

   #region Il colore

   /// <summary>Il colore del filtro, sul campione da premere</summary>
   public IBrush? Tinta => Valori is FiltroFotografico valori ? CampioneDi(valori) : null;

   /// <summary>Sceglie il colore del filtro: mentre si sceglie si vede sul quadro</summary>
   [RelayCommand]
   public async Task ScegliColore()
   {
      if (!Puo || ChiediColore is null)
      {
         return;
      }

      _regolazione.ConfermaInSospeso();
      LasciaContagocce();
      if (Valori is not FiltroFotografico valori)
      {
         return;
      }

      SKColor prima = valori.Colore;
      try
      {
         Color? scelto = await ChiediColore(AColore(prima), Lingua.Istanza.T("regolazione.filtro.colore.scegli", "Colore del filtro"), c => _regolazione.Prova(r => ConColore(r, new SKColor(c.R, c.G, c.B))));
         if (scelto is Color c && new SKColor(c.R, c.G, c.B) is SKColor nuovo && nuovo != prima)
         {
            _regolazione.Cambia(r => ConColore(r, nuovo));
         }
      }
      finally
      {
         _regolazione.Prova(null);
      }
   }

   /// <summary>La dominante va dall'altra parte: un filtro caldo diventa freddo</summary>
   [RelayCommand]
   public void UsaOpposto()
   {
      if (Puo)
      {
         _regolazione.ConfermaInSospeso();
         _regolazione.Cambia(r => r is FiltroFotografico f ? f.Opposto() : r);
      }
   }

   //Un filtro più intenso dello schermo resta com'è, se il colore che si vede è già quello
   private static RegolazioneLivello ConColore(RegolazioneLivello r, SKColor colore) => r is FiltroFotografico f && f.Colore != colore ? f.ConColore(colore) : r;

   private static Color AColore(SKColor c) => Color.FromRgb(c.Red, c.Green, c.Blue);

   //Che cosa diventa il bianco, dal cursore a sinistra a quello a destra
   private IBrush? StrisciaDensita() => Valori is not FiltroFotografico valori ? null
      : new ImmutableLinearGradientBrush([.. new[] { (0, 0.0), (FiltroFotografico.DensitaIniziale, 0.5), (FiltroFotografico.Pieno, 1.0) }
            .Select(p => new ImmutableGradientStop(p.Item2, AColore((valori with { Densita = p.Item1, MantieniLuminosita = false }).Cambiato(SKColors.White))))],
         startPoint: RelativePoint.TopLeft, endPoint: new RelativePoint(1, 0, RelativeUnit.Relative));

   internal override void Aggiorna()
   {
      base.Aggiorna();
      Densita.AggiornaColori();
   }

   #endregion

   #region Contagocce

   /// <summary>Il contagocce del grigio, accanto al colore</summary>
   public VoceContagocce Grigio => Contagocce[0];

   public override void UsaContagocce(PuntoToni punto)
   {
      if (punto == PuntoToni.Grigio)
      {
         base.UsaContagocce(punto);
      }
      else
      {
         _regolazione.Avvisa(Lingua.Istanza.T("regolazione.filtro.contagocce.solo", "Il filtro fotografico ha un contagocce solo: quello del grigio, che toglie la dominante"));
      }
   }

   protected override RegolazioneLivello DalColore(RegolazioneLivello valori, PuntoToni punto, SKColor colore) => ((FiltroFotografico)valori).SenzaDominante(colore) ?? valori;

   protected override string? Rifiuta(PuntoToni punto, SKColor colore) => Valori is FiltroFotografico valori && valori.SenzaDominante(colore) is null
      ? Lingua.Istanza.T("regolazione.filtro.contagocce.niente", "Nessun filtro può rendere grigio questo punto: è nero, o troppo colorato. Scegline uno che dovrebbe essere grigio") : null;

   protected override string Descrivi(PuntoToni punto) => Lingua.Istanza.T("regolazione.filtro.contagocce.descrizione", "Contagocce: clicca un punto che dovrebbe essere grigio, e il filtro prende il colore che toglie la dominante");

   protected override IBrush TintaDi(PuntoToni punto) => Brushes.Gray;

   #endregion

   /// <summary>Le voci del filtro fotografico nel menu ☰</summary>
   public IReadOnlyList<VoceMenu> VociMenu(Func<string, bool, VoceMenu> voce)
   {
      VoceMenu luminosita = voce("layer.adjustment.photo.preserveLuminosity", Puo);
      luminosita.Spuntata = MantieniLuminosita;
      return [voce("layer.adjustment.photo.color", Puo), voce("layer.adjustment.photo.opposite", Puo), luminosita, VoceMenu.Separatore];
   }
}
