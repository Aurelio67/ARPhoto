using Avalonia;
using Avalonia.Input;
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
/// La parte delle Proprietà che si vede con Bianco e nero: quanto diventano chiari i sei colori, la tinta dei grigi e lo strumento che regola un colore trascinandolo sull'immagine.
/// I valori pronti e i file sono di <see cref="ParteRegolazioneViewModel"/>
/// </summary>
public sealed partial class BiancoENeroRegolazioneViewModel : ParteRegolazioneViewModel
{
   //Le tinte sotto il cursore della tonalità: una ogni tanti gradi
   private const int PassoTinte = 15;

   private readonly ProprietaRegolazioneViewModel _regolazione;
   private readonly Func<DocumentoViewModel?> _documento;

   public BiancoENeroRegolazioneViewModel(ProprietaRegolazioneViewModel regolazione, Func<DocumentoViewModel?> documento) : base(regolazione, documento, conContagocce: false)
   {
      _regolazione = regolazione;
      _documento = documento;
      Colori = [.. Enum.GetValues<FasciaTinte>().Where(f => f != FasciaTinte.Tutte).Select(UnColore)];
      Tonalita = new(regolazione, Chiave + ".tonalita", r => r is BiancoENero b ? Math.Round(b.Tonalita) % ValoriTinta.Giro : null, (r, v) => r is BiancoENero b ? b with { Tonalita = v } : r, _ => (0, ValoriTinta.Giro - 1))
      {
         Unita = "°", NeutroDi = () => ValoriTinta.TonalitaMassima, Striscia = StrisciaTinte
      };
      Saturazione = new(regolazione, Chiave + ".saturazione", r => r is BiancoENero b ? Math.Round(b.Saturazione) : null, (r, v) => r is BiancoENero b ? b with { Saturazione = v } : r, _ => (0, BiancoENero.Pieno))
      {
         Unita = "%", NeutroDi = () => BiancoENero.Pieno / 2, Striscia = StrisciaSaturazione
      };
      Campi = [.. Colori, Tonalita, Saturazione];
      foreach (CampoRegolazione campo in new[] { Tonalita, Saturazione })
      {
         //Mentre si prova un valore i colori lo seguono
         campo.PropertyChanged += (_, e) =>
         {
            if (e.PropertyName == nameof(CampoNumerico.Cursore) && !_inAggiornamento)
            {
               AggiornaColori();
            }
         };
      }

      TintePronte = [.. BiancoENero.TintePronte.Select(t => new VoceTintaPronta(t.Chiave, t.Colore, UsaTinta))];

      CampoRegolazione UnColore(FasciaTinte colore) => new(regolazione, Chiave + "." + NomeChiave(colore), r => (r as BiancoENero)?.Di(colore), (r, v) => r is BiancoENero b ? b.Con(colore, (int)v) : r,
         _ => (BiancoENero.Minimo, BiancoENero.Massimo))
      {
         //A metà del cursore: il valore di partenza
         Unita = "%", Neutro = BiancoENero.Neutri.Di(colore), Striscia = () => Ha ? _strisce[(int)colore - 1] : null
      };
   }

   /// <summary>Selezionando una di queste regolazioni si accende subito lo strumento sull'immagine; lo sa chi ha le impostazioni</summary>
   public Func<bool>? SubitoSullImmagine { get; set; }

   /// <summary>Chiede un colore, partendo da uno e con quel titolo; a ogni prova lo dice</summary>
   public Func<Color, string, Action<Color>, Task<Color?>>? ChiediColore { get; set; }

   #region Regolazione

   public BiancoENero? Valori => Attuali as BiancoENero;

   public override string Chiave => "regolazione.biancoNero";

   protected override RegolazioneLivello Neutri => BiancoENero.Neutri;

   protected override IEnumerable<(string Chiave, RegolazioneLivello Valori)> Pronti => BiancoENero.Predefiniti.Select(p => (p.Chiave, (RegolazioneLivello)p.Valori));

   //I valori pronti sono solo i sei: la tinta resta quella che c'è
   protected override bool StessiPronti(RegolazioneLivello pronto, RegolazioneLivello altro) => pronto is BiancoENero a && altro is BiancoENero b && a.StessiValori(b);

   protected override RegolazioneLivello DaPronto(RegolazioneLivello adesso, RegolazioneLivello pronto) => ((BiancoENero)adesso).ConValoriDi((BiancoENero)pronto);

   protected override bool Sua(RegolazioneLivello regolazione) => regolazione is BiancoENero;

   public override string Estensione => FileBiancoENero.Estensione;

   public override IReadOnlyList<string> Estensioni => [FileBiancoENero.Estensione];

   public override RegolazioneLivello Leggi(string percorso) => FileBiancoENero.Leggi(percorso);

   public override void Scrivi(string percorso, RegolazioneLivello valori) => FileBiancoENero.Scrivi(percorso, (BiancoENero)valori);

   /// <summary>Quanto diventano chiari rossi, gialli, verdi, cianici, blu e magenta</summary>
   public IReadOnlyList<CampoRegolazione> Colori { get; }

   /// <summary>Il campo di un colore</summary>
   public CampoRegolazione Campo(FasciaTinte colore) => Colori[(int)colore - 1];

   internal override IReadOnlyList<CampoRegolazione> Campi { get; }

   private static string NomeChiave(FasciaTinte colore) => colore.ToString().ToLowerInvariant();

   #endregion

   #region Tinta

   public CampoRegolazione Tonalita { get; }

   public CampoRegolazione Saturazione { get; }

   public IReadOnlyList<VoceTintaPronta> TintePronte { get; }

   /// <summary>I grigi prendono un colore. Con livelli diversi, com'è il più alto</summary>
   public bool ConTinta
   {
      get => Valori?.ConTinta == true;
      set
      {
         //Cambiando livello la casella rimanda il valore che mostra: non è una scelta
         if (Puo && value != ConTinta)
         {
            _regolazione.ConfermaInSospeso();
            _regolazione.Cambia(r => r is BiancoENero b ? b with { ConTinta = value } : r);
         }
      }
   }

   /// <summary>Il colore della tinta, sul campione da premere</summary>
   public IBrush? Campione => Mostrati is BiancoENero valori ? new ImmutableSolidColorBrush(AColore(valori.Colore)) : null;

   private void UsaTinta(SKColor colore)
   {
      if (Puo)
      {
         _regolazione.ConfermaInSospeso();
         _regolazione.Cambia(r => ConColore(r, colore));
      }
   }

   /// <summary>Sceglie il colore dei grigi; se la tinta era spenta si accende</summary>
   [RelayCommand]
   private async Task ScegliTinta()
   {
      if (!Puo || ChiediColore is null)
      {
         return;
      }

      _regolazione.ConfermaInSospeso();
      LasciaContagocce();
      if (Valori is not BiancoENero valori)
      {
         return;
      }

      SKColor prima = valori.Colore;
      try
      {
         Color? scelto = await ChiediColore(AColore(prima), Lingua.Istanza.T("regolazione.biancoNero.tinta.scegli", "Colore della tinta"), c => _regolazione.Prova(r => ConColore(r, new SKColor(c.R, c.G, c.B))));
         if (scelto is Color c && new SKColor(c.R, c.G, c.B) is SKColor nuovo && (nuovo != prima || !valori.ConTinta))
         {
            _regolazione.Cambia(r => ConColore(r, nuovo));
         }
      }
      finally
      {
         _regolazione.Prova(null);
      }
   }

   private static RegolazioneLivello ConColore(RegolazioneLivello r, SKColor colore) => r is not BiancoENero b ? r : (b.Colore == colore ? b : b.ConColore(colore)) with { ConTinta = true };

   #endregion

   #region Colori dei cursori

   private static readonly IBrush[] _strisce = [.. new SKColor[] { new(255, 0, 0), new(255, 255, 0), new(0, 255, 0), new(0, 255, 255), new(0, 0, 255), new(255, 0, 255) }.Select(c => UnaStriscia([SKColors.Black, c, SKColors.White]))];

   private static Color AColore(SKColor c) => Color.FromRgb(c.Red, c.Green, c.Blue);

   private static IBrush UnaStriscia(IReadOnlyList<SKColor> colori) => new ImmutableLinearGradientBrush([.. colori.Select((c, i) => new ImmutableGradientStop(i / (double)(colori.Count - 1), AColore(c)))],
      startPoint: RelativePoint.TopLeft, endPoint: new RelativePoint(1, 0, RelativeUnit.Relative));

   private IBrush? StrisciaTinte() => !Ha ? null : UnaStriscia([.. Enumerable.Range(0, (ValoriTinta.Giro / PassoTinte) + 1).Select(i => SKColor.FromHsv(i * PassoTinte % ValoriTinta.Giro, 100, 100))]);

   private IBrush? StrisciaSaturazione() => Mostrati is BiancoENero v ? UnaStriscia([(v with { Saturazione = 0 }).Colore, (v with { Saturazione = BiancoENero.Pieno }).Colore]) : null;

   //I valori con quello che si sta provando nei campi della tinta
   private BiancoENero? Mostrati => Valori is not BiancoENero valori ? null
      : valori with { Tonalita = Tonalita.SiProva ? Tonalita.Valore : valori.Tonalita, Saturazione = Saturazione.SiProva ? Saturazione.Valore : valori.Saturazione };

   //Il pannello aggiorna un campo dopo l'altro: i colori si rifanno una volta sola, alla fine
   private bool _inAggiornamento;

   private void AggiornaColori()
   {
      foreach (CampoRegolazione campo in Campi)
      {
         campo.AggiornaColori();
      }

      SKColor? adesso = ConTinta ? Mostrati?.Colore : null;
      foreach (VoceTintaPronta voce in TintePronte)
      {
         voce.Acceso = voce.Colore == adesso;
      }

      OnPropertyChanged(nameof(Campione));
   }

   #endregion

   #region Sull'immagine

   private (double Valore, CampoRegolazione Campo, bool Mosso)? _trascinato;

   /// <summary>Trascinando un colore sull'immagine cambia il suo valore</summary>
   [ObservableProperty]
   public partial bool SullImmagine { get; private set; }

   public override StandardCursorType? Puntatore => StandardCursorType.SizeWestEast;

   /// <summary>Accende lo strumento, o lo spegne se è già acceso</summary>
   [RelayCommand]
   public void UsaSullImmagine()
   {
      bool accende = Puo && !SullImmagine;
      LasciaContagocce();
      SullImmagine = accende && Prende(Lingua.Istanza.T("regolazione.biancoNero.sullImmagine.acceso",
         "Trascina un colore dell'immagine a destra per schiarirlo, a sinistra per scurirlo · Clic: va al suo campo · Esc: spegne lo strumento"));
   }

   public override void UsaContagocce(PuntoToni punto) => _regolazione.Avvisa(Lingua.Istanza.T("regolazione.biancoNero.contagocce", "Bianco e nero non ha contagocce: un colore si regola trascinandolo sull'immagine"));

   public override void LasciaContagocce()
   {
      _ = FermaProva();
      SullImmagine = false;
      base.LasciaContagocce();
   }

   public override bool AnnullaContagocce() => FermaProva() || base.AnnullaContagocce();

   private bool FermaProva()
   {
      if (_trascinato is not (_, CampoRegolazione campo, _))
      {
         return false;
      }

      _trascinato = null;
      campo.Annulla();
      return true;
   }

   public override bool PremiQuadro(Point punto, KeyModifiers tasti)
   {
      if (!SullImmagine || !Guarda() || ColoreIn(punto) is not SKColor colore)
      {
         return false;
      }

      _regolazione.ConfermaInSospeso();
      if (BiancoENero.Prevalente(colore) is not FasciaTinte prevalente)
      {
         _regolazione.Avvisa(Lingua.Istanza.T("regolazione.biancoNero.grigio", "Questo punto è già un grigio: nessuno dei sei valori lo cambia"));
         return false;
      }

      _regolazione.AltroValore();
      _trascinato = (Campo(prevalente).Valore, Campo(prevalente), false);
      return true;
   }

   public override void TrascinaQuadro(Point punto, Vector spostamento)
   {
      if (_trascinato is (double valore, CampoRegolazione campo, bool mosso) && _documento() is DocumentoViewModel documento)
      {
         //Un punto dello schermo è un'unità
         double nuovo = Math.Round(valore + (spostamento.X * documento.Fattore));
         if (mosso || nuovo != valore)
         {
            _trascinato = (valore, campo, true);
            campo.Prova(nuovo);
         }
      }
   }

   public override void RilasciaQuadro()
   {
      if (_trascinato is not (_, CampoRegolazione campo, bool mosso))
      {
         return;
      }

      _trascinato = null;
      if (mosso)
      {
         campo.Conferma();
      }
      else
      {
         campo.Scrivi();
      }
   }

   #endregion

   #region Menu

   /// <summary>Le voci di Bianco e nero nel menu ☰</summary>
   public IReadOnlyList<VoceMenu> VociMenu(Func<string, bool, VoceMenu> voce)
   {
      VoceMenu tinta = voce("layer.adjustment.bw.tint", Puo), subito = voce("layer.adjustment.bw.autoOnImage", true);
      tinta.Spuntata = ConTinta;
      subito.Spuntata = SubitoSullImmagine?.Invoke() == true;
      return [tinta, subito, VoceMenu.Separatore];
   }

   #endregion

   #region Dal pannello

   protected override void LivelloScelto()
   {
      if (SubitoSullImmagine?.Invoke() == true)
      {
         UsaSullImmagine();
      }
   }

   internal override void Lascia()
   {
      base.Lascia();
      _trascinato = null;
   }

   internal override void Aggiorna()
   {
      _inAggiornamento = true;
      base.Aggiorna();
      _inAggiornamento = false;
      AggiornaColori();
   }

   internal override void AggiornaTesti()
   {
      base.AggiornaTesti();
      foreach (VoceTintaPronta voce in TintePronte)
      {
         voce.AggiornaTesti();
      }
   }

   #endregion

   #region Non servono

   //I tre contagocce dei toni qui non ci sono
   protected override RegolazioneLivello DalColore(RegolazioneLivello valori, PuntoToni punto, SKColor colore) => valori;

   protected override string Descrivi(PuntoToni punto) => string.Empty;

   protected override IBrush TintaDi(PuntoToni punto) => Brushes.Transparent;

   #endregion
}
