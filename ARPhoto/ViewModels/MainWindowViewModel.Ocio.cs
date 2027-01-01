using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Modello.Ocio;
using ARPhoto.Servizi;
using ARPhoto.ViewModels.Pannelli;
using Serilog;

namespace ARPhoto.ViewModels;

/// <summary>I comandi di Trasformazione OpenColorIO: il verso, il dithering, le configurazioni e i file delle correzioni CDL. Trasformazioni pronte, salvate e file sono quelli di ogni regolazione</summary>
public sealed partial class MainWindowViewModel
{
   private const int ConfigurazioniRicordate = 8;

   /// <summary>Chiede un file: titolo, nome proposto (null = da leggere), testo del tipo ed estensioni</summary>
   public event Func<string, string?, string, IReadOnlyList<string>, Task<string?>>? RichiestaFileOcio;

   private void InizializzaOcio(OcioRegolazioneViewModel ocio)
   {
      ocio.Salvati = () => OpzioniRegolazioni.PredefinitiOcio.Select(p => (p.Nome, (RegolazioneLivello?)p.Valori()));
      ocio.Recenti = () => OpzioniRegolazioni.ConfigurazioniOcio;
      ConfigurazioniIncluse.DiPartenza = () => FileConfigurazioni.Trova(OpzioniRegolazioni.ConfigurazioneOcio);
   }

   private void EseguiOcio(string idFunzione)
   {
      if (DocumentoPerCronologia is not Documenti.DocumentoViewModel documento)
      {
         return;
      }

      OcioRegolazioneViewModel ocio = _factory.Proprieta.Regolazione.Ocio;
      if (!ocio.Ha)
      {
         Messaggio = Lingua.Istanza.T("regolazione.ocio.nessuna", "Serve un livello di regolazione Trasformazione OpenColorIO");
         return;
      }

      //Queste due non cambiano il livello
      if (idFunzione == "layer.adjustment.ocio.defaultConfig")
      {
         ConfigurazioneColore configurazione = ocio.Valori!.Configurazione;
         CambiaOpzioneRegolazioni(o => o.ConfigurazioneOcio = FileConfigurazioni.Riferimento(configurazione));
         ocio.Aggiorna();
         Messaggio = Lingua.Istanza.F("regolazione.ocio.perLeNuove", configurazione.Nome);
         return;
      }

      if (idFunzione == "layer.adjustment.ocio.exportCdl")
      {
         _ = EsportaCdl(ocio);
         return;
      }

      if (RegolazioniDaCambiare(documento).Count == 0)
      {
         return;
      }

      _factory.MostraPannello("proprieta");
      switch (idFunzione)
      {
         case "layer.adjustment.ocio.flip" when !ocio.PuoInvertire:
            Messaggio = Lingua.Istanza.T("regolazione.ocio.senzaVerso", "Una correzione CDL non ha un verso da cambiare");
            break;
         case "layer.adjustment.ocio.flip":
            ocio.CambiaVerso();
            break;
         case "layer.adjustment.ocio.dither":
            ocio.Dithering = !ocio.Dithering;
            break;
         case "layer.adjustment.ocio.loadConfig":
            _ = CaricaConfigurazione(ocio);
            break;
         case "layer.adjustment.ocio.loadCdl":
            _ = CaricaCdl(ocio);
            break;
      }
   }

   private async Task CaricaConfigurazione(OcioRegolazioneViewModel ocio)
   {
      string titolo = Lingua.Istanza.T("regolazione.ocio.carica.configurazione", "Carica configurazione");
      if (RichiestaFileOcio is null || await RichiestaFileOcio(titolo, null, Lingua.Istanza.T("regolazione.ocio.file.configurazioni", "Configurazioni OpenColorIO"), FileConfigurazioni.Estensioni) is not string percorso)
      {
         return;
      }

      try
      {
         ConfigurazioneColore letta = await Task.Run(() => FileConfigurazioni.Leggi(percorso));
         CambiaOpzioneRegolazioni(o => o.ConfigurazioniOcio = [letta.Percorso!, .. o.ConfigurazioniOcio.Where(p => p != letta.Percorso).Take(ConfigurazioniRicordate - 1)]);
         ocio.UsaConfigurazione(letta);
         Messaggio = Lingua.Istanza.F("regolazione.ocio.carica.fatto", letta.Nome, letta.SpaziMostrati.Count, letta.Schermi.Count, letta.Nominate.Count);
      }
      catch (ErroreConfigurazione ex)
      {
         Log.Warning(ex, "Configurazione non letta da {File}", percorso);
         Avviso?.Invoke(titolo, Lingua.Istanza.F("regolazione.ocio.carica.rovinata", Path.GetFileName(percorso), OcioRegolazioneViewModel.Descrivi(ex)));
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
      {
         Log.Warning(ex, "Configurazione non letta da {File}", percorso);
         Avviso?.Invoke(titolo, Lingua.Istanza.F("regolazione.ocio.carica.noLetta", Path.GetFileName(percorso)));
      }
   }

   private async Task CaricaCdl(OcioRegolazioneViewModel ocio)
   {
      string titolo = Lingua.Istanza.T("regolazione.ocio.carica.cdl", "Carica correzione CDL");
      if (RichiestaFileOcio is null || await RichiestaFileOcio(titolo, null, Lingua.Istanza.T("regolazione.ocio.file.cdl", "Correzioni CDL"), FileTrasformazioni.Cdl) is not string percorso)
      {
         return;
      }

      try
      {
         RaccoltaCdl raccolta = new(Path.GetFileName(percorso), FileTrasformazioni.LeggiCdl(percorso));
         ocio.UsaCdl(raccolta);
         Messaggio = raccolta.Correzioni.Count == 1 ? Lingua.Istanza.F("regolazione.livelli.carica.fatto", raccolta.File) : Lingua.Istanza.F("regolazione.ocio.carica.cdl.tante", raccolta.File, raccolta.Correzioni.Count);
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
      {
         Log.Warning(ex, "Correzioni CDL non lette da {File}", percorso);
         Avviso?.Invoke(titolo, Lingua.Istanza.F("regolazione.ocio.carica.cdl.errore", Path.GetFileName(percorso)));
      }
   }

   private async Task EsportaCdl(OcioRegolazioneViewModel ocio)
   {
      _factory.Proprieta.Regolazione.ConfermaInSospeso();
      string titolo = Lingua.Istanza.T("regolazione.ocio.esporta.cdl", "Salva correzione CDL");
      if (ocio.Valori is not TrasformazioneOcio valori || RichiestaFileOcio is null || await RichiestaFileOcio(titolo, "cdl", Lingua.Istanza.T("regolazione.ocio.file.cdl", "Correzioni CDL"), ["cc"]) is not string percorso)
      {
         return;
      }

      try
      {
         FileTrasformazioni.ScriviCdl(percorso, valori.Cdl.InCorrezione(Path.GetFileNameWithoutExtension(percorso)));
         Messaggio = Lingua.Istanza.F("regolazione.livelli.salva.fatto", Path.GetFileName(percorso));
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         Log.Warning(ex, "Correzione CDL non salvata in {File}", percorso);
         Avviso?.Invoke(titolo, Lingua.Istanza.F("contorno.salva.errore", Path.GetFileName(percorso)));
      }
   }
}
