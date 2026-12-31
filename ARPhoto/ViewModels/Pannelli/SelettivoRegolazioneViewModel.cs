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
/// La parte delle Proprietà che si vede con Colore selettivo: il gruppo di colori che si cambia, i suoi quattro inchiostri, il metodo e lo strumento che trova il gruppo di un colore dell'immagine e, trascinando,
/// lo schiarisce o lo scurisce. I valori pronti e i file sono di <see cref="ParteRegolazioneViewModel"/>
/// </summary>
public sealed partial class SelettivoRegolazioneViewModel : ParteRegolazioneViewModel
{
   private readonly ProprietaRegolazioneViewModel _regolazione;
   private readonly Func<DocumentoViewModel?> _documento;

   public SelettivoRegolazioneViewModel(ProprietaRegolazioneViewModel regolazione, Func<DocumentoViewModel?> documento) : base(regolazione, documento, contagocce: [])
   {
      _regolazione = regolazione;
      _documento = documento;
      Ciano = Campo("ciano", i => i.Ciano, (i, v) => i with { Ciano = v }, Colors.Red, Colors.Cyan);
      Magenta = Campo("magenta", i => i.Magenta, (i, v) => i with { Magenta = v }, Colors.Lime, Colors.Magenta);
      Giallo = Campo("giallo", i => i.Giallo, (i, v) => i with { Giallo = v }, Colors.Blue, Colors.Yellow);
      Nero = Campo("nero", i => i.Nero, (i, v) => i with { Nero = v }, Colors.White, Colors.Black);
      Campi = [Ciano, Magenta, Giallo, Nero];
      foreach (CampoRegolazione campo in Campi)
      {
         //Mentre si prova un valore i cerchi lo seguono
         campo.PropertyChanged += (_, e) =>
         {
            if (e.PropertyName == nameof(CampoNumerico.Cursore) && !_inAggiornamento)
            {
               AggiornaGruppi();
            }
         };
      }

      Gruppi = [.. Enum.GetValues<GruppoColori>().Select(g => new VoceGruppoColori(g, Pennello(Colore(g)), ScegliGruppo, Descrivi))];

      CampoRegolazione Campo(string chiave, Func<InchiostriColore, int> valore, Func<InchiostriColore, int, InchiostriColore> con, Color meno, Color piu)
      {
         IBrush striscia = new ImmutableLinearGradientBrush([new(0, meno), new(1, piu)], startPoint: RelativePoint.TopLeft, endPoint: new RelativePoint(1, 0, RelativeUnit.Relative));
         return new(regolazione, Chiave + "." + chiave, r => r is ColoreSelettivo s ? valore(s.Di(Gruppo)) : null,
            (r, v) => r is ColoreSelettivo s ? s.Con(Gruppo, con(s.Di(Gruppo), (int)v)) : r, _ => (-InchiostriColore.Massimo, InchiostriColore.Massimo)) { Unita = "%", Striscia = () => striscia };
      }
   }

   /// <summary>Selezionando una di queste regolazioni si accende subito lo strumento sull'immagine; lo sa chi ha le impostazioni</summary>
   public Func<bool>? SubitoSullImmagine { get; set; }

   #region Regolazione

   public ColoreSelettivo? Valori => Attuali as ColoreSelettivo;

   public override string Chiave => "regolazione.selettivo";

   protected override RegolazioneLivello Neutri => ColoreSelettivo.Iniziale;

   protected override IEnumerable<(string Chiave, RegolazioneLivello Valori)> Pronti => ColoreSelettivo.Predefiniti.Select(p => (p.Chiave, (RegolazioneLivello)p.Valori));

   protected override bool Sua(RegolazioneLivello regolazione) => regolazione is ColoreSelettivo;

   public override string Estensione => FileSelettivo.Estensione;

   public override IReadOnlyList<string> Estensioni => [FileSelettivo.Estensione];

   public override RegolazioneLivello Leggi(string percorso) => FileSelettivo.Leggi(percorso);

   public override void Scrivi(string percorso, RegolazioneLivello valori) => FileSelettivo.Scrivi(percorso, (ColoreSelettivo)valori);

   /// <summary>Più ciano o, sotto zero, più rosso</summary>
   public CampoRegolazione Ciano { get; }

   /// <summary>Più magenta o, sotto zero, più verde</summary>
   public CampoRegolazione Magenta { get; }

   /// <summary>Più giallo o, sotto zero, più blu</summary>
   public CampoRegolazione Giallo { get; }

   /// <summary>Più scuro o, sotto zero, più chiaro</summary>
   public CampoRegolazione Nero { get; }

   internal override IReadOnlyList<CampoRegolazione> Campi { get; }

   //Con metodi diversi nessuno è acceso, così ognuno si può dare a tutte
   private bool? Metodo => _regolazione.Regolazioni.OfType<ColoreSelettivo>().Select(s => s.Assoluto).Distinct().ToArray() is [bool uno] ? uno : null;

   /// <summary>L'inchiostro è in proporzione a quello che c'è già</summary>
   public bool Relativo { get => Ha && Metodo == false; set => ScegliMetodo(value, assoluto: false); }

   /// <summary>L'inchiostro si somma così com'è</summary>
   public bool Assoluto { get => Ha && Metodo == true; set => ScegliMetodo(value, assoluto: true); }

   //Una scelta che si spegne non dice niente: conta quella che si accende
   private void ScegliMetodo(bool acceso, bool assoluto)
   {
      if (acceso && Puo && Metodo != assoluto)
      {
         _regolazione.ConfermaInSospeso();
         _regolazione.Cambia(r => r is ColoreSelettivo s ? s with { Assoluto = assoluto } : r);
      }
   }

   #endregion

   #region Gruppi di colori

   /// <summary>I colori che si cambiano</summary>
   public GruppoColori Gruppo { get; private set; }

   public IReadOnlyList<VoceGruppoColori> Gruppi { get; }

   public string NomeGruppo => Nome(Gruppo);

   public bool GruppoModificato => Puo && Valori is ColoreSelettivo valori && valori.Di(Gruppo) != default;

   /// <summary>Passa a un altro gruppo: quello che si stava scrivendo vale per quello di prima</summary>
   public void ScegliGruppo(GruppoColori gruppo)
   {
      if (gruppo != Gruppo)
      {
         _regolazione.ConfermaInSospeso();
         Gruppo = gruppo;
         _regolazione.AltroValore();
         _regolazione.Aggiorna();
      }
   }

   /// <summary>Gli inchiostri del gruppo che si vede tornano a zero; gli altri restano</summary>
   public void RipristinaGruppo()
   {
      if (GruppoModificato)
      {
         _regolazione.ConfermaInSospeso();
         _regolazione.Cambia(r => r is ColoreSelettivo s ? s.Con(Gruppo, default) : r);
      }
   }

   public static string Nome(GruppoColori gruppo) => gruppo switch
   {
      GruppoColori.Bianchi => Lingua.Istanza.T("regolazione.selettivo.bianchi", "Bianchi"),
      GruppoColori.Neutri => Lingua.Istanza.T("regolazione.selettivo.neutri", "Neutri"),
      GruppoColori.Neri => Lingua.Istanza.T("regolazione.selettivo.neri", "Neri"),
      _ => TonalitaRegolazioneViewModel.Nome((FasciaTinte)((int)gruppo + 1))
   };

   private static string Descrivi(GruppoColori gruppo) => Lingua.Istanza.F(gruppo switch
   {
      GruppoColori.Bianchi => "regolazione.selettivo.bianchi.suggerimento",
      GruppoColori.Neutri => "regolazione.selettivo.neutri.suggerimento",
      GruppoColori.Neri => "regolazione.selettivo.neri.suggerimento",
      _ => "regolazione.selettivo.gruppo.suggerimento"
   }, Nome(gruppo), "Alt+" + (((int)gruppo + 3) % 10));

   //Il colore che appartiene solo a quel gruppo
   private static SKColor Colore(GruppoColori gruppo) => gruppo switch
   {
      GruppoColori.Rossi => new(255, 0, 0),
      GruppoColori.Gialli => new(255, 255, 0),
      GruppoColori.Verdi => new(0, 255, 0),
      GruppoColori.Cianici => new(0, 255, 255),
      GruppoColori.Blu => new(0, 0, 255),
      GruppoColori.Magenta => new(255, 0, 255),
      GruppoColori.Bianchi => SKColors.White,
      GruppoColori.Neutri => new(128, 128, 128),
      _ => SKColors.Black
   };

   private static ImmutableSolidColorBrush Pennello(SKColor c) => new(Color.FromRgb(c.Red, c.Green, c.Blue));

   //I valori con quello che si sta provando nei campi
   private ColoreSelettivo? Mostrati => Valori?.Con(Gruppo, new((int)Ciano.Valore, (int)Magenta.Valore, (int)Giallo.Valore, (int)Nero.Valore));

   //Il pannello aggiorna un campo dopo l'altro: i cerchi si rifanno una volta sola, alla fine
   private bool _inAggiornamento;

   private void AggiornaGruppi()
   {
      ColoreSelettivo? valori = Mostrati;
      foreach (VoceGruppoColori voce in Gruppi)
      {
         voce.Acceso = Ha && voce.Gruppo == Gruppo;
         voce.Modificato = valori is not null && valori.Di(voce.Gruppo) != default;
         voce.Dopo = valori is null ? voce.Prima : Pennello(valori.Cambiato(Colore(voce.Gruppo)));
      }
   }

   protected override void AltriLivelli() => Gruppo = GruppoColori.Rossi;

   #endregion

   #region Sull'immagine

   private (double Valore, bool Mosso)? _trascinato;

   /// <summary>Un clic sull'immagine trova il gruppo di quel colore; trascinando si schiarisce o si scurisce</summary>
   [ObservableProperty]
   public partial bool SullImmagine { get; private set; }

   public override StandardCursorType? Puntatore => StandardCursorType.SizeWestEast;

   /// <summary>Accende lo strumento, o lo spegne se è già acceso</summary>
   [RelayCommand]
   public void UsaSullImmagine()
   {
      bool accende = Puo && !SullImmagine;
      LasciaContagocce();
      SullImmagine = accende && Prende(Lingua.Istanza.T("regolazione.selettivo.sullImmagine.acceso",
         "Clicca un colore dell'immagine: si aprono i suoi inchiostri · Trascina a destra per schiarirlo, a sinistra per scurirlo · Con Shift: bianchi, neutri o neri · Esc: spegne lo strumento"));
   }

   public override void UsaContagocce(PuntoToni punto) => _regolazione.Avvisa(Lingua.Istanza.T("regolazione.selettivo.contagocce", "Colore selettivo non ha contagocce: con lo strumento sull'immagine un clic trova il gruppo di quel colore"));

   public override void LasciaContagocce()
   {
      _ = FermaProva();
      SullImmagine = false;
      base.LasciaContagocce();
   }

   public override bool AnnullaContagocce() => FermaProva() || base.AnnullaContagocce();

   private bool FermaProva()
   {
      if (_trascinato is null)
      {
         return false;
      }

      _trascinato = null;
      Nero.Annulla();
      return true;
   }

   public override bool PremiQuadro(Point punto, KeyModifiers tasti)
   {
      if (!SullImmagine || !Guarda() || ColoreIn(punto) is not SKColor colore)
      {
         return false;
      }

      _regolazione.ConfermaInSospeso();
      ScegliGruppo(ColoreSelettivo.Prevalente(colore, conToni: tasti.HasFlag(KeyModifiers.Shift)));
      _regolazione.AltroValore();
      _trascinato = (Nero.Valore, false);
      return true;
   }

   public override void TrascinaQuadro(Point punto, Vector spostamento)
   {
      if (_trascinato is (double valore, bool mosso) && _documento() is DocumentoViewModel documento)
      {
         //Un punto dello schermo è un'unità; a destra si toglie nero
         double nuovo = Math.Round(valore - (spostamento.X * documento.Fattore));
         if (mosso || nuovo != valore)
         {
            _trascinato = (valore, true);
            Nero.Prova(nuovo);
         }
      }
   }

   public override void RilasciaQuadro()
   {
      if (_trascinato is not (_, bool mosso))
      {
         return;
      }

      _trascinato = null;
      if (mosso)
      {
         Nero.Conferma();
      }
      else
      {
         Ciano.Scrivi();
      }
   }

   #endregion

   /// <summary>Le voci di Colore selettivo nel menu ☰</summary>
   public IReadOnlyList<VoceMenu> VociMenu(Func<string, bool, VoceMenu> voce)
   {
      VoceMenu assoluto = voce("layer.adjustment.selective.absolute", Puo), subito = voce("layer.adjustment.selective.autoOnImage", true);
      assoluto.Spuntata = Assoluto;
      subito.Spuntata = SubitoSullImmagine?.Invoke() == true;
      return [assoluto, voce("layer.adjustment.channel.reset", GruppoModificato), subito, VoceMenu.Separatore];
   }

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
      AggiornaGruppi();
   }

   internal override void AggiornaTesti()
   {
      foreach (VoceGruppoColori voce in Gruppi)
      {
         voce.AggiornaTesti();
      }

      base.AggiornaTesti();
   }

   #endregion

   #region Non servono

   //I tre contagocce dei toni qui non ci sono
   protected override RegolazioneLivello DalColore(RegolazioneLivello valori, PuntoToni punto, SKColor colore) => valori;

   protected override string Descrivi(PuntoToni punto) => string.Empty;

   protected override IBrush TintaDi(PuntoToni punto) => Brushes.Transparent;

   #endregion
}
