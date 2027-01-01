using Avalonia.Media;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using ARPhoto.ViewModels.Documenti;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.ViewModels;

/// <summary>I comandi dei livelli tonali, delle curve e dell'esposizione: canali, contagocce, come si scelgono i valori automatici, i valori salvati e i loro file</summary>
public sealed partial class MainWindowViewModel
{
   //Come si scelgono i valori automatici finché il programma è aperto; nelle impostazioni ci sono quelli della prossima volta
   private OpzioniToni _toni = new();

   /// <summary>La finestra mostra come si scelgono i valori automatici: vero se si conferma</summary>
   public event Func<OpzioniToniViewModel, Task<bool>>? RichiestaOpzioniToni;

   /// <summary>La finestra chiede un colore, da quello di adesso e con quel titolo; null se si rinuncia</summary>
   public event Func<Color, string, Task<Color?>>? RichiestaColoreToni;

   /// <summary>La finestra chiede un nome, con quel titolo e proponendone uno; null se si rinuncia</summary>
   public event Func<string, string, Task<string?>>? RichiestaNomeToni;

   /// <summary>La finestra chiede un file di valori, con quel titolo e della regolazione che si vede: da leggere se il nome proposto è null, altrimenti da scrivere; null se si rinuncia</summary>
   public event Func<string, string?, ParteRegolazioneViewModel, Task<string?>>? RichiestaFileToni;

   private void EseguiToni(string idFunzione)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      ProprietaRegolazioneViewModel regolazione = _factory.Proprieta.Regolazione;
      if (idFunzione.StartsWith("layer.adjustment.channel.", StringComparison.Ordinal) && regolazione.Tonalita.Ha)
      {
         //Gli stessi tasti scelgono i canali, o le prime fasce di tinte
         EseguiTonalita(idFunzione);
         return;
      }

      if (idFunzione.StartsWith("layer.adjustment.channel.", StringComparison.Ordinal) && regolazione.Bilanciamento.Ha)
      {
         //O le fasce di toni
         EseguiBilanciamento(idFunzione);
         return;
      }

      if (idFunzione.StartsWith("layer.adjustment.channel.", StringComparison.Ordinal) && regolazione.BiancoENero.Ha)
      {
         //O i campi dei colori
         EseguiBiancoENero(idFunzione);
         return;
      }

      if (idFunzione.StartsWith("layer.adjustment.channel.", StringComparison.Ordinal) && regolazione.Miscelatore.Ha)
      {
         //O il canale da rifare
         EseguiMiscelatore(idFunzione);
         return;
      }

      if (idFunzione.StartsWith("layer.adjustment.channel.", StringComparison.Ordinal) && regolazione.Selettivo.Ha)
      {
         //O i gruppi di colori
         EseguiSelettivo(idFunzione);
         return;
      }

      if (idFunzione == "layer.adjustment.autoOptions" || idFunzione.StartsWith("layer.adjustment.channel.", StringComparison.Ordinal))
      {
         if (regolazione.ACanali is CanaliRegolazioneViewModel canali)
         {
            EseguiCanali(documento, canali, idFunzione);
         }
         else
         {
            Messaggio = Lingua.Istanza.T("regolazione.livelli.nessuno", "Serve un livello di regolazione Livelli o Curve");
         }

         return;
      }

      if (regolazione.Parte is not ParteRegolazioneViewModel toni)
      {
         Messaggio = Lingua.Istanza.T("regolazione.parte.nessuna", "Serve un livello di regolazione Livelli, Curve, Esposizione, Tonalità/saturazione, Bilanciamento colore, Bianco e nero, Filtro fotografico, Miscelatore canale, Ricerca colore, Colore selettivo, Colore e vividezza, Chiarezza e rimozione foschia, Grana o Trasformazione OpenColorIO");
         return;
      }

      switch (idFunzione)
      {
         case "layer.adjustment.preset.save":
            _ = SalvaPredefinitoToni(toni);
            break;
         case "layer.adjustment.preset.delete":
            _ = EliminaPredefinitoToni(toni);
            break;
         case "layer.adjustment.preset.load":
            _ = CaricaToni(documento, toni);
            break;
         case "layer.adjustment.preset.export":
            _ = EsportaToni(toni);
            break;
         case "layer.adjustment.dropper.black" or "layer.adjustment.dropper.gray" or "layer.adjustment.dropper.white":
            if (RegolazioniDaCambiare(documento).Count > 0)
            {
               _factory.MostraPannello("proprieta");
               toni.UsaContagocce(idFunzione switch { "layer.adjustment.dropper.black" => PuntoToni.Nero, "layer.adjustment.dropper.white" => PuntoToni.Bianco, _ => PuntoToni.Grigio });
            }

            break;
      }
   }

   private void EseguiCanali(DocumentoViewModel documento, CanaliRegolazioneViewModel toni, string idFunzione)
   {
      switch (idFunzione)
      {
         case "layer.adjustment.autoOptions":
            _ = OpzioniAutomatiche(documento);
            break;
         case "layer.adjustment.channel.reset":
            if (RegolazioniDaCambiare(documento).Count > 0)
            {
               toni.RipristinaCanale();
            }

            break;
         default:
            _factory.MostraPannello("proprieta");
            toni.ScegliCanale(idFunzione switch
            {
               "layer.adjustment.channel.red" => CanaleToni.Rosso,
               "layer.adjustment.channel.green" => CanaleToni.Verde,
               "layer.adjustment.channel.blue" => CanaleToni.Blu,
               _ => CanaleToni.Rgb
            });
            break;
      }
   }

   /// <summary>Come si scelgono i valori automatici: ogni scelta si vede sul quadro e, confermando, i livelli prendono quei valori</summary>
   private async Task OpzioniAutomatiche(DocumentoViewModel documento)
   {
      if (RichiestaOpzioniToni is null || RegolazioniDaCambiare(documento) is not { Count: > 0 } indici)
      {
         return;
      }

      StatoDocumento prima = documento.Documento.Stato;
      ProprietaRegolazioneViewModel regolazione = _factory.Proprieta.Regolazione;
      Func<StatoDocumento, int, ToniSotto> misurati = (regolazione.ACanali ?? regolazione.Toni).Toni;
      bool finita = false;
      Action<OpzioniToni> mostra = SoloUltima<OpzioniToni>(opzioni =>
      {
         if (!finita)
         {
            documento.MostraAnteprima(opzioni is null ? null : RegolazioneLivelli.Automatiche(prima, indici, opzioni, misurati));
         }
      });
      try
      {
         OpzioniToniViewModel finestra = new(_toni, opzioni => mostra(opzioni!));
         finestra.Mostra();
         if (await RichiestaOpzioniToni(finestra))
         {
            _toni = finestra.Opzioni;
            if (finestra.Predefinite)
            {
               CambiaOpzioneRegolazioni(o => o.Toni = _toni);
            }

            regolazione.AggiornaTesti();
            if (documento.Documento.Stato == prima)
            {
               ApplicaAutomatici(documento, indici, prima, RegolazioneLivelli.Automatiche(prima, indici, _toni, misurati));
            }
         }
      }
      finally
      {
         finita = true;
         documento.MostraAnteprima(null);
      }
   }

   /// <summary>Il colore a cui porta un contagocce: resta anche la prossima volta</summary>
   private async Task CambiaDestinazioneContagocce(PuntoToni punto)
   {
      SkiaSharp.SKColor adesso = _toni.Destinazione(punto);
      string titolo = punto switch
      {
         PuntoToni.Nero => Lingua.Istanza.T("opzioniToni.colore.ombre", "Colore delle ombre"),
         PuntoToni.Bianco => Lingua.Istanza.T("opzioniToni.colore.luci", "Colore delle luci"),
         _ => Lingua.Istanza.T("opzioniToni.colore.mezziToni", "Colore dei mezzi toni")
      };
      if (RichiestaColoreToni is not null && await RichiestaColoreToni(Color.FromRgb(adesso.Red, adesso.Green, adesso.Blue), titolo) is Color colore)
      {
         SkiaSharp.SKColor nuovo = new(colore.R, colore.G, colore.B);
         _toni = _toni.ConDestinazione(punto, nuovo);
         CambiaOpzioneRegolazioni(o => o.Toni = o.Toni.ConDestinazione(punto, nuovo));
         _factory.Proprieta.Regolazione.AggiornaTesti();
      }
   }

   private async Task SalvaPredefinitoToni(ParteRegolazioneViewModel toni)
   {
      _factory.Proprieta.Regolazione.ConfermaInSospeso();
      string titolo = Lingua.Istanza.T(toni.Chiave + ".salva");
      if (toni.Attuali is RicercaColore { Tabella: null })
      {
         Messaggio = Lingua.Istanza.T("regolazione.ricerca.salva.niente", "Prima scegli o carica una tabella");
         return;
      }

      if (toni.Attuali is not RegolazioneLivello valori || RichiestaNomeToni is null
          || await RichiestaNomeToni(titolo, toni.NomeProposto) is not string nome)
      {
         return;
      }

      if (toni.Salvati().Any(p => string.Equals(p.Nome, nome, StringComparison.CurrentCultureIgnoreCase)) && RichiestaConferma is not null
          && !await RichiestaConferma(titolo, Lingua.Istanza.F("regolazione.livelli.salva.esiste", nome)))
      {
         return;
      }

      CambiaOpzioneRegolazioni(o =>
      {
         switch (valori)
         {
            case LivelliTonali livelli:
               Metti(o.PredefinitiToni, PredefinitoToni.Di(nome, livelli), p => p.Nome);
               break;
            case CurveTonali curve:
               Metti(o.PredefinitiCurve, new(nome, curve.Canali), p => p.Nome);
               break;
            case EsposizioneLuce esposizione:
               Metti(o.PredefinitiEsposizione, PredefinitoEsposizione.Di(nome, esposizione), p => p.Nome);
               break;
            case TonalitaColori tonalita:
               Metti(o.PredefinitiTonalita, PredefinitoTonalita.Di(nome, tonalita), p => p.Nome);
               break;
            case BilanciamentoColore bilanciamento:
               Metti(o.PredefinitiBilanciamento, PredefinitoBilanciamento.Di(nome, bilanciamento), p => p.Nome);
               break;
            case BiancoENero biancoENero:
               Metti(o.PredefinitiBiancoENero, PredefinitoBiancoENero.Di(nome, biancoENero), p => p.Nome);
               break;
            case FiltroFotografico filtro:
               Metti(o.PredefinitiFiltro, PredefinitoFiltro.Di(nome, filtro), p => p.Nome);
               break;
            case MiscelatoreCanale miscelatore:
               Metti(o.PredefinitiMiscela, PredefinitoMiscela.Di(nome, miscelatore), p => p.Nome);
               break;
            case ColoreSelettivo selettivo:
               Metti(o.PredefinitiSelettivo, PredefinitoSelettivo.Di(nome, selettivo), p => p.Nome);
               break;
            case ColoreVividezza colore:
               Metti(o.PredefinitiColore, PredefinitoColore.Di(nome, colore), p => p.Nome);
               break;
            case ChiarezzaFoschia chiarezza:
               Metti(o.PredefinitiChiarezza, PredefinitoChiarezza.Di(nome, chiarezza), p => p.Nome);
               break;
            case GranaImmagine grana:
               Metti(o.PredefinitiGrana, PredefinitoGrana.Di(nome, grana), p => p.Nome);
               break;
            case TrasformazioneOcio ocio:
               Metti(o.PredefinitiOcio, PredefinitoOcio.Di(nome, ocio), p => p.Nome);
               break;
            case RicercaColore ricerca:
               ArchivioTabelle.Aggiorna(o.PredefinitiRicerca, () => Metti(o.PredefinitiRicerca, PredefinitoRicerca.Di(nome, ricerca), p => p.Nome));
               break;
         }
      });
      toni.Aggiorna();
      Messaggio = Lingua.Istanza.F("regolazione.livelli.salva.fatto", nome);

      //Al posto di quello con lo stesso nome, se c'è
      static void Metti<T>(List<T> salvati, T nuovo, Func<T, string> nomeDi)
      {
         int posto = salvati.FindIndex(p => string.Equals(nomeDi(p), nomeDi(nuovo), StringComparison.CurrentCultureIgnoreCase));
         if (posto >= 0)
         {
            salvati[posto] = nuovo;
         }
         else
         {
            salvati.Add(nuovo);
         }
      }
   }

   private async Task EliminaPredefinitoToni(ParteRegolazioneViewModel toni)
   {
      if (toni.Salvato is not string nome)
      {
         Messaggio = Lingua.Istanza.T("regolazione.livelli.elimina.nessuno", "Si eliminano solo i predefiniti salvati da te: prima sceglilo dall'elenco");
         return;
      }

      if (RichiestaConferma is null || await RichiestaConferma(Lingua.Istanza.T("layer.adjustment.preset.delete", "Elimina predefinito"), Lingua.Istanza.F("regolazione.livelli.elimina.domanda", nome)))
      {
         CambiaOpzioneRegolazioni(o => _ = toni.Attuali switch
         {
            CurveTonali => o.PredefinitiCurve.RemoveAll(p => p.Nome == nome),
            EsposizioneLuce => o.PredefinitiEsposizione.RemoveAll(p => p.Nome == nome),
            TonalitaColori => o.PredefinitiTonalita.RemoveAll(p => p.Nome == nome),
            BilanciamentoColore => o.PredefinitiBilanciamento.RemoveAll(p => p.Nome == nome),
            BiancoENero => o.PredefinitiBiancoENero.RemoveAll(p => p.Nome == nome),
            FiltroFotografico => o.PredefinitiFiltro.RemoveAll(p => p.Nome == nome),
            MiscelatoreCanale => o.PredefinitiMiscela.RemoveAll(p => p.Nome == nome),
            ColoreSelettivo => o.PredefinitiSelettivo.RemoveAll(p => p.Nome == nome),
            ColoreVividezza => o.PredefinitiColore.RemoveAll(p => p.Nome == nome),
            ChiarezzaFoschia => o.PredefinitiChiarezza.RemoveAll(p => p.Nome == nome),
            GranaImmagine => o.PredefinitiGrana.RemoveAll(p => p.Nome == nome),
            TrasformazioneOcio => o.PredefinitiOcio.RemoveAll(p => p.Nome == nome),
            RicercaColore => TogliTabella(o, nome),
            _ => o.PredefinitiToni.RemoveAll(p => p.Nome == nome)
         });
         toni.Aggiorna();
      }

      static int TogliTabella(OpzioniRegolazioni o, string nome)
      {
         int prima = o.PredefinitiRicerca.Count;
         ArchivioTabelle.Aggiorna(o.PredefinitiRicerca, () => o.PredefinitiRicerca.RemoveAll(p => p.Nome == nome));
         return prima - o.PredefinitiRicerca.Count;
      }
   }

   private async Task CaricaToni(DocumentoViewModel documento, ParteRegolazioneViewModel toni)
   {
      string titolo = Lingua.Istanza.T(toni.Chiave + ".carica");
      if (RegolazioniDaCambiare(documento).Count == 0 || RichiestaFileToni is null || await RichiestaFileToni(titolo, null, toni) is not string percorso)
      {
         return;
      }

      try
      {
         toni.Usa(toni.Leggi(percorso));
         Messaggio = Lingua.Istanza.F("regolazione.livelli.carica.fatto", Path.GetFileName(percorso));
      }
      catch (FileNotFoundException ex) when (toni.Attuali is TrasformazioneOcio && ex.FileName is string configurazione)
      {
         Log.Warning(ex, "Manca la configurazione di {File}", percorso);
         Avviso?.Invoke(titolo, Lingua.Istanza.F("regolazione.ocio.carica.manca", Path.GetFileName(percorso), configurazione));
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
      {
         Log.Warning(ex, "Valori della regolazione non letti da {File}", percorso);
         Avviso?.Invoke(titolo, Lingua.Istanza.F(toni.Chiave + ".carica.errore", Path.GetFileName(percorso)));
      }
   }

   private async Task EsportaToni(ParteRegolazioneViewModel toni)
   {
      _factory.Proprieta.Regolazione.ConfermaInSospeso();
      string titolo = Lingua.Istanza.T(toni.Chiave + ".esporta");
      if (toni.Attuali is not RegolazioneLivello valori || RichiestaFileToni is null || await RichiestaFileToni(titolo, toni.Predefinito, toni) is not string percorso)
      {
         return;
      }

      try
      {
         toni.Scrivi(percorso, valori);
         Messaggio = Lingua.Istanza.F("regolazione.livelli.salva.fatto", Path.GetFileName(percorso));
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         Log.Warning(ex, "Valori della regolazione non salvati in {File}", percorso);
         Avviso?.Invoke(titolo, Lingua.Istanza.F("contorno.salva.errore", Path.GetFileName(percorso)));
      }
   }
}
