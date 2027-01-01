using Avalonia.Media;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Modello.Ocio;
using ARPhoto.Servizi;
using ARPhoto.ViewModels.Documenti;
using SkiaSharp;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// La parte delle Proprietà che si vede con Trasformazione OpenColorIO: la configurazione, il tipo e le scelte di quel tipo, ognuna con il suo menu (<see cref="SceltaOcio"/>).
/// Trasformazioni pronte, salvate e file sono di <see cref="ParteRegolazioneViewModel"/>
/// </summary>
public sealed partial class OcioRegolazioneViewModel : ParteRegolazioneViewModel
{
   private readonly ProprietaRegolazioneViewModel _regolazione;
   private readonly IReadOnlyList<SceltaOcio> _spazi, _schermo, _cdl, _nominata;
   private CanaleToni _canale = CanaleToni.Rgb;

   public OcioRegolazioneViewModel(ProprietaRegolazioneViewModel regolazione, Func<DocumentoViewModel?> documento) : base(regolazione, documento, contagocce: [])
   {
      _regolazione = regolazione;
      Configurazione = Scelta("configurazione", o => o.Configurazione.Nome, VociConfigurazione, suggerimento: DescriviConfigurazione);
      Tipo = Scelta("tipo", o => NomeTipo(o.Tipo), VociTipo);
      _spazi =
      [
         Scelta("ingresso", o => Spazio(o, o.Ingresso), o => VociSpazi(o, o.Ingresso, (r, nome) => r with { Ingresso = nome }), suggerimento: () => DescriviSpazio(o => o.Ingresso)),
         Scelta("uscita", o => Spazio(o, o.Uscita), o => VociSpazi(o, o.Uscita, (r, nome) => r with { Uscita = nome }), suggerimento: () => DescriviSpazio(o => o.Uscita))
      ];
      _schermo =
      [
         Scelta("spazioSchermo", o => Spazio(o, o.SpazioSchermo), o => VociSpazi(o, o.SpazioSchermo, (r, nome) => r with { SpazioSchermo = nome }), suggerimento: () => DescriviSpazio(o => o.SpazioSchermo)),
         Scelta("schermo", o => o.Schermo.Length > 0 ? o.Schermo : DaScegliere, VociSchermi),
         Scelta("visione", o => o.Visione.Length > 0 ? o.Visione : DaScegliere, VociVisioni, o => o.Schermo.Length > 0,
            () => Valori is { Schermo.Length: 0 } ? Lingua.Istanza.T(Chiave + ".visione.spenta", "Prima scegli lo schermo") : Valori is TrasformazioneOcio o ? Descritta(o.Configurazione.Visione(o.Schermo, o.Visione)?.Descrizione) : null)
      ];
      _cdl =
      [
         Scelta("correzione", NomeCorrezione, VociCorrezioni),
         Scelta("spazioCdl", o => Spazio(o, o.SpazioCdl), o => VociSpazi(o, o.SpazioCdl, (r, nome) => r with { SpazioCdl = nome }), suggerimento: () => DescriviSpazio(o => o.SpazioCdl))
      ];
      _nominata = [Scelta("nominata", o => o.Nominata.Length > 0 ? o.Nominata : DaScegliere, VociNominate, suggerimento: () => Valori is TrasformazioneOcio o ? Descritta(o.Configurazione.Nominata(o.Nominata)?.Descrizione) : null)];
      Pendenza = Campo("pendenza", v => v.Pendenza, (v, c) => v with { Pendenza = c }, 0, ValoriCdl.PendenzaMassima, 1);
      Somma = Campo("somma", v => v.Somma, (v, c) => v with { Somma = c }, -ValoriCdl.SommaMassima, ValoriCdl.SommaMassima, 0);
      Potenza = Campo("potenza", v => v.Potenza, (v, c) => v with { Potenza = c }, 0, ValoriCdl.PotenzaMassima, 1);
      Saturazione = new(regolazione, Chiave + ".saturazione", r => r is TrasformazioneOcio o ? o.Cdl.Saturazione : null, (r, v) => r is TrasformazioneOcio o ? o with { Cdl = (o.Cdl with { Saturazione = v }).NeiLimiti() } : r,
         _ => (0, ValoriCdl.SaturazioneMassima)) { Decimali = ValoriCdl.Decimali, Neutro = 1, Largo = 60 };
      Campi = [Pendenza, Somma, Potenza, Saturazione];

      SceltaOcio Scelta(string nome, Func<TrasformazioneOcio, string> testo, Func<TrasformazioneOcio, IReadOnlyList<VoceMenu>> voci, Func<TrasformazioneOcio, bool>? attiva = null, Func<string?>? suggerimento = null) =>
         new(Chiave + "." + nome, () => Valori is TrasformazioneOcio o ? testo(o) : string.Empty, () => Valori is TrasformazioneOcio o ? voci(o) : [], () => Puo && Valori is TrasformazioneOcio o && attiva?.Invoke(o) != false, suggerimento);

      CampoRegolazione Campo(string nome, Func<ValoriCdl, Colore> valore, Func<ValoriCdl, Colore, ValoriCdl> con, double minimo, double massimo, double neutro) =>
         new(regolazione, Chiave + "." + nome, r => r is TrasformazioneOcio o ? Di(valore(o.Cdl), _canale) : null, (r, v) => r is TrasformazioneOcio o ? o with { Cdl = con(o.Cdl, Con(valore(o.Cdl), _canale, v)).NeiLimiti() } : r, _ => (minimo, massimo))
         {
            Decimali = ValoriCdl.Decimali, Neutro = neutro, Largo = 60
         };
   }

   #region Regolazione

   public TrasformazioneOcio? Valori => Attuali as TrasformazioneOcio;

   public override string Chiave => "regolazione.ocio";

   protected override RegolazioneLivello Neutri => TrasformazioneOcio.Nuova(Valori?.Configurazione ?? ConfigurazioniIncluse.PerLeNuove);

   protected override IEnumerable<(string Chiave, RegolazioneLivello Valori)> Pronti => Valori is TrasformazioneOcio o ? TrasformazioneOcio.Pronte(o.Configurazione).Select(p => (p.Chiave, (RegolazioneLivello)p.Valori)) : [];

   //Il dithering è a parte, e il file delle correzioni non cambia i colori
   protected override bool Stessi(RegolazioneLivello uno, RegolazioneLivello altro) => uno is TrasformazioneOcio a && altro is TrasformazioneOcio b && a with { Dithering = b.Dithering, Raccolta = b.Raccolta } == b;

   protected override RegolazioneLivello DaPronto(RegolazioneLivello adesso, RegolazioneLivello pronto) => (TrasformazioneOcio)pronto with { Dithering = ((TrasformazioneOcio)adesso).Dithering };

   protected override bool Sua(RegolazioneLivello regolazione) => regolazione is TrasformazioneOcio;

   public override string Estensione => FileOcio.Estensione;

   public override IReadOnlyList<string> Estensioni => [FileOcio.Estensione];

   public override RegolazioneLivello Leggi(string percorso) => FileOcio.Leggi(percorso);

   public override void Scrivi(string percorso, RegolazioneLivello valori) => FileOcio.Scrivi(percorso, (TrasformazioneOcio)valori);

   internal override IReadOnlyList<CampoRegolazione> Campi { get; }

   /// <summary>La configurazione da cui vengono spazi, schermi e trasformazioni</summary>
   public SceltaOcio Configurazione { get; }

   /// <summary>Che cosa fa la trasformazione</summary>
   public SceltaOcio Tipo { get; }

   /// <summary>Le scelte del tipo di adesso</summary>
   public IReadOnlyList<SceltaOcio> Scelte => Valori?.Tipo switch
   {
      TipoTrasformazione.Schermo => _schermo,
      TipoTrasformazione.Cdl => _cdl,
      TipoTrasformazione.Nominata => _nominata,
      _ => _spazi
   };

   public bool ConSpazi => Valori?.Tipo == TipoTrasformazione.Spazi;

   public bool ConCdl => Valori?.Tipo == TipoTrasformazione.Cdl;

   /// <summary>Il verso si sceglie con una casella</summary>
   public bool ConVerso => Valori?.Tipo is TipoTrasformazione.Schermo or TipoTrasformazione.Nominata;

   /// <summary>C'è un verso da cambiare</summary>
   public bool PuoInvertire => Puo && !ConCdl && !(ConSpazi && Valori is { Ingresso.Length: 0, Uscita.Length: 0 });

   /// <summary>La trasformazione va al contrario</summary>
   public bool Contraria
   {
      get => Valori is TrasformazioneOcio o && (o.Tipo == TipoTrasformazione.Schermo ? o.SchermoContrario : o.Tipo == TipoTrasformazione.Nominata && o.NominataContraria);
      set
      {
         //Cambiando livello la casella rimanda il valore che mostra: non è una scelta
         if (Puo && ConVerso && value != Contraria)
         {
            Cambia(o => o.Tipo == TipoTrasformazione.Schermo ? o with { SchermoContrario = value } : o with { NominataContraria = value });
         }
      }
   }

   /// <summary>L'arrotondamento cambia da un punto all'altro. Con livelli diversi, com'è il più alto</summary>
   public bool Dithering
   {
      get => Valori?.Dithering == true;
      set
      {
         if (Puo && value != Dithering)
         {
            Cambia(o => o with { Dithering = value });
         }
      }
   }

   /// <summary>Che cosa manca, o perché la trasformazione non si può fare; vuota se va tutto bene</summary>
   public string Nota => Valori is not TrasformazioneOcio o ? string.Empty
      : o.Errore is ErroreConfigurazione errore ? Lingua.Istanza.F(Chiave + ".errore", Descrivi(errore))
      : !o.Completa ? o.Tipo switch
      {
         TipoTrasformazione.Schermo => Lingua.Istanza.T(Chiave + ".manca.schermo", "Scegli uno schermo e una visione: per ora i colori restano come sono"),
         TipoTrasformazione.Nominata => o.Configurazione.Nominate.Count == 0 ? Lingua.Istanza.T(Chiave + ".manca.nessunaNominata", "Questa configurazione non ha trasformazioni con un nome")
            : Lingua.Istanza.T(Chiave + ".manca.nominata", "Scegli una trasformazione: per ora i colori restano come sono"),
         _ => Lingua.Istanza.T(Chiave + ".manca.spazi", "Scegli da quale spazio a quale: per ora i colori restano come sono")
      }
      : string.Empty;

   public bool ConNota => Nota.Length > 0;

   /// <summary>La nota è un errore</summary>
   public bool ConErrore => Valori?.Errore is not null;

   /// <summary>Che cosa non va in una configurazione</summary>
   public static string Descrivi(ErroreConfigurazione errore) => Lingua.Istanza.F("regolazione.ocio.errore." + errore.Tipo switch
   {
      TipoErrore.SpazioMancante => "spazio",
      TipoErrore.VisioneMancante => "visione",
      TipoErrore.AspettoMancante => "aspetto",
      TipoErrore.NominataMancante => "nominata",
      TipoErrore.FileMancante => "file",
      TipoErrore.FileRovinato => "fileRovinato",
      TipoErrore.TrasformazioneSconosciuta => "sconosciuta",
      TipoErrore.Cerchio => "cerchio",
      _ => "rovinata"
   }, errore.Nome);

   private static string DaScegliere => Lingua.Istanza.T("regolazione.ocio.daScegliere", "Da scegliere…");

   //Quasi sempre i conti sono pronti subito. Il contrario di una tabella a tre dimensioni vuole qualche secondo: intanto il programma resta vivo
   private async void Cambia(Func<TrasformazioneOcio, TrasformazioneOcio> come)
   {
      const int Subito = 700;
      _regolazione.ConfermaInSospeso();
      TrasformazioneOcio[] nuove = [.. _regolazione.Regolazioni.OfType<TrasformazioneOcio>().Select(come)];
      IReadOnlyList<(long, int)> livelli = _regolazione.Chiavi;
      Task prepara = Task.Run(() => Array.ForEach(nuove, n => _ = n.Neutra));
      if (!prepara.Wait(Subito))
      {
         _regolazione.Avvisa(Lingua.Istanza.T(Chiave + ".prepara", "Preparo la trasformazione…"));
         await prepara;
         _regolazione.Avvisa(string.Empty);
         if (!livelli.SequenceEqual(_regolazione.Chiavi))
         {
            return;
         }
      }

      _regolazione.Cambia(r => r is TrasformazioneOcio o ? come(o) : r);
   }

   protected override void AggiornaParte()
   {
      foreach (SceltaOcio scelta in Tutte)
      {
         scelta.Aggiorna();
      }
   }

   internal override void AggiornaTesti()
   {
      AggiornaParte();
      base.AggiornaTesti();
   }

   private IEnumerable<SceltaOcio> Tutte => [Configurazione, Tipo, .. _spazi, .. _schermo, .. _cdl, .. _nominata];

   #endregion

   #region Configurazione e tipo

   /// <summary>I file di configurazione usati per ultimi</summary>
   public Func<IReadOnlyList<string>> Recenti { get; set; } = () => [];

   private IReadOnlyList<VoceMenu> VociConfigurazione(TrasformazioneOcio adesso)
   {
      string[] recenti = [.. Recenti()];
      if (adesso.Configurazione.Percorso is string percorso && !recenti.Contains(percorso))
      {
         recenti = [percorso, .. recenti];
      }

      return
      [
         .. ConfigurazioniIncluse.Nomi.Select(n => Una(n, n, Lingua.Istanza.T("regolazione.ocio.configurazione." + n))), VoceMenu.Separatore,
         .. recenti.Length > 0 ? [.. recenti.Select(p => Una(Path.GetFileNameWithoutExtension(p), p, p)), VoceMenu.Separatore] : Array.Empty<VoceMenu>(),
         Comando("layer.adjustment.ocio.loadConfig", Puo), Comando("layer.adjustment.ocio.defaultConfig", Ha, PerLeNuove)
      ];

      VoceMenu Una(string titolo, string riferimento, string suggerimento) => new()
      {
         Titolo = VoceMenu.Letterale(titolo), Suggerimento = suggerimento, Attiva = Puo, Spuntata = FileConfigurazioni.Riferimento(adesso.Configurazione) == riferimento, Comando = new RelayCommand(() => UsaConfigurazione(riferimento))
      };
   }

   /// <summary>I livelli nuovi cominciano con la configurazione di adesso</summary>
   public bool PerLeNuove => Valori?.Configurazione.Equals(ConfigurazioniIncluse.PerLeNuove) == true;

   private void UsaConfigurazione(string riferimento)
   {
      if (FileConfigurazioni.Trova(riferimento) is ConfigurazioneColore configurazione)
      {
         UsaConfigurazione(configurazione);
      }
      else
      {
         _regolazione.Avvisa(Lingua.Istanza.F("regolazione.ocio.configurazione.persa", riferimento));
      }
   }

   /// <summary>Le scelte che la configurazione nuova non ha si tolgono; le altre restano</summary>
   internal void UsaConfigurazione(ConfigurazioneColore configurazione) => Cambia(o => o.Con(configurazione));

   private string? DescriviConfigurazione() => Valori?.Configurazione is not ConfigurazioneColore c ? null
      : string.Join("\n", new[] { Lingua.Istanza.T(Chiave + ".configurazione.suggerimento", "Da dove vengono spazi, schermi e trasformazioni"), c.Percorso, PrimaRiga(c.Descrizione) }.Where(t => !string.IsNullOrEmpty(t)));

   private static string NomeTipo(TipoTrasformazione tipo) => tipo switch
   {
      TipoTrasformazione.Schermo => Lingua.Istanza.T("regolazione.ocio.tipo.schermo", "Schermo"),
      TipoTrasformazione.Cdl => Lingua.Istanza.T("regolazione.ocio.tipo.cdl", "Correzione CDL"),
      TipoTrasformazione.Nominata => Lingua.Istanza.T("regolazione.ocio.tipo.nominata", "Con un nome"),
      _ => Lingua.Istanza.T("regolazione.ocio.tipo.spazi", "Spazio di colore")
   };

   private IReadOnlyList<VoceMenu> VociTipo(TrasformazioneOcio adesso) =>
      [.. Enum.GetValues<TipoTrasformazione>().Select(t => Voce(NomeTipo(t), adesso.Tipo == t, o => o with { Tipo = t }, Lingua.Istanza.T("regolazione.ocio.tipo." + t.ToString().ToLowerInvariant() + ".suggerimento")))];

   #endregion

   #region Spazi, schermi e trasformazioni

   //Con un ruolo si dice anche lo spazio che è adesso
   private static string Spazio(TrasformazioneOcio o, string nome) => nome.Length == 0 ? DaScegliere
      : o.Configurazione.Ruoli.FirstOrDefault(r => r.Ruolo == nome) is { Ruolo: not null } ruolo ? $"{ruolo.Ruolo} ({ruolo.Spazio.Nome})" : nome;

   private string? DescriviSpazio(Func<TrasformazioneOcio, string> quale) => Valori is TrasformazioneOcio o ? Descritta(o.Configurazione.Spazio(quale(o))?.Descrizione) : null;

   private static string? Descritta(string? descrizione) => string.IsNullOrEmpty(descrizione) ? null : Accorciata(descrizione);

   private static string PrimaRiga(string testo) => testo.Split('\n')[0].Trim();

   //Un suggerimento non copre mezzo schermo
   private static string Accorciata(string testo)
   {
      const int Righe = 12, Lunga = 110;
      string[] righe = [.. testo.Split('\n').Select(r => r.TrimEnd()).SelectMany(r => r.Length == 0 ? [r] : r.Chunk(Lunga).Select(p => new string(p)))];
      return string.Join('\n', righe.Take(Righe)) + (righe.Length > Righe ? "\n…" : string.Empty);
   }

   //Prima i ruoli, poi le famiglie una dentro l'altra come le scrive la configurazione
   private IReadOnlyList<VoceMenu> VociSpazi(TrasformazioneOcio adesso, string scelto, Func<TrasformazioneOcio, string, TrasformazioneOcio> con)
   {
      ConfigurazioneColore c = adesso.Configurazione;
      return
      [
         .. c.Ruoli.Select(r => Uno($"{r.Ruolo} ({r.Spazio.Nome})", r.Ruolo, r.Spazio.Descrizione)),
         .. c.Ruoli.Count > 0 ? [VoceMenu.Separatore] : Array.Empty<VoceMenu>(),
         .. InFamiglie(c.SpaziMostrati, s => s.Famiglia, s => Uno(s.Nome, s.Nome, s.Descrizione), c.Separatore)
      ];

      VoceMenu Uno(string titolo, string nome, string descrizione) =>
         Voce(titolo, string.Equals(nome, scelto, StringComparison.OrdinalIgnoreCase), o => o.Configurazione.Spazio(nome) is null ? o : con(o, nome), Descritta(descrizione));
   }

   private static List<VoceMenu> InFamiglie<T>(IEnumerable<T> tutti, Func<T, string> famiglia, Func<T, VoceMenu> voce, char separatore)
   {
      return Livello(tutti.Select(t => (famiglia(t).Split(separatore, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), voce(t))), 0);

      static List<VoceMenu> Livello(IEnumerable<(string[] Famiglia, VoceMenu Voce)> voci, int quale)
      {
         List<VoceMenu> qui = [];
         foreach (IGrouping<string?, (string[], VoceMenu Voce)> gruppo in voci.GroupBy(v => v.Famiglia.ElementAtOrDefault(quale)))
         {
            if (gruppo.Key is string nome)
            {
               List<VoceMenu> dentro = Livello(gruppo, quale + 1);
               qui.Add(new() { Titolo = VoceMenu.Letterale(nome), Voci = dentro, Parziale = dentro.Any(v => v.Segnata) });
            }
            else
            {
               qui.AddRange(gruppo.Select(v => v.Voce));
            }
         }

         return qui;
      }
   }

   //Con uno schermo nuovo la visione resta, se ce l'ha anche lui; altrimenti la sua prima
   private IReadOnlyList<VoceMenu> VociSchermi(TrasformazioneOcio adesso) => [.. adesso.Configurazione.Schermi.Select(s => Voce(s.Nome, s.Nome == adesso.Schermo, o => o.Configurazione.Schermo(s.Nome) is not SchermoColore suo ? o
      : o with { Schermo = suo.Nome, Visione = (o.Configurazione.Visione(suo.Nome, o.Visione) ?? suo.Visioni.FirstOrDefault())?.Nome ?? string.Empty }))];

   private IReadOnlyList<VoceMenu> VociVisioni(TrasformazioneOcio adesso) => [.. (adesso.Configurazione.Schermo(adesso.Schermo)?.Visioni ?? []).Select(v =>
      Voce(v.Nome, v.Nome == adesso.Visione, o => o.Configurazione.Visione(o.Schermo, v.Nome) is null ? o : o with { Visione = v.Nome }, Descritta(v.Descrizione)))];

   private IReadOnlyList<VoceMenu> VociNominate(TrasformazioneOcio adesso) => adesso.Configurazione.Nominate.Count == 0 ? [new() { Titolo = Lingua.Istanza.T(Chiave + ".nominata.nessuna", "Nessuna in questa configurazione"), Attiva = false }]
      : InFamiglie(adesso.Configurazione.Nominate, n => n.Famiglia, n => Voce(n.Nome, n.Nome == adesso.Nominata, o => o.Configurazione.Nominata(n.Nome) is null ? o : o with { Nominata = n.Nome }, Descritta(n.Descrizione)), adesso.Configurazione.Separatore);

   private VoceMenu Voce(string titolo, bool scelta, Func<TrasformazioneOcio, TrasformazioneOcio> come, string? suggerimento = null) =>
      new() { Titolo = VoceMenu.Letterale(titolo), Spuntata = scelta, Attiva = Puo, Suggerimento = suggerimento, Comando = new RelayCommand(() => Cambia(come)) };

   private VoceMenu Comando(string id, bool attiva, bool spuntata = false)
   {
      Catalogo.Funzione? funzione = Catalogo.CatalogoFunzioni.Trova(id);
      return new() { Titolo = Lingua.Istanza.T("regolazione.ocio.voce." + id[(id.LastIndexOf('.') + 1)..], funzione?.Titolo ?? id), Icona = funzione?.Icona, Attiva = attiva, Spuntata = spuntata, Comando = new RelayCommand(() => _regolazione.Esegui(id)) };
   }

   /// <summary>Ingresso e uscita si scambiano, o la trasformazione cambia verso</summary>
   [RelayCommand]
   private void Inverti() => _regolazione.Esegui("layer.adjustment.ocio.flip");

   internal void CambiaVerso() => Cambia(o => o.Contraria);

   #endregion

   #region CDL

   /// <summary>Quanto si moltiplica</summary>
   public CampoRegolazione Pendenza { get; }

   /// <summary>Quanto si somma</summary>
   public CampoRegolazione Somma { get; }

   /// <summary>A quanto si eleva</summary>
   public CampoRegolazione Potenza { get; }

   /// <summary>Quanto sono vivi i colori</summary>
   public CampoRegolazione Saturazione { get; }

   public bool CanaleRgb { get => _canale == CanaleToni.Rgb; set => ScegliCanale(value, CanaleToni.Rgb); }

   public bool CanaleRosso { get => _canale == CanaleToni.Rosso; set => ScegliCanale(value, CanaleToni.Rosso); }

   public bool CanaleVerde { get => _canale == CanaleToni.Verde; set => ScegliCanale(value, CanaleToni.Verde); }

   public bool CanaleBlu { get => _canale == CanaleToni.Blu; set => ScegliCanale(value, CanaleToni.Blu); }

   //Quello che si stava scrivendo vale per il canale di prima
   private void ScegliCanale(bool si, CanaleToni canale)
   {
      if (si && canale != _canale)
      {
         _regolazione.ConfermaInSospeso();
         _canale = canale;
         _regolazione.AltroValore();
         _regolazione.Aggiorna();
      }
   }

   //Tutti insieme: la media, e cambiandola i canali tengono la distanza che hanno
   private static double Di(Colore c, CanaleToni canale) => canale switch { CanaleToni.Rosso => c.R, CanaleToni.Verde => c.G, CanaleToni.Blu => c.B, _ => Math.Round((c.R + c.G + c.B) / 3, ValoriCdl.Decimali) };

   private static Colore Con(Colore c, CanaleToni canale, double v)
   {
      double sposta = v - Di(c, CanaleToni.Rgb);
      return canale switch
      {
         CanaleToni.Rosso => c with { R = v }, CanaleToni.Verde => c with { G = v }, CanaleToni.Blu => c with { B = v },
         _ => c.R == c.G && c.G == c.B ? new(v, v, v) : sposta == 0 ? c : c.Tutti(x => x + sposta)
      };
   }

   private static string NomeCorrezione(TrasformazioneOcio o) => o.Raccolta?.Correzioni is { } tutte && tutte.Select((c, i) => (c, i)).FirstOrDefault(p => ValoriCdl.Di(p.c) == o.Cdl) is { c: not null } trovata ? Titolo(trovata.c, trovata.i)
      : o.Cdl == ValoriCdl.Neutri ? Lingua.Istanza.T("regolazione.ocio.correzione.nessuna", "Nessuna") : Lingua.Istanza.T("regolazione.livelli.pronti.personale", "Personale");

   private static string Titolo(CorrezioneCdl c, int posto) => c.Nome.Length > 0 ? c.Nome : Lingua.Istanza.F("regolazione.ocio.correzione.numero", posto + 1);

   private IReadOnlyList<VoceMenu> VociCorrezioni(TrasformazioneOcio adesso) =>
   [
      Voce(Lingua.Istanza.T(Chiave + ".correzione.nessuna", "Nessuna"), adesso.Cdl == ValoriCdl.Neutri, o => o with { Cdl = ValoriCdl.Neutri }), VoceMenu.Separatore,
      .. adesso.Raccolta is RaccoltaCdl raccolta
         ? [new VoceMenu { Titolo = VoceMenu.Letterale(raccolta.File), Attiva = false }, .. raccolta.Correzioni.Select((c, i) => Voce(Titolo(c, i), ValoriCdl.Di(c) == adesso.Cdl, o => o with { Cdl = ValoriCdl.Di(c), Raccolta = raccolta }, Descritta(c.Descrizione))), VoceMenu.Separatore]
         : Array.Empty<VoceMenu>(),
      Comando("layer.adjustment.ocio.loadCdl", Puo), Comando("layer.adjustment.ocio.exportCdl", Ha)
   ];

   /// <summary>Usa la prima correzione di un file, e tiene le altre nell'elenco</summary>
   internal void UsaCdl(RaccoltaCdl raccolta) => Cambia(o => o with { Tipo = TipoTrasformazione.Cdl, Raccolta = raccolta, Cdl = ValoriCdl.Di(raccolta.Correzioni[0]) });

   #endregion

   #region Contagocce

   //I colori li dice la configurazione: di contagocce non ce ne sono
   protected override RegolazioneLivello DalColore(RegolazioneLivello valori, PuntoToni punto, SKColor colore) => valori;

   protected override string Descrivi(PuntoToni punto) => string.Empty;

   protected override IBrush TintaDi(PuntoToni punto) => Brushes.Transparent;

   public override void UsaContagocce(PuntoToni punto) => _regolazione.Avvisa(Lingua.Istanza.T(Chiave + ".contagocce.nessuno", "Trasformazione OpenColorIO non ha contagocce: i colori li dice la configurazione"));

   #endregion

   /// <summary>Le voci di Trasformazione OpenColorIO nel menu ☰</summary>
   public IReadOnlyList<VoceMenu> VociMenu(Func<string, bool, VoceMenu> voce)
   {
      VoceMenu dithering = voce("layer.adjustment.ocio.dither", Puo), nuove = voce("layer.adjustment.ocio.defaultConfig", Ha);
      dithering.Spuntata = Dithering;
      nuove.Spuntata = PerLeNuove;
      return
      [
         voce("layer.adjustment.ocio.flip", PuoInvertire), dithering, VoceMenu.Separatore, voce("layer.adjustment.ocio.loadConfig", Puo), nuove, VoceMenu.Separatore,
         voce("layer.adjustment.ocio.loadCdl", Puo), voce("layer.adjustment.ocio.exportCdl", ConCdl), VoceMenu.Separatore
      ];
   }
}
