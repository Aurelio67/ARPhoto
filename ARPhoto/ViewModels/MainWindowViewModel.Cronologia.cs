using ARPhoto.Catalogo;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.ViewModels;

/// <summary>Scelte della finestra Nuova istantanea</summary>
public sealed record SceltaIstantanea(string Nome, OrigineIstantanea Origine);

/// <summary>
/// Annulla, Ripeti e i comandi della cronologia (menu Modifica, pannello Cronologia, Elimina dalla memoria),
/// e le operazioni di Immagine › Rotazione immagine, le prime che modificano il documento.
/// Le finestre (Opzioni cronologia, Nuova istantanea, conferme) le mostra la View attraverso gli eventi.
/// </summary>
public sealed partial class MainWindowViewModel
{
   /// <summary>La finestra mostra Opzioni cronologia con una copia delle opzioni: restituisce quelle confermate, o null</summary>
   public event Func<OpzioniCronologia, Task<OpzioniCronologia?>>? RichiestaOpzioniCronologia;

   /// <summary>La finestra mostra Nuova istantanea con il nome proposto: restituisce nome e origine, o null</summary>
   public event Func<string, Task<SceltaIstantanea?>>? RichiestaNuovaIstantanea;

   /// <summary>La finestra chiede conferma (titolo, testo): true se si prosegue</summary>
   public event Func<string, string, Task<bool>>? RichiestaConferma;

   //Le operazioni di Immagine › Rotazione immagine con il nome che prendono nella cronologia
   private static readonly Dictionary<string, (TipoRotazione Tipo, string Chiave, string Nome)> _rotazioni = new()
   {
      ["image.rotation.180"] = (TipoRotazione.Ruota180, "cronologia.ruota180", "Rotazione 180°"),
      ["image.rotation.90InSensoOrario"] = (TipoRotazione.Orario90, "cronologia.ruotaOrario", "Rotazione 90° orario"),
      ["image.rotation.90InSensoAntiorario"] = (TipoRotazione.Antiorario90, "cronologia.ruotaAntiorario", "Rotazione 90° antiorario"),
      ["image.rotation.riflettiQuadroOrizzontale"] = (TipoRotazione.RiflettiOrizzontale, "cronologia.riflettiOrizzontale", "Rifletti quadro orizzontale"),
      ["image.rotation.riflettiQuadroVerticale"] = (TipoRotazione.RiflettiVerticale, "cronologia.riflettiVerticale", "Rifletti quadro verticale")
   };

   //La cronologia legge le opzioni dalle impostazioni e i suoi testi nella lingua in uso; il pannello segue il documento attivo
   private void InizializzaCronologia()
   {
      Cronologia.Opzioni = _impostazioni.Impostazioni.Cronologia;
      Cronologia.Testo = (chiave, testo) => Lingua.Istanza.T(chiave, testo);
      _factory.Cronologia.Comando = id => Esegui(CatalogoFunzioni.Trova(id));
      _factory.Cronologia.IstantaneaDalPulsante = alt => _ = NuovaIstantanea(Cronologia.Opzioni.ChiediNomeIstantanea != alt);
      _factory.Cronologia.NuovoDocumento = NuovoDocumentoDaStato;
   }

   /// <summary>Documento di cui lavora la cronologia: quello attivo, se si vede l'area di lavoro</summary>
   private DocumentoViewModel? DocumentoPerCronologia => HomeVisibile ? null : _factory.DocumentoAttivo;

   /// <summary>Comandi della cronologia e delle rotazioni; false se la funzione non è di questa parte</summary>
   private bool EseguiCronologia(Funzione funzione)
   {
      DocumentoViewModel? documento = DocumentoPerCronologia;
      Cronologia? cronologia = documento?.Documento.Cronologia;
      if (_rotazioni.TryGetValue(funzione.Id, out (TipoRotazione Tipo, string Chiave, string Nome) rotazione))
      {
         if (documento is not null)
         {
            Modifica(documento, Lingua.Istanza.T(rotazione.Chiave, rotazione.Nome), funzione.Id, s => RotazioneImmagine.Applica(s, rotazione.Tipo));
         }

         return true;
      }

      switch (funzione.Id)
      {
         case "edit.undo" or "history.stepBackward":
            if (cronologia?.NomeDaAnnullare is string annullato)
            {
               cronologia.Annulla();
               Messaggio = Lingua.Istanza.F("cronologia.annullaNome", annullato);
            }

            return true;
         case "edit.redo" or "history.stepForward":
            if (cronologia?.NomeDaRipetere is string ripetuto)
            {
               cronologia.Ripeti();
               Messaggio = Lingua.Istanza.F("cronologia.ripetiNome", ripetuto);
            }

            return true;
         case "edit.toggleLast":
            cronologia?.AlternaUltimo();
            return true;
         case "history.clear":
            cronologia?.Cancella();
            return true;
         case "history.deleteState" or "history.deleteSnapshot":
            if (cronologia?.Selezionato is object selezionato && (funzione.Id == "history.deleteState" || selezionato is Istantanea))
            {
               cronologia.Elimina(selezionato);
            }

            return true;
         case "history.newSnapshot":
            _ = NuovaIstantanea(conFinestra: true);
            return true;
         case "history.renameSnapshot":
            MostraAreaDiLavoro();
            _factory.MostraPannello("cronologia");
            _factory.Cronologia.RinominaSelezionata();
            return true;
         case "history.selectState" or "history.selectSnapshot":
            //Si sceglie nel pannello: il comando lo mostra
            MostraAreaDiLavoro();
            _factory.MostraPannello("cronologia");
            return true;
         case "history.newDocument":
            if (cronologia?.Selezionato is object voce)
            {
               NuovoDocumentoDaStato(voce);
            }

            return true;
         case "history.options":
            _ = MostraOpzioniCronologia();
            return true;
         case "edit.purge.cronologia" or "edit.purge.tutto":
            _ = EliminaCronologie(funzione);
            return true;
      }

      return false;
   }

   /// <summary>
   /// Fa un'operazione sul documento e la mette nella cronologia. Se manca la memoria il documento resta com'era e lo si dice.
   /// Con <paramref name="continua"/> prosegue l'ultima riga, se è della stessa funzione sugli stessi <paramref name="livelli"/>
   /// </summary>
   private void Modifica(DocumentoViewModel documento, string nome, string idFunzione, Func<StatoDocumento, StatoDocumento> operazione,
      IReadOnlyList<int>? livelli = null, bool continua = false)
   {
      try
      {
         documento.Documento.Esegui(nome, idFunzione, operazione, livelli, continua);
         Messaggio = nome;
      }
      catch (Exception ex) when (ex is OutOfMemoryException || (ex is AggregateException a && a.InnerExceptions.All(e => e is OutOfMemoryException)))
      {
         Log.Warning(ex, "Operazione {Operazione} non riuscita per mancanza di memoria", idFunzione);
         Avviso?.Invoke(nome, Lingua.Istanza.T("cronologia.memoria", "Memoria insufficiente per questa operazione: il documento non è cambiato. Eliminare dalla memoria la cronologia può liberarne."));
      }
   }

   /// <summary>Nuova istantanea dello stato selezionato; con la finestra si sceglie nome e cosa prendere</summary>
   private async Task NuovaIstantanea(bool conFinestra)
   {
      Cronologia? cronologia = DocumentoPerCronologia?.Documento.Cronologia;
      if (cronologia is null)
      {
         return;
      }

      if (!conFinestra || RichiestaNuovaIstantanea is null)
      {
         _ = cronologia.NuovaIstantanea();
         return;
      }

      if (await RichiestaNuovaIstantanea(cronologia.ProssimoNomeIstantanea) is SceltaIstantanea scelta)
      {
         try
         {
            _ = cronologia.NuovaIstantanea(scelta.Nome, scelta.Origine);
         }
         catch (OutOfMemoryException ex)
         {
            Log.Warning(ex, "Istantanea non creata");
            Avviso?.Invoke(CatalogoFunzioni.Trova("history.newSnapshot")?.Titolo ?? "ARPhoto", Lingua.Istanza.T("cronologia.memoria"));
         }
      }
   }

   /// <summary>Nuovo documento dallo stato o dall'istantanea: nuova scheda con il nome della voce e una copia dei livelli</summary>
   private void NuovoDocumentoDaStato(object voce)
   {
      try
      {
         Documento documento = Documento.DaStato(Cronologia.Documento(voce));
         string nome = Cronologia.Nome(voce);
         //Il contenuto non è in nessun file: alla chiusura si chiede se salvarlo
         documento.Modificato = true;
         documento.AvviaCronologia(Lingua.Istanza.T("cronologia.duplicaStato", "Duplica stato"), "history.newDocument", nome);
         _ = _factory.AggiungiDocumento(new DocumentoViewModel(documento, nome));
         HomeVisibile = false;
      }
      catch (OutOfMemoryException ex)
      {
         Log.Warning(ex, "Nuovo documento dallo stato non creato");
         Avviso?.Invoke(CatalogoFunzioni.Trova("history.newDocument")?.Titolo ?? "ARPhoto", Lingua.Istanza.T("cronologia.memoria"));
      }
   }

   private async Task MostraOpzioniCronologia()
   {
      if (RichiestaOpzioniCronologia is null)
      {
         return;
      }

      OpzioniCronologia opzioni = _impostazioni.Impostazioni.Cronologia;
      if (await RichiestaOpzioniCronologia(opzioni.Copia()) is not OpzioniCronologia scelte)
      {
         return;
      }

      opzioni.Prendi(scelte);
      _impostazioni.Salva();
      //Meno stati o meno memoria di prima: quelli in più si perdono subito
      foreach (DocumentoViewModel documento in _factory.Documenti)
      {
         documento.Documento.Cronologia.ApplicaLimiti();
      }

      _factory.Cronologia.Aggiorna();
   }

   /// <summary>Modifica › Elimina dalla memoria › Cronologia (o Tutto): dopo la conferma, a ogni documento aperto resta solo lo stato attuale</summary>
   private async Task EliminaCronologie(Funzione funzione)
   {
      IReadOnlyList<DocumentoViewModel> documenti = _factory.Documenti;
      if (documenti.Count == 0)
      {
         return;
      }

      long memoria = documenti.Sum(d => d.Documento.Cronologia.Memoria);
      string testo = Lingua.Istanza.F("cronologia.eliminaDomanda", FormattaMemoria(memoria));
      if (RichiestaConferma is not null && !await RichiestaConferma(funzione.Titolo, testo))
      {
         return;
      }

      foreach (DocumentoViewModel documento in documenti)
      {
         documento.Documento.Cronologia.Svuota();
      }

      Messaggio = Lingua.Istanza.T("cronologia.eliminata", "Cronologia eliminata dalla memoria");
   }

   /// <summary>Byte in MB o GB, per il pannello e le domande</summary>
   public static string FormattaMemoria(long byteTotali) => byteTotali >= 1024L * 1024 * 1024
      ? (byteTotali / (1024.0 * 1024 * 1024)).ToString("0.0", System.Globalization.CultureInfo.CurrentCulture) + " GB"
      : (byteTotali / (1024.0 * 1024)).ToString("0", System.Globalization.CultureInfo.CurrentCulture) + " MB";

   /// <summary>Prima di aprire il menu: Annulla e Ripeti con il nome dell'operazione, accesi solo se c'è qualcosa da fare</summary>
   private void AggiornaVociCronologia(VoceMenu voce, Funzione funzione)
   {
      Cronologia? cronologia = DocumentoPerCronologia?.Documento.Cronologia;
      switch (funzione.Id)
      {
         case "edit.undo":
            voce.Titolo = cronologia?.NomeDaAnnullare is string annulla ? Lingua.Istanza.F("cronologia.annullaNome", annulla) : funzione.Titolo;
            voce.Attiva = cronologia?.PuoAnnullare == true;
            break;
         case "edit.redo":
            voce.Titolo = cronologia?.NomeDaRipetere is string ripeti ? Lingua.Istanza.F("cronologia.ripetiNome", ripeti) : funzione.Titolo;
            voce.Attiva = cronologia?.PuoRipetere == true;
            break;
         case "history.stepBackward":
            voce.Attiva = cronologia?.PuoAnnullare == true;
            break;
         case "history.stepForward":
            voce.Attiva = cronologia?.PuoRipetere == true;
            break;
         case "edit.toggleLast":
            voce.Attiva = cronologia?.PuoAlternare == true;
            break;
         case "edit.purge.cronologia" or "edit.purge.tutto":
            voce.Attiva = _factory.NumeroDocumenti > 0;
            break;
         default:
            if (_rotazioni.ContainsKey(funzione.Id))
            {
               voce.Attiva = cronologia is not null;
            }

            break;
      }
   }
}
