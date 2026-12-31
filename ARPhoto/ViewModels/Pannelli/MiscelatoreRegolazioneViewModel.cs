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
/// La parte delle Proprietà che si vede con il Miscelatore canale: il canale che si rifà, quanto prende dagli altri, il totale e se il risultato è in grigio. Le miscele pronte, i file e il contagocce, che toglie
/// la dominante da un punto, sono di <see cref="ParteRegolazioneViewModel"/>
/// </summary>
public sealed partial class MiscelatoreRegolazioneViewModel : ParteRegolazioneViewModel
{
   private readonly ProprietaRegolazioneViewModel _regolazione;
   private readonly IReadOnlyList<VoceCanaleToni> _colori, _grigio;

   //Il canale scelto a colori: in monocromatico aspetta
   private CanaleToni _canale = CanaleToni.Rosso;

   public MiscelatoreRegolazioneViewModel(ProprietaRegolazioneViewModel regolazione, Func<DocumentoViewModel?> documento) : base(regolazione, documento, [PuntoToni.Grigio])
   {
      _regolazione = regolazione;
      Rosso = Campo("rosso", m => m.Rosso, (m, v) => m with { Rosso = v }, Colors.Red);
      Verde = Campo("verde", m => m.Verde, (m, v) => m with { Verde = v }, Colors.Lime);
      Blu = Campo("blu", m => m.Blu, (m, v) => m with { Blu = v }, Colors.Blue);
      Costante = Campo("costante", m => m.Costante, (m, v) => m with { Costante = v }, Colors.Gray);
      Campi = [Rosso, Verde, Blu, Costante];
      foreach (CampoRegolazione campo in Campi)
      {
         //Mentre si prova un valore il totale lo segue
         campo.PropertyChanged += (_, e) =>
         {
            if (e.PropertyName == nameof(CampoNumerico.Cursore))
            {
               AggiornaTotale();
            }
         };
      }

      _colori = [.. new[] { CanaleToni.Rosso, CanaleToni.Verde, CanaleToni.Blu }.Select(Voce)];
      _grigio = [Voce(CanaleToni.Rgb)];

      VoceCanaleToni Voce(CanaleToni canale) => new(canale, CanaliRegolazioneViewModel.Pennello(canale), ScegliCanale, DescriviCanale);

      CampoRegolazione Campo(string chiave, Func<MiscelaCanale, int> valore, Func<MiscelaCanale, int, MiscelaCanale> con, Color colore)
      {
         IBrush striscia = new ImmutableLinearGradientBrush([new(0, Colors.Black), new(0.5, colore), new(1, Colors.White)], startPoint: RelativePoint.TopLeft, endPoint: new RelativePoint(1, 0, RelativeUnit.Relative));
         return new(regolazione, Chiave + "." + chiave, r => r is MiscelatoreCanale m ? valore(m.Di(_canale)) : null,
            (r, v) => r is MiscelatoreCanale m ? m.Con(_canale, con(m.Di(_canale), (int)v)) : r, _ => (-MiscelaCanale.Massimo, MiscelaCanale.Massimo)) { Unita = "%", Striscia = () => striscia };
      }
   }

   #region Regolazione

   public MiscelatoreCanale? Valori => Attuali as MiscelatoreCanale;

   public override string Chiave => "regolazione.miscelatore";

   protected override RegolazioneLivello Neutri => MiscelatoreCanale.Neutri;

   protected override IEnumerable<(string Chiave, RegolazioneLivello Valori)> Pronti => MiscelatoreCanale.Predefiniti.Select(p => (p.Chiave, (RegolazioneLivello)p.Valori));

   protected override bool Sua(RegolazioneLivello regolazione) => regolazione is MiscelatoreCanale;

   public override string Estensione => FileMiscela.Estensione;

   public override IReadOnlyList<string> Estensioni => [FileMiscela.Estensione];

   public override RegolazioneLivello Leggi(string percorso) => FileMiscela.Leggi(percorso);

   public override void Scrivi(string percorso, RegolazioneLivello valori) => FileMiscela.Scrivi(percorso, (MiscelatoreCanale)valori);

   /// <summary>Quanto si prende dal rosso di prima</summary>
   public CampoRegolazione Rosso { get; }

   /// <summary>Quanto si prende dal verde di prima</summary>
   public CampoRegolazione Verde { get; }

   /// <summary>Quanto si prende dal blu di prima</summary>
   public CampoRegolazione Blu { get; }

   /// <summary>Quanto si schiarisce o si scurisce tutto il canale</summary>
   public CampoRegolazione Costante { get; }

   internal override IReadOnlyList<CampoRegolazione> Campi { get; }

   /// <summary>Una miscela sola, e l'immagine è in grigio. Con livelli diversi, com'è il più alto</summary>
   public bool Monocromatico
   {
      get => Valori?.Monocromatico == true;
      set
      {
         //Cambiando livello la casella rimanda il valore che mostra: non è una scelta
         if (Puo && value != Monocromatico)
         {
            _regolazione.ConfermaInSospeso();
            LasciaContagocce();
            _regolazione.Cambia(r => r is MiscelatoreCanale m ? m.ConMonocromatico(value) : r);
         }
      }
   }

   #endregion

   #region Canali

   /// <summary>Il canale che si rifà; in monocromatico è uno solo, il grigio</summary>
   public CanaleToni Canale => Monocromatico ? CanaleToni.Rgb : _canale;

   public override IReadOnlyList<VoceCanaleToni> Canali => Monocromatico ? _grigio : _colori;

   public bool CanaleModificato => Puo && Valori is MiscelatoreCanale valori && Modificato(valori, Canale);

   private static bool Modificato(MiscelatoreCanale valori, CanaleToni canale) => canale == CanaleToni.Rgb ? valori.Rosso != MiscelatoreCanale.GrigioIniziale : valori.Di(canale) != MiscelatoreCanale.Neutri.Di(canale);

   /// <summary>Passa a un altro canale: quello che si stava scrivendo vale per quello di prima</summary>
   public void ScegliCanale(CanaleToni canale)
   {
      if (canale != Canale && !Monocromatico && canale != CanaleToni.Rgb)
      {
         _regolazione.ConfermaInSospeso();
         _canale = canale;
         _regolazione.AltroValore();
         _regolazione.Aggiorna();
      }
   }

   /// <summary>Il canale che si vede torna com'era in partenza; gli altri restano</summary>
   public void RipristinaCanale()
   {
      if (CanaleModificato)
      {
         _regolazione.ConfermaInSospeso();
         _regolazione.Cambia(r => r is MiscelatoreCanale m ? m.Con(_canale, m.Monocromatico ? MiscelatoreCanale.GrigioIniziale : MiscelatoreCanale.Neutri.Di(_canale)) : r);
      }
   }

   private static string DescriviCanale(CanaleToni canale) => canale == CanaleToni.Rgb ? Lingua.Istanza.T("regolazione.miscelatore.canale.grigio", "Grigio: in monocromatico la miscela è una sola")
      : Lingua.Istanza.F("regolazione.miscelatore.canale.suggerimento", NomiRegolazioni.Canale(canale), "Alt+" + (2 + (int)canale));

   protected override void AltriLivelli() => _canale = CanaleToni.Rosso;

   protected override void AggiornaParte()
   {
      foreach (VoceCanaleToni voce in _colori.Concat(_grigio))
      {
         voce.Acceso = Ha && voce.Canale == Canale;
         voce.Modificato = Valori is MiscelatoreCanale valori && Modificato(valori, voce.Canale);
      }
   }

   internal override void AggiornaTesti()
   {
      foreach (VoceCanaleToni voce in _colori.Concat(_grigio))
      {
         voce.AggiornaTesti();
      }

      base.AggiornaTesti();
   }

   #endregion

   #region Totale

   //La miscela che si vede, con quello che si sta provando nei campi
   private MiscelaCanale Mostrata => new((int)Rosso.Valore, (int)Verde.Valore, (int)Blu.Valore, (int)Costante.Valore);

   public string Totale => Ha ? Lingua.Istanza.F("regolazione.miscelatore.totale.valore", Mostrata.Totale) : string.Empty;

   /// <summary>Il totale è sopra 100: le parti chiare possono perdere i particolari</summary>
   public bool Troppo => Ha && Mostrata.Totale > MiscelaCanale.Pieno;

   public string SuggerimentoTotale => Troppo ? Lingua.Istanza.T("regolazione.miscelatore.totale.troppo", "Il totale è sopra 100%: le parti chiare possono diventare bianche e perdere i particolari")
      : Lingua.Istanza.T("regolazione.miscelatore.totale.suggerimento", "Quanto si prende in tutto dai tre canali. A 100% i bianchi e i grigi restano chiari com'erano, sotto diventano più scuri; la costante non conta");

   public bool PuoNormalizzare => Puo && Mostrata is { Totale: not MiscelaCanale.Pieno } m && m.Normalizzata() is not null;

   public string SuggerimentoNormalizza => !Puo ? _regolazione.Motivo : Mostrata.Totale == MiscelaCanale.Pieno ? Lingua.Istanza.T("regolazione.miscelatore.normalizza.fatto", "Il totale è già 100%")
      : PuoNormalizzare ? Lingua.Istanza.T("regolazione.miscelatore.normalizza.suggerimento", "Porta il totale a 100% con le stesse proporzioni fra i canali: l'immagine non si schiarisce e non si scurisce")
      : Lingua.Istanza.T("regolazione.miscelatore.normalizza.niente", "Con questi valori il totale non può arrivare a 100% tenendo le proporzioni: alza prima uno dei canali");

   /// <summary>Porta a 100 il totale del canale che si vede, con le stesse proporzioni</summary>
   [RelayCommand]
   public void Normalizza()
   {
      if (!Puo)
      {
         return;
      }

      _regolazione.ConfermaInSospeso();
      if (!PuoNormalizzare)
      {
         _regolazione.Avvisa(SuggerimentoNormalizza);
         return;
      }

      _regolazione.Cambia(r => r is MiscelatoreCanale m && m.Di(_canale).Normalizzata() is MiscelaCanale nuova ? m.Con(_canale, nuova) : r);
   }

   private void AggiornaTotale()
   {
      OnPropertyChanged(nameof(Totale));
      OnPropertyChanged(nameof(Troppo));
      OnPropertyChanged(nameof(SuggerimentoTotale));
      OnPropertyChanged(nameof(PuoNormalizzare));
      OnPropertyChanged(nameof(SuggerimentoNormalizza));
   }

   #endregion

   #region Contagocce

   //Uno solo, ma nella riga dei canali: li cambia tutti e tre
   public override bool ContagocceInRiga => true;

   public override void UsaContagocce(PuntoToni punto)
   {
      if (punto != PuntoToni.Grigio)
      {
         _regolazione.Avvisa(Lingua.Istanza.T("regolazione.miscelatore.contagocce.solo", "Il miscelatore canale ha un contagocce solo: quello del grigio, che toglie la dominante"));
      }
      else if (Monocromatico)
      {
         _regolazione.Avvisa(Lingua.Istanza.T("regolazione.miscelatore.contagocce.grigio", "In monocromatico l'immagine è già grigia: non c'è una dominante da togliere"));
      }
      else
      {
         base.UsaContagocce(punto);
      }
   }

   protected override RegolazioneLivello DalColore(RegolazioneLivello valori, PuntoToni punto, SKColor colore) => ((MiscelatoreCanale)valori).SenzaDominante(colore) ?? valori;

   protected override string? Rifiuta(PuntoToni punto, SKColor colore) => Valori is MiscelatoreCanale valori && valori.SenzaDominante(colore) is null
      ? Lingua.Istanza.T("regolazione.miscelatore.contagocce.niente", "Questi canali non possono rendere grigio questo punto: è nero, o troppo colorato. Scegline uno che dovrebbe essere grigio") : null;

   protected override string Descrivi(PuntoToni punto) => Lingua.Istanza.T("regolazione.miscelatore.contagocce.descrizione", "Contagocce: clicca un punto che dovrebbe essere grigio, e ogni canale si rinforza o si indebolisce quanto basta");

   protected override IBrush TintaDi(PuntoToni punto) => Brushes.Gray;

   #endregion

   /// <summary>Le voci del miscelatore nel menu ☰</summary>
   public IReadOnlyList<VoceMenu> VociMenu(Func<string, bool, VoceMenu> voce)
   {
      VoceMenu grigio = voce("layer.adjustment.mixer.monochrome", Puo);
      grigio.Spuntata = Monocromatico;
      return [grigio, voce("layer.adjustment.mixer.normalize", PuoNormalizzare), voce("layer.adjustment.channel.reset", CanaleModificato), VoceMenu.Separatore];
   }
}
