using ARPhoto.Catalogo;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;
using ARPhoto.ViewModels.Pannelli;
using SkiaSharp;

namespace ARPhoto.ViewModels;

/// <summary>
/// I livelli: nuovo livello, Sfondo da livello e livello da Sfondo, duplica (anche in un altro documento), rinomina, elimina, ordine nella pila (Disponi, righe trascinate), metodo di fusione, opacità e riempimento (pannello e tastiera), blocchi, collegamenti, maschera di ritaglio, colore dell'etichetta, unisci e timbra, pulizia, filtro del pannello, gruppi (nuovo, da livelli, raggruppa, separa, unisci, apri e chiudi), scelta dei livelli su cui lavorare, visibilità e opzioni del pannello Livelli.
/// </summary>
public sealed partial class MainWindowViewModel
{
   /// <summary>La finestra mostra Opzioni pannello Livelli con quelle attuali: restituisce quelle confermate, o null</summary>
   public event Func<OpzioniPannelloLivelli, Task<OpzioniPannelloLivelli?>>? RichiestaOpzioniLivelli;

   /// <summary>La finestra mostra Nuovo livello (stato del documento, nome proposto, sotto il livello attivo): restituisce le scelte, o null</summary>
   public event Func<StatoDocumento, string, bool, Task<OpzioniNuovoLivello?>>? RichiestaNuovoLivello;

   /// <summary>La finestra mostra Livello da sfondo (stato del documento, nome proposto): restituisce le scelte, o null</summary>
   public event Func<StatoDocumento, string, Task<OpzioniNuovoLivello?>>? RichiestaLivelloDaSfondo;

   /// <summary>La finestra mostra Nuovo gruppo o, con true, Gruppo da livelli (stato del documento, nome proposto): restituisce le scelte, o null</summary>
   public event Func<StatoDocumento, string, bool, Task<OpzioniNuovoLivello?>>? RichiestaNuovoGruppo;

   /// <summary>La finestra chiede che cosa eliminare di un gruppo (titolo, domanda, risposte possibili)</summary>
   public event Func<string, string, bool, bool, Task<RispostaGruppo>>? RichiestaEliminaGruppo;

   /// <summary>La finestra chiede conferma prima di eliminare (titolo, domanda), con "Non chiedere più"</summary>
   public event Func<string, string, Task<RispostaConferma>>? RichiestaConfermaElimina;

   /// <summary>La finestra mostra Duplica livello (o Copia livelli nel documento): restituisce le scelte, o null</summary>
   public event Func<RichiestaDuplica, Task<SceltaDuplica?>>? RichiestaDuplicaLivello;

   /// <summary>La finestra mostra Blocca livelli (stato del documento): restituisce i blocchi da mettere e da togliere, o null</summary>
   public event Func<StatoDocumento, Task<(BlocchiLivello Metti, BlocchiLivello Togli)?>>? RichiestaBlocchi;

   /// <summary>La finestra mostra Pulizia livelli (stato del documento, scelte dell'ultima volta): restituisce che cosa fare e le scelte nuove, o null</summary>
   public event Func<StatoDocumento, OpzioniPulizia, Task<(IReadOnlyList<VocePulizia> Voci, OpzioniPulizia Opzioni)?>>? RichiestaPulizia;

   //Scheda scelta l'ultima volta in Copia livelli nel documento: la finestra la ripropone
   private string? _ultimaDestinazione;

   //Le voci di Livello › Disponi
   private static readonly Dictionary<string, Disposizione> Disposizioni = new()
   {
      ["layer.arrange.portaInPrimoPiano"] = Disposizione.PrimoPiano,
      ["layer.arrange.portaAvanti"] = Disposizione.Avanti,
      ["layer.arrange.portaIndietro"] = Disposizione.Indietro,
      ["layer.arrange.portaInFondo"] = Disposizione.InFondo,
      ["layer.arrange.inverti"] = Disposizione.Inverti
   };

   //I comandi che accendono o spengono un blocco
   private static readonly Dictionary<string, BlocchiLivello> ComandiBlocco = new()
   {
      ["layer.toggleLockTransparency"] = BlocchiLivello.Trasparenza,
      ["layer.toggleLockImage"] = BlocchiLivello.Immagine,
      ["layer.toggleLockPosition"] = BlocchiLivello.Posizione,
      ["layer.toggleLockNesting"] = BlocchiLivello.Annidamento,
      ["layer.toggleLockAll"] = BlocchiLivello.Tutto
   };

   //Quelli tolti l'ultima volta con il tasto /, che li rimette
   private BlocchiLivello _ultimiBlocchi = BlocchiLivello.Trasparenza;

   private void InizializzaLivelli()
   {
      LivelliViewModel pannello = _factory.Livelli;
      pannello.Comando = id => Esegui(CatalogoFunzioni.Trova(id));
      pannello.ImpostaVisibilita = ImpostaVisibilita;
      pannello.MostraSolo = indice => MostraSolo([indice]);
      pannello.NuovoLivelloDalPulsante = (conFinestra, sotto) => _ = AggiungiLivello(conFinestra, sotto);
      pannello.NuovoGruppoDalPulsante = conFinestra => _ = AggiungiGruppo(conFinestra);
      pannello.RaggruppaTrascinati = (indici, conFinestra) => _ = Raggruppa(indici, conFinestra, "layer.new.groupFromLayers");
      pannello.LivelloDaSfondo = conFinestra => _ = LivelloDaSfondo(conFinestra);
      pannello.DuplicaTrascinato = (indici, conFinestra) =>
      {
         if (conFinestra)
         {
            _ = DuplicaConFinestra(indici, "layer.duplicate");
         }
         else
         {
            Duplica(indici, "layer.duplicate");
         }
      };
      pannello.Riordina = Riordina;
      pannello.NomiCopie = indici => DocumentoPerCronologia is DocumentoViewModel d ? NomiCopie(d, [.. GruppiLivelli.Principali(d.Documento.Stato, indici).Select(i => d.Documento.Livelli[i])], d) : [];
      pannello.EliminaSubito = indici => Elimina(indici ?? Selezionati, nascosti: false);
      pannello.Rinomina = (documento, indice, nome) =>
         Modifica(documento, Lingua.Istanza.T("livelli.rinomina", "Rinomina livello"), "layer.rename", s => RinominaLivelli.Rinomina(s, indice, nome));
      pannello.Opacita.Imposta = (documento, percento) => ImpostaPercento(documento, PercentualeLivelli.Opacita, percento, continua: true);
      pannello.Riempimento.Imposta = (documento, percento) => ImpostaPercento(documento, PercentualeLivelli.Riempimento, percento, continua: true);
      pannello.ImpostaMetodo = (documento, metodo) => ImpostaMetodo(documento, metodo, continua: true);
      pannello.Sblocca = indici => CambiaBlocchi("layer.unlock", s => BlocchiLivelli.Sblocca(s, indici), indici.Count);
      pannello.CommutaCollegamento = CommutaCollegamento;
      pannello.SelezionaCollegati = SelezionaCollegati;
      pannello.CommutaRitaglio = CommutaRitaglio;
      pannello.CommutaEffetto = CommutaEffetto;
      pannello.ApriEffetto = ApriEffetto;
      pannello.EliminaEffetto = EliminaEffetto;
      pannello.SpostaEffetto = SpostaEffetto;
      pannello.EspandiEffetti = EspandiEffetti;
      pannello.ImpostaColore = ImpostaColore;
      pannello.Avvisa = testo => Messaggio = testo;
      pannello.ImpostaRigaFiltro = mostra =>
      {
         _impostazioni.Impostazioni.PannelloLivelli.MostraFiltro = mostra;
         _impostazioni.Salva();
      };
      InizializzaMaschere();
      InizializzaRiempimento();
      InizializzaRegolazioni();
      pannello.ImpostaOpzioni(_impostazioni.Impostazioni.PannelloLivelli);
   }

   //I livelli su cui lavorano i comandi (posti dal basso; nessuno se non c'è un documento)
   private IReadOnlyList<int> Selezionati => DocumentoPerCronologia?.Documento.Stato.Selezionati ?? [];

   /// <summary>Comandi dei livelli; false se la funzione non è di questa parte</summary>
   private bool EseguiLivelli(Funzione funzione)
   {
      Documento? documento = DocumentoPerCronologia?.Documento;
      IReadOnlyList<int> scelti = Selezionati;
      //I comandi che scelgono i livelli passano solo dalle righe che si vedono: il filtro e i gruppi chiusi ne nascondono
      IReadOnlyList<int> mostrati = DocumentoPerCronologia?.Mostrati ?? [];
      if (Disposizioni.TryGetValue(funzione.Id, out Disposizione disposizione))
      {
         Disponi(disposizione, funzione);
         return true;
      }

      if (VoceStile.Effetto(funzione.Id) is TipoEffetto effetto && funzione.Stato == StatoFunzione.Completata)
      {
         _ = MostraStileLivello(effetto);
         return true;
      }

      if (ComandiBlocco.TryGetValue(funzione.Id, out BlocchiLivello blocco))
      {
         CambiaBlocchi(funzione.Id, s => BlocchiLivelli.Commuta(s, blocco));
         return true;
      }

      switch (funzione.Id)
      {
         case "layer.new.layer":
            _ = AggiungiLivello(conFinestra: true, sotto: false);
            return true;
         case "layer.new.layerQuick":
            _ = AggiungiLivello(conFinestra: false, sotto: false);
            return true;
         case "layer.new.group":
            _ = AggiungiGruppo(conFinestra: true);
            return true;
         case "layer.new.groupFromLayers" or "layer.groupLayers":
            _ = Raggruppa(scelti, conFinestra: funzione.Id == "layer.new.groupFromLayers", funzione.Id);
            return true;
         case "layer.ungroupLayers":
            Separa();
            return true;
         case "layer.mergeGroup":
            UnisciGruppo(timbra: AltSullaVoce);
            return true;
         case "layer.setExpanded" or "layer.expandAllGroups" or "layer.collapseAllGroups":
            ApriGruppi(funzione.Id);
            return true;
         case "layer.new.backgroundFromLayer":
            SfondoDaLivello();
            return true;
         case "layer.new.layerFromBackground":
            _ = LivelloDaSfondo(conFinestra: true);
            return true;
         case "layer.duplicate" or "layer.copyToDocument":
            _ = DuplicaConFinestra(scelti, funzione.Id);
            return true;
         case "layer.new.viaCopy":
            Duplica(scelti, funzione.Id);
            return true;
         case "layer.rename":
            RinominaAttivo();
            return true;
         case "layer.layerStyle.opzioniDiFusione":
            _ = MostraStileLivello();
            return true;
         case "layer.layerStyle.replace":
            ModificaStile();
            return true;
         case "layer.layerStyle.bevel.contour":
            _ = MostraStileLivello(scegli: finestra => finestra.MostraProfilo());
            return true;
         case "layer.layerStyle.bevel.texture":
            _ = MostraStileLivello(scegli: finestra => finestra.MostraTrama());
            return true;
         case "layer.layerStyle.bevel.stroke":
            _ = MostraStileLivello(scegli: finestra => finestra.ScegliRilievoTraccia());
            return true;
         case "layer.layerStyle.globalLight":
            _ = MostraLuceGlobale();
            return true;
         case "layer.layerStyle.contours.new" or "layer.layerStyle.contours.delete" or "layer.layerStyle.contours.load" or "layer.layerStyle.contours.save":
            MostraContorni(funzione.Id);
            return true;
         case "gradient.presets.new" or "gradient.presets.edit" or "gradient.presets.importGrd" or "gradient.presets.reset":
            MostraSfumature(funzione.Id);
            return true;
         case "pattern.presets.new" or "pattern.presets.edit" or "pattern.rename" or "pattern.delete" or "pattern.import" or "pattern.export":
            MostraPattern(funzione.Id);
            return true;
         case "layer.layerStyle.copiaStileLivello" or "layer.layerStyle.incollaStileLivello" or "layer.layerStyle.cancellaStileLivello" or "layer.layerStyle.clearDisabled" or "layer.layerStyle.clearAllDisabled"
            or "layer.layerStyle.nascondiTuttiGliEffetti" or "layer.layerStyle.showAllEffects" or "layer.layerStyle.scalaEffetti" or "layer.layerStyle.creaLivello":
            GestisciStile(funzione);
            return true;
         case "layer.layerStyle.transferEffects":
            //Si trascina nel pannello: il comando lo mostra e dice come
            MostraAreaDiLavoro();
            _factory.MostraPannello("livelli");
            Messaggio = Lingua.Istanza.T("effetti.comeSpostare", "Nel pannello Livelli trascina il segno fx, la riga Effetti o un solo effetto su un altro livello; con Alt ne porti una copia");
            return true;
         case "layer.setEffectsVisible":
            CommutaEffettiSelezionati();
            return true;
         case "layer.setEffectsExpanded":
            if (!scelti.Any(i => !documento!.Livelli[i].Effetti.Vuoto))
            {
               Messaggio = MotivoNoEffetti;
            }

            EspandiEffetti(scelti);
            return true;
         case "layer.delete":
            _ = EliminaConDomanda(nascosti: false);
            return true;
         case "layer.deleteQuick":
            Elimina(scelti, nascosti: false);
            return true;
         case "layer.deleteHidden":
            _ = EliminaConDomanda(nascosti: true);
            return true;
         case "layer.cleanup":
            _ = PulisciConFinestra();
            return true;
         case "layer.filter" or "select.findLayers":
            MostraAreaDiLavoro();
            _factory.MostraPannello("livelli");
            if (funzione.Id == "layer.filter")
            {
               _factory.Livelli.FiltraDaComando();
            }
            else
            {
               _factory.Livelli.TrovaPerNome();
            }

            return true;
         case "select.isolateLayers":
            MostraAreaDiLavoro();
            _factory.MostraPannello("livelli");
            _factory.Livelli.CommutaIsolamento();
            return true;
         case "layer.select" or "layer.moveTo" or "layer.setLabelColor":
            //Si sceglie, si trascina e si colora nel pannello: il comando lo mostra
            MostraAreaDiLavoro();
            _factory.MostraPannello("livelli");
            return true;
         //Dal menu, con Alt premuto, Unisci diventa Timbra
         case "layer.mergeDown" or "layer.mergeLayers" or "layer.stampDown":
            _ = Unisci(timbra: funzione.Id == "layer.stampDown" || AltSullaVoce);
            return true;
         case "layer.mergeVisible" or "layer.stampVisible":
            UnisciVisibili(timbra: funzione.Id == "layer.stampVisible" || AltSullaVoce);
            return true;
         case "layer.flattenImage":
            _ = UnisciImmagine();
            return true;
         case "layer.lockLayers":
            _ = BloccaConFinestra();
            return true;
         case "layer.toggleLock":
            CambiaBlocchi(funzione.Id, s =>
            {
               (StatoDocumento nuovo, _ultimiBlocchi) = BlocchiLivelli.CommutaUltimi(s, _ultimiBlocchi);
               return nuovo;
            });
            return true;
         case "layer.unlock":
            CambiaBlocchi(funzione.Id, s => BlocchiLivelli.Sblocca(s, scelti));
            return true;
         case "layer.linkLayers":
            Collega();
            return true;
         case "layer.selectLinked":
            SelezionaCollegati(scelti);
            return true;
         case "layer.toggleLink":
            CommutaCollegamento(scelti);
            return true;
         //Una voce sola: se i livelli selezionati sono già ritagliati, Crea diventa Rilascia
         case "layer.createClippingMask" or "layer.releaseClippingMask":
            Ritaglia(rilascia: funzione.Id == "layer.releaseClippingMask" || (documento is not null && RitaglioLivelli.Rilascia(documento.Stato)));
            return true;
         case "layer.setOpacity":
            VaiAspetto("opacita", _factory.Livelli.Opacita.Scrivi);
            return true;
         case "layer.setFill":
            VaiAspetto("riempimento", _factory.Livelli.Riempimento.Scrivi);
            return true;
         case "layer.setBlendMode":
            VaiAspetto("metodo", _factory.Livelli.ScegliMetodo);
            return true;
         case "layer.selectAbove":
            //Dall'ultimo in cima si ricomincia dal fondo, e viceversa
            documento?.SelezionaLivello(SelezioneLivelli.Vicino(documento.Stato, sopra: true, mostrati));
            return true;
         case "layer.selectBelow":
            documento?.SelezionaLivello(SelezioneLivelli.Vicino(documento.Stato, sopra: false, mostrati));
            return true;
         case "layer.selectTop":
            documento?.SelezionaLivello(mostrati.LastOrDefault(-1));
            return true;
         case "layer.selectBottom":
            documento?.SelezionaLivello(mostrati.FirstOrDefault(-1));
            return true;
         case "layer.addAboveToSelection" or "layer.addBelowToSelection":
            documento?.SelezionaLivelli(SelezioneLivelli.Estendi(documento.Stato, sopra: funzione.Id == "layer.addAboveToSelection", mostrati));
            return true;
         case "select.allLayers":
            //Anche quelli nei gruppi chiusi, ma non quelli che il filtro nasconde
            documento?.SelezionaLivelli(SelezioneLivelli.Tutti(documento.Stato, DocumentoPerCronologia!.Filtro.Trovati(documento.Stato)));
            return true;
         case "select.deselectLayers":
            documento?.SelezionaLivelli([]);
            return true;
         case "layer.hideLayers":
            //La scorciatoia alterna: se sono già tutti nascosti li mostra
            ImpostaVisibilita(scelti, documento is not null && scelti.All(i => !documento.Livelli[i].Visibile), funzione);
            return true;
         case "layer.showLayers":
            ImpostaVisibilita(scelti, true, funzione);
            return true;
         case "layer.showOnly":
            MostraSolo(scelti);
            return true;
         case "layer.panelOptions":
            _ = MostraOpzioniLivelli();
            return true;
      }

      return false;
   }

   /// <summary>Livello nuovo accanto a quelli selezionati: con la finestra si sceglie tutto, senza è vuoto e normale</summary>
   private async Task AggiungiLivello(bool conFinestra, bool sotto)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      OpzioniNuovoLivello? opzioni = new(NuovoLivello.NomeProposto(stato, Lingua.Istanza.T("livello.nome", "Livello {0}")))
      {
         Sotto = sotto,
         Colore = GruppiLivelli.ColoreDelGruppo(stato, sotto: sotto)
      };
      if (conFinestra && RichiestaNuovoLivello is not null)
      {
         opzioni = await RichiestaNuovoLivello(stato, opzioni.Nome, sotto);
      }

      if (opzioni is not null)
      {
         Modifica(documento, Lingua.Istanza.T("cronologia.nuovoLivello", "Nuovo livello"), "layer.new.layer", s => NuovoLivello.Aggiungi(s, opzioni));
      }
   }

   #region Gruppi

   /// <summary>Un gruppo vuoto sopra i livelli selezionati: con la finestra si sceglie tutto, senza ha il nome proposto e Attraversa</summary>
   private async Task AggiungiGruppo(bool conFinestra)
   {
      if (DocumentoPerCronologia is DocumentoViewModel documento && await ScelteGruppo(documento.Documento.Stato, conFinestra, daLivelli: false) is OpzioniNuovoLivello opzioni)
      {
         Modifica(documento, Lingua.Istanza.T("cronologia.nuovoGruppo", "Nuovo gruppo"), "layer.new.group", s => GruppiLivelli.Nuovo(s, opzioni));
      }
   }

   private async Task<OpzioniNuovoLivello?> ScelteGruppo(StatoDocumento stato, bool conFinestra, bool daLivelli)
   {
      string nome = NuovoLivello.NomeProposto(stato, Lingua.Istanza.T("gruppo.nome", "Gruppo {0}"));
      return conFinestra && RichiestaNuovoGruppo is not null
         ? await RichiestaNuovoGruppo(stato, nome, daLivelli)
         : new OpzioniNuovoLivello(nome) { Metodo = MetodoFusione.Attraversa, Colore = GruppiLivelli.ColoreDelGruppo(stato, nuovoGruppo: true) };
   }

   /// <summary>I livelli indicati vanno in un gruppo nuovo. Senza livelli selezionati Raggruppa ne crea uno vuoto in cima</summary>
   private async Task Raggruppa(IReadOnlyList<int> indici, bool conFinestra, string idFunzione)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato.ConSelezionati(indici);
      if (indici.Count == 0 && idFunzione == "layer.groupLayers")
      {
         await AggiungiGruppo(conFinestra: false);
      }
      else if (!GruppiLivelli.Raggruppabili(stato))
      {
         Messaggio = indici.Count == 0 ? MotivoNoElimina(stato)
            : Lingua.Istanza.T("livelli.gruppo.sfondo", "Lo Sfondo non può stare in un gruppo: prima va trasformato in un livello (doppio clic sulla sua riga)");
      }
      else if (await ScelteGruppo(stato, conFinestra, daLivelli: true) is OpzioniNuovoLivello opzioni)
      {
         string nome = idFunzione == "layer.groupLayers" ? CatalogoFunzioni.Trova(idFunzione)?.Titolo ?? string.Empty : Lingua.Istanza.T("cronologia.gruppoDaLivelli", "Gruppo da livelli");
         Modifica(documento, nome, idFunzione, s => GruppiLivelli.Raggruppa(s.ConSelezionati(indici), opzioni));
      }
   }

   private void Separa()
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      if (GruppiLivelli.Separabili(stato))
      {
         Modifica(documento, CatalogoFunzioni.Trova("layer.ungroupLayers")?.Titolo ?? string.Empty, "layer.ungroupLayers", GruppiLivelli.Separa);
      }
      else
      {
         Messaggio = MotivoNoGruppo(stato);
      }
   }

   private void UnisciGruppo(bool timbra)
   {
      if (DocumentoPerCronologia?.Documento.Stato is StatoDocumento stato && !LivelliViewModel.SoloGruppo(stato))
      {
         Messaggio = MotivoNoGruppo(stato);
      }
      else
      {
         _ = Unisci(timbra);
      }
   }

   private static string MotivoNoGruppo(StatoDocumento stato) => stato.Selezionati.Count == 0
      ? MotivoNoElimina(stato)
      : Lingua.Istanza.T("livelli.gruppo.nessuno", "Fra i livelli selezionati non c'è un gruppo");

   /// <summary>Apre o chiude i gruppi selezionati (se non ce ne sono, quelli in cui stanno i livelli selezionati), o tutti</summary>
   private void ApriGruppi(string idFunzione)
   {
      if (DocumentoPerCronologia?.Documento is not Documento documento)
      {
         return;
      }

      StatoDocumento stato = documento.Stato;
      int[] gruppi = [.. Enumerable.Range(0, stato.Livelli.Count).Where(i => stato.Livelli[i].Gruppo)];
      if (idFunzione != "layer.setExpanded")
      {
         documento.ApriGruppi(gruppi, idFunzione == "layer.expandAllGroups");
         return;
      }

      int[] scelti = [.. gruppi.Where(stato.Selezionati.Contains)];
      if (scelti.Length == 0)
      {
         scelti = [.. stato.Selezionati.Select(i => GruppiLivelli.Padre(stato, i)).Where(i => i >= 0).Distinct()];
      }

      if (scelti.Length == 0)
      {
         Messaggio = MotivoNoGruppo(stato);
         return;
      }

      documento.ApriGruppi(scelti, scelti.Any(i => !stato.Livelli[i].Aperto));
   }

   #endregion

   /// <summary>Il livello attivo (il più alto dei selezionati) diventa lo Sfondo. Le parti trasparenti prendono il colore di sfondo: bianco, finché non ci sono i colori degli strumenti</summary>
   private void SfondoDaLivello()
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento prima = documento.Documento.Stato;
      if (prima.Selezionati.Count == 0)
      {
         Messaggio = MotivoNoElimina(prima);
         return;
      }

      if (!SfondoLivello.PuoDiventareSfondo(prima))
      {
         Messaggio = !SfondoLivello.HaSfondo(prima) ? Lingua.Istanza.T("livelli.sfondo.gruppo", "Un gruppo non può diventare lo Sfondo: prima va unito in un livello (Ctrl+E)")
            : Lingua.Istanza.T("livelli.sfondo.esiste", "Il documento ha già uno Sfondo: può averne uno solo");
         return;
      }

      Modifica(documento, Lingua.Istanza.T("cronologia.sfondoDaLivello", "Sfondo da livello"), "layer.new.backgroundFromLayer",
         s => SfondoLivello.DaLivello(s, Lingua.Istanza.T("livello.sfondo", "Sfondo"), SKColors.White));
      StatoDocumento dopo = documento.Documento.Stato;
      if (dopo != prima && dopo.LivelloAttivo?.Pixel != prima.LivelloAttivo?.Pixel)
      {
         Messaggio = Lingua.Istanza.T("livelli.sfondo.riempito", "Sfondo da livello: le parti trasparenti ora sono bianche");
      }
   }

   /// <summary>Lo Sfondo diventa un livello, anche se quello attivo è un altro: con la finestra si sceglie tutto, senza è normale con il nome proposto</summary>
   private async Task LivelloDaSfondo(bool conFinestra)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      if (!SfondoLivello.HaSfondo(stato))
      {
         Messaggio = Lingua.Istanza.T("livelli.sfondo.manca", "Il documento non ha uno Sfondo");
         return;
      }

      OpzioniNuovoLivello? opzioni = new(SfondoLivello.NomeProposto(stato, Lingua.Istanza.T("livello.nome", "Livello {0}")));
      if (conFinestra && RichiestaLivelloDaSfondo is not null)
      {
         opzioni = await RichiestaLivelloDaSfondo(stato, opzioni.Nome);
      }

      if (opzioni is not null)
      {
         Modifica(documento, Lingua.Istanza.T("livelloDaSfondo.titolo", "Livello da sfondo"), "layer.new.layerFromBackground", s => SfondoLivello.DaSfondo(s, opzioni));
      }
   }

   /// <summary>Copia subito i livelli sopra gli originali: Ctrl+J, riga trascinata sul pulsante Nuovo livello</summary>
   private void Duplica(IReadOnlyList<int> indici, string idFunzione)
   {
      if (DocumentoPerCronologia is DocumentoViewModel documento && indici.Count > 0)
      {
         //Un gruppo si copia con quello che contiene
         StatoDocumento stato = documento.Documento.Stato;
         indici = GruppiLivelli.Principali(stato, indici);
         IReadOnlyList<string> nomi = NomiCopie(documento, [.. indici.Select(i => stato.Livelli[i])], documento);
         Modifica(documento, NomeDuplica(idFunzione, stato, indici), idFunzione,
            //Un livello solo copiato con Ctrl+J è pronto da modificare: non prende i blocchi dell'originale. Un gruppo li tiene
            s => DuplicaLivelli.Duplica(s, indici, nomi, senzaBlocchi: idFunzione == "layer.new.viaCopy" && indici.Count == 1 && !stato.Livelli[indici[0]].Gruppo));
      }
   }

   /// <summary>Duplica livello e Copia livelli nel documento: la finestra è la stessa, la seconda parte dagli altri documenti</summary>
   private async Task DuplicaConFinestra(IReadOnlyList<int> indici, string idFunzione)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel origine || RichiestaDuplicaLivello is null || indici.Count == 0)
      {
         return;
      }

      bool altrove = idFunzione == "layer.copyToDocument";
      StatoDocumento stato = origine.Documento.Stato;
      indici = GruppiLivelli.Principali(stato, indici);
      IReadOnlyList<Livello> originali = [.. indici.Select(i => stato.Livelli[i])];
      string operazione = NomeDuplica(idFunzione, stato, indici);
      IReadOnlyList<DocumentoViewModel> documenti = altrove ? [.. _factory.Documenti.Where(d => d != origine)] : _factory.Documenti;
      DocumentoViewModel? iniziale = altrove ? documenti.FirstOrDefault(d => d.Id == _ultimaDestinazione) ?? documenti.FirstOrDefault() : origine;
      SceltaDuplica? scelta = await RichiestaDuplicaLivello(new RichiestaDuplica(operazione, origine, originali, documenti, iniziale,
         d => NomiCopie(origine, originali, d)[0], _factory.ProssimoSenzaTitolo));
      if (scelta is null)
      {
         return;
      }

      //Un livello solo prende il nome scritto, più di uno ognuno il suo
      IReadOnlyList<string> nomi = indici.Count == 1 ? [scelta.Nome] : NomiCopie(origine, originali, scelta.Destinazione);
      string copiati = indici.Count == 1 ? Lingua.Istanza.F("duplica.fattoUno", scelta.Nome) : Lingua.Istanza.F("livelli.quanti", indici.Count);
      if (scelta.Destinazione == origine)
      {
         Modifica(origine, operazione, idFunzione, s => DuplicaLivelli.Duplica(s, indici, nomi));
         return;
      }

      if (scelta.Destinazione is not DocumentoViewModel destinazione)
      {
         DuplicaInNuovo(() => DuplicaLivelli.InDocumentoNuovo(stato, indici, nomi), scelta.NomeDocumento, copiati, operazione, idFunzione);
         return;
      }

      _ultimaDestinazione = destinazione.Id;
      StatoDocumento prima = destinazione.Documento.Stato;
      Modifica(destinazione, operazione, idFunzione, s => DuplicaLivelli.CopiaIn(s, stato, indici, nomi, scelta.AlCentro));
      if (destinazione.Documento.Stato == prima)
      {
         return;
      }

      Messaggio = Lingua.Istanza.F("duplica.fatto", copiati, destinazione.Nome);
      if (scelta.Passa)
      {
         _factory.AttivaDocumento(destinazione);
      }
   }

   private void DuplicaInNuovo(Func<Documento> crea, string? nomeScelto, string copiati, string operazione, string idFunzione)
   {
      try
      {
         Documento documento = crea();
         string nome = _factory.NomeNuovo(nomeScelto);
         //Il contenuto non è in nessun file: alla chiusura si chiede se salvarlo
         documento.Modificato = true;
         documento.AvviaCronologia(operazione, idFunzione, nome);
         _ = _factory.AggiungiDocumento(new DocumentoViewModel(documento, nome));
         Messaggio = Lingua.Istanza.F("duplica.fatto", copiati, nome);
      }
      catch (OutOfMemoryException ex)
      {
         Log.Warning(ex, "Livello non duplicato in un documento nuovo");
         Avviso?.Invoke(operazione, Lingua.Istanza.T("cronologia.memoria"));
      }
   }

   /// <summary>Il nome si scrive nella riga del pannello Livelli, che si mostra se è chiuso. Lo Sfondo non ha un nome da cambiare: la barra di stato dice perché</summary>
   private void RinominaAttivo()
   {
      if (DocumentoPerCronologia?.Documento.Stato is not StatoDocumento stato)
      {
         return;
      }

      if (!RinominaLivelli.Possibile(stato, stato.IndiceAttivo))
      {
         Messaggio = Lingua.Istanza.T("livelli.rinomina.sfondo", "Lo Sfondo non si può rinominare: prima va trasformato in un livello (doppio clic sulla sua riga)");
         return;
      }

      MostraAreaDiLavoro();
      _factory.MostraPannello("livelli");
      _factory.Livelli.RinominaAttivo();
   }

   /// <summary>I livelli selezionati vanno più su, più giù o si scambiano i posti; se non si può, la barra di stato dice perché</summary>
   private void Disponi(Disposizione come, Funzione funzione)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      if (DisponiLivelli.Possibile(documento.Documento.Stato, come))
      {
         Modifica(documento, funzione.Titolo, funzione.Id, s => DisponiLivelli.Disponi(s, come));
      }
      else
      {
         Messaggio = MotivoNoDisponi(documento.Documento.Stato, documento.Documento.Stato.Selezionati, come);
      }
   }

   private static string MotivoNoDisponi(StatoDocumento stato, IReadOnlyList<int> indici, Disposizione come) =>
      indici.Count == 0 ? MotivoNoElimina(stato)
      : !DisponiLivelli.Spostabili(stato, indici) ? Lingua.Istanza.T("livelli.disponi.sfondo", "Lo Sfondo resta sempre in fondo: per spostarlo va prima trasformato in un livello (doppio clic sulla sua riga)")
      : come switch
      {
         Disposizione.Inverti => Lingua.Istanza.T("livelli.disponi.inverti", "Per invertire l'ordine servono almeno due livelli selezionati"),
         Disposizione.PrimoPiano or Disposizione.Avanti => Lingua.Istanza.T("livelli.disponi.cima", "I livelli selezionati sono già in cima"),
         _ => Lingua.Istanza.T("livelli.disponi.fondo", "I livelli selezionati sono già in fondo")
      };

   /// <summary>Righe trascinate nel pannello: i livelli vanno nello spazio indicato, o ci vanno delle copie</summary>
   private void Riordina(IReadOnlyList<int> indici, PostoPila posto, bool copia)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento || indici.Count == 0)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      if (copia)
      {
         indici = GruppiLivelli.Principali(stato, indici);
         IReadOnlyList<string> nomi = NomiCopie(documento, [.. indici.Select(i => stato.Livelli[i])], documento);
         Modifica(documento, NomeDuplica("layer.duplicate", stato, indici), "layer.duplicate", s => DisponiLivelli.Copia(s, indici, posto, nomi));
      }
      else if (!DisponiLivelli.Spostabili(stato, indici))
      {
         Messaggio = MotivoNoDisponi(stato, indici, Disposizione.Avanti);
      }
      else if (DisponiLivelli.Sposta(stato, indici, posto) != stato)
      {
         Modifica(documento, Lingua.Istanza.T("cronologia.ordineLivelli", "Ordine dei livelli"), "layer.moveTo", s => DisponiLivelli.Sposta(s, indici, posto));
      }
   }

   #region Opacità e riempimento

   //Due cifre entro questo tempo fanno un numero solo
   private const long TempoCifre = 700;

   //Con questi strumenti i tasti numerici e quelli del metodo di fusione sono dello strumento (opacità, flusso, intensità), non del livello
   private static readonly HashSet<string> _strumentiPittura =
   [
      "tool.brush", "tool.pencil", "tool.colorReplacement", "tool.mixerBrush", "tool.adjustmentBrush", "tool.cloneStamp", "tool.patternStamp",
      "tool.historyBrush", "tool.artHistoryBrush", "tool.eraser", "tool.backgroundEraser", "tool.magicEraser", "tool.gradient", "tool.paintBucket",
      "tool.blur", "tool.sharpen", "tool.smudge", "tool.dodge", "tool.burn", "tool.sponge"
   ];

   //L'ultima cifra premuta: quando, per quale valore e su quali livelli
   private (int Cifra, long Ora, PercentualeLivelli Regola, DocumentoViewModel Documento, IReadOnlyList<int> Livelli)? _ultimaCifra;

   /// <summary>Tasto numerico fuori dai campi di testo: l'opacità dei livelli selezionati o, con Shift, il riempimento. Falso se il tasto non serve qui</summary>
   public bool TastoPercento(int cifra, bool riempimento)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return false;
      }

      PercentualeLivelli regola = riempimento ? PercentualeLivelli.Riempimento : PercentualeLivelli.Opacita;
      if (_strumentiPittura.Contains(StrumentoAttivo.Id))
      {
         Messaggio = Lingua.Istanza.F($"livelli.{ChiaveAspetto(regola)}.strumento", StrumentoAttivo.Titolo);
         return true;
      }

      ConfermaPannelli();
      IReadOnlyList<int> livelli = documento.Documento.Stato.Selezionati;
      long ora = Environment.TickCount64;
      int? prima = _ultimaCifra is { } ultima && ora - ultima.Ora <= TempoCifre && ultima.Regola == regola && ultima.Documento == documento && ultima.Livelli.SequenceEqual(livelli)
         ? ultima.Cifra : null;
      _ultimaCifra = (cifra, ora, regola, documento, livelli);
      //La seconda cifra corregge la riga della prima; un numero nuovo ne ha una sua
      ImpostaPercento(documento, regola, PercentualeLivelli.DaCifre(prima, cifra), continua: prima is not null);
      return true;
   }

   private static string ChiaveAspetto(PercentualeLivelli regola) => regola == PercentualeLivelli.Riempimento ? "riempimento" : "opacita";

   private void ImpostaPercento(DocumentoViewModel documento, PercentualeLivelli regola, int percento, bool continua)
   {
      string chiave = ChiaveAspetto(regola);
      CambiaAspetto(documento, chiave, regola == PercentualeLivelli.Riempimento ? "layer.setFill" : "layer.setOpacity", s => regola.Imposta(s, percento),
         Lingua.Istanza.F("livelli." + chiave, $"{Math.Clamp(percento, 0, 100)}%"), continua);
   }

   //Opacità, riempimento o metodo di fusione dei livelli selezionati: quelli bloccati del tutto restano com'erano, e lo si dice
   private void CambiaAspetto(DocumentoViewModel documento, string chiave, string id, Func<StatoDocumento, StatoDocumento> operazione, string messaggio, bool continua)
   {
      StatoDocumento stato = documento.Documento.Stato;
      if (documento.VistaMaschera == VistaMaschera.Sola)
      {
         Messaggio = LivelliViewModel.MotivoSoloMaschera;
         return;
      }

      if (!AspettoLivelli.Possibile(stato))
      {
         Messaggio = MotivoNoAspetto(stato, chiave);
         return;
      }

      if (!continua)
      {
         documento.Documento.Cronologia.ChiudiRiga();
      }

      Modifica(documento, Lingua.Istanza.T("cronologia." + chiave), id, operazione, AspettoLivelli.Modificabili(stato), continua);
      int bloccati = EliminaLivelli.Bloccati(stato, stato.Selezionati).Count;
      Messaggio = messaggio + (bloccati > 0 ? " · " + Lingua.Istanza.F("livelli.blocchi.saltati", bloccati) : string.Empty);
   }

   /// <summary>Perché opacità, riempimento o metodo ("opacita", "riempimento", "metodo") non si possono cambiare: nessun livello selezionato, solo lo Sfondo o solo livelli bloccati</summary>
   internal static string MotivoNoAspetto(StatoDocumento stato, string chiave) => stato.Selezionati.Count == 0
      ? MotivoNoElimina(stato)
      : Lingua.Istanza.T($"livelli.{chiave}.{(BlocchiLivelli.Possibile(stato) ? "bloccato" : "sfondo")}");

   //Il comando porta nel pannello, dove il valore si scrive o si sceglie
   private void VaiAspetto(string chiave, Action scegli)
   {
      MostraAreaDiLavoro();
      _factory.MostraPannello("livelli");
      if (DocumentoPerCronologia?.Documento.Stato is StatoDocumento stato && !AspettoLivelli.Possibile(stato))
      {
         Messaggio = MotivoNoAspetto(stato, chiave);
      }
      else
      {
         scegli();
      }
   }

   #endregion

   #region Metodo di fusione

   /// <summary>Shift+Alt+lettera: il metodo di quella lettera. Falso se la lettera è libera o non c'è un documento</summary>
   public bool TastoMetodo(char lettera)
   {
      if (NomiLivelli.MetodoDaLettera(lettera) is not MetodoFusione metodo || !MetodoDaTastiera(out DocumentoViewModel? documento))
      {
         return false;
      }

      if (documento is not null)
      {
         ImpostaMetodo(documento, metodo, continua: false);
      }

      return true;
   }

   /// <summary>Shift+più e Shift+meno: il metodo dopo o prima nell'elenco. Falso se non c'è un documento</summary>
   public bool TastoMetodoVicino(bool avanti)
   {
      if (!MetodoDaTastiera(out DocumentoViewModel? documento))
      {
         return false;
      }

      if (documento is not null)
      {
         ImpostaMetodo(documento, AspettoLivelli.MetodoVicino(documento.Documento.Stato, avanti), continua: true);
      }

      return true;
   }

   //Con uno strumento che dipinge i tasti sono del suo metodo: vero, ma senza documento. Il pennello miscelatore non ne ha uno
   private bool MetodoDaTastiera(out DocumentoViewModel? documento)
   {
      documento = DocumentoPerCronologia;
      if (documento is null)
      {
         return false;
      }

      if (StrumentoAttivo.Id != "tool.mixerBrush" && _strumentiPittura.Contains(StrumentoAttivo.Id))
      {
         Messaggio = Lingua.Istanza.F("livelli.metodo.strumento", StrumentoAttivo.Titolo);
         documento = null;
         return true;
      }

      ConfermaPannelli();
      return true;
   }

   private void ImpostaMetodo(DocumentoViewModel documento, MetodoFusione metodo, bool continua) =>
      CambiaMetodo(documento, metodo, continua);

   private void CambiaMetodo(DocumentoViewModel documento, MetodoFusione metodo, bool continua)
   {
      StatoDocumento stato = documento.Documento.Stato;
      if (metodo == MetodoFusione.Attraversa && AspettoLivelli.Possibile(stato) && !AspettoLivelli.ConGruppi(stato))
      {
         Messaggio = Lingua.Istanza.T("livelli.metodo.soloGruppi", "Attraversa vale solo per i gruppi: fra i livelli selezionati non ce n'è uno");
         return;
      }

      CambiaAspetto(documento, "metodo", "layer.setBlendMode", s => AspettoLivelli.ImpostaMetodo(s, metodo), Lingua.Istanza.F("livelli.metodo", NomiLivelli.Metodo(metodo)), continua);
   }

   #endregion

   #region Blocchi

   /// <summary>Blocca livelli…: i cinque blocchi insieme</summary>
   private async Task BloccaConFinestra()
   {
      if (DocumentoPerCronologia?.Documento.Stato is not StatoDocumento stato)
      {
         return;
      }

      if (!BlocchiLivelli.Possibile(stato))
      {
         Messaggio = MotivoNoBlocchi(stato);
      }
      else if (RichiestaBlocchi is not null && await RichiestaBlocchi(stato) is { } scelta)
      {
         CambiaBlocchi("layer.lockLayers", s => BlocchiLivelli.Imposta(s, scelta.Metti, scelta.Togli));
      }
   }

   /// <summary>Una riga di cronologia, Blocca o Sblocca secondo cosa cambia; se non si può, la barra di stato dice perché</summary>
   private void CambiaBlocchi(string idFunzione, Func<StatoDocumento, StatoDocumento> operazione, int? quanti = null)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      if (quanti is null && !BlocchiLivelli.Possibile(stato))
      {
         Messaggio = MotivoNoBlocchi(stato);
         return;
      }

      StatoDocumento nuovo = operazione(stato);
      bool aggiunge = nuovo.Livelli.Zip(stato.Livelli).Any(c => (c.First.Blocchi & ~c.Second.Blocchi) != 0);
      bool piu = (quanti ?? BlocchiLivelli.Modificabili(stato).Count) > 1;
      Modifica(documento, aggiunge
         ? piu ? Lingua.Istanza.T("cronologia.bloccaPiu", "Blocca livelli") : Lingua.Istanza.T("cronologia.blocca", "Blocca livello")
         : piu ? Lingua.Istanza.T("cronologia.sbloccaPiu", "Sblocca livelli") : Lingua.Istanza.T("cronologia.sblocca", "Sblocca livello"),
         idFunzione, _ => nuovo);
   }

   /// <summary>Perché i blocchi non si possono cambiare: nessun livello selezionato, o solo lo Sfondo</summary>
   internal static string MotivoNoBlocchi(StatoDocumento stato) => stato.Selezionati.Count == 0
      ? MotivoNoElimina(stato)
      : Lingua.Istanza.T("livelli.blocchi.sfondo", "I blocchi dello Sfondo sono fissi: per cambiarli va prima trasformato in un livello (clic sul suo lucchetto)");

   #endregion

   #region Collegamenti

   internal static string MotivoNoCollega => Lingua.Istanza.T("livelli.collega.pochi", "Per collegarli servono almeno due livelli selezionati");

   /// <summary>Collega i livelli selezionati o, se lo sono già tutti, li scollega</summary>
   private void Collega()
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      bool scollega = CollegaLivelli.Scollegabili(stato);
      if (!scollega && !CollegaLivelli.Collegabili(stato))
      {
         Messaggio = stato.Selezionati.Count == 0 ? MotivoNoElimina(stato) : MotivoNoCollega;
         return;
      }

      Modifica(documento, LivelliViewModel.TitoloCollega(stato), "layer.linkLayers", scollega ? CollegaLivelli.Scollega : CollegaLivelli.Collega);
   }

   /// <summary>Alla selezione si aggiungono i livelli collegati a quelli indicati. Restano fuori quelli con il collegamento disattivato e quelli che il filtro nasconde</summary>
   private void SelezionaCollegati(IReadOnlyList<int> indici)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      IReadOnlyList<int> collegati = CollegaLivelli.ConCollegati(stato, indici);
      if (collegati.Count == indici.Count)
      {
         Messaggio = indici.Count == 0 ? MotivoNoElimina(stato)
            : CollegaLivelli.Selezionabili(stato.ConSelezionati(indici)) ? Lingua.Istanza.T("livelli.collegati.gia", "I livelli collegati sono già tutti selezionati")
            : indici.Any(i => stato.Livelli[i].Collegamento != 0) ? Lingua.Istanza.T("livelli.collegati.disattivati", "Il collegamento è disattivato: Shift+clic sulla catena per riattivarlo")
            : MotivoNoCollegato;
         return;
      }

      int[] visti = [.. collegati.Where(i => documento.Filtro.Mostra(stato, i))];
      documento.Documento.SelezionaLivelli(visti);
      Messaggio = Lingua.Istanza.F("livelli.collegati.selezionati", visti.Length)
         + (visti.Length < collegati.Count ? " · " + Lingua.Istanza.F("livelli.collegati.nascosti", collegati.Count - visti.Length) : string.Empty);
   }

   private static string MotivoNoCollegato => Lingua.Istanza.T("livelli.collegati.nessuno", "Nessuno dei livelli selezionati è collegato");

   /// <summary>Se fra i livelli indicati c'è un collegamento attivo si disattivano tutti, altrimenti si riattivano</summary>
   private void CommutaCollegamento(IReadOnlyList<int> indici)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato.ConSelezionati(indici);
      if (!stato.HaSelezionato(l => l.Collegamento != 0))
      {
         Messaggio = indici.Count == 0 ? MotivoNoElimina(stato) : MotivoNoCollegato;
         return;
      }

      bool attivo = !stato.HaSelezionato(l => l is { Collegamento: not 0, CollegamentoDisattivato: false });
      Modifica(documento, LivelliViewModel.TitoloAttivaCollegamento(stato), "layer.toggleLink", s => CollegaLivelli.Attiva(s, indici, attivo));
   }

   #endregion

   #region Maschera di ritaglio

   /// <summary>Ritaglia i livelli selezionati su quello che hanno sotto, o li libera</summary>
   private void Ritaglia(bool rilascia)
   {
      if (DocumentoPerCronologia is DocumentoViewModel documento)
      {
         Ritaglia(documento, documento.Documento.Stato.Selezionati, rilascia);
      }
   }

   private void Ritaglia(DocumentoViewModel documento, IReadOnlyList<int> indici, bool rilascia)
   {
      StatoDocumento stato = documento.Documento.Stato;
      if (rilascia ? !RitaglioLivelli.Rilasciabile(stato, indici) : !RitaglioLivelli.Creabile(stato, indici))
      {
         Messaggio = indici.Count == 0 ? MotivoNoElimina(stato)
            : rilascia ? Lingua.Istanza.T("livelli.ritaglio.nessuno", "Nessuno dei livelli selezionati è ritagliato")
            : LivelliViewModel.MotivoNoRitaglio(stato, indici);
         return;
      }

      string id = rilascia ? "layer.releaseClippingMask" : "layer.createClippingMask";
      Modifica(documento, CatalogoFunzioni.Trova(id)?.Titolo ?? id, id, s => rilascia ? RitaglioLivelli.Rilascia(s, indici) : RitaglioLivelli.Crea(s, indici));
   }

   /// <summary>Alt+clic sul bordo fra due righe: quella sopra si ritaglia, o torna libera. I livelli selezionati non cambiano</summary>
   private void CommutaRitaglio(int indice)
   {
      if (DocumentoPerCronologia is DocumentoViewModel documento)
      {
         Ritaglia(documento, [indice], rilascia: documento.Documento.Livelli[indice].Ritaglio);
      }
   }

   #endregion

   #region Colore

   /// <summary>I livelli selezionati prendono il colore, o lo perdono; il nome in cronologia dice quale</summary>
   private void ImpostaColore(ColoreLivello colore)
   {
      if (DocumentoPerCronologia is DocumentoViewModel documento)
      {
         Modifica(documento, Lingua.Istanza.F("cronologia.coloreLivello", NomiLivelli.Colore(colore)), "layer.setLabelColor", s => ColoreLivelli.Imposta(s, colore));
      }
   }

   #endregion

   #region Unisci e timbra

   /// <summary>Il comando viene da una voce di menu scelta con Alt premuto (lo dice la finestra): Unisci diventa Timbra</summary>
   public bool AltSullaVoce { get; set; }

   /// <summary>
   /// Unisci sotto, livelli o maschera di ritaglio, secondo i livelli selezionati; con <paramref name="timbra"/> gli originali restano.
   /// Se il livello sotto ha una maschera, che varrebbe anche per quello che ci si unisce, prima si chiede se applicarla
   /// </summary>
   private async Task Unisci(bool timbra)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      TipoUnione tipo = UnisciLivelli.Tipo(stato);
      if (tipo == TipoUnione.Nessuna)
      {
         Messaggio = MotivoNoUnisci(stato);
         return;
      }

      string id = timbra ? "layer.stampDown" : tipo switch
      {
         TipoUnione.Livelli => "layer.mergeLayers",
         TipoUnione.Gruppo => "layer.mergeGroup",
         _ => "layer.mergeDown"
      };
      string titolo = timbra ? LivelliViewModel.TitoloTimbra(stato) : LivelliViewModel.TitoloUnisci(stato);
      bool applica = false;
      if (UnisciLivelli.ChiedeMaschera(stato) && RichiestaDomanda is not null)
      {
         RispostaDomanda risposta = await RichiestaDomanda(new Domanda(titolo, Lingua.Istanza.F("livelli.unisci.maschera", stato.Livelli[UnisciLivelli.PostoSotto(stato)].Nome),
            Lingua.Istanza.T("livelli.maschera.applica", "Applica"), Lingua.Istanza.T("livelli.maschera.conserva", "Conserva")));
         if (risposta.Scelta == SceltaDomanda.Annulla)
         {
            return;
         }

         applica = risposta.Scelta == SceltaDomanda.Prima;
      }

      Modifica(documento, titolo, id, s => timbra
         ? UnisciLivelli.Timbra(s, Lingua.Istanza.F("livelli.unisci.nomeTimbro", s.LivelloAttivo!.Nome), applica)
         : UnisciLivelli.Unisci(s, applica));
   }

   private void UnisciVisibili(bool timbra)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      if (!UnisciLivelli.PossibileVisibili(stato))
      {
         Messaggio = UnisciLivelli.Visibili(stato).Count < 2
            ? Lingua.Istanza.T("livelli.unisci.pochiVisibili", "Servono almeno due livelli visibili")
            : Lingua.Istanza.T("livelli.unisci.attivoNascosto", "Il livello attivo non si vede: per unire i visibili va mostrato, o ne va scelto uno visibile");
         return;
      }

      string id = timbra ? "layer.stampVisible" : "layer.mergeVisible";
      Modifica(documento, CatalogoFunzioni.Trova(id)?.Titolo ?? string.Empty, id, s => timbra
         ? UnisciLivelli.TimbraVisibili(s, NuovoLivello.NomeProposto(s, Lingua.Istanza.T("livello.nome", "Livello {0}")))
         : UnisciLivelli.UnisciVisibili(s));
   }

   /// <summary>Tutto diventa lo Sfondo; se ci sono livelli nascosti, che si perdono, prima lo chiede</summary>
   private async Task UnisciImmagine()
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      if (!UnisciLivelli.PossibileImmagine(stato))
      {
         Messaggio = Lingua.Istanza.T("livelli.unisci.soloSfondo", "Il documento ha già solo lo Sfondo");
         return;
      }

      string titolo = CatalogoFunzioni.Trova("layer.flattenImage")?.Titolo ?? string.Empty;
      OpzioniPannelloLivelli opzioni = _impostazioni.Impostazioni.PannelloLivelli;
      IReadOnlyList<int> nascosti = EliminaLivelli.Nascosti(stato);
      if (nascosti.Count > 0 && opzioni.ChiediUnisciImmagine && RichiestaConfermaElimina is not null)
      {
         RispostaConferma risposta = await RichiestaConfermaElimina(titolo, DomandaElenco("livelli.unisci.domandaNascosti", stato, nascosti));
         if (!risposta.Conferma)
         {
            return;
         }

         if (risposta.NonChiederePiu)
         {
            opzioni.ChiediUnisciImmagine = false;
            _impostazioni.Salva();
         }
      }

      //Il bianco non dipende dal colore di sfondo scelto negli strumenti
      Modifica(documento, titolo, "layer.flattenImage", s => UnisciLivelli.UnisciImmagine(s, Lingua.Istanza.T("livello.sfondo", "Sfondo"), SKColors.White));
   }

   /// <summary>Perché i livelli selezionati non si possono unire: nessuno, nascosti, bloccati, gruppi di ritaglio a metà o niente sotto</summary>
   internal static string MotivoNoUnisci(StatoDocumento stato)
   {
      if (stato.LivelloAttivo is not Livello livello)
      {
         return MotivoNoElimina(stato);
      }

      if (stato.Selezionati.Count > 1)
      {
         return stato.Selezionati.All(i => stato.Livelli[i].Contenuto is RegolazioneLivello)
            ? Lingua.Istanza.T("livelli.unisci.soloRegolazioni", "Le regolazioni da sole non hanno pixel: va selezionato anche il livello che cambiano")
            : stato.Selezionati.Any(i => stato.Livelli[i].Visibile) ? Lingua.Istanza.T("livelli.unisci.gruppoParziale", "Un livello e quelli ritagliati su di lui si uniscono insieme: vanno selezionati tutti")
            : Lingua.Istanza.T("livelli.unisci.nascosti", "I livelli selezionati sono nascosti: ne serve almeno uno visibile");
      }

      Livello? sotto = UnisciLivelli.PostoSotto(stato) is >= 0 and int posto ? stato.Livelli[posto] : null;
      return !livello.Visibile ? Lingua.Istanza.F("livelli.unisci.nascosto", livello.Nome)
         : BlocchiLivelli.Vale(stato, stato.IndiceAttivo, BlocchiLivello.Tutto) ? Lingua.Istanza.F("livelli.unisci.bloccato", livello.Nome)
         : sotto is null ? Lingua.Istanza.T("livelli.unisci.nienteSotto", "Sotto non c'è nessun livello con cui unirlo")
         : sotto.Gruppo ? Lingua.Istanza.F("livelli.unisci.sottoGruppo", sotto.Nome)
         : !sotto.Visibile ? Lingua.Istanza.F("livelli.unisci.nascosto", sotto.Nome)
         : sotto.Contenuto is RegolazioneLivello ? Lingua.Istanza.F("livelli.unisci.sottoRegolazione", sotto.Nome)
         : sotto.Contenuto is not null ? Lingua.Istanza.F("livelli.unisci.sottoRiempimento", sotto.Nome)
         : BlocchiLivelli.Vale(sotto, BlocchiLivello.Immagine) ? Lingua.Istanza.F("livelli.unisci.bloccato", sotto.Nome)
         : Lingua.Istanza.F("livelli.unisci.sottoRitagliato", sotto.Nome);
   }

   #endregion

   /// <summary>Pulizia livelli: via i vuoti e nomi che dicono che cosa c'è, dopo aver visto l'elenco. Tutto in una riga di cronologia</summary>
   private async Task PulisciConFinestra()
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento || RichiestaPulizia is null)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      if (!PulisciLivelli.Possibile(stato))
      {
         Messaggio = MotivoNoPulizia;
         return;
      }

      if (await RichiestaPulizia(stato, _impostazioni.Impostazioni.PuliziaLivelli) is not { } scelta)
      {
         return;
      }

      _impostazioni.Impostazioni.PuliziaLivelli = scelta.Opzioni;
      _impostazioni.Salva();
      Modifica(documento, Lingua.Istanza.T("pulizia.titolo", "Pulizia livelli"), "layer.cleanup", s => PulisciLivelli.Applica(s, scelta.Voci));
      StatoDocumento dopo = documento.Documento.Stato;
      int eliminati = stato.Livelli.Count - dopo.Livelli.Count;
      Messaggio = Lingua.Istanza.F("pulizia.fatto", eliminati, scelta.Voci.Count(v => v.Nome is not null));
   }

   internal static string MotivoNoPulizia => Lingua.Istanza.T("pulizia.soloSfondo", "C'è solo lo Sfondo: non c'è niente da pulire");

   private static string NomeDuplica(string idFunzione, StatoDocumento stato, IReadOnlyList<int> indici) => idFunzione switch
   {
      "layer.copyToDocument" => Lingua.Istanza.T("duplica.titoloCopia", "Copia livelli nel documento"),
      "layer.new.viaCopy" => CatalogoFunzioni.Trova(idFunzione)?.Titolo ?? string.Empty,
      _ => indici.Count > 1 ? Lingua.Istanza.T("duplica.titoloPiu", "Duplica livelli")
         : stato.Livelli[indici[0]].Gruppo ? Lingua.Istanza.T("duplica.titoloGruppo", "Duplica gruppo") : Lingua.Istanza.T("duplica.titolo", "Duplica livello")
   };

   //In un altro documento il nome resta quello, tranne lo Sfondo dove uno Sfondo c'è già; l'opzione del pannello può togliere "copia"
   private IReadOnlyList<string> NomiCopie(DocumentoViewModel origine, IReadOnlyList<Livello> livelli, DocumentoViewModel? destinazione)
   {
      List<string> presenti = [.. destinazione?.Documento.Livelli.Select(l => l.Nome) ?? []];
      List<string> nomi = [];
      foreach (Livello livello in livelli)
      {
         bool copia = destinazione == origine || (livello.Sfondo && destinazione?.Documento.Livelli.Any(l => l.Sfondo) == true);
         string nome = copia && _impostazioni.Impostazioni.PannelloLivelli.AggiungiCopia
            ? DuplicaLivelli.NomeCopia(presenti, livello.Nome, Lingua.Istanza.T("duplica.suffisso", "copia"))
            : livello.Nome;
         presenti.Add(nome);
         nomi.Add(nome);
      }

      return nomi;
   }

   /// <summary>Elimina i livelli selezionati, o quelli nascosti, dopo la conferma (se non è stata spenta)</summary>
   private async Task EliminaConDomanda(bool nascosti)
   {
      if (DocumentoPerCronologia?.Documento.Stato is not StatoDocumento stato)
      {
         return;
      }

      IReadOnlyList<int> indici = nascosti ? EliminaLivelli.Nascosti(stato) : stato.Selezionati;
      if (!nascosti && RichiestaEliminaGruppo is not null && EliminaLivelli.ConGruppiPieni(stato, indici) && EliminaLivelli.PossibileInParte(stato, indici))
      {
         await EliminaGruppo(stato, indici);
         return;
      }

      if (!EliminaLivelli.Possibile(stato, indici))
      {
         Messaggio = nascosti && indici.Count == 0 ? Lingua.Istanza.T("livelli.eliminaNascosti.nessuno", "Non ci sono livelli nascosti") : MotivoNoElimina(stato, indici);
         return;
      }

      OpzioniPannelloLivelli opzioni = _impostazioni.Impostazioni.PannelloLivelli;
      if ((nascosti ? opzioni.ChiediEliminaNascosti : opzioni.ChiediElimina) && RichiestaConfermaElimina is not null)
      {
         RispostaConferma risposta = await RichiestaConfermaElimina(NomeElimina(stato, indici, nascosti), DomandaElimina(stato, indici, nascosti));
         if (!risposta.Conferma)
         {
            return;
         }

         if (risposta.NonChiederePiu)
         {
            _ = nascosti ? opzioni.ChiediEliminaNascosti = false : opzioni.ChiediElimina = false;
            _impostazioni.Salva();
         }
      }

      Elimina(indici, nascosti);
   }

   /// <summary>Di un gruppo si può eliminare tutto o solo il gruppo, e il contenuto resta: è una scelta, quindi si chiede sempre</summary>
   private async Task EliminaGruppo(StatoDocumento stato, IReadOnlyList<int> indici)
   {
      int quanti = GruppiLivelli.ConContenuto(stato, indici).Count(i => !stato.Livelli[i].Gruppo);
      string domanda = indici.Count == 1
         ? Lingua.Istanza.F("livelli.eliminaGruppo.domanda", stato.Livelli[indici[0]].Nome, quanti)
         : DomandaElenco("livelli.eliminaGruppo.domandaPiu", stato, indici);
      string nome = NomeElimina(stato, indici, nascosti: false);
      switch (await RichiestaEliminaGruppo!(nome, domanda, EliminaLivelli.Possibile(stato, indici), GruppiLivelli.PossibileSoloGruppi(stato, indici)))
      {
         case RispostaGruppo.Tutto:
            Elimina(indici, nascosti: false);
            break;
         case RispostaGruppo.SoloGruppo when DocumentoPerCronologia is DocumentoViewModel documento:
            Modifica(documento, nome, "layer.delete", s => GruppiLivelli.EliminaSoloGruppi(s, indici));
            break;
      }
   }

   private void Elimina(IReadOnlyList<int> indici, bool nascosti)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      if (!EliminaLivelli.Possibile(documento.Documento.Stato, indici))
      {
         Messaggio = MotivoNoElimina(documento.Documento.Stato, indici);
      }
      else
      {
         Modifica(documento, NomeElimina(documento.Documento.Stato, indici, nascosti), nascosti ? "layer.deleteHidden" : "layer.delete", s => EliminaLivelli.Elimina(s, indici));
      }
   }

   /// <summary>Perché i livelli indicati (se non si dice, quelli selezionati) non si possono eliminare: non ce ne sono, uno è bloccato, è l'unico, o sono tutti</summary>
   internal static string MotivoNoElimina(StatoDocumento stato, IReadOnlyList<int>? indici = null) =>
      EliminaLivelli.Bloccati(stato, indici ?? stato.Selezionati) is { Count: > 0 } bloccati ? Lingua.Istanza.F("livelli.elimina.bloccato", stato.Livelli[bloccati[^1]].Nome)
      : (indici ?? stato.Selezionati).Count == 0 ? Lingua.Istanza.T("livelli.nessunoSelezionato", "Nessun livello è selezionato")
      : stato.Livelli.Count == 1 ? Lingua.Istanza.T("livelli.elimina.unico", "È l'unico livello del documento: non si può eliminare")
      : Lingua.Istanza.T("livelli.elimina.tutti", "Sono tutti i livelli del documento: ne deve restare almeno uno");

   private static string NomeElimina(StatoDocumento stato, IReadOnlyList<int> indici, bool nascosti) => nascosti
      ? Lingua.Istanza.T("livelli.eliminaNascosti", "Elimina livelli nascosti")
      : indici.Count > 1 ? Lingua.Istanza.T("livelli.eliminaPiu", "Elimina livelli")
      : stato.Livelli[indici[0]].Gruppo ? Lingua.Istanza.T("livelli.eliminaGruppo", "Elimina gruppo")
      : Lingua.Istanza.T("livelli.elimina", "Elimina livello");

   //Se sono più di uno, o nascosti, dice quali sono, dall'alto come nel pannello (i primi dieci): possono essere fuori vista
   private static string DomandaElimina(StatoDocumento stato, IReadOnlyList<int> indici, bool nascosti)
   {
      if (!nascosti && indici.Count == 1)
      {
         return Lingua.Istanza.F("livelli.elimina.domanda", stato.Livelli[indici[0]].Nome);
      }

      return DomandaElenco(nascosti ? "livelli.eliminaNascosti.domanda" : "livelli.elimina.domandaPiu", stato, indici);
   }

   private static string DomandaElenco(string chiave, StatoDocumento stato, IReadOnlyList<int> indici)
   {
      const int massimo = 10;
      string nomi = string.Join(Environment.NewLine, indici.Reverse().Take(massimo).Select(i => "• " + stato.Livelli[i].Nome));
      return Lingua.Istanza.F(chiave, indici.Count) + Environment.NewLine + nomi
         + (indici.Count > massimo ? Environment.NewLine + Lingua.Istanza.F("livelli.eliminaNascosti.altri", indici.Count - massimo) : string.Empty);
   }

   //Dal pannello (occhio)
   private void ImpostaVisibilita(IReadOnlyCollection<int> indici, bool visibile) => ImpostaVisibilita(indici, visibile, null);

   private void ImpostaVisibilita(IReadOnlyCollection<int> indici, bool visibile, Funzione? daMenu)
   {
      Funzione? funzione = CatalogoFunzioni.Trova(visibile ? "layer.showLayers" : "layer.hideLayers");
      string nome = daMenu is not null && funzione is not null ? funzione.Titolo : Lingua.Istanza.T("cronologia.visibilita", "Visibilità livello");
      CambiaVisibilita(nome, funzione?.Id ?? "layer.hideLayers", s => VisibilitaLivelli.Imposta(s, indici, visibile));
   }

   private void MostraSolo(IReadOnlyList<int> indici)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento || documento.Documento.Livelli.Count < 2 || indici.Count == 0)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      IReadOnlyList<bool>? prima = documento.VisibilitaPrima;
      documento.VisibilitaPrima = VisibilitaLivelli.Solo(stato, indici) ? null : [.. stato.Livelli.Select(l => l.Visibile)];
      CambiaVisibilita(CatalogoFunzioni.Trova("layer.showOnly")?.Titolo ?? string.Empty, "layer.showOnly", s => VisibilitaLivelli.SoloQuesti(s, indici, prima));
   }

   //Con "visibilità annullabile" spenta nelle opzioni della cronologia il documento cambia senza una riga nuova
   private void CambiaVisibilita(string nome, string idFunzione, Func<StatoDocumento, StatoDocumento> operazione)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      if (Cronologia.Opzioni.VisibilitaAnnullabile)
      {
         Modifica(documento, nome, idFunzione, operazione);
      }
      else
      {
         documento.Documento.EseguiSenzaCronologia(operazione);
         Messaggio = nome;
      }
   }

   private async Task MostraOpzioniLivelli()
   {
      if (RichiestaOpzioniLivelli is not null && await RichiestaOpzioniLivelli(_impostazioni.Impostazioni.PannelloLivelli) is OpzioniPannelloLivelli scelte)
      {
         _impostazioni.Impostazioni.PannelloLivelli = scelte;
         _impostazioni.Salva();
         _factory.Livelli.ImpostaOpzioni(scelte);
      }
   }

   /// <summary>Prima di aprire il menu: Nascondi e Mostra accese secondo i livelli selezionati, le altre se c'è un documento</summary>
   private void AggiornaVociLivelli(VoceMenu voce, Funzione funzione)
   {
      StatoDocumento? stato = DocumentoPerCronologia?.Documento.Stato;
      if (Disposizioni.TryGetValue(funzione.Id, out Disposizione disposizione))
      {
         voce.Attiva = stato is not null && DisponiLivelli.Possibile(stato, disposizione);
         return;
      }

      if (ComandiBlocco.TryGetValue(funzione.Id, out BlocchiLivello blocco))
      {
         voce.Attiva = stato is not null && BlocchiLivelli.Possibile(stato, blocco);
         voce.Spuntata = voce.Attiva && BlocchiLivelli.Comune(stato!, blocco) == true;
         return;
      }

      if (VoceStile.Effetto(funzione.Id) is TipoEffetto effetto && funzione.Stato == StatoFunzione.Completata)
      {
         voce.Attiva = stato is not null && StileLivello.Possibile(stato);
         voce.Spuntata = LivelliViewModel.HaEffettoAcceso(stato, effetto);
         return;
      }

      switch (funzione.Id)
      {
         case "layer.setLabelColor":
            voce.Attiva = stato is not null && ColoreLivelli.Possibile(stato);
            foreach (VoceMenu scelta in voce.Voci)
            {
               LivelliViewModel.AggiornaVoceColore(scelta, stato);
            }

            break;
         case "layer.lockLayers" or "layer.toggleLock":
            voce.Attiva = stato is not null && BlocchiLivelli.Possibile(stato);
            break;
         case "layer.linkLayers":
            voce.Attiva = stato is not null && (CollegaLivelli.Collegabili(stato) || CollegaLivelli.Scollegabili(stato));
            voce.Titolo = LivelliViewModel.TitoloCollega(stato);
            break;
         case "layer.createClippingMask":
            voce.Attiva = stato is not null && LivelliViewModel.PuoRitagliare(stato);
            voce.Titolo = LivelliViewModel.TitoloRitaglio(stato);
            break;
         case "layer.selectLinked":
            voce.Attiva = stato is not null && CollegaLivelli.Selezionabili(stato);
            break;
         case "select.findLayers":
            voce.Attiva = stato is not null;
            break;
         case "select.isolateLayers":
            voce.Spuntata = _factory.Livelli.Isolati;
            voce.Attiva = _factory.Livelli.PuoIsolare;
            break;
         case "layer.new.layer" or "select.deselectLayers" or "select.allLayers":
            voce.Attiva = stato is not null && (funzione.Id == "layer.new.layer" || (funzione.Id == "select.allLayers" ? DocumentoPerCronologia!.Filtro.Trovati(stato).Any(i => !stato.Livelli[i].Sfondo) : stato.Selezionati.Count > 0));
            break;
         case "layer.duplicate" or "layer.copyToDocument" or "layer.new.viaCopy":
            voce.Attiva = stato?.Selezionati.Count > 0;
            if (funzione.Id == "layer.duplicate")
            {
               voce.Titolo = LivelliViewModel.TitoloDuplica(stato);
            }

            break;
         case "layer.new.group":
            voce.Attiva = stato is not null;
            break;
         case "layer.new.groupFromLayers":
            voce.Attiva = stato is not null && GruppiLivelli.Raggruppabili(stato);
            break;
         case "layer.groupLayers":
            voce.Attiva = stato is not null && (stato.Selezionati.Count == 0 || GruppiLivelli.Raggruppabili(stato));
            break;
         case "layer.ungroupLayers":
            voce.Attiva = stato is not null && GruppiLivelli.Separabili(stato);
            break;
         case "layer.mergeGroup":
            voce.Attiva = stato is not null && UnisciLivelli.Tipo(stato) == TipoUnione.Gruppo;
            break;
         case "layer.new.backgroundFromLayer":
            voce.Attiva = stato is not null && SfondoLivello.PuoDiventareSfondo(stato);
            break;
         case "layer.new.layerFromBackground":
            voce.Attiva = stato is not null && SfondoLivello.HaSfondo(stato);
            break;
         case "layer.rename":
            voce.Attiva = stato is not null && RinominaLivelli.Possibile(stato, stato.IndiceAttivo);
            voce.Titolo = LivelliViewModel.TitoloRinomina(stato);
            break;
         case "layer.layerStyle.globalLight":
            voce.Attiva = stato is not null;
            break;
         case "layer.layerStyle.copiaStileLivello" or "layer.layerStyle.incollaStileLivello" or "layer.layerStyle.cancellaStileLivello" or "layer.layerStyle.clearDisabled" or "layer.layerStyle.clearAllDisabled"
            or "layer.layerStyle.nascondiTuttiGliEffetti" or "layer.layerStyle.showAllEffects" or "layer.layerStyle.scalaEffetti":
            voce.Attiva = stato is not null && LivelliViewModel.PossibileGestione(funzione.Id, stato, _factory.Livelli.StileCopiato);
            break;
         case "layer.layerStyle.creaLivello":
            voce.Attiva = stato is not null && CreaLivelli.Possibile(stato);
            voce.Titolo = LivelliViewModel.TitoloCreaLivelli(stato);
            break;
         case "layer.layerStyle.makeDefault" or "layer.layerStyle.defaultFor":
            voce.Attiva = stato?.Selezionati.Count == 1 && !stato.LivelloAttivo!.Effetti.Vuoto && (funzione.Id == "layer.layerStyle.makeDefault" || StileLivello.Possibile(stato));
            break;
         case "style.presets.new":
            voce.Attiva = Stili.PuoCreare;
            break;
         case "layer.layerStyle.transferEffects":
            voce.Attiva = stato is not null && stato.Livelli.Any(l => !l.Effetti.Vuoto);
            break;
         case "layer.layerStyle.opzioniDiFusione":
            voce.Attiva = stato is not null && StileLivello.Possibile(stato);
            break;
         case "layer.delete":
            voce.Attiva = stato is not null && EliminaLivelli.PossibileInParte(stato, stato.Selezionati);
            voce.Titolo = LivelliViewModel.SoloGruppo(stato) ? Lingua.Istanza.T("livelli.menuEliminaGruppo", "Gruppo") : stato?.Selezionati.Count > 1 ? Lingua.Istanza.T("livelli.menuElimina", "Livelli") : funzione.Titolo;
            break;
         case "layer.deleteHidden":
            voce.Attiva = stato is not null && EliminaLivelli.PossibileNascosti(stato);
            break;
         case "layer.mergeDown":
            voce.Attiva = stato is not null && UnisciLivelli.Tipo(stato) != TipoUnione.Nessuna;
            voce.Titolo = LivelliViewModel.TitoloUnisci(stato);
            break;
         case "layer.stampDown":
            voce.Attiva = stato is not null && UnisciLivelli.Tipo(stato) != TipoUnione.Nessuna;
            voce.Titolo = LivelliViewModel.TitoloTimbra(stato);
            break;
         case "layer.mergeVisible" or "layer.stampVisible":
            voce.Attiva = stato is not null && UnisciLivelli.PossibileVisibili(stato);
            break;
         case "layer.flattenImage":
            voce.Attiva = stato is not null && UnisciLivelli.PossibileImmagine(stato);
            break;
         case "layer.hideLayers":
            voce.Attiva = stato?.Selezionati.Any(i => stato.Livelli[i].Visibile) == true;
            break;
         case "layer.showLayers":
            voce.Attiva = stato?.Selezionati.Any(i => !stato.Livelli[i].Visibile) == true;
            break;
         case "layer.showOnly":
            voce.Attiva = stato?.Livelli.Count > 1 && stato.Selezionati.Count > 0;
            voce.Titolo = LivelliViewModel.TitoloMostraSolo(stato);
            voce.Spuntata = voce.Attiva && VisibilitaLivelli.Solo(stato!, stato!.Selezionati);
            break;
      }
   }
}
