using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Un'immagine in lavorazione: lo stato attuale (dimensioni, risoluzione, pila dei livelli, il primo è quello in fondo)
/// e la sua cronologia. Non sa nulla dell'interfaccia: la scheda che lo mostra è DocumentoViewModel.
/// </summary>
/// <remarks>
/// Ogni modifica passa da <see cref="Esegui"/>: crea uno stato nuovo e lo mette nella cronologia,
/// così si annulla, si ripete e compare nel pannello Cronologia.
/// </remarks>
public sealed class Documento : IDisposable
{
   //Modificato prima che parta la cronologia (es. foto raddrizzata all'apertura) e stato che corrisponde al file salvato
   private bool _modificato;
   private StatoDocumento? _salvato;

   public Documento(int larghezza, int altezza, double risoluzione)
   {
      Stato = new StatoDocumento(larghezza, altezza, risoluzione, [], -1);
      Cronologia = new Cronologia(this);
   }

   /// <summary>Il documento com'è adesso</summary>
   public StatoDocumento Stato { get; private set; }

   public Cronologia Cronologia { get; }

   /// <summary>Lo stato è cambiato (operazione, annulla, ripeti, clic nella cronologia): l'immagine va ridisegnata</summary>
   public event Action? Cambiato;

   /// <summary>È cambiata solo la selezione dei livelli, o un gruppo si è aperto o chiuso: l'immagine è la stessa e non va ridisegnata</summary>
   public event Action? AttivoCambiato;

   public int Larghezza => Stato.Larghezza;

   public int Altezza => Stato.Altezza;

   /// <summary>Pixel per pollice</summary>
   public double Risoluzione => Stato.Risoluzione;

   /// <summary>Pila dei livelli dal basso verso l'alto</summary>
   public IReadOnlyList<Livello> Livelli => Stato.Livelli;

   /// <summary>Livello su cui lavorano gli strumenti</summary>
   public Livello? LivelloAttivo => Stato.LivelloAttivo;

   /// <summary>File da cui è stato aperto o in cui è stato salvato l'ultima volta (null per un documento nuovo mai salvato)</summary>
   public string? Percorso { get; set; }

   /// <summary>
   /// Ci sono modifiche non salvate (anche quelle fatte all'apertura, come il raddrizzamento della foto).
   /// Annullando fino allo stato salvato il documento torna non modificato
   /// </summary>
   public bool Modificato
   {
      get => Cronologia.Avviata ? !Stato.StessoContenuto(_salvato) : _modificato;
      set
      {
         _modificato = value;
         _salvato = value ? null : Stato;
      }
   }

   /// <summary>
   /// Documento nuovo con un solo livello: lo Sfondo pieno di un colore (bianco se non indicato),
   /// oppure, con <paramref name="colore"/> trasparente, un livello normale vuoto (lo Sfondo non ha trasparenza)
   /// </summary>
   public static Documento Nuovo(int larghezza, int altezza, double risoluzione, string nomeLivello, SKColor? colore = null)
   {
      SKColor pieno = colore ?? SKColors.White;
      SKBitmap pixel = StatoDocumento.NuovaBitmap(larghezza, altezza);
      pixel.Erase(pieno);

      Documento documento = new(larghezza, altezza, risoluzione);
      documento.AggiungiLivello(new Livello(nomeLivello, pixel, Sfondo: pieno.Alpha == 255));
      return documento;
   }

   /// <summary>Documento nuovo da uno stato (Nuovo documento dallo stato): i livelli sono copiati, i due documenti non condividono pixel</summary>
   public static Documento DaStato(StatoDocumento stato)
   {
      Documento documento = new(stato.Larghezza, stato.Altezza, stato.Risoluzione);
      List<Livello> livelli = [.. stato.Livelli.Select(l => l with
      {
         Pixel = l.Gruppo ? l.Pixel : l.Pixel.Copy(),
         Maschera = l.Maschera?.Copia()
      })];
      documento.Stato = new StatoDocumento(stato.Larghezza, stato.Altezza, stato.Risoluzione, livelli, stato.Selezionati, stato.Luce, stato.EffettiNascosti);
      return documento;
   }

   /// <summary>Aggiunge un livello mentre si costruisce il documento (apertura, Nuovo), prima che parta la cronologia</summary>
   public void AggiungiLivello(Livello livello)
   {
      if (Cronologia.Avviata)
      {
         throw new InvalidOperationException("Con la cronologia avviata i livelli si aggiungono con Esegui");
      }

      Stato = Stato.ConLivello(livello);
   }

   /// <summary>Fa partire la cronologia con la prima riga (Apri, Nuovo...) e l'istantanea con il nome del documento</summary>
   public void AvviaCronologia(string primoStato, string? idFunzione, string nomeIstantanea)
   {
      if (!Cronologia.Avviata)
      {
         _salvato = _modificato ? null : Stato;
         Cronologia.Avvia(primoStato, idFunzione, nomeIstantanea);
      }
   }

   /// <summary>Operazione sul documento: <paramref name="operazione"/> crea lo stato nuovo da quello attuale, che va nella cronologia con <paramref name="nome"/>.
   /// Con <paramref name="continua"/> può cambiare l'ultima riga, se è della stessa funzione sugli stessi <paramref name="livelli"/> (mai quella dello stato salvato, a cui si deve poter tornare)</summary>
   public void Esegui(string nome, string? idFunzione, Func<StatoDocumento, StatoDocumento> operazione, IReadOnlyList<int>? livelli = null, bool continua = false)
   {
      StatoDocumento nuovo = operazione(Stato);
      if (nuovo != Stato)
      {
         Cronologia.Esegui(nome, idFunzione, nuovo, livelli, continua && !Stato.StessoContenuto(_salvato));
      }
   }

   /// <summary>Sceglie il solo livello su cui lavorare</summary>
   public void SelezionaLivello(int indice)
   {
      if (indice >= 0 && indice < Livelli.Count)
      {
         SelezionaLivelli([indice]);
      }
   }

   /// <summary>
   /// Sceglie i livelli su cui lavorare (vuoto = nessuno). Non è un'operazione: non va nella cronologia e il documento non risulta modificato
   /// </summary>
   public void SelezionaLivelli(IEnumerable<int> indici)
   {
      StatoDocumento nuovo = Stato.ConSelezionati(indici);
      if (nuovo.Selezionati.SequenceEqual(Stato.Selezionati))
      {
         return;
      }

      Stato = nuovo;
      Cronologia.Sostituisci(Stato);
      AttivoCambiato?.Invoke();
   }

   /// <summary>
   /// Apre o chiude i gruppi indicati nel pannello Livelli. Come la selezione, non è un'operazione e il documento non risulta modificato
   /// </summary>
   public void ApriGruppi(IReadOnlyCollection<int> indici, bool aperti)
   {
      if (indici.All(i => !Livelli[i].Gruppo || Livelli[i].Aperto == aperti))
      {
         return;
      }

      Stato = Stato.ConLivelli([.. Livelli.Select((l, i) => l.Gruppo && indici.Contains(i) ? l with { Aperto = aperti } : l)]);
      Cronologia.Sostituisci(Stato);
      AttivoCambiato?.Invoke();
   }

   /// <summary>Mostra o nasconde nel pannello Livelli le righe degli effetti dei livelli indicati; come <see cref="ApriGruppi"/>, non è un'operazione</summary>
   public void ApriEffetti(IReadOnlyCollection<int> indici, bool aperti)
   {
      if (indici.All(i => Livelli[i].EffettiAperti == aperti))
      {
         return;
      }

      Stato = Stato.ConLivelli([.. Livelli.Select((l, i) => indici.Contains(i) ? l with { EffettiAperti = aperti } : l)]);
      Cronologia.Sostituisci(Stato);
      AttivoCambiato?.Invoke();
   }

   /// <summary>
   /// Cambia il documento senza una riga nella cronologia: per la visibilità dei livelli, quando le opzioni la vogliono non annullabile
   /// </summary>
   public void EseguiSenzaCronologia(Func<StatoDocumento, StatoDocumento> operazione)
   {
      StatoDocumento nuovo = operazione(Stato);
      if (nuovo != Stato)
      {
         Cronologia.Sostituisci(nuovo);
         Imposta(nuovo);
      }
   }

   /// <summary>La cronologia torna a uno stato già fatto: i gruppi restano aperti o chiusi come sono adesso</summary>
   internal void Torna(StatoDocumento stato)
   {
      StatoDocumento uguale = GruppiLivelli.ConAperture(stato, Stato);
      if (uguale != stato)
      {
         Cronologia.Sostituisci(uguale);
      }

      Imposta(uguale);
   }

   /// <summary>La cronologia porta il documento a uno stato</summary>
   internal void Imposta(StatoDocumento stato)
   {
      Stato = stato;
      Cambiato?.Invoke();
   }

   /// <summary>Immagine finale su una bitmap grande quanto il documento</summary>
   public void ComponiSu(SKBitmap risultato) => Stato.ComponiSu(risultato);

   public void Dispose() => Cronologia.Dispose();
}
