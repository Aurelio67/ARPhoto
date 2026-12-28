using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Servizi;
using ARPhoto.Servizi.Aggiornamenti;

namespace ARPhoto.ViewModels;

/// <summary>
/// Aggiornamento di ARPhoto: vive quanto l'app, così lo scaricamento continua anche con la finestra Aggiornamenti chiusa.
/// </summary>
public sealed partial class AggiornamentiViewModel : ObservableObject
{
   private readonly AggiornamentiService _servizio;
   private readonly ImpostazioniService _impostazioni;
   private CancellationTokenSource? _scaricamento;

   public AggiornamentiViewModel(AggiornamentiService servizio, ImpostazioniService impostazioni)
   {
      _servizio = servizio;
      _impostazioni = impostazioni;
      Lingua.Istanza.Cambiata += () => OnPropertyChanged(string.Empty);
   }

   /// <summary>Si installa e si riavvia: la finestra principale chiede delle modifiche non salvate e chiude ARPhoto</summary>
   public event Action? RichiestaRiavvio;

   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(Titolo), nameof(Dettaglio), nameof(HaNovita), nameof(PuoControllare), nameof(PuoScaricare), nameof(StaScaricando),
      nameof(PuoInstallare), nameof(PuoRimandare), nameof(PuoSaltare), nameof(Segnala), nameof(TestoSegnale), nameof(MostraPagina))]
   public partial StatoAggiornamento Stato { get; set; }

   /// <summary>L'ultima versione pubblicata, dopo il controllo</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(Novita))]
   public partial VersionePubblicata? Ultima { get; set; }

   /// <summary>Scaricamento, da 0 a 1</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(Dettaglio))]
   public partial double Avanzamento { get; set; }

   /// <summary>La versione pronta si installa quando si chiude ARPhoto</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(Titolo), nameof(Dettaglio), nameof(PuoRimandare), nameof(TestoSegnale), nameof(PuoSaltare))]
   public partial bool AllaChiusura { get; set; }

   //Il programma si può sostituire da sé: si guarda a ogni controllo, perché la cartella può cambiare permessi
   private bool _installabile;

   /// <summary>All'avvio: posto nell'elenco (Scarica, Avvisa, Mai)</summary>
   public int Controllo
   {
      get => (int)_impostazioni.Impostazioni.Aggiornamenti;
      set
      {
         if (value >= 0 && value != Controllo)
         {
            _impostazioni.Impostazioni.Aggiornamenti = (ControlloAggiornamenti)value;
            _impostazioni.Salva();
            OnPropertyChanged();
         }
      }
   }

   public string Titolo => Stato switch
   {
      StatoAggiornamento.Fermo or StatoAggiornamento.Controllo => Lingua.Istanza.T("aggiornamenti.controllo", "Controllo in corso…"),
      StatoAggiornamento.Aggiornato => Lingua.Istanza.T("aggiornamenti.aggiornato", "Hai già l'ultima versione"),
      StatoAggiornamento.Disponibile => Lingua.Istanza.F("aggiornamenti.disponibile", Ultima?.Versione),
      StatoAggiornamento.Scaricamento => Lingua.Istanza.F("aggiornamenti.scaricamento", Ultima?.Versione),
      StatoAggiornamento.Pronto when AllaChiusura => Lingua.Istanza.F("aggiornamenti.allaChiusura", Ultima?.Versione),
      StatoAggiornamento.Pronto => Lingua.Istanza.F("aggiornamenti.pronto", Ultima?.Versione),
      _ => Errore
   };

   public string Dettaglio => Stato switch
   {
      StatoAggiornamento.Disponibile when !_installabile => Lingua.Istanza.T(AggiornamentiService.Programma is null
         ? "aggiornamenti.daSorgenti" : "aggiornamenti.cartellaProtetta"),
      StatoAggiornamento.Disponibile => Lingua.Istanza.F("aggiornamenti.inUsoPeso", AggiornamentiService.Attuale, Megabyte(Ultima?.Dimensione ?? 0)),
      StatoAggiornamento.Scaricamento => Lingua.Istanza.F("aggiornamenti.avanzamento", Megabyte((long)(Avanzamento * (Ultima?.Dimensione ?? 0))), Megabyte(Ultima?.Dimensione ?? 0)),
      _ => Lingua.Istanza.F("aggiornamenti.inUso", AggiornamentiService.Attuale)
   };

   /// <summary>Che cosa non è riuscito, da mostrare con lo stato Errore</summary>
   private string Errore { get; set; } = string.Empty;

   /// <summary>Che cosa cambia, nella lingua di ARPhoto</summary>
   public string? Novita => Ultima?.Novita(Lingua.Istanza.Codice);

   public bool HaNovita => !string.IsNullOrEmpty(Novita) && Stato is not (StatoAggiornamento.Fermo or StatoAggiornamento.Controllo or StatoAggiornamento.Errore);

   public bool PuoControllare => Stato is StatoAggiornamento.Aggiornato or StatoAggiornamento.Errore;

   public bool PuoScaricare => Stato == StatoAggiornamento.Disponibile && _installabile;

   public bool StaScaricando => Stato == StatoAggiornamento.Scaricamento;

   public bool PuoInstallare => Stato == StatoAggiornamento.Pronto;

   public bool PuoRimandare => PuoInstallare && !AllaChiusura;

   public bool PuoSaltare => Stato is StatoAggiornamento.Disponibile || PuoRimandare;

   /// <summary>La pagina della versione: quando non si può installare da qui, o qualcosa non è riuscito</summary>
   public bool MostraPagina => Stato == StatoAggiornamento.Errore || (Stato == StatoAggiornamento.Disponibile && !_installabile);

   /// <summary>Pagina da aprire nel browser</summary>
   public Uri Pagina => Ultima?.Pagina ?? new Uri("https://github.com/Aurelio67/ARPhoto/releases/latest");

   /// <summary>Pulsante nella barra del titolo: c'è una versione nuova che l'utente non ha saltato</summary>
   public bool Segnala => Stato is StatoAggiornamento.Disponibile or StatoAggiornamento.Scaricamento or StatoAggiornamento.Pronto && !Saltata;

   public string TestoSegnale => Lingua.Istanza.F(Stato switch
   {
      StatoAggiornamento.Pronto when AllaChiusura => "aggiornamenti.segnale.allaChiusura",
      StatoAggiornamento.Pronto => "aggiornamenti.segnale.pronto",
      _ => "aggiornamenti.segnale.disponibile"
   }, Ultima?.Versione);

   private bool Saltata => Ultima is not null && _impostazioni.Impostazioni.VersioneSaltata == Ultima.Versione.ToString();

   /// <summary>All'avvio, secondo la scelta dell'utente: senza rete o senza novità non si vede niente</summary>
   public async Task ControllaAllAvvio()
   {
      ControlloAggiornamenti scelta = _impostazioni.Impostazioni.Aggiornamenti;
      if (scelta == ControlloAggiornamenti.Mai || Stato != StatoAggiornamento.Fermo)
      {
         return;
      }

      await Cerca();
      if (scelta == ControlloAggiornamenti.Scarica && PuoScaricare && !Saltata)
      {
         await Scarica();
      }
   }

   /// <summary>Controlla adesso (finestra Aggiornamenti); se c'è già una versione trovata o pronta si tiene quella</summary>
   [RelayCommand]
   private async Task Cerca()
   {
      if (Stato is StatoAggiornamento.Controllo or StatoAggiornamento.Scaricamento or StatoAggiornamento.Pronto)
      {
         return;
      }

      Stato = StatoAggiornamento.Controllo;
      try
      {
         VersionePubblicata ultima = await _servizio.Cerca();
         Ultima = ultima;
         _installabile = ultima is { Indirizzo: not null, Impronta: not null } && AggiornamentiService.PuoInstallare();
         Stato = ultima.Versione > AggiornamentiService.Attuale ? StatoAggiornamento.Disponibile : StatoAggiornamento.Aggiornato;
         Log.Information("Ultima versione pubblicata: {Versione}", ultima.Versione);
      }
      catch (AggiornamentoException ex)
      {
         NonRiuscito(ex, "aggiornamenti.erroreControllo");
      }
   }

   [RelayCommand]
   private async Task Scarica()
   {
      if (Ultima is not { } versione || !PuoScaricare)
      {
         return;
      }

      TogliSalto();
      Avanzamento = 0;
      Stato = StatoAggiornamento.Scaricamento;
      using CancellationTokenSource annulla = new();
      _scaricamento = annulla;
      try
      {
         await _servizio.Scarica(versione, new Progress<double>(v => Avanzamento = v), annulla.Token);
         Stato = StatoAggiornamento.Pronto;
      }
      catch (OperationCanceledException)
      {
         Stato = StatoAggiornamento.Disponibile;
      }
      catch (AggiornamentoException ex)
      {
         NonRiuscito(ex, "aggiornamenti.erroreScaricamento");
      }
      finally
      {
         _scaricamento = null;
      }
   }

   [RelayCommand]
   private void FermaScaricamento() => _scaricamento?.Cancel();

   /// <summary>Installa e riapre ARPhoto (dopo le domande sulle modifiche non salvate)</summary>
   [RelayCommand]
   private void InstallaERiavvia()
   {
      if (!AltroAperto())
      {
         TogliSalto();
         RichiestaRiavvio?.Invoke();
      }
   }

   /// <summary>Installa quando si chiude ARPhoto, senza riaprirlo</summary>
   [RelayCommand]
   private void InstallaAllaChiusura()
   {
      TogliSalto();
      Prenota(riavvia: false, []);
      AllaChiusura = true;
   }

   /// <summary>Questa versione non si propone più; la prossima sì</summary>
   [RelayCommand]
   private void Salta()
   {
      _impostazioni.Impostazioni.VersioneSaltata = Ultima?.Versione.ToString();
      _impostazioni.Salva();
      OnPropertyChanged(nameof(Segnala));
   }

   /// <summary>L'installazione parte appena ARPhoto si è chiuso</summary>
   public void Prenota(bool riavvia, IEnumerable<string> file)
   {
      if (Stato == StatoAggiornamento.Pronto && Ultima is { } versione)
      {
         _servizio.InstallaAllaChiusura(versione.Versione, riavvia, file);
      }
   }

   /// <summary>La versione non si è installata: si è tornati a questa e all'avvio non si riprova da soli</summary>
   public void NonInstallata(string versione)
   {
      _impostazioni.Impostazioni.VersioneSaltata = versione;
      _impostazioni.Salva();
   }

   //Una versione saltata e poi scelta a mano torna a essere segnalata
   private void TogliSalto()
   {
      if (_impostazioni.Impostazioni.VersioneSaltata is not null)
      {
         _impostazioni.Impostazioni.VersioneSaltata = null;
         _impostazioni.Salva();
      }
   }

   /// <summary>Un'altra finestra di ARPhoto impedisce la sostituzione: si dice nella finestra, lo stato resta Pronto</summary>
   [ObservableProperty]
   public partial bool AvvisoAltroAperto { get; set; }

   private bool AltroAperto() => AvvisoAltroAperto = AggiornamentiService.AltroAperto();

   private void NonRiuscito(AggiornamentoException ex, string chiave)
   {
      Log.Warning(ex, "Aggiornamento non riuscito");
      Errore = Lingua.Istanza.T(chiave);
      Stato = StatoAggiornamento.Errore;
   }

   private static string Megabyte(long b) => (b / 1048576.0).ToString("0.0", System.Globalization.CultureInfo.CurrentUICulture);
}
