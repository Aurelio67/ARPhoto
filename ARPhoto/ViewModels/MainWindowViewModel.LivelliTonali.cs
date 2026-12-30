using Avalonia.Media;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using ARPhoto.ViewModels.Documenti;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.ViewModels;

/// <summary>I comandi dei soli livelli tonali: canali, contagocce, come si scelgono i valori automatici, i valori salvati e i loro file</summary>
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

   /// <summary>La finestra chiede un file di valori, con quel titolo: da leggere se il nome proposto è null, altrimenti da scrivere; null se si rinuncia</summary>
   public event Func<string, string?, Task<string?>>? RichiestaFileToni;

   private void EseguiToni(string idFunzione)
   {
      ToniRegolazioneViewModel toni = _factory.Proprieta.Regolazione.Toni;
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      if (!toni.Ha)
      {
         Messaggio = Lingua.Istanza.T("regolazione.livelli.nessuno", "Serve un livello di regolazione Livelli");
         return;
      }

      switch (idFunzione)
      {
         case "layer.adjustment.autoOptions":
            _ = OpzioniAutomatiche(documento);
            break;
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
      ToniRegolazioneViewModel toni = _factory.Proprieta.Regolazione.Toni;
      bool finita = false;
      Action<OpzioniToni> mostra = SoloUltima<OpzioniToni>(opzioni =>
      {
         if (!finita)
         {
            documento.MostraAnteprima(opzioni is null ? null : RegolazioneLivelli.Automatiche(prima, indici, opzioni, toni.Toni));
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

            toni.AggiornaTesti();
            if (documento.Documento.Stato == prima)
            {
               ApplicaAutomatici(documento, indici, prima, RegolazioneLivelli.Automatiche(prima, indici, _toni, toni.Toni));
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
         _factory.Proprieta.Regolazione.Toni.AggiornaTesti();
      }
   }

   private async Task SalvaPredefinitoToni(ToniRegolazioneViewModel toni)
   {
      _factory.Proprieta.Regolazione.ConfermaInSospeso();
      string titolo = Lingua.Istanza.T("regolazione.livelli.salva", "Salva predefinito di Livelli");
      if (toni.Valori is not LivelliTonali valori || RichiestaNomeToni is null
          || await RichiestaNomeToni(titolo, Lingua.Istanza.F("regolazione.livelli.nome", OpzioniRegolazioni.PredefinitiToni.Count + 1)) is not string nome)
      {
         return;
      }

      List<PredefinitoToni> salvati = OpzioniRegolazioni.PredefinitiToni;
      int posto = salvati.FindIndex(p => string.Equals(p.Nome, nome, StringComparison.CurrentCultureIgnoreCase));
      if (posto >= 0 && RichiestaConferma is not null && !await RichiestaConferma(titolo, Lingua.Istanza.F("regolazione.livelli.salva.esiste", nome)))
      {
         return;
      }

      CambiaOpzioneRegolazioni(_ =>
      {
         if (posto >= 0)
         {
            salvati[posto] = new(nome, valori);
         }
         else
         {
            salvati.Add(new(nome, valori));
         }
      });
      toni.Aggiorna();
      Messaggio = Lingua.Istanza.F("regolazione.livelli.salva.fatto", nome);
   }

   private async Task EliminaPredefinitoToni(ToniRegolazioneViewModel toni)
   {
      if (toni.Salvato is not PredefinitoToni salvato)
      {
         Messaggio = Lingua.Istanza.T("regolazione.livelli.elimina.nessuno", "Si eliminano solo i predefiniti salvati da te: prima sceglilo dall'elenco");
         return;
      }

      if (RichiestaConferma is null || await RichiestaConferma(Lingua.Istanza.T("layer.adjustment.preset.delete", "Elimina predefinito"), Lingua.Istanza.F("regolazione.livelli.elimina.domanda", salvato.Nome)))
      {
         CambiaOpzioneRegolazioni(o => _ = o.PredefinitiToni.Remove(salvato));
         toni.Aggiorna();
      }
   }

   private async Task CaricaToni(DocumentoViewModel documento, ToniRegolazioneViewModel toni)
   {
      string titolo = Lingua.Istanza.T("regolazione.livelli.carica", "Carica valori di Livelli");
      if (RegolazioniDaCambiare(documento).Count == 0 || RichiestaFileToni is null || await RichiestaFileToni(titolo, null) is not string percorso)
      {
         return;
      }

      try
      {
         toni.Usa(FileToni.Leggi(percorso));
         Messaggio = Lingua.Istanza.F("regolazione.livelli.carica.fatto", Path.GetFileName(percorso));
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
      {
         Log.Warning(ex, "Valori dei livelli non letti da {File}", percorso);
         Avviso?.Invoke(titolo, Lingua.Istanza.F("regolazione.livelli.carica.errore", Path.GetFileName(percorso)));
      }
   }

   private async Task EsportaToni(ToniRegolazioneViewModel toni)
   {
      _factory.Proprieta.Regolazione.ConfermaInSospeso();
      string titolo = Lingua.Istanza.T("regolazione.livelli.esporta", "Salva valori di Livelli");
      if (toni.Valori is not LivelliTonali valori || RichiestaFileToni is null || await RichiestaFileToni(titolo, toni.Predefinito) is not string percorso)
      {
         return;
      }

      try
      {
         FileToni.Scrivi(percorso, valori);
         Messaggio = Lingua.Istanza.F("regolazione.livelli.salva.fatto", Path.GetFileName(percorso));
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         Log.Warning(ex, "Valori dei livelli non salvati in {File}", percorso);
         Avviso?.Invoke(titolo, Lingua.Istanza.F("contorno.salva.errore", Path.GetFileName(percorso)));
      }
   }
}
