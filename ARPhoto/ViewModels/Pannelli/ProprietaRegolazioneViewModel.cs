using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// La parte del pannello Proprietà che si vede con un livello di regolazione: i suoi valori, che si provano sul quadro, e i pulsanti che valgono per ogni regolazione. Con più livelli
/// dello stesso tipo mostra i valori del più alto, e ogni voce cambia solo quella in tutti
/// </summary>
public sealed partial class ProprietaRegolazioneViewModel : ObservableObject
{
   private readonly ProprietaViewModel _pannello;

   //Com'era ogni regolazione quando si è selezionato il livello: è lo stato precedente, da rivedere o a cui tornare
   private Dictionary<long, RegolazioneLivello> _prima = [];

   /// <param name="pannello">Il pannello che dà il documento e mostra la prova</param>
   public ProprietaRegolazioneViewModel(ProprietaViewModel pannello)
   {
      _pannello = pannello;
      Luminosita = new(this, "regolazione.luminosita.campo", r => (r as LuminositaContrasto)?.Luminosita,
         (r, v) => r is LuminositaContrasto l ? (l with { Luminosita = v }).NeiLimiti() : r, r => LuminositaContrasto.LimitiLuminosita(((LuminositaContrasto)r).ModoPrecedente));
      Contrasto = new(this, "regolazione.contrasto.campo", r => (r as LuminositaContrasto)?.Contrasto,
         (r, v) => r is LuminositaContrasto l ? (l with { Contrasto = v }).NeiLimiti() : r, r => LuminositaContrasto.LimitiContrasto(((LuminositaContrasto)r).ModoPrecedente));
      Comandi =
      [
         new("layer.createClippingMask", MaterialIconKind.ArrowDownLeft, Esegui, () => Ritagliata
               ? Lingua.Istanza.T("regolazione.ritaglio.acceso", "La regolazione cambia solo il livello sotto · Clic: cambia tutti quelli che ha sotto")
               : PuoRitagliare ? Lingua.Istanza.T("regolazione.ritaglio.spento", "La regolazione cambia tutti i livelli che ha sotto · Clic: solo il primo (maschera di ritaglio)")
               : Lingua.Istanza.T("regolazione.ritaglio.niente", "Sotto non c'è un livello su cui ritagliare la regolazione"),
            () => PuoRitagliare, () => Ritagliata),
         new("layer.adjustment.reset", MaterialIconKind.Restore, Esegui, () => !Puo ? Motivo : Cambiata
               ? Lingua.Istanza.T("regolazione.ripristina.precedente", "Torna allo stato precedente: i valori che c'erano quando hai selezionato il livello")
               : Lingua.Istanza.T("regolazione.ripristina", "Riporta la regolazione ai valori di partenza, che non cambiano niente"),
            () => Cambiata || Ripristinabile),
         new("layer.hideLayers", MaterialIconKind.EyeOutline, Esegui, () => Lingua.Istanza.T("regolazione.visibile", "Mostra o nasconde la regolazione"),
            () => Ha, () => Stato is StatoDocumento s && s.Selezionati.Any(i => s.Livelli[i].Visibile), MaterialIconKind.EyeOffOutline),
         new("layer.deleteQuick", MaterialIconKind.DeleteOutline, Esegui, () => Lingua.Istanza.T("regolazione.elimina", "Elimina il livello di regolazione"),
            () => Stato is StatoDocumento s && EliminaLivelli.PossibileInParte(s, s.Selezionati))
      ];
   }

   /// <summary>Cambia le regolazioni modificabili di un documento, in una sola operazione; vero alla fine se è lo stesso valore di prima che cambia ancora: resta una riga sola della cronologia</summary>
   public Action<DocumentoViewModel, Func<StatoDocumento, IReadOnlyList<int>, StatoDocumento>, bool>? Usa { get; set; }

   /// <summary>Se aprendo una regolazione si scrive subito nel primo campo; lo sa chi ha le impostazioni</summary>
   public Func<bool>? SelezionaParametro { get; set; }

   //L'ultimo campo che ha cambiato un valore
   private object? _ultimo;

   public CampoRegolazione Luminosita { get; }

   public CampoRegolazione Contrasto { get; }

   /// <summary>I pulsanti in fondo; quello dello stato precedente è a parte, perché vale finché resta premuto</summary>
   public IReadOnlyList<PulsanteLivelli> Comandi { get; }

   #region Che cosa c'è

   private StatoDocumento? Stato => _pannello.Documento?.Visto;

   private IReadOnlyList<int> Modificabili => Stato is StatoDocumento s ? RegolazioneLivelli.Modificabili(s) : [];

   //Le regolazioni che si possono cambiare o, se sono tutte bloccate, loro
   private IReadOnlyList<Livello> Livelli => Stato is not StatoDocumento s ? []
      : [.. (Modificabili is { Count: > 0 } liberi ? liberi : RegolazioneLivelli.Selezionate(s)).Select(i => s.Livelli[i])];

   internal IReadOnlyList<RegolazioneLivello> Regolazioni => [.. Livelli.Select(l => (RegolazioneLivello)l.Contenuto!)];

   public bool Ha => Livelli.Count > 0;

   public bool Puo => Modificabili.Count > 0;

   internal string Motivo => Stato is StatoDocumento s ? MainWindowViewModel.MotivoNoRegolazione(s) : string.Empty;

   public MaterialIconKind Icona => Regolazioni is { Count: > 0 } r ? NomiRegolazioni.Icona(r[^1]) : MaterialIconKind.Tune;

   public string Titolo => Regolazioni is { Count: > 0 } r ? NomiRegolazioni.Nome(r[^1]) : string.Empty;

   /// <summary>Di quale livello sono i valori, o quanti sono</summary>
   public string DiChi => Livelli is { Count: > 0 } livelli ? livelli.Count == 1 ? livelli[0].Nome : Lingua.Istanza.F("regolazione.quante", livelli.Count) : string.Empty;

   /// <summary>Sono Luminosità/contrasto: si vedono i loro campi</summary>
   public bool ConLuminosita => Regolazioni is { Count: > 0 } r && r[^1] is LuminositaContrasto;

   public string SuggerimentoAuto => Puo ? Lingua.Istanza.T("regolazione.auto.suggerimento", "Sceglie i valori guardando quello che c'è sotto il livello, dove la maschera lo lascia vedere") : Motivo;

   private bool Ritagliata => Stato is StatoDocumento s && Ha && RitaglioLivelli.Rilascia(s);

   private bool PuoRitagliare => Stato is StatoDocumento s && LivelliViewModel.PuoRitagliare(s);

   private bool Ripristinabile => Puo && Regolazioni.Any(r => r != r.Ripristinata);

   /// <summary>Almeno una non è più com'era quando si è selezionata</summary>
   public bool Cambiata => Puo && Livelli.Any(l => _prima.TryGetValue(l.Id, out RegolazioneLivello? prima) && prima != l.Contenuto);

   public string SuggerimentoPrecedente => Cambiata
      ? Lingua.Istanza.T("regolazione.precedente", "Tieni premuto: rivedi l'immagine con i valori che c'erano quando hai selezionato il livello")
      : Lingua.Istanza.T("regolazione.precedente.niente", "Da quando hai selezionato il livello i valori non sono cambiati");

   #endregion

   #region Che cosa si cambia

   /// <summary>I toni si sommano, invece di curvarsi: come una volta. Con livelli diversi, quello del più alto</summary>
   public bool ModoPrecedente
   {
      get => Regolazioni is { Count: > 0 } r && r[^1] is LuminositaContrasto { ModoPrecedente: true };
      set
      {
         //Cambiando livello la casella rimanda il valore che mostra: non è una scelta
         if (Puo && value != ModoPrecedente)
         {
            Cambia(r => r is LuminositaContrasto l ? (l with { ModoPrecedente = value }).NeiLimiti() : r);
         }
      }
   }

   [RelayCommand]
   private void Auto() => Esegui("layer.adjustment.auto");

   /// <param name="campo">Il campo che cambia; null se è un'altra voce</param>
   internal void Cambia(Func<RegolazioneLivello, RegolazioneLivello> come, object? campo = null)
   {
      bool continua = campo is not null && _ultimo == campo;
      _ultimo = campo;
      if (_pannello.Documento is DocumentoViewModel documento)
      {
         Usa?.Invoke(documento, (s, indici) => RiempimentoLivelli.Cambia(s, indici, c => c is RegolazioneLivello r ? come(r) : c), continua);
      }
   }

   /// <summary>Torna allo stato precedente o, se è già quello, ai valori di partenza</summary>
   public StatoDocumento Ripristina(StatoDocumento stato, IReadOnlyList<int> indici) => Cambiata ? Precedente(stato, indici)
      : RiempimentoLivelli.Cambia(stato, indici, c => c is RegolazioneLivello r ? r.Ripristinata : c);

   private StatoDocumento Precedente(StatoDocumento stato, IReadOnlyList<int> indici) =>
      indici.Aggregate(stato, (s, i) => _prima.TryGetValue(s.Livelli[i].Id, out RegolazioneLivello? prima) ? RiempimentoLivelli.Cambia(s, [i], prima) : s);

   /// <summary>Finché si tiene premuto il pulsante si vede lo stato precedente</summary>
   public void MostraPrecedente(bool si)
   {
      if (si && Cambiata)
      {
         _pannello.Anteprima(s => Precedente(s, RegolazioneLivelli.Modificabili(s)));
      }
      else if (!si)
      {
         _pannello.Anteprima(null);
      }
   }

   /// <summary>Le voci della regolazione nel menu ☰</summary>
   public IReadOnlyList<VoceMenu> VociMenu(Func<string, bool, VoceMenu> voce)
   {
      VoceMenu modo = voce("layer.adjustment.legacy", Puo && ConLuminosita), scrivi = voce("layer.adjustment.autoSelect", true);
      modo.Spuntata = ModoPrecedente;
      scrivi.Spuntata = SelezionaParametro?.Invoke() == true;
      return [voce("layer.adjustment.auto", Puo), voce("layer.adjustment.reset", Cambiata || Ripristinabile), modo, VoceMenu.Separatore, scrivi, voce("layer.replaceAdjustment", Puo)];
   }

   internal void Prova(Func<RegolazioneLivello, RegolazioneLivello>? come) => _pannello.Anteprima(come is null ? null
      : s => RiempimentoLivelli.Cambia(s, RegolazioneLivelli.Modificabili(s), c => c is RegolazioneLivello r ? come(r) : c));

   internal void Esegui(string idFunzione) => _pannello.Comando?.Invoke(idFunzione);

   internal void Avvisa(string messaggio) => _pannello.Avvisa?.Invoke(messaggio);

   internal void InTrascinamento(bool si) => _pannello.InTrascinamento = si;

   #endregion

   #region Dal pannello

   internal void ConfermaInSospeso()
   {
      Luminosita.Conferma();
      Contrasto.Conferma();
   }

   internal void Lascia()
   {
      Luminosita.Lascia();
      Contrasto.Lascia();
   }

   internal void Annulla()
   {
      Luminosita.Annulla();
      Contrasto.Annulla();
   }

   internal void Aggiorna()
   {
      Ricorda();
      Luminosita.Aggiorna();
      Contrasto.Aggiorna();
      foreach (PulsanteLivelli pulsante in Comandi)
      {
         pulsante.AggiornaAttivo();
      }

      OnPropertyChanged(string.Empty);
   }

   internal void AggiornaTesti()
   {
      Luminosita.AggiornaTesti();
      Contrasto.AggiornaTesti();
      foreach (PulsanteLivelli pulsante in Comandi)
      {
         pulsante.AggiornaTesti();
      }
   }

   //Un livello appena selezionato entra com'è, uno non più selezionato si dimentica
   private void Ricorda()
   {
      Dictionary<long, RegolazioneLivello> adesso = [];
      foreach (Livello livello in Stato is StatoDocumento s ? RegolazioneLivelli.Selezionate(s).Select(i => s.Livelli[i]) : [])
      {
         adesso[livello.Id] = _prima.GetValueOrDefault(livello.Id, (RegolazioneLivello)livello.Contenuto!);
      }

      _prima = adesso;
   }

   #endregion
}
