using Avalonia.Threading;
using ARPhoto.Catalogo;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.ViewModels;

/// <summary>I livelli di regolazione: si aggiungono con i valori di partenza, che non cambiano niente, e si regolano nel pannello Proprietà</summary>
public sealed partial class MainWindowViewModel
{
   private OpzioniRegolazioni OpzioniRegolazioni => _impostazioni.Impostazioni.Regolazioni;

   private void InizializzaRegolazioni()
   {
      _factory.Livelli.NuovaRegolazione = id => _ = NuovaRegolazione(id, conFinestra: AltSullaVoce);
      _factory.Livelli.SostituisciRegolazione = SostituisciRegolazione;
      _factory.Regolazioni.Nuova = id => _ = NuovaRegolazione(id, conFinestra: AltSullaVoce);
      _factory.Regolazioni.Comando = id => Esegui(CatalogoFunzioni.Trova(id));
      _factory.Regolazioni.Opzioni = OpzioniRegolazioni;
      ProprietaRegolazioneViewModel regolazione = _factory.Proprieta.Regolazione;
      regolazione.SelezionaParametro = () => OpzioniRegolazioni.SelezionaParametro;
      regolazione.Usa = CambiaRegolazione;
      regolazione.Sostituisci = SostituisciRegolazione;
      foreach (ParteRegolazioneViewModel parte in regolazione.Parti)
      {
         if (parte is CanaliRegolazioneViewModel canali)
         {
            canali.Opzioni = () => _toni;
            canali.MostraTaglio = () => OpzioniRegolazioni.MostraTaglio;
            canali.CambiaDestinazione = punto => _ = CambiaDestinazioneContagocce(punto);
         }

         parte.ContagocceSpento = suggerimento => Messaggio = Messaggio == suggerimento ? string.Empty : Messaggio;
      }

      regolazione.Toni.Salvati = () => OpzioniRegolazioni.PredefinitiToni.Select(p => (p.Nome, (RegolazioneLivello?)p.Valori()));
      regolazione.Curve.Salvati = () => OpzioniRegolazioni.PredefinitiCurve.Select(p => (p.Nome, (RegolazioneLivello?)p.Valori()));
      regolazione.Esposizione.Salvati = () => OpzioniRegolazioni.PredefinitiEsposizione.Select(p => (p.Nome, (RegolazioneLivello?)p.Valori()));
      regolazione.Tonalita.Salvati = () => OpzioniRegolazioni.PredefinitiTonalita.Select(p => (p.Nome, (RegolazioneLivello?)p.Valori()));
      regolazione.Bilanciamento.Salvati = () => OpzioniRegolazioni.PredefinitiBilanciamento.Select(p => (p.Nome, (RegolazioneLivello?)p.Valori()));
      regolazione.BiancoENero.Salvati = () => OpzioniRegolazioni.PredefinitiBiancoENero.Select(p => (p.Nome, (RegolazioneLivello?)p.Valori()));
      regolazione.BiancoENero.SubitoSullImmagine = () => OpzioniRegolazioni.BiancoENeroSullImmagine;
      regolazione.BiancoENero.ChiediColore = (prima, titolo, prova) => RichiestaColoreTinte?.Invoke(prima, titolo, prova) ?? Task.FromResult<Avalonia.Media.Color?>(null);
      regolazione.Filtro.Salvati = () => OpzioniRegolazioni.PredefinitiFiltro.Select(p => (p.Nome, (RegolazioneLivello?)p.Valori()));
      regolazione.Filtro.ChiediColore = (prima, titolo, prova) => RichiestaColoreTinte?.Invoke(prima, titolo, prova) ?? Task.FromResult<Avalonia.Media.Color?>(null);
      regolazione.Miscelatore.Salvati = () => OpzioniRegolazioni.PredefinitiMiscela.Select(p => (p.Nome, (RegolazioneLivello?)p.Valori()));
      regolazione.Ricerca.Salvati = () => OpzioniRegolazioni.PredefinitiRicerca.Select(p => (p.Nome, (RegolazioneLivello?)p.Valori()));
      regolazione.Selettivo.Salvati = () => OpzioniRegolazioni.PredefinitiSelettivo.Select(p => (p.Nome, (RegolazioneLivello?)p.Valori()));
      regolazione.Colore.Salvati = () => OpzioniRegolazioni.PredefinitiColore.Select(p => (p.Nome, (RegolazioneLivello?)p.Valori()));
      regolazione.Chiarezza.Salvati = () => OpzioniRegolazioni.PredefinitiChiarezza.Select(p => (p.Nome, (RegolazioneLivello?)p.Valori()));
      regolazione.Grana.Salvati = () => OpzioniRegolazioni.PredefinitiGrana.Select(p => (p.Nome, (RegolazioneLivello?)p.Valori()));
      InizializzaOcio(regolazione.Ocio);
      regolazione.Selettivo.SubitoSullImmagine = () => OpzioniRegolazioni.SelettivoSullImmagine;
      regolazione.Tonalita.SubitoSullImmagine = () => OpzioniRegolazioni.TonalitaSullImmagine;
      regolazione.Tonalita.ChiediColore = (prima, titolo, prova) => RichiestaColoreTinte?.Invoke(prima, titolo, prova) ?? Task.FromResult<Avalonia.Media.Color?>(null);
      regolazione.Curve.Vista = () => OpzioniRegolazioni.Curve;
      InizializzaMappa(regolazione.Mappa);
      _toni = OpzioniRegolazioni.Toni.NeiLimiti();
      //Con un altro strumento il quadro torna suo
      PropertyChanged += (_, e) =>
      {
         if (e.PropertyName == nameof(StrumentoAttivo))
         {
            foreach (ParteRegolazioneViewModel parte in regolazione.Parti)
            {
               parte.LasciaContagocce();
            }
         }
      };
   }

   /// <summary>Esc: annulla quello che un contagocce, o lo strumento sull'immagine, del pannello Proprietà sta provando, o lo spegne; falso se non ce n'è uno acceso</summary>
   public bool AnnullaContagocce() => _factory.Proprieta.Regolazione.Parti.Any(p => p.AnnullaContagocce());

   /// <summary>Comandi dei livelli di regolazione; false se la funzione non è di questa parte</summary>
   private bool EseguiRegolazioni(Funzione funzione)
   {
      ProprietaRegolazioneViewModel regolazione = _factory.Proprieta.Regolazione;
      switch (funzione.Id)
      {
         case "layer.newAdjustmentLayer.luminositaContrasto" or "layer.newAdjustmentLayer.livelli" or "layer.newAdjustmentLayer.curve" or "layer.newAdjustmentLayer.esposizione" or "layer.newAdjustmentLayer.vividezza"
              or "layer.newAdjustmentLayer.tonalitaSaturazione" or "layer.newAdjustmentLayer.bilanciamentoColore" or "layer.newAdjustmentLayer.biancoENero" or "layer.newAdjustmentLayer.filtroFotografico" or "layer.newAdjustmentLayer.miscelatoreCanale"
              or "layer.newAdjustmentLayer.ricercaColore" or "layer.newAdjustmentLayer.inverti" or "layer.newAdjustmentLayer.posterizza" or "layer.newAdjustmentLayer.soglia"
              or "layer.newAdjustmentLayer.mappaSfumatura" or "layer.newAdjustmentLayer.coloreSelettivo" or "layer.newAdjustmentLayer.light" or "layer.newAdjustmentLayer.colorVibrance" or "layer.newAdjustmentLayer.clarityDehaze" or "layer.newAdjustmentLayer.grain"
              or "layer.newAdjustmentLayer.openColorIO":
            _ = NuovaRegolazione(funzione.Id, conFinestra: !AltSullaVoce);
            return true;
         case "layer.setAdjustment":
            VaiRegolazione(scrivi: true);
            return true;
         case "layer.replaceAdjustment":
            //Il comando da solo non dice con quale: si sceglie dal menu del pannello
            VaiRegolazione(scrivi: false);
            if (DocumentoPerCronologia is DocumentoViewModel aperto && RegolazioniDaCambiare(aperto).Count > 0)
            {
               Messaggio = Lingua.Istanza.T("regolazione.sostituisci.scegli", "Scegli la regolazione nuova dal menu ☰ delle Proprietà, o con il tasto destro sul livello");
            }

            return true;
         case "layer.adjustment.auto":
            RegolazioneAutomatica();
            return true;
         case "layer.adjustment.autoOptions" or "layer.adjustment.preset.save" or "layer.adjustment.preset.delete" or "layer.adjustment.preset.load" or "layer.adjustment.preset.export"
              or "layer.adjustment.channel.rgb" or "layer.adjustment.channel.red" or "layer.adjustment.channel.green" or "layer.adjustment.channel.blue"
              or "layer.adjustment.dropper.black" or "layer.adjustment.dropper.gray" or "layer.adjustment.dropper.white" or "layer.adjustment.channel.reset":
            EseguiToni(funzione.Id);
            return true;
         case "curves.presets.save" or "curves.presets.load" or "curves.presets.delete":
            if (ConCurve())
            {
               EseguiToni(funzione.Id.Replace("curves.presets.", "layer.adjustment.preset."));
            }

            return true;
         case "layer.adjustment.hue.cyans" or "layer.adjustment.hue.blues" or "layer.adjustment.hue.magentas" when regolazione.BiancoENero.Ha:
         case string bianco when bianco.StartsWith("layer.adjustment.bw.", StringComparison.Ordinal):
            EseguiBiancoENero(funzione.Id);
            return true;
         case "layer.adjustment.hue.cyans" or "layer.adjustment.hue.blues" or "layer.adjustment.hue.magentas" when regolazione.Selettivo.Ha:
         case string selettivo when selettivo.StartsWith("layer.adjustment.selective.", StringComparison.Ordinal):
            EseguiSelettivo(funzione.Id);
            return true;
         case string id when id.StartsWith("layer.adjustment.hue.", StringComparison.Ordinal):
            EseguiTonalita(id);
            return true;
         case string id when id.StartsWith("layer.adjustment.balance.", StringComparison.Ordinal):
            EseguiBilanciamento(id);
            return true;
         case string id when id.StartsWith("layer.adjustment.photo.", StringComparison.Ordinal):
            EseguiFiltro(id);
            return true;
         case string id when id.StartsWith("layer.adjustment.mixer.", StringComparison.Ordinal):
            EseguiMiscelatore(id);
            return true;
         case string id when id.StartsWith("layer.adjustment.lookup.", StringComparison.Ordinal):
            EseguiRicerca(id);
            return true;
         case string id when id.StartsWith("layer.adjustment.invert.", StringComparison.Ordinal):
            EseguiInverti(id);
            return true;
         case string id when id.StartsWith("layer.adjustment.light.", StringComparison.Ordinal):
            EseguiVersioneLuce(id);
            return true;
         case "layer.adjustment.color.whiteBalance":
            EseguiToni("layer.adjustment.dropper.gray");
            return true;
         case string id when id.StartsWith("layer.adjustment.color.", StringComparison.Ordinal):
            EseguiVersioneColore(id);
            return true;
         case "layer.adjustment.grain.newPattern":
            ConfermaPannelli();
            if (!regolazione.Grana.Ha)
            {
               Messaggio = Lingua.Istanza.T("regolazione.grana.nessuna", "Serve un livello di regolazione Grana");
            }
            else if (DocumentoPerCronologia is DocumentoViewModel conGrana && RegolazioniDaCambiare(conGrana).Count > 0)
            {
               regolazione.Grana.CambiaDisegno();
            }

            return true;
         case string id when id.StartsWith("layer.adjustment.ocio.", StringComparison.Ordinal):
            EseguiOcio(id);
            return true;
         case string id when id.StartsWith("layer.adjustment.gradient.", StringComparison.Ordinal):
            EseguiMappa(id);
            return true;
         case string id when id.StartsWith("layer.adjustment.curve.", StringComparison.Ordinal):
            EseguiCurve(id);
            return true;
         case "layer.adjustment.showClipping":
            CambiaOpzioneRegolazioni(o => o.MostraTaglio = !o.MostraTaglio);
            regolazione.Toni.AggiornaTaglio();
            regolazione.Curve.AggiornaTaglio();
            return true;
         case "layer.adjustment.reset":
            if (DocumentoPerCronologia is DocumentoViewModel documento && RegolazioniDaCambiare(documento) is { Count: > 0 } indici)
            {
               bool precedente = regolazione.Cambiata;
               Modifica(documento, precedente ? Lingua.Istanza.T("cronologia.regolazione.precedente", "Regolazione com'era") : Lingua.Istanza.T("cronologia.regolazione.ripristina", "Ripristina regolazione"),
                  funzione.Id, s => regolazione.Ripristina(s, indici), indici);
            }

            return true;
         case "layer.adjustment.legacy":
            regolazione.ModoPrecedente = !regolazione.ModoPrecedente;
            return true;
         case "layer.adjustment.autoSelect":
            CambiaOpzioneRegolazioni(o => o.SelezionaParametro = !o.SelezionaParametro);
            return true;
         case "adjustment.addMask":
            CambiaOpzioneRegolazioni(o => o.Maschera = !o.Maschera);
            return true;
         case "adjustment.clip":
            CambiaOpzioneRegolazioni(o => o.Ritaglia = !o.Ritaglia);
            return true;
         case "adjustment.listView":
            CambiaOpzioneRegolazioni(o => o.InElenco = !o.InElenco);
            return true;
      }

      return false;
   }

   private void CambiaOpzioneRegolazioni(Action<OpzioniRegolazioni> come)
   {
      come(OpzioniRegolazioni);
      _impostazioni.Salva();
      _factory.Regolazioni.AggiornaOpzioni();
   }

   /// <summary>Un livello di regolazione nuovo, con la finestra di Nuovo livello o subito; poi il pannello Proprietà</summary>
   private async Task NuovaRegolazione(string idFunzione, bool conFinestra)
   {
      if (NomiRegolazioni.Neutra(idFunzione) is not RegolazioneLivello neutra)
      {
         Esegui(CatalogoFunzioni.Trova(idFunzione));
         return;
      }

      ConfermaPannelli();
      bool fatto = false;
      OpzioniRegolazioni opzioni = OpzioniRegolazioni;
      await NuovoRiempimento(conFinestra, NomiRegolazioni.NomeLivello(neutra), (documento, _, nuovo) =>
      {
         StatoDocumento prima = documento.Documento.Stato;
         Modifica(documento, NomiRegolazioni.Nuova(neutra), idFunzione, s => nuovo(s, neutra));
         fatto = documento.Documento.Stato != prima;
         return Task.FromResult(fatto);
      }, conMaschera: opzioni.Maschera, ritaglia: opzioni.Ritaglia);
      if (fatto)
      {
         VaiRegolazione(scrivi: opzioni.SelezionaParametro);
      }
   }

   /// <summary>Le regolazioni selezionate diventano quella di un'altra funzione, con i valori di partenza, e tengono tutto il resto; poi il pannello Proprietà</summary>
   private void SostituisciRegolazione(string idFunzione)
   {
      if (NomiRegolazioni.Neutra(idFunzione) is not RegolazioneLivello neutra)
      {
         Esegui(CatalogoFunzioni.Trova(idFunzione));
         return;
      }

      ConfermaPannelli();
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento prima = documento.Documento.Stato;
      int[] indici = [.. RegolazioneLivelli.Sostituibili(prima)], diversi = [.. indici.Where(i => prima.Livelli[i].Contenuto!.GetType() != neutra.GetType())];
      int bloccate = prima.Selezionati.Count(i => prima.Livelli[i].Contenuto is RegolazioneLivello) - indici.Length;
      string nome = NomiRegolazioni.Nome(neutra);
      if (diversi.Length == 0)
      {
         Messaggio = indici.Length == 0 ? MotivoNoRegolazione(prima) : Lingua.Istanza.F("regolazione.sostituisci.uguale", nome);
         return;
      }

      Modifica(documento, Lingua.Istanza.F("cronologia.regolazione.sostituisci", nome), "layer.replaceAdjustment",
         s => RegolazioneLivelli.Sostituisci(s, diversi, neutra, NomiRegolazioni.Automatico, NomiRegolazioni.NomeLivello(neutra)));
      if (documento.Documento.Stato == prima)
      {
         return;
      }

      VaiRegolazione(scrivi: OpzioniRegolazioni.SelezionaParametro);
      if (bloccate > 0)
      {
         Messaggio = Lingua.Istanza.F("regolazione.sostituisci.bloccate", nome, diversi.Length, bloccate);
      }
   }

   /// <summary>Mostra i valori della regolazione selezionata nel pannello Proprietà</summary>
   /// <param name="scrivi">Il cursore va nel primo campo</param>
   private void VaiRegolazione(bool scrivi)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      if (RegolazioneLivelli.Selezionate(documento.Documento.Stato).Count == 0)
      {
         Messaggio = MotivoNoRegolazione(documento.Documento.Stato);
         return;
      }

      MostraAreaDiLavoro();
      _factory.MostraPannello("proprieta");
      if (scrivi && _factory.Proprieta.Regolazione.Puo)
      {
         //Se il pannello era dietro un altro i suoi campi non ci sono ancora: si aspetta che si veda. E se chi aveva il fuoco è sparito (un contagocce), che il fuoco si sia fermato
         Dispatcher.UIThread.Post(_factory.Proprieta.Regolazione.Scrivi, DispatcherPriority.ContextIdle);
      }
   }

   //Le regolazioni selezionate che si possono cambiare; se non ce ne sono, lo dice
   private IReadOnlyList<int> RegolazioniDaCambiare(DocumentoViewModel documento)
   {
      StatoDocumento stato = documento.Documento.Stato;
      IReadOnlyList<int> indici = RegolazioneLivelli.Modificabili(stato);
      if (indici.Count == 0)
      {
         Messaggio = MotivoNoRegolazione(stato);
      }

      return indici;
   }

   private void CambiaRegolazione(DocumentoViewModel documento, Func<StatoDocumento, IReadOnlyList<int>, StatoDocumento> come, bool continua)
   {
      if (RegolazioniDaCambiare(documento) is { Count: > 0 } indici)
      {
         Modifica(documento, NomiRegolazioni.Modifica((RegolazioneLivello)documento.Documento.Stato.Livelli[indici[^1]].Contenuto!), "layer.setAdjustment", s => come(s, indici), indici, continua);
      }
   }

   private void RegolazioneAutomatica()
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento || RegolazioniDaCambiare(documento) is not { Count: > 0 } indici)
      {
         return;
      }

      if (_factory.Proprieta.Regolazione is { PuoAuto: false } senza)
      {
         Messaggio = senza.SuggerimentoAuto;
         return;
      }

      StatoDocumento prima = documento.Documento.Stato, dopo = RegolazioneLivelli.Automatiche(prima, indici, _toni);
      ApplicaAutomatici(documento, indici, prima, dopo);
   }

   private void ApplicaAutomatici(DocumentoViewModel documento, IReadOnlyList<int> indici, StatoDocumento prima, StatoDocumento dopo)
   {
      if (indici.All(i => prima.Livelli[i].Contenuto == dopo.Livelli[i].Contenuto))
      {
         Messaggio = Lingua.Istanza.T("regolazione.auto.niente", "I valori automatici sono già questi");
         return;
      }

      //I valori sono pronti: l'operazione li mette soltanto
      Modifica(documento, Lingua.Istanza.T("cronologia.regolazione.auto", "Regolazione automatica"), "layer.adjustment.auto",
         s => indici.Aggregate(s, (stato, i) => RiempimentoLivelli.Cambia(stato, [i], dopo.Livelli[i].Contenuto!)), indici);
      if (dopo.Livelli[indici[^1]].Contenuto is RegolazioneLivello valori)
      {
         Messaggio = Lingua.Istanza.F("regolazione.auto.fatto", NomiRegolazioni.Descrizione(valori));
      }
   }

   /// <summary>Perché i valori dei livelli selezionati non si possono cambiare: nessuno, non di regolazione o bloccati</summary>
   internal static string MotivoNoRegolazione(StatoDocumento stato) =>
      stato.Selezionati.Count == 0 ? MotivoNoElimina(stato)
      : RegolazioneLivelli.Selezionate(stato) is { Count: > 0 } bloccate ? Lingua.Istanza.F("riempimento.bloccato", stato.Livelli[bloccate[^1]].Nome)
      : Lingua.Istanza.T("regolazione.nessuna", "Serve un livello di regolazione: gli altri non hanno valori da regolare");

   /// <summary>Prima di aprire il menu: le voci delle regolazioni secondo i livelli selezionati</summary>
   private static void AggiornaVociRegolazioni(VoceMenu voce, Funzione funzione, StatoDocumento? stato)
   {
      if (NomiRegolazioni.Neutra(funzione.Id) is not null)
      {
         voce.Attiva = stato is not null;
      }
   }
}
