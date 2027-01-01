using ARPhoto.Localizzazione;
using ARPhoto.Enums;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using ARPhoto.Servizi.Aggiornamenti;
using ARPhoto.Servizi.Salvataggio;
using ARPhoto.ViewModels;
using ARPhoto.ViewModels.Dock;
using ARPhoto.ViewModels.Documenti;
using ARPhoto.ViewModels.Pannelli;
using Microsoft.Extensions.Configuration;

namespace ARPhoto.Anteprima;

/// <summary>
/// Dati di esempio per l'anteprima XAML dell'IDE (Design.DataContext nelle View).
/// L'anteprima non passa da Program.Main: niente Host, quindi i ViewModel si creano qui a mano.
/// Il compilatore XAML toglie le proprietà Design.* dall'applicazione vera: questa classe si usa solo nell'anteprima.
/// </summary>
public static class DatiAnteprima
{
   /// <summary>Finestra principale con un documento aperto, così si vede l'area di lavoro e non la Home</summary>
   public static MainWindowViewModel Finestra
   {
      get
      {
         MainWindowViewModel vm = NuovaFinestra();
         vm.NuovoDocumentoCommand.Execute(vm.Predefiniti[0]);
         return vm;
      }
   }

   /// <summary>Finestra senza documenti: la Home</summary>
   public static MainWindowViewModel Home => NuovaFinestra();

   public static DocumentoViewModel Documento => DocumentoViewModel.Nuovo(Lingua.Istanza.F("documento.senzaTitolo", 1), 1920, 1080, 72);

   /// <summary>Finestra Nuovo con qualche recente e un predefinito personale</summary>
   public static NuovoDocumentoViewModel NuovoDocumento => new(PredefinitiDocumento.Rapidi[0].Formato, Lingua.Istanza.F("documento.senzaTitolo", 1),
      [PredefinitiDocumento.Rapidi[0].Formato, PredefinitiDocumento.Stampa[0].Formato with { Sfondo = Enums.ContenutoSfondo.Trasparente }],
      [PredefinitiDocumento.Social[1].Formato with { Nome = "Locandina negozio" }], [], []);

   /// <summary>Un pannello segnaposto con descrizione e contenuti previsti</summary>
   /// <summary>Opzioni TIFF di un documento di esempio (finestra delle opzioni dei formati)</summary>
   public static OpzioniFormato OpzioniFormato =>
      SalvataggioImmagini.Di(Enums.FormatoSalvataggio.Tiff).Opzioni!(ImmagineDaSalvare.Da(Documento.Documento), "esempio.tif");

   /// <summary>Pulizia di un documento con un livello pieno e due vuoti</summary>
   public static PuliziaLivelliViewModel PuliziaLivelli
   {
      get
      {
         StatoDocumento stato = Documento.Documento.Stato;
         for (int i = 1; i <= 3; i++)
         {
            stato = NuovoLivello.Aggiungi(stato, new OpzioniNuovoLivello(Lingua.Istanza.F("livello.nome", i)) { Metodo = MetodoFusione.Sovrapponi, RiempiNeutro = i == 2 });
         }

         return new PuliziaLivelliViewModel(stato, new OpzioniPulizia());
      }
   }

   /// <summary>Una versione nuova da scaricare</summary>
   public static AggiornamentiViewModel Aggiornamenti => new(new AggiornamentiService(new ConfigurationBuilder().Build()), new ImpostazioniService())
   {
      Ultima = new VersionePubblicata(new Version(9, 9, 9), "• Una funzione nuova\n• Un errore corretto", "• A new feature\n• A fixed bug", new Uri("https://github.com/Aurelio67/ARPhoto/releases"), null, 60 * 1048576, null),
      Stato = StatoAggiornamento.Disponibile
   };

   public static PannelloViewModel Pannello => PannelloDellaDisposizione("canali");

   public static RoadmapViewModel Roadmap => (RoadmapViewModel)PannelloDellaDisposizione("roadmap");

   /// <summary>Cronologia di un documento di esempio con un'istantanea e qualche operazione, una annullata</summary>
   public static CronologiaViewModel Cronologia
   {
      get
      {
         CronologiaViewModel cronologia = (CronologiaViewModel)PannelloDellaDisposizione("cronologia");
         DocumentoViewModel documento = DocumentoViewModel.Nuovo(Lingua.Istanza.F("documento.senzaTitolo", 1), 640, 480, 72);
         documento.Documento.Esegui("Rotazione 180°", "image.rotation.180", s => RotazioneImmagine.Applica(s, TipoRotazione.Ruota180));
         documento.Documento.Esegui("Rifletti quadro orizzontale", "image.rotation.riflettiQuadroOrizzontale", s => RotazioneImmagine.Applica(s, TipoRotazione.RiflettiOrizzontale));
         documento.Documento.Cronologia.Annulla();
         cronologia.Documento = documento;
         return cronologia;
      }
   }

   /// <summary>Pannello Livelli di un documento di esempio con tre livelli, uno nascosto e uno, con la maschera, in un gruppo</summary>
   public static LivelliViewModel Livelli
   {
      get
      {
         LivelliViewModel livelli = (LivelliViewModel)PannelloDellaDisposizione("livelli");
         DocumentoViewModel documento = DocumentoViewModel.Nuovo(Lingua.Istanza.F("documento.senzaTitolo", 1), 640, 480, 72);
         documento.Documento.Esegui("Livelli", null, s => s
            .ConLivello(new Livello(Lingua.Istanza.F("livello.nome", 1), StatoDocumento.NuovaBitmap(640, 480), false) { Visibile = false, Effetti = EffettiLivello.Nessuno.Con(new SovrapposizioneColore()) })
            .ConLivello(new Livello(Lingua.Istanza.F("livello.nome", 2), StatoDocumento.NuovaBitmap(640, 480), false) { Opacita = 0.6, Riempimento = 0.8, Metodo = MetodoFusione.Moltiplica, Blocchi = BlocchiLivello.Posizione, Maschera = MascheraLivello.Uniforme(640, 480, 255) }));
         documento.Documento.Esegui("Gruppo", null, s => GruppiLivelli.Raggruppa(s, new OpzioniNuovoLivello(Lingua.Istanza.F("gruppo.nome", 1)) { Metodo = MetodoFusione.Attraversa }));
         documento.Documento.ApriGruppi([documento.Documento.Stato.IndiceAttivo], true);
         livelli.Documento = documento;
         return livelli;
      }
   }

   /// <summary>Pannello Proprietà con la maschera di uno dei livelli di esempio</summary>
   public static ProprietaViewModel Proprieta
   {
      get
      {
         ProprietaViewModel proprieta = (ProprietaViewModel)PannelloDellaDisposizione("proprieta");
         DocumentoViewModel documento = DocumentoViewModel.Nuovo(Lingua.Istanza.F("documento.senzaTitolo", 1), 640, 480, 72);
         documento.Documento.Esegui("Livello", null, s => s.ConLivello(new Livello(Lingua.Istanza.F("livello.nome", 1), StatoDocumento.NuovaBitmap(640, 480), false)
         {
            Maschera = MascheraLivello.Uniforme(640, 480, 255) with { Densita = 80 }
         }));
         proprieta.Documento = documento;
         return proprieta;
      }
   }

   /// <summary>La sfumatura di un livello di riempimento nel pannello Proprietà</summary>
   public static ProprietaSfumaturaViewModel ProprietaSfumatura
   {
      get
      {
         ProprietaViewModel proprieta = (ProprietaViewModel)PannelloDellaDisposizione("proprieta");
         DocumentoViewModel documento = DocumentoViewModel.Nuovo(Lingua.Istanza.F("documento.senzaTitolo", 1), 640, 480, 72);
         documento.Documento.Esegui("Sfumatura", null, s => RiempimentoLivelli.Nuovo(s, new OpzioniNuovoLivello(Lingua.Istanza.F("riempimento.sfumatura.nome", 1)), new RiempimentoSfumatura(new()), null));
         proprieta.Documento = documento;
         return proprieta.Gradiente;
      }
   }

   /// <summary>Il pattern di un livello di riempimento nel pannello Proprietà</summary>
   public static ProprietaPatternViewModel ProprietaPattern
   {
      get
      {
         ProprietaViewModel proprieta = (ProprietaViewModel)PannelloDellaDisposizione("proprieta");
         DocumentoViewModel documento = DocumentoViewModel.Nuovo(Lingua.Istanza.F("documento.senzaTitolo", 1), 640, 480, 72);
         documento.Documento.Esegui("Pattern", null, s => RiempimentoLivelli.Nuovo(s, new OpzioniNuovoLivello(Lingua.Istanza.F("riempimento.pattern.nome", 1)), new RiempimentoPattern(new()), null));
         proprieta.Documento = documento;
         return proprieta.Pattern;
      }
   }

   /// <summary>I valori di un livello di regolazione nel pannello Proprietà</summary>
   public static ProprietaRegolazioneViewModel ProprietaRegolazione
   {
      get
      {
         ProprietaViewModel proprieta = (ProprietaViewModel)PannelloDellaDisposizione("proprieta");
         DocumentoViewModel documento = DocumentoViewModel.Nuovo(Lingua.Istanza.F("documento.senzaTitolo", 1), 640, 480, 72);
         documento.Documento.Esegui("Regolazione", null, s => RiempimentoLivelli.Nuovo(s, new OpzioniNuovoLivello(Lingua.Istanza.F("regolazione.luminosita.nome", 1)), new LuminositaContrasto(20, 10), null));
         proprieta.Documento = documento;
         return proprieta.Regolazione;
      }
   }

   /// <summary>I livelli tonali nel pannello Proprietà</summary>
   public static ToniRegolazioneViewModel ToniRegolazione
   {
      get
      {
         ProprietaRegolazioneViewModel regolazione = ProprietaRegolazione;
         regolazione.Cambia(_ => LivelliTonali.Neutri with { Rgb = new(20, 1.2, 235) });
         return regolazione.Toni;
      }
   }

   /// <summary>Le curve nel pannello Proprietà</summary>
   public static CurveRegolazioneViewModel CurveRegolazione
   {
      get
      {
         ProprietaRegolazioneViewModel regolazione = ProprietaRegolazione;
         regolazione.Cambia(_ => CurveTonali.Predefiniti[^1].Valori);
         return regolazione.Curve;
      }
   }

   /// <summary>L'esposizione nel pannello Proprietà</summary>
   public static EsposizioneRegolazioneViewModel EsposizioneRegolazione
   {
      get
      {
         ProprietaRegolazioneViewModel regolazione = ProprietaRegolazione;
         regolazione.Cambia(_ => new EsposizioneLuce(1, -0.01, 1.2));
         return regolazione.Esposizione;
      }
   }

   /// <summary>Tonalità/saturazione nel pannello Proprietà</summary>
   public static TonalitaRegolazioneViewModel TonalitaRegolazione
   {
      get
      {
         ProprietaRegolazioneViewModel regolazione = ProprietaRegolazione;
         regolazione.Cambia(_ => TonalitaColori.Neutri with { Tutte = new(20, 10, 0) });
         return regolazione.Tonalita;
      }
   }

   /// <summary>Bilanciamento colore nel pannello Proprietà</summary>
   public static BilanciamentoRegolazioneViewModel BilanciamentoRegolazione
   {
      get
      {
         ProprietaRegolazioneViewModel regolazione = ProprietaRegolazione;
         regolazione.Cambia(_ => BilanciamentoColore.Neutri with { Mezzitoni = new(20, 0, -20) });
         return regolazione.Bilanciamento;
      }
   }

   /// <summary>Bianco e nero nel pannello Proprietà</summary>
   public static BiancoENeroRegolazioneViewModel BiancoENeroRegolazione
   {
      get
      {
         ProprietaRegolazioneViewModel regolazione = ProprietaRegolazione;
         regolazione.Cambia(_ => BiancoENero.Neutri with { ConTinta = true });
         return regolazione.BiancoENero;
      }
   }

   /// <summary>Un filtro fotografico nel pannello Proprietà</summary>
   public static FiltroRegolazioneViewModel FiltroRegolazione
   {
      get
      {
         ProprietaRegolazioneViewModel regolazione = ProprietaRegolazione;
         regolazione.Cambia(_ => FiltroFotografico.Neutri);
         return regolazione.Filtro;
      }
   }

   /// <summary>Un miscelatore canale nel pannello Proprietà</summary>
   public static MiscelatoreRegolazioneViewModel MiscelatoreRegolazione
   {
      get
      {
         ProprietaRegolazioneViewModel regolazione = ProprietaRegolazione;
         regolazione.Cambia(_ => MiscelatoreCanale.Neutri);
         return regolazione.Miscelatore;
      }
   }

   /// <summary>Un colore selettivo nel pannello Proprietà</summary>
   public static SelettivoRegolazioneViewModel SelettivoRegolazione
   {
      get
      {
         ProprietaRegolazioneViewModel regolazione = ProprietaRegolazione;
         regolazione.Cambia(_ => ColoreSelettivo.Iniziale with { Rossi = new(-20, 0, 30, 0) });
         return regolazione.Selettivo;
      }
   }

   /// <summary>Un colore e vividezza nel pannello Proprietà</summary>
   public static ColoreRegolazioneViewModel ColoreRegolazione
   {
      get
      {
         ProprietaRegolazioneViewModel regolazione = ProprietaRegolazione;
         regolazione.Cambia(_ => new ColoreVividezza(20, -5, 30));
         return regolazione.Colore;
      }
   }

   /// <summary>Una chiarezza e rimozione foschia nel pannello Proprietà</summary>
   public static ChiarezzaRegolazioneViewModel ChiarezzaRegolazione
   {
      get
      {
         ProprietaRegolazioneViewModel regolazione = ProprietaRegolazione;
         regolazione.Cambia(_ => new ChiarezzaFoschia(25, 40));
         return regolazione.Chiarezza;
      }
   }

   /// <summary>Una grana nel pannello Proprietà</summary>
   public static GranaRegolazioneViewModel GranaRegolazione
   {
      get
      {
         ProprietaRegolazioneViewModel regolazione = ProprietaRegolazione;
         regolazione.Cambia(_ => new GranaImmagine(40, 35, 60, 1234));
         return regolazione.Grana;
      }
   }

   /// <summary>Una trasformazione OpenColorIO nel pannello Proprietà</summary>
   public static OcioRegolazioneViewModel OcioRegolazione
   {
      get
      {
         ProprietaRegolazioneViewModel regolazione = ProprietaRegolazione;
         regolazione.Cambia(_ => TrasformazioneOcio.Nuova(Modello.Ocio.ConfigurazioniIncluse.PerLeNuove) with { Tipo = TipoTrasformazione.Cdl });
         return regolazione.Ocio;
      }
   }

   /// <summary>Una ricerca colore nel pannello Proprietà</summary>
   public static RicercaRegolazioneViewModel RicercaRegolazione
   {
      get
      {
         ProprietaRegolazioneViewModel regolazione = ProprietaRegolazione;
         regolazione.Cambia(_ => RicercaColore.Neutri.Con(TabelleIncluse.Tutte[0]));
         return regolazione.Ricerca;
      }
   }

   /// <summary>Una mappa sfumatura nel pannello Proprietà</summary>
   public static MappaRegolazioneViewModel MappaRegolazione
   {
      get
      {
         ProprietaRegolazioneViewModel regolazione = ProprietaRegolazione;
         regolazione.Cambia(_ => MappaSfumatura.Iniziale);
         return regolazione.Mappa;
      }
   }

   /// <summary>Il pannello Regolazioni</summary>
   public static RegolazioniViewModel Regolazioni => (RegolazioniViewModel)PannelloDellaDisposizione("regolazioni");

   /// <summary>La finestra del pattern di un livello di riempimento</summary>
   public static SceltaPatternViewModel PatternRiempimento => new(new(), null, new ElencoPatternViewModel(new Impostazioni()), () => { });

   /// <summary>La finestra della sfumatura di un livello di riempimento</summary>
   public static SceltaSfumaturaViewModel SfumaturaRiempimento => new(new(), new SkiaSharp.SKSizeI(640, 480), _ => SkiaSharp.SKRectI.Create(640, 480), new ElencoSfumatureViewModel(new Impostazioni()), () => { });

   /// <summary>Pannello Stili con quelli inclusi</summary>
   public static StiliViewModel Stili
   {
      get
      {
         StiliViewModel stili = (StiliViewModel)PannelloDellaDisposizione("stili");
         stili.Elenco = new ElencoStiliViewModel(new Impostazioni());
         return stili;
      }
   }

   /// <summary>L'opacità dei livelli di esempio</summary>
   public static CampoNumerico CampoNumerico => Livelli.Opacita;

   /// <summary>La finestra Scala effetti, su un documento senza effetti</summary>
   public static ScalaEffettiViewModel ScalaEffetti => new(Livelli.Documento!.Documento.Stato);

   /// <summary>Opzioni della cronologia predefinite (finestra Opzioni cronologia)</summary>
   public static OpzioniCronologia OpzioniCronologia => new();

   /// <summary>I pannelli nascono con la disposizione, con icona, titolo e contenuti</summary>
   private static PannelloViewModel PannelloDellaDisposizione(string id)
   {
      ARPhotoDockFactory factory = new();
      _ = factory.CreateLayout();
      return factory.Pannelli.First(p => p.Id == id);
   }

   private static MainWindowViewModel NuovaFinestra()
   {
      ImpostazioniService impostazioni = new();
      return new MainWindowViewModel(impostazioni, new ARPhotoDockFactory(), new FileRecentiService(impostazioni), Aggiornamenti);
   }
}
