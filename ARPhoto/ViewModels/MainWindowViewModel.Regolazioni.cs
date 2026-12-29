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
      _factory.Regolazioni.Nuova = id => _ = NuovaRegolazione(id, conFinestra: AltSullaVoce);
      _factory.Regolazioni.Comando = id => Esegui(CatalogoFunzioni.Trova(id));
      _factory.Regolazioni.Opzioni = OpzioniRegolazioni;
      ProprietaRegolazioneViewModel regolazione = _factory.Proprieta.Regolazione;
      regolazione.SelezionaParametro = () => OpzioniRegolazioni.SelezionaParametro;
      regolazione.Usa = CambiaRegolazione;
   }

   /// <summary>Comandi dei livelli di regolazione; false se la funzione non è di questa parte</summary>
   private bool EseguiRegolazioni(Funzione funzione)
   {
      ProprietaRegolazioneViewModel regolazione = _factory.Proprieta.Regolazione;
      switch (funzione.Id)
      {
         case "layer.newAdjustmentLayer.luminositaContrasto":
            _ = NuovaRegolazione(funzione.Id, conFinestra: !AltSullaVoce);
            return true;
         case "layer.setAdjustment":
            VaiRegolazione(scrivi: true);
            return true;
         case "layer.adjustment.auto":
            RegolazioneAutomatica();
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
      if (idFunzione != "layer.newAdjustmentLayer.luminositaContrasto")
      {
         Esegui(CatalogoFunzioni.Trova(idFunzione));
         return;
      }

      ConfermaPannelli();
      bool fatto = false;
      OpzioniRegolazioni opzioni = OpzioniRegolazioni;
      await NuovoRiempimento(conFinestra, Lingua.Istanza.T("regolazione.luminosita.nome", "Luminosità/contrasto {0}"), (documento, _, nuovo) =>
      {
         StatoDocumento prima = documento.Documento.Stato;
         Modifica(documento, Lingua.Istanza.T("cronologia.nuovaLuminosita", "Nuova luminosità/contrasto"), idFunzione, s => nuovo(s, new LuminositaContrasto(0, 0)));
         fatto = documento.Documento.Stato != prima;
         return Task.FromResult(fatto);
      }, conMaschera: opzioni.Maschera, ritaglia: opzioni.Ritaglia);
      if (fatto)
      {
         VaiRegolazione(scrivi: opzioni.SelezionaParametro);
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
      if (scrivi && _factory.Proprieta.Regolazione.Luminosita.Possibile)
      {
         //Se il pannello era dietro un altro i suoi campi non ci sono ancora: si aspetta che si veda
         Dispatcher.UIThread.Post(_factory.Proprieta.Regolazione.Luminosita.Scrivi, DispatcherPriority.Background);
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
         Modifica(documento, Lingua.Istanza.T("cronologia.modificaLuminosita", "Modifica luminosità/contrasto"), "layer.setAdjustment", s => come(s, indici), indici, continua);
      }
   }

   private void RegolazioneAutomatica()
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento || RegolazioniDaCambiare(documento) is not { Count: > 0 } indici)
      {
         return;
      }

      StatoDocumento prima = documento.Documento.Stato, dopo = RegolazioneLivelli.Automatiche(prima, indici);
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
      if (funzione.Id == "layer.newAdjustmentLayer.luminositaContrasto")
      {
         voce.Attiva = stato is not null;
      }
   }
}
