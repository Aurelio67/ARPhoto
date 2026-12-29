using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// La parte del pannello Proprietà che si vede con un livello di riempimento sfumatura. Con più livelli mostra i valori del più alto, e ogni voce cambia solo quella in tutti:
/// le altre restano diverse da un livello all'altro. Ogni scelta è un'operazione; angolo e scala si provano prima sul quadro
/// </summary>
public sealed partial class ProprietaSfumaturaViewModel : ObservableObject
{
   private readonly ProprietaViewModel _pannello;
   private IReadOnlyList<string>? _stili, _metodi;

   /// <param name="pannello">Il pannello che dà il documento e mostra la prova</param>
   public ProprietaSfumaturaViewModel(ProprietaViewModel pannello)
   {
      _pannello = pannello;
      Angolo = new(this, scala: false);
      Scala = new(this, scala: true);
   }

   /// <summary>Le sfumature pronte e quelle dell'utente: l'elenco si rifà ogni volta che si apre, perché può essere cambiato altrove</summary>
   public Func<ElencoSfumatureViewModel>? Elenco { get; set; }

   /// <summary>Cambia i livelli indicati di un documento, in una sola operazione</summary>
   public Action<DocumentoViewModel, Func<StatoDocumento, IReadOnlyList<int>, StatoDocumento>>? Usa { get; set; }

   public CampoSfumatura Angolo { get; }

   public CampoSfumatura Scala { get; }

   #region Che cosa c'è

   private StatoDocumento? Stato => _pannello.Documento?.Visto;

   //I livelli che si possono cambiare o, se sono tutti bloccati, loro
   private IReadOnlyList<int> Posti => Stato is not StatoDocumento s ? []
      : RiempimentoLivelli.Di<RiempimentoSfumatura>(s) is { Count: > 0 } liberi ? liberi : [.. s.Selezionati.Where(i => s.Livelli[i].Contenuto is RiempimentoSfumatura)];

   internal IReadOnlyList<StesuraSfumatura> Stesure => [.. Posti.Select(i => ((RiempimentoSfumatura)Stato!.Livelli[i].Contenuto!).Stesura)];

   private StesuraSfumatura Stesura => Stesure is { Count: > 0 } stesure ? stesure[^1] : new();

   public bool Ha => Posti.Count > 0;

   public bool Puo => Stato is StatoDocumento s && RiempimentoLivelli.Di<RiempimentoSfumatura>(s).Count > 0;

   internal string Motivo => Stato is StatoDocumento s ? MainWindowViewModel.MotivoNoContenuto(s) : string.Empty;

   public string Titolo => Lingua.Istanza.T("riempimento.sfumatura", "Sfumatura");

   /// <summary>Di quale livello è la sfumatura, o quante sono</summary>
   public string DiChi => Posti is { Count: > 0 } posti ? posti.Count == 1 ? Stato!.Livelli[posti[0]].Nome : Lingua.Istanza.F("riempimento.quanti", posti.Count) : string.Empty;

   public Gradiente Gradiente => Stesura.Gradiente;

   public string Nome => VoceSfumatura.NomeDi(Gradiente);

   public string Suggerimento => Puo ? Nome + Environment.NewLine + Lingua.Istanza.T("riempimento.sfumatura.cambia", "Clic: apre tutte le opzioni della sfumatura, che si vedono subito sul quadro") : Motivo;

   #endregion

   #region Che cosa si cambia

   public IReadOnlyList<string> Stili => _stili ??= StileLivelloViewModel.NomiStili(traccia: false);

   public IReadOnlyList<string> Metodi => _metodi ??= StileLivelloViewModel.NomiMetodi();

   public int StileScelto
   {
      get => (int)Stesura.Stile;
      set => Scegli(value, StileScelto, s => s with { Stile = (StileSfumatura)value });
   }

   public int MetodoScelto
   {
      get => (int)Stesura.Metodo;
      set => Scegli(value, MetodoScelto, s => s with { Metodo = (MetodoSfumatura)value });
   }

   public MetodoSfumatura Metodo => Stesura.Metodo;

   public bool Inverti
   {
      get => Stesura.Inverti;
      set => Scegli(value, Inverti, s => s with { Inverti = value });
   }

   public bool Dithering
   {
      get => Stesura.Dithering;
      set => Scegli(value, Dithering, s => s with { Dithering = value });
   }

   public bool Allinea
   {
      get => Stesura.AllineaLivello;
      set => Scegli(value, Allinea, s => s with { AllineaLivello = value });
   }

   public string SuggerimentoAllinea => SceltaSfumaturaViewModel.DescrizioneAllinea;

   public bool Spostata => Puo && Stesure.Any(s => s.SpostamentoX != 0 || s.SpostamentoY != 0);

   /// <summary>Una sfumatura dell'elenco</summary>
   public void UsaGradiente(Gradiente gradiente) => Cambia(s => s with { Gradiente = gradiente });

   [RelayCommand]
   private void Modifica() => Esegui("layer.contentOptions");

   [RelayCommand]
   private void Rimetti() => Cambia(s => s.AlCentro());

   [RelayCommand]
   private void Adatta()
   {
      if (_pannello.Documento is DocumentoViewModel documento)
      {
         Usa?.Invoke(documento, RiempimentoLivelli.SulDocumento);
      }
   }

   //Cambiando documento o livello i controlli rimandano il valore che mostrano, e un elenco che si chiude manda -1: non è una scelta
   private void Scegli<T>(T nuovo, T attuale, Func<StesuraSfumatura, StesuraSfumatura> come)
   {
      if (Puo && nuovo is not < 0 && !Equals(nuovo, attuale))
      {
         Cambia(come);
      }
   }

   internal void Cambia(Func<StesuraSfumatura, StesuraSfumatura> come)
   {
      if (_pannello.Documento is DocumentoViewModel documento)
      {
         Usa?.Invoke(documento, (s, indici) => RiempimentoLivelli.CambiaSfumature(s, indici, come));
      }
   }

   internal void Prova(Func<StesuraSfumatura, StesuraSfumatura>? come) =>
      _pannello.Anteprima(come is null ? null : s => RiempimentoLivelli.CambiaSfumature(s, RiempimentoLivelli.Di<RiempimentoSfumatura>(s), come));

   internal void Esegui(string idFunzione) => _pannello.Comando?.Invoke(idFunzione);

   internal void Avvisa(string messaggio) => _pannello.Avvisa?.Invoke(messaggio);

   internal void InTrascinamento(bool si) => _pannello.InTrascinamento = si;

   #endregion

   #region Dal pannello

   internal void ConfermaInSospeso()
   {
      Angolo.Conferma();
      Scala.Conferma();
   }

   internal void Lascia()
   {
      Angolo.Lascia();
      Scala.Lascia();
   }

   internal void Annulla()
   {
      Angolo.Annulla();
      Scala.Annulla();
   }

   internal void Aggiorna()
   {
      Angolo.Aggiorna();
      Scala.Aggiorna();
      OnPropertyChanged(string.Empty);
   }

   internal void AggiornaTesti()
   {
      _stili = _metodi = null;
      Angolo.AggiornaTesti();
      Scala.AggiornaTesti();
   }

   #endregion
}
