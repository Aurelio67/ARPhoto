using ARPhoto.Catalogo;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using ARPhoto.ViewModels.Documenti;
using Serilog;
using SkiaSharp;

namespace ARPhoto.ViewModels;

/// <summary>
/// I livelli di riempimento: Nuovo livello di riempimento, Opzioni contenuto livello e Rasterizza. Il colore, la sfumatura o il pattern si provano sul quadro e nei pannelli mentre si scelgono,
/// e valgono alla conferma, in una sola operazione; annullando non resta niente
/// </summary>
public sealed partial class MainWindowViewModel
{
   /// <summary>La finestra mostra Nuovo livello per un riempimento (stato del documento, nome proposto): restituisce le scelte, o null</summary>
   public event Func<StatoDocumento, string, bool, Task<OpzioniNuovoLivello?>>? RichiestaNuovoRiempimento;

   /// <summary>La finestra mostra la scelta del colore di un riempimento, con il contagocce sul quadro del documento: vero se si conferma</summary>
   public event Func<SceltaTintaViewModel, DocumentoViewModel, Task<bool>>? RichiestaTinta;

   /// <summary>La finestra mostra la scelta della sfumatura di un riempimento, che si può trascinare sul quadro del documento: vero se si conferma</summary>
   public event Func<SceltaSfumaturaViewModel, DocumentoViewModel, Task<bool>>? RichiestaSfumatura;

   /// <summary>La finestra mostra la scelta del pattern di un riempimento, che si può trascinare sul quadro del documento: vero se si conferma</summary>
   public event Func<SceltaPatternViewModel, DocumentoViewModel, Task<bool>>? RichiestaPattern;

   private void InizializzaRiempimento()
   {
      //Dal pannello si sceglie subito il contenuto; con Alt, prima nome, metodo e opacità
      _factory.Livelli.NuovaTinta = () => _ = NuovaTinta(conFinestra: AltSullaVoce);
      _factory.Livelli.NuovaSfumatura = () => _ = NuovaSfumatura(conFinestra: AltSullaVoce);
      _factory.Livelli.NuovoPattern = () => _ = NuovoPattern(conFinestra: AltSullaVoce);
      _factory.Proprieta.Gradiente.Elenco = () => new ElencoSfumatureViewModel(_impostazioni.Impostazioni, _impostazioni.Salva);
      _factory.Proprieta.Gradiente.Usa = (documento, come) => CambiaRiempimento<RiempimentoSfumatura>(documento, Lingua.Istanza.T("cronologia.modificaSfumatura", "Modifica riempimento sfumatura"), come);
      _factory.Proprieta.Pattern.Elenco = () => new ElencoPatternViewModel(_impostazioni.Impostazioni, _impostazioni.Salva);
      _factory.Proprieta.Pattern.Usa = (documento, come) => CambiaRiempimento<RiempimentoPattern>(documento, Lingua.Istanza.T("cronologia.modificaPattern", "Modifica riempimento pattern"), come);
      _factory.Proprieta.ColoriRecenti = () => ColoreRecente.Elenco(_impostazioni.Impostazioni);
      _factory.Proprieta.UsaTinta = colore =>
      {
         if (DocumentoPerCronologia is DocumentoViewModel documento)
         {
            CambiaTinta(documento, colore);
         }
      };
   }

   /// <summary>Comandi dei livelli di riempimento; false se la funzione non è di questa parte</summary>
   private bool EseguiRiempimento(Funzione funzione)
   {
      switch (funzione.Id)
      {
         case "layer.newFillLayer.tintaUnita":
            _ = NuovaTinta(conFinestra: !AltSullaVoce);
            return true;
         case "layer.newFillLayer.sfumatura":
            _ = NuovaSfumatura(conFinestra: !AltSullaVoce);
            return true;
         case "layer.newFillLayer.pattern":
            _ = NuovoPattern(conFinestra: !AltSullaVoce);
            return true;
         case "layer.contentOptions":
            _ = CambiaContenuto();
            return true;
         case "layer.rasterize.riempimento" or "layer.rasterize.livello" or "layer.rasterize.tuttiILivelli":
            Rasterizza(funzione.Id);
            return true;
      }

      return false;
   }

   /// <summary>Un livello di riempimento nuovo: prima, se serve, nome, metodo e opacità, poi il contenuto</summary>
   /// <param name="nome">Il nome proposto, con {0} al posto del numero</param>
   /// <param name="scegli">La scelta del contenuto: riceve la maschera del livello e chi lo aggiunge a uno stato; vero se si è confermato</param>
   /// <param name="conMaschera">Nasce con una maschera bianca; null = come dicono le opzioni dei riempimenti. La passano solo le regolazioni, che hanno un'opzione loro</param>
   /// <param name="ritaglia">Senza la finestra nasce ritagliato sul livello sotto, se c'è</param>
   private async Task NuovoRiempimento(bool conFinestra, string nome, Func<DocumentoViewModel, MascheraLivello?, Func<StatoDocumento, RiempimentoLivello, StatoDocumento>, Task<bool>> scegli,
      bool? conMaschera = null, bool ritaglia = false)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      OpzioniNuovoLivello? opzioni = new(NuovoLivello.NomeProposto(stato, nome)) { Colore = GruppiLivelli.ColoreDelGruppo(stato), Ritaglio = ritaglia };
      if (conFinestra && RichiestaNuovoRiempimento is not null)
      {
         opzioni = await RichiestaNuovoRiempimento(stato, opzioni.Nome, conMaschera is not null);
      }

      if (opzioni is null || documento.Documento.Stato != stato)
      {
         return;
      }

      //La stessa maschera per ogni prova e per il livello confermato: non cambia mai
      MascheraLivello? maschera = conMaschera ?? _impostazioni.Impostazioni.PannelloLivelli.MaschereRiempimento ? MascheraLivello.Uniforme(stato.Larghezza, stato.Altezza, 255) : null;
      //Anche il livello è sempre lo stesso, o a ogni scelta il pannello ne vedrebbe uno nuovo
      long id = 0;
      bool attiva = documento.MascheraAttiva;
      documento.LavoraSullaMaschera(false);
      if (!await scegli(documento, maschera, Nuovo))
      {
         documento.LavoraSullaMaschera(attiva);
      }

      StatoDocumento Nuovo(StatoDocumento s, RiempimentoLivello contenuto)
      {
         StatoDocumento nuovo = RiempimentoLivelli.Nuovo(s, opzioni, contenuto, maschera);
         id = id == 0 ? nuovo.LivelloAttivo!.Id : id;
         return MascheraLivelli.Cambia(nuovo, [nuovo.IndiceAttivo], l => l with { Id = id });
      }
   }

   private Task NuovaTinta(bool conFinestra) => NuovoRiempimento(conFinestra, Lingua.Istanza.T("riempimento.tinta.nome", "Tinta unita {0}"), (documento, _, nuovo) => ScegliTinta(documento,
      ColoreRecente.Elenco(_impostazioni.Impostazioni) is [ColoreRecente primo, ..] ? new SKColor(primo.Colore.R, primo.Colore.G, primo.Colore.B) : SKColors.Black,
      Lingua.Istanza.T("riempimento.tinta.scegli", "Colore della tinta unita"), documento.Documento.Stato, nuovo, Lingua.Istanza.T("cronologia.nuovaTinta", "Nuova tinta unita"), "layer.newFillLayer.tintaUnita"));

   private Task NuovaSfumatura(bool conFinestra) => NuovoRiempimento(conFinestra, Lingua.Istanza.T("riempimento.sfumatura.nome", "Sfumatura {0}"), (documento, maschera, nuovo) => ScegliSfumatura(documento,
      (_impostazioni.Impostazioni.RiempimentoSfumatura ?? new()).Sana(riempimento: true), Lingua.Istanza.T("riempimento.sfumatura.scegli", "Riempimento sfumatura"), maschera, nuovo,
      Lingua.Istanza.T("cronologia.nuovaSfumatura", "Nuovo riempimento sfumatura"), "layer.newFillLayer.sfumatura"));

   private Task NuovoPattern(bool conFinestra) => NuovoRiempimento(conFinestra, Lingua.Istanza.T("riempimento.pattern.nome", "Pattern {0}"), (documento, maschera, nuovo) => ScegliPattern(documento,
      (_impostazioni.Impostazioni.RiempimentoPattern ?? new()).Sana(), Lingua.Istanza.T("riempimento.pattern.scegli", "Riempimento pattern"), maschera, nuovo,
      Lingua.Istanza.T("cronologia.nuovoPattern", "Nuovo riempimento pattern"), "layer.newFillLayer.pattern"));

   /// <summary>Opzioni contenuto livello: il contenuto dei livelli di riempimento selezionati dello stesso tipo del più alto, tutti insieme. Si parte da quello suo</summary>
   private async Task CambiaContenuto()
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      IReadOnlyList<int> indici = RiempimentoLivelli.Simili(stato);
      if (indici.Count == 0)
      {
         Messaggio = MotivoNoContenuto(stato);
         return;
      }

      Livello livello = stato.Livelli[indici[^1]];
      if (livello.Contenuto is RegolazioneLivello)
      {
         VaiRegolazione(scrivi: OpzioniRegolazioni.SelezionaParametro);
         return;
      }

      //Si sceglie guardando l'immagine, non la maschera
      documento.MostraMaschera(VistaMaschera.Nessuna);
      switch (livello.Contenuto)
      {
         case TintaUnita tinta:
            _ = await ScegliTinta(documento, tinta.Colore,
               indici.Count == 1 ? Lingua.Istanza.F("riempimento.tinta.scegliDi", livello.Nome) : Lingua.Istanza.F("riempimento.tinta.scegliPiu", indici.Count),
               RiempimentoLivelli.Senza(stato, indici), Cambia, Lingua.Istanza.T("cronologia.modificaTinta", "Modifica tinta unita"), "layer.contentOptions");
            break;
         case RiempimentoSfumatura sfumatura:
            _ = await ScegliSfumatura(documento, sfumatura.Stesura,
               indici.Count == 1 ? Lingua.Istanza.F("riempimento.sfumatura.scegliDi", livello.Nome) : Lingua.Istanza.F("riempimento.sfumatura.scegliPiu", indici.Count),
               livello.Maschera, Cambia, Lingua.Istanza.T("cronologia.modificaSfumatura", "Modifica riempimento sfumatura"), "layer.contentOptions");
            break;
         case RiempimentoPattern pattern:
            _ = await ScegliPattern(documento, pattern.Stesura,
               indici.Count == 1 ? Lingua.Istanza.F("riempimento.pattern.scegliDi", livello.Nome) : Lingua.Istanza.F("riempimento.pattern.scegliPiu", indici.Count),
               livello.Maschera, Cambia, Lingua.Istanza.T("cronologia.modificaPattern", "Modifica riempimento pattern"), "layer.contentOptions");
            break;
      }

      StatoDocumento Cambia(StatoDocumento s, RiempimentoLivello contenuto) => RiempimentoLivelli.Cambia(s, indici, contenuto);
   }

   //Un colore scelto direttamente nel pannello Proprietà
   private void CambiaTinta(DocumentoViewModel documento, SKColor colore)
   {
      StatoDocumento stato = documento.Documento.Stato;
      IReadOnlyList<int> indici = RiempimentoLivelli.Di<TintaUnita>(stato);
      if (indici.Count == 0)
      {
         Messaggio = MotivoNoContenuto(stato);
         return;
      }

      Modifica(documento, Lingua.Istanza.T("cronologia.modificaTinta", "Modifica tinta unita"), "layer.contentOptions", s => RiempimentoLivelli.Cambia(s, indici, new TintaUnita(colore)), indici);
      ColoreRecente.Ricorda(_impostazioni.Impostazioni, colore);
      _impostazioni.Salva();
      _factory.Proprieta.AggiornaTinta();
   }

   //Una voce della sfumatura o del pattern cambiata nel pannello Proprietà: ogni livello tiene le altre sue
   private void CambiaRiempimento<T>(DocumentoViewModel documento, string nome, Func<StatoDocumento, IReadOnlyList<int>, StatoDocumento> come) where T : RiempimentoLivello
   {
      StatoDocumento stato = documento.Documento.Stato;
      IReadOnlyList<int> indici = RiempimentoLivelli.Di<T>(stato);
      if (indici.Count == 0)
      {
         Messaggio = MotivoNoContenuto(stato);
         return;
      }

      Modifica(documento, nome, "layer.contentOptions", s => come(s, indici), indici);
   }

   /// <summary>La finestra del colore, con le prove sul quadro e nei pannelli. Vero se si è confermato</summary>
   /// <param name="senza">Il documento senza il riempimento, per il contagocce</param>
   /// <param name="con">Il documento con quel riempimento</param>
   private async Task<bool> ScegliTinta(DocumentoViewModel documento, SKColor iniziale, string titolo, StatoDocumento senza, Func<StatoDocumento, RiempimentoLivello, StatoDocumento> con, string nome, string idFunzione)
   {
      if (RichiestaTinta is null)
      {
         return false;
      }

      bool scoperto = false;
      SceltaTintaViewModel? scelta = null;
      using ProvaRiempimento prova = new(documento, s => con(s, new TintaUnita(scelta!.Scelto)), () => scoperto ? senza : null);
      using (scelta = new(iniziale, _impostazioni.Impostazioni, _ => prova.Aggiorna(), senza.Unisci, scopri =>
      {
         scoperto = scopri;
         prova.Aggiorna();
      }) { Titolo = titolo })
      {
         prova.Mostra();
         if (!await RichiestaTinta(scelta, documento))
         {
            return false;
         }

         prova.Ferma();
         Modifica(documento, nome, idFunzione, s => con(s, new TintaUnita(scelta.Scelto)));
         ColoreRecente.Ricorda(_impostazioni.Impostazioni, scelta.Scelto);
         _impostazioni.Salva();
         _factory.Proprieta.AggiornaTinta();
         return true;
      }
   }

   /// <summary>La finestra della sfumatura, con le prove sul quadro e nei pannelli. Vero se si è confermato; il prossimo riempimento partirà da questa</summary>
   /// <param name="maschera">Quella del livello, su cui la sfumatura si può misurare</param>
   /// <param name="con">Il documento con quel riempimento</param>
   private async Task<bool> ScegliSfumatura(DocumentoViewModel documento, StesuraSfumatura iniziale, string titolo, MascheraLivello? maschera, Func<StatoDocumento, RiempimentoLivello, StatoDocumento> con, string nome, string idFunzione)
   {
      if (RichiestaSfumatura is null)
      {
         return false;
      }

      StatoDocumento stato = documento.Documento.Stato;
      SceltaSfumaturaViewModel? scelta = null;
      using ProvaRiempimento prova = new(documento, s => con(s, new RiempimentoSfumatura(scelta!.Scelta)));
      scelta = new(iniziale, new SKSizeI(stato.Larghezza, stato.Altezza), s => new RiempimentoSfumatura(s).Misurato(stato.Larghezza, stato.Altezza, maschera),
         new ElencoSfumatureViewModel(_impostazioni.Impostazioni, _impostazioni.Salva), prova.Aggiorna) { Titolo = titolo };
      prova.Mostra();
      if (!await RichiestaSfumatura(scelta, documento))
      {
         return false;
      }

      prova.Ferma();
      Modifica(documento, nome, idFunzione, s => con(s, new RiempimentoSfumatura(scelta.Scelta)));
      _impostazioni.Impostazioni.RiempimentoSfumatura = scelta.Scelta.AlCentro();
      _impostazioni.Salva();
      return true;
   }

   /// <summary>La finestra del pattern, con le prove sul quadro e nei pannelli. Vero se si è confermato; il prossimo riempimento partirà da questo</summary>
   /// <param name="maschera">Quella del livello, da cui il pattern può cominciare</param>
   /// <param name="con">Il documento con quel riempimento</param>
   private async Task<bool> ScegliPattern(DocumentoViewModel documento, StesuraPattern iniziale, string titolo, MascheraLivello? maschera, Func<StatoDocumento, RiempimentoLivello, StatoDocumento> con, string nome, string idFunzione)
   {
      if (RichiestaPattern is null)
      {
         return false;
      }

      SceltaPatternViewModel? scelta = null;
      using ProvaRiempimento prova = new(documento, s => con(s, new RiempimentoPattern(scelta!.Scelta)));
      scelta = new(iniziale, maschera, new ElencoPatternViewModel(_impostazioni.Impostazioni, _impostazioni.Salva), prova.Aggiorna) { Titolo = titolo };
      prova.Mostra();
      if (!await RichiestaPattern(scelta, documento))
      {
         return false;
      }

      prova.Ferma();
      Modifica(documento, nome, idFunzione, s => con(s, new RiempimentoPattern(scelta.Scelta)));
      ArchivioPattern.Aggiorna(_impostazioni.Impostazioni, () => _impostazioni.Impostazioni.RiempimentoPattern = scelta.Scelta.DaCapo());
      _impostazioni.Salva();
      return true;
   }

   /// <summary>Un riempimento che si sta scegliendo, sul quadro e nei pannelli: si vede sempre l'ultima scelta, e chiudendo torna il documento</summary>
   /// <param name="con">Il documento con la scelta di adesso</param>
   /// <param name="quadro">Che cosa mostrare sul quadro al posto della prova; null = la prova</param>
   private sealed class ProvaRiempimento : IDisposable
   {
      private readonly DocumentoViewModel _documento;
      private readonly Func<StatoDocumento, StatoDocumento> _con;
      private readonly Func<StatoDocumento?>? _quadro;
      private readonly StatoDocumento _stato;
      private readonly HashSet<SKBitmap> _sue;
      private readonly Action<StatoDocumento?> _aggiorna;

      //I pixel dipinti per la prova che si vede: non sono del documento
      private List<SKBitmap> _dipinti = [];
      private bool _ferma;

      public ProvaRiempimento(DocumentoViewModel documento, Func<StatoDocumento, StatoDocumento> con, Func<StatoDocumento?>? quadro = null)
      {
         _documento = documento;
         _con = con;
         _quadro = quadro;
         _stato = documento.Documento.Stato;
         _sue = [.. _stato.Bitmap];
         _aggiorna = SoloUltima<StatoDocumento>(_ => Mostra());
      }

      /// <summary>La scelta è cambiata: si mostra appena c'è tempo</summary>
      public void Aggiorna() => _aggiorna(null);

      public void Mostra()
      {
         if (_ferma)
         {
            return;
         }

         try
         {
            StatoDocumento prova = _con(_stato);
            _documento.MostraInCorso(prova, _quadro?.Invoke() ?? prova);
            Libera([.. prova.Livelli.Where(l => l.Contenuto is not null && !_sue.Contains(l.Pixel)).Select(l => l.Pixel).Distinct()]);
         }
         catch (OutOfMemoryException ex)
         {
            Log.Warning(ex, "Prova del riempimento non mostrata");
         }
      }

      /// <summary>Confermato: quello che si vede resta finché il documento non è cambiato, ma non si aggiorna più</summary>
      public void Ferma() => _ferma = true;

      //Dopo l'operazione: così il quadro non torna un attimo com'era
      public void Dispose()
      {
         _ferma = true;
         _documento.MostraInCorso(null, null);
         Libera([]);
      }

      private void Libera(List<SKBitmap> nuovi)
      {
         _dipinti.ForEach(b => b.Dispose());
         _dipinti = nuovi;
      }
   }

   private void Rasterizza(string idFunzione)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      bool tutti = idFunzione == "layer.rasterize.tuttiILivelli";
      IReadOnlyList<int> indici = RiempimentoLivelli.Rasterizzabili(stato, tutti);
      if (indici.Count == 0)
      {
         Messaggio = MotivoNoRasterizza(stato, tutti);
         return;
      }

      Modifica(documento, idFunzione switch
      {
         "layer.rasterize.riempimento" => Lingua.Istanza.T("cronologia.rasterizza.riempimento", "Rasterizza riempimento"),
         "layer.rasterize.livello" when indici.Count == 1 => Lingua.Istanza.T("cronologia.rasterizza.livello", "Rasterizza livello"),
         _ => Lingua.Istanza.T("cronologia.rasterizza.livelli", "Rasterizza livelli")
      }, idFunzione, s => RiempimentoLivelli.Rasterizza(s, indici));
      Messaggio = indici.Count == 1 ? Lingua.Istanza.F("riempimento.rasterizzato", stato.Livelli[indici[0]].Nome) : Lingua.Istanza.F("riempimento.rasterizzati", indici.Count);
   }

   /// <summary>Perché dei livelli selezionati non si può cambiare il contenuto: nessuno, non di riempimento o bloccati</summary>
   internal static string MotivoNoContenuto(StatoDocumento stato) =>
      stato.Selezionati.Count == 0 ? MotivoNoElimina(stato)
      : stato.Selezionati.FirstOrDefault(i => stato.Livelli[i].Contenuto is not null, -1) is >= 0 and int bloccato ? Lingua.Istanza.F("riempimento.bloccato", stato.Livelli[bloccato].Nome)
      : Lingua.Istanza.T("riempimento.nessuno", "Serve un livello di riempimento: gli altri non hanno un contenuto da scegliere");

   private static string MotivoNoRasterizza(StatoDocumento stato, bool tutti) =>
      !tutti && stato.Selezionati.Count == 0 ? MotivoNoElimina(stato)
      : (tutti ? Enumerable.Range(0, stato.Livelli.Count) : GruppiLivelli.ConContenuto(stato, stato.Selezionati)).FirstOrDefault(i => stato.Livelli[i].Contenuto is not null, -1) is >= 0 and int bloccato
         ? Lingua.Istanza.F("riempimento.bloccato", stato.Livelli[bloccato].Nome)
      : tutti ? Lingua.Istanza.T("riempimento.giaTutti", "I livelli del documento sono già tutti di pixel") : Lingua.Istanza.T("riempimento.giaPixel", "I livelli selezionati sono già di pixel");

   /// <summary>Prima di aprire il menu: le voci dei riempimenti secondo i livelli selezionati</summary>
   private static void AggiornaVociRiempimento(VoceMenu voce, Funzione funzione, StatoDocumento? stato)
   {
      switch (funzione.Id)
      {
         case "layer.newFillLayer.tintaUnita" or "layer.newFillLayer.sfumatura" or "layer.newFillLayer.pattern":
            voce.Attiva = stato is not null;
            break;
         case "layer.contentOptions":
            voce.Attiva = stato is not null && RiempimentoLivelli.Modificabili(stato).Count > 0;
            break;
         case "layer.rasterize.riempimento" or "layer.rasterize.livello" or "layer.rasterize.tuttiILivelli":
            voce.Attiva = stato is not null && RiempimentoLivelli.Rasterizzabili(stato, funzione.Id == "layer.rasterize.tuttiILivelli").Count > 0;
            break;
      }
   }
}
