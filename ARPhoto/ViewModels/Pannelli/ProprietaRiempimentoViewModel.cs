using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// La parte del pannello Proprietà che si vede con un livello di riempimento steso con un angolo e una scala: una sfumatura o un pattern. Con più livelli mostra i valori del più alto,
/// e ogni voce cambia solo quella in tutti: le altre restano diverse da un livello all'altro. Ogni scelta è un'operazione; angolo e scala si provano prima sul quadro
/// </summary>
public abstract partial class ProprietaRiempimentoViewModel : ObservableObject
{
   private readonly ProprietaViewModel _pannello;

   /// <param name="pannello">Il pannello che dà il documento e mostra la prova</param>
   /// <param name="angolo">L'angolo di un riempimento nuovo</param>
   /// <param name="suggerimentoAngolo">La chiave del testo che spiega l'angolo</param>
   /// <param name="suggerimentoScala">La chiave del testo che spiega la scala</param>
   protected ProprietaRiempimentoViewModel(ProprietaViewModel pannello, double angolo, string suggerimentoAngolo, string suggerimentoScala)
   {
      _pannello = pannello;
      Angolo = new(this, scala: false, angolo, suggerimentoAngolo);
      Scala = new(this, scala: true, 100, suggerimentoScala);
   }

   /// <summary>Cambia i livelli indicati di un documento, in una sola operazione</summary>
   public Action<DocumentoViewModel, Func<StatoDocumento, IReadOnlyList<int>, StatoDocumento>>? Usa { get; set; }

   public CampoStesura Angolo { get; }

   public CampoStesura Scala { get; }

   #region Che cosa c'è

   /// <summary>È un contenuto di quelli di questa parte</summary>
   protected abstract bool Suo(RiempimentoLivello? contenuto);

   /// <summary>L'angolo o la scala di un contenuto suo</summary>
   protected abstract int Valore(RiempimentoLivello contenuto, bool scala);

   /// <summary>Lo stesso contenuto con un altro angolo o un'altra scala</summary>
   internal abstract RiempimentoLivello Con(RiempimentoLivello contenuto, bool scala, int valore);

   private StatoDocumento? Stato => _pannello.Documento?.Visto;

   private IReadOnlyList<int> Modificabili(StatoDocumento stato) => [.. RiempimentoLivelli.Modificabili(stato).Where(i => Suo(stato.Livelli[i].Contenuto))];

   /// <summary>I livelli che si possono cambiare o, se sono tutti bloccati, loro</summary>
   protected IReadOnlyList<Livello> Livelli => Stato is not StatoDocumento s ? []
      : [.. (Modificabili(s) is { Count: > 0 } liberi ? liberi : s.Selezionati.Where(i => Suo(s.Livelli[i].Contenuto))).Select(i => s.Livelli[i])];

   internal IReadOnlyList<int> Valori(bool scala) => [.. Livelli.Select(l => Valore(l.Contenuto!, scala))];

   public bool Ha => Livelli.Count > 0;

   public bool Puo => Stato is StatoDocumento s && Modificabili(s).Count > 0;

   internal string Motivo => Stato is StatoDocumento s ? MainWindowViewModel.MotivoNoContenuto(s) : string.Empty;

   /// <summary>Di quale livello è il contenuto, o quanti sono</summary>
   public string DiChi => Livelli is { Count: > 0 } livelli ? livelli.Count == 1 ? livelli[0].Nome : Lingua.Istanza.F("riempimento.quanti", livelli.Count) : string.Empty;

   #endregion

   #region Che cosa si cambia

   [RelayCommand]
   private void Modifica() => Esegui("layer.contentOptions");

   /// <summary>Cambiando documento o livello i controlli rimandano il valore che mostrano, e un elenco che si chiude manda -1: non è una scelta</summary>
   protected void Scegli<T>(T nuovo, T attuale, Func<RiempimentoLivello, RiempimentoLivello> come)
   {
      if (Puo && nuovo is not < 0 && !Equals(nuovo, attuale))
      {
         Cambia(come);
      }
   }

   internal void Cambia(Func<RiempimentoLivello, RiempimentoLivello> come) => Cambia((s, indici) => RiempimentoLivelli.Cambia(s, indici, come));

   protected void Cambia(Func<StatoDocumento, IReadOnlyList<int>, StatoDocumento> come)
   {
      if (_pannello.Documento is DocumentoViewModel documento)
      {
         Usa?.Invoke(documento, come);
      }
   }

   internal void Prova(Func<RiempimentoLivello, RiempimentoLivello>? come) =>
      _pannello.Anteprima(come is null ? null : s => RiempimentoLivelli.Cambia(s, Modificabili(s), come));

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

   internal virtual void AggiornaTesti()
   {
      Angolo.AggiornaTesti();
      Scala.AggiornaTesti();
   }

   #endregion
}
