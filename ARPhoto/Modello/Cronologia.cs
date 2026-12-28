using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>Una riga della cronologia: l'operazione fatta e il documento come è diventato</summary>
public sealed class StatoCronologia(string nome, string? idFunzione, StatoDocumento documento)
{
   /// <summary>Nome dell'operazione (es. "Rotazione 180°"), nella lingua in uso quando è stata fatta</summary>
   public string Nome { get; } = nome;

   /// <summary>Funzione del catalogo che l'ha prodotta (per l'icona); null se non viene da una funzione</summary>
   public string? IdFunzione { get; } = idFunzione;

   /// <summary>Il documento dopo l'operazione. Cambia solo per ciò che non è un'operazione: il livello attivo, la visibilità non annullabile</summary>
   public StatoDocumento Documento { get; internal set; } = documento;

   public DateTime Ora { get; } = DateTime.Now;

   /// <summary>Byte delle bitmap nuove rispetto allo stato prima (quanto costa tenerlo)</summary>
   public long Memoria { get; internal set; }
}

/// <summary>Un'istantanea: un momento del documento tenuto da parte, che non si perde quando gli stati vanno oltre il limite</summary>
public sealed class Istantanea(string nome, StatoDocumento documento)
{
   public string Nome { get; internal set; } = nome;

   public StatoDocumento Documento { get; } = documento;

   public DateTime Ora { get; } = DateTime.Now;
}

/// <summary>
/// La cronologia di un documento: istantanee in cima, poi gli stati dal più vecchio; uno di essi è quello selezionato
/// (il documento è com'era lì). Annulla e Ripeti si muovono fra gli stati; un'operazione nuova cancella gli stati dopo
/// quello selezionato, se la cronologia non è "non lineare".
/// </summary>
/// <remarks>
/// Gli stati sono <see cref="StatoDocumento"/> immutabili che condividono le bitmap dei livelli non toccati:
/// la memoria la occupano solo i livelli cambiati. Le bitmap appartengono alla cronologia, che le libera
/// quando nessuno stato, istantanea o il documento stesso le usa più (<see cref="Libera"/>).
/// </remarks>
public sealed class Cronologia : IDisposable
{
   private readonly Documento _documento;
   private readonly List<StatoCronologia> _stati = [];
   private readonly List<Istantanea> _istantanee = [];
   //Tutte le bitmap passate dalla cronologia: quelle che nessuno usa più si liberano
   private readonly HashSet<SKBitmap> _bitmap = [];
   //Per Attiva/disattiva ultimo stato e per Annulla dopo un'istantanea: la voce selezionata prima di quella attuale
   private object? _precedente;
   //Cancella cronologia si può annullare finché non si fa altro: gli stati tolti restano qui
   private (List<StatoCronologia> Stati, object? Selezionato)? _primaDiCancella;
   private int _numeroIstantanee;
   //L'ultima operazione, se le prossime uguali sugli stessi livelli possono continuare la sua riga (opacità): finisce appena si fa altro
   private (StatoCronologia Stato, IReadOnlyList<int> Livelli)? _continuabile;

   internal Cronologia(Documento documento)
   {
      _documento = documento;
   }

   /// <summary>Opzioni comuni a tutti i documenti (dalle impostazioni)</summary>
   public static OpzioniCronologia Opzioni { get; set; } = new();

   /// <summary>Testi dei nomi creati dalla cronologia stessa ("Istantanea {0}", "Cancella cronologia"): li imposta l'interfaccia nella lingua in uso</summary>
   public static Func<string, string, string> Testo { get; set; } = (_, base_) => base_;

   /// <summary>Cambiano gli stati, le istantanee o quello selezionato</summary>
   public event Action? Cambiata;

   public IReadOnlyList<StatoCronologia> Stati => _stati;

   public IReadOnlyList<Istantanea> Istantanee => _istantanee;

   /// <summary>Lo stato o l'istantanea in cui si trova il documento</summary>
   public object? Selezionato { get; private set; }

   /// <summary>Indice dello stato selezionato (-1 se è selezionata un'istantanea)</summary>
   public int IndiceCorrente => Selezionato is StatoCronologia stato ? _stati.IndexOf(stato) : -1;

   public bool Avviata { get; private set; }

   /// <summary>Byte occupati dalle bitmap di stati e istantanee (ognuna contata una volta)</summary>
   public long Memoria => Usate().Sum(Byte);

   #region Inizio e operazioni

   /// <summary>Prima riga della cronologia (Apri, Nuovo...) e, se le opzioni lo chiedono, l'istantanea con il nome del documento</summary>
   public void Avvia(string primoStato, string? idFunzione, string nomeIstantanea)
   {
      StatoDocumento iniziale = _documento.Stato;
      Registra(iniziale);
      if (Opzioni.PrimaIstantaneaAutomatica)
      {
         _istantanee.Add(new Istantanea(nomeIstantanea, iniziale));
      }

      StatoCronologia primo = new(primoStato, idFunzione, iniziale) { Memoria = iniziale.Bitmap.Distinct().Sum(Byte) };
      _stati.Add(primo);
      Selezionato = primo;
      Avviata = true;
      Cambiata?.Invoke();
   }

   /// <summary>
   /// Operazione fatta: il documento diventa <paramref name="nuovo"/> e lo stato va in fondo alla cronologia.
   /// In una cronologia lineare gli stati dopo quello selezionato (o tutti, se era selezionata un'istantanea) si perdono.
   /// Con <paramref name="continua"/>, se l'ultima riga è della stessa funzione sugli stessi <paramref name="livelli"/>, cambia quella invece di aggiungerne una.
   /// </summary>
   public void Esegui(string nome, string? idFunzione, StatoDocumento nuovo, IReadOnlyList<int>? livelli = null, bool continua = false)
   {
      if (continua && livelli is not null && _continuabile is var (ultimo, suoi) && ultimo == Selezionato && ultimo == _stati[^1]
          && ultimo.IdFunzione == idFunzione && suoi.SequenceEqual(livelli))
      {
         Registra(nuovo);
         ultimo.Documento = nuovo;
         _documento.Imposta(nuovo);
         Libera();
         Cambiata?.Invoke();
         return;
      }

      StatoDocumento prima = _documento.Stato;
      _primaDiCancella = null;
      if (!Opzioni.NonLineare)
      {
         int dopo = IndiceCorrente + 1;
         _stati.RemoveRange(dopo, _stati.Count - dopo);
      }

      Registra(nuovo);
      HashSet<SKBitmap> giaUsate = [.. prima.Bitmap];
      StatoCronologia stato = new(nome, idFunzione, nuovo) { Memoria = nuovo.Bitmap.Distinct().Where(b => !giaUsate.Contains(b)).Sum(Byte) };
      _stati.Add(stato);
      _precedente = Selezionato;
      Selezionato = stato;
      _continuabile = livelli is null ? null : (stato, livelli);
      _documento.Imposta(nuovo);
      RispettaLimiti();
      Libera();
      Cambiata?.Invoke();
   }

   /// <summary>La prossima operazione avrà una riga sua, anche se è uguale all'ultima</summary>
   public void ChiudiRiga() => _continuabile = null;

   /// <summary>
   /// Lo stato selezionato diventa <paramref name="nuovo"/> senza una riga in più (livello attivo, visibilità non annullabile):
   /// tornandoci si ritrova così. Un'istantanea invece resta com'era quando è stata fatta
   /// </summary>
   internal void Sostituisci(StatoDocumento nuovo)
   {
      Registra(nuovo);
      if (Selezionato is StatoCronologia stato)
      {
         stato.Documento = nuovo;
      }
   }

   /// <summary>Torna allo stato o all'istantanea</summary>
   public void VaiA(object voce)
   {
      if (voce == Selezionato || !Contiene(voce))
      {
         return;
      }

      _primaDiCancella = null;
      _continuabile = null;
      _precedente = Selezionato;
      Selezionato = voce;
      _documento.Torna(DocumentoDi(voce));
      Libera();
      Cambiata?.Invoke();
   }

   #endregion

   #region Annulla e ripeti

   public bool PuoAnnullare => _primaDiCancella is not null || IndiceCorrente > 0 || (Selezionato is Istantanea && _precedente is not null && Contiene(_precedente));

   public bool PuoRipetere => IndiceCorrente >= 0 && IndiceCorrente < _stati.Count - 1;

   public bool PuoAlternare => _precedente is not null && Contiene(_precedente) && _precedente != Selezionato;

   /// <summary>Nome dell'operazione che Annulla toglierebbe (per "Annulla Rotazione 180°")</summary>
   public string? NomeDaAnnullare => _primaDiCancella is not null ? NomeCancella
      : Selezionato is Istantanea istantanea ? istantanea.Nome
      : IndiceCorrente > 0 ? _stati[IndiceCorrente].Nome : null;

   /// <summary>Nome dell'operazione che Ripeti rifarebbe</summary>
   public string? NomeDaRipetere => PuoRipetere ? _stati[IndiceCorrente + 1].Nome : null;

   /// <summary>Un passo indietro (Ctrl+Z): allo stato prima; da un'istantanea, alla voce selezionata prima; dopo Cancella cronologia, la riporta</summary>
   public void Annulla()
   {
      if (_primaDiCancella is var (stati, selezionato))
      {
         _primaDiCancella = null;
         _stati.Clear();
         _stati.AddRange(stati);
         Selezionato = selezionato;
         _documento.Torna(DocumentoDi(Selezionato!));
         Cambiata?.Invoke();
      }
      else if (IndiceCorrente > 0)
      {
         VaiA(_stati[IndiceCorrente - 1]);
      }
      else if (Selezionato is Istantanea && _precedente is not null)
      {
         VaiA(_precedente);
      }
   }

   /// <summary>Un passo avanti (Ctrl+Shift+Z)</summary>
   public void Ripeti()
   {
      if (PuoRipetere)
      {
         VaiA(_stati[IndiceCorrente + 1]);
      }
   }

   /// <summary>Attiva/disattiva ultimo stato (Ctrl+Alt+Z): fra la voce attuale e quella di prima, avanti e indietro</summary>
   public void AlternaUltimo()
   {
      if (PuoAlternare)
      {
         VaiA(_precedente!);
      }
   }

   #endregion

   #region Istantanee

   /// <summary>Nome proposto per la prossima istantanea ("Istantanea 1", "Istantanea 2"...)</summary>
   public string ProssimoNomeIstantanea => string.Format(System.Globalization.CultureInfo.CurrentCulture, Testo("cronologia.istantaneaN", "Istantanea {0}"), _numeroIstantanee + 1);

   /// <summary>Istantanea della voce selezionata (o di quella indicata): il documento intero, i livelli uniti o il solo livello attivo</summary>
   public Istantanea NuovaIstantanea(string? nome = null, OrigineIstantanea origine = OrigineIstantanea.DocumentoIntero, object? da = null)
   {
      StatoDocumento sorgente = da is not null && Contiene(da) ? DocumentoDi(da) : _documento.Stato;
      StatoDocumento stato = origine switch
      {
         OrigineIstantanea.LivelliUniti => Unito(sorgente),
         OrigineIstantanea.LivelloAttivo when sorgente.LivelloAttivo is Livello attivo =>
            new StatoDocumento(sorgente.Larghezza, sorgente.Altezza, sorgente.Risoluzione, [attivo], 0, sorgente.Luce, sorgente.EffettiNascosti),
         _ => sorgente
      };

      if (string.IsNullOrWhiteSpace(nome) || nome == ProssimoNomeIstantanea)
      {
         nome = ProssimoNomeIstantanea;
         _numeroIstantanee++;
      }

      _continuabile = null;
      Registra(stato);
      Istantanea istantanea = new(nome.Trim(), stato);
      _istantanee.Add(istantanea);
      Cambiata?.Invoke();
      return istantanea;
   }

   public void RinominaIstantanea(Istantanea istantanea, string nome)
   {
      if (!string.IsNullOrWhiteSpace(nome) && _istantanee.Contains(istantanea) && istantanea.Nome != nome.Trim())
      {
         istantanea.Nome = nome.Trim();
         Cambiata?.Invoke();
      }
   }

   //Livelli visibili in uno solo: lo Sfondo se in fondo c'è lo Sfondo, altrimenti un livello normale
   private static StatoDocumento Unito(StatoDocumento sorgente)
   {
      bool sfondo = sorgente.Livelli.Count > 0 && sorgente.Livelli[0] is { Sfondo: true, Visibile: true, Opacita: >= 1 };
      string nome = sfondo ? Testo("livello.sfondo", "Sfondo") : string.Format(System.Globalization.CultureInfo.CurrentCulture, Testo("livello.nome", "Livello {0}"), 1);
      return new StatoDocumento(sorgente.Larghezza, sorgente.Altezza, sorgente.Risoluzione, [new Livello(nome, sorgente.Unisci(), sfondo)], 0, sorgente.Luce, sorgente.EffettiNascosti);
   }

   #endregion

   #region Eliminare

   /// <summary>
   /// Si può eliminare: un'istantanea sempre; uno stato se ne resta almeno uno
   /// (in una cronologia lineare con lo stato si perdono anche quelli dopo, quindi non il primo)
   /// </summary>
   public bool PuoEliminare(object? voce) => voce switch
   {
      Istantanea i => _istantanee.Contains(i),
      StatoCronologia s => _stati.Contains(s) && (Opzioni.NonLineare ? _stati.Count > 1 : _stati.IndexOf(s) > 0),
      _ => false
   };

   /// <summary>
   /// Elimina l'istantanea, o lo stato (in una cronologia lineare anche quelli dopo). Se era quella selezionata,
   /// il documento torna allo stato prima (per un'istantanea: all'ultimo stato)
   /// </summary>
   public void Elimina(object voce)
   {
      if (!PuoEliminare(voce))
      {
         return;
      }

      _primaDiCancella = null;
      bool eraSelezionata = voce == Selezionato || (Selezionato is StatoCronologia sel && !Opzioni.NonLineare && voce is StatoCronologia v && _stati.IndexOf(sel) >= _stati.IndexOf(v));
      object? nuova = null;
      if (voce is Istantanea istantanea)
      {
         _ = _istantanee.Remove(istantanea);
         nuova = _stati.LastOrDefault();
      }
      else if (voce is StatoCronologia stato)
      {
         int indice = _stati.IndexOf(stato);
         if (Opzioni.NonLineare)
         {
            _stati.RemoveAt(indice);
         }
         else
         {
            _stati.RemoveRange(indice, _stati.Count - indice);
         }

         nuova = _stati[Math.Max(0, Math.Min(indice - 1, _stati.Count - 1))];
      }

      if (_precedente is not null && !Contiene(_precedente))
      {
         _precedente = null;
      }

      if (eraSelezionata && nuova is not null)
      {
         Selezionato = nuova;
         _documento.Imposta(DocumentoDi(nuova));
      }

      Libera();
      Cambiata?.Invoke();
   }

   private string NomeCancella => Testo("history.clear", "Cancella cronologia");

   /// <summary>Cancella cronologia: resta solo lo stato selezionato (le istantanee restano). Si può annullare finché non si fa altro</summary>
   public void Cancella()
   {
      if (Selezionato is not StatoCronologia selezionato || _stati.Count <= 1)
      {
         return;
      }

      _primaDiCancella = ([.. _stati], Selezionato);
      _continuabile = null;
      _stati.Clear();
      _stati.Add(selezionato);
      _precedente = null;
      Cambiata?.Invoke();
   }

   /// <summary>
   /// Elimina dalla memoria la cronologia: resta solo il documento com'è adesso, come unico stato (con il nome dello stato selezionato).
   /// Le istantanee restano. Non si può annullare
   /// </summary>
   public void Svuota()
   {
      string nome = Selezionato switch
      {
         StatoCronologia s => s.Nome,
         Istantanea i => i.Nome,
         _ => string.Empty
      };
      StatoCronologia? stato = Selezionato as StatoCronologia;
      _stati.Clear();
      _stati.Add(stato ?? new StatoCronologia(nome, null, _documento.Stato));
      Selezionato = _stati[0];
      _precedente = null;
      _primaDiCancella = null;
      Libera();
      Cambiata?.Invoke();
   }

   #endregion

   #region Memoria

   //Oltre il numero di stati o la memoria massima si perdono gli stati più vecchi (mai quello selezionato, mai le istantanee)
   private void RispettaLimiti()
   {
      long massima = Opzioni.MemoriaMassima;
      while (_stati.Count > 1 && (_stati.Count > Math.Clamp(Opzioni.StatiMassimi, 1, OpzioniCronologia.StatiLimite) || Memoria > massima))
      {
         StatoCronologia? piuVecchio = _stati.FirstOrDefault(s => s != Selezionato);
         if (piuVecchio is null)
         {
            break;
         }

         _ = _stati.Remove(piuVecchio);
         if (_precedente == piuVecchio)
         {
            _precedente = null;
         }
      }
   }

   /// <summary>Si sono cambiati i limiti nelle opzioni: gli stati in più si perdono subito</summary>
   public void ApplicaLimiti()
   {
      int prima = _stati.Count;
      RispettaLimiti();
      if (_stati.Count != prima)
      {
         Libera();
         Cambiata?.Invoke();
      }
   }

   private void Registra(StatoDocumento stato)
   {
      foreach (SKBitmap bitmap in stato.Bitmap)
      {
         _ = _bitmap.Add(bitmap);
      }
   }

   //Bitmap che qualcuno usa ancora: stati, istantanee, stati tolti da Cancella (finché si può annullare) e il documento
   private HashSet<SKBitmap> Usate()
   {
      HashSet<SKBitmap> usate = [.. _documento.Stato.Bitmap];
      IEnumerable<StatoDocumento> stati = _stati.Select(s => s.Documento)
         .Concat(_istantanee.Select(i => i.Documento))
         .Concat(_primaDiCancella?.Stati.Select(s => s.Documento) ?? []);
      foreach (StatoDocumento stato in stati)
      {
         usate.UnionWith(stato.Bitmap);
      }

      return usate;
   }

   /// <summary>Libera le bitmap che nessuno stato usa più</summary>
   private void Libera()
   {
      HashSet<SKBitmap> usate = Usate();
      foreach (SKBitmap bitmap in _bitmap.Where(b => !usate.Contains(b)).ToList())
      {
         _ = _bitmap.Remove(bitmap);
         bitmap.Dispose();
      }
   }

   private static long Byte(SKBitmap bitmap) => (long)bitmap.RowBytes * bitmap.Height;

   #endregion

   private bool Contiene(object voce) => voce switch
   {
      StatoCronologia s => _stati.Contains(s),
      Istantanea i => _istantanee.Contains(i),
      _ => false
   };

   private static StatoDocumento DocumentoDi(object voce) => voce switch
   {
      StatoCronologia s => s.Documento,
      Istantanea i => i.Documento,
      _ => throw new ArgumentException("Voce della cronologia sconosciuta", nameof(voce))
   };

   /// <summary>Lo stato del documento di una voce (per Nuovo documento dallo stato)</summary>
   public static StatoDocumento Documento(object voce) => DocumentoDi(voce);

   /// <summary>Il nome di una voce</summary>
   public static string Nome(object voce) => voce switch
   {
      StatoCronologia s => s.Nome,
      Istantanea i => i.Nome,
      _ => string.Empty
   };

   public void Dispose()
   {
      _bitmap.UnionWith(_documento.Stato.Bitmap);
      foreach (SKBitmap bitmap in _bitmap)
      {
         bitmap.Dispose();
      }

      _bitmap.Clear();
      _stati.Clear();
      _istantanee.Clear();
      _primaDiCancella = null;
   }
}
