using System.Globalization;
using ARPhoto.ViewModels;

namespace ARPhoto.Servizi.Salvataggio;

/// <summary>
/// Un'opzione della finestra delle opzioni di un formato (qualità, compressione, caselle...). Il valore si salva come testo
/// nelle impostazioni, per formato e chiave. Un'opzione è spenta se dipende da un'altra (<see cref="AttivaSe"/>)
/// o se aspetta una funzione del catalogo non ancora realizzata (<see cref="Funzione"/>, con l'avviso nel suggerimento).
/// </summary>
public abstract partial class Opzione(string chiave, string titolo) : ObservableObject
{
   /// <summary>Nome dell'opzione nelle impostazioni e nel codice che scrive il file</summary>
   public string Chiave { get; } = chiave;

   public string Titolo { get; } = titolo;

   /// <summary>Si può cambiare adesso</summary>
   [ObservableProperty]
   public partial bool Attiva { get; set; } = true;

   /// <summary>Quando l'opzione ha senso, secondo le altre (null: sempre)</summary>
   public Func<bool>? AttivaSe { get; init; }

   /// <summary>Funzione del catalogo che serve all'opzione: finché non è realizzata l'opzione resta spenta</summary>
   public string? Funzione { get; init; }

   /// <summary>Spiegazione dell'opzione; per quelle che aspettano una funzione, in che fase arriva</summary>
   public string? Suggerimento => OpzioneElenco.NonRealizzata(Funzione) ?? SuggerimentoBase;

   public string? SuggerimentoBase { get; init; }

   /// <summary>Il valore come testo (impostazioni)</summary>
   public abstract string Valore { get; set; }

   /// <summary>Il valore è cambiato (le altre opzioni e il peso del file si ricalcolano)</summary>
   public event Action? Cambiata;

   protected void AvvisaCambio() => Cambiata?.Invoke();

   internal void AggiornaAttiva() => Attiva = OpzioneElenco.NonRealizzata(Funzione) is null && (AttivaSe?.Invoke() ?? true);
}

/// <summary>Una voce di una scelta: pulsante di opzione o riga di un elenco</summary>
public sealed partial class VoceScelta(string valore, string titolo, string? funzione = null) : ObservableObject
{
   public string Valore { get; } = valore;

   public string Titolo { get; } = titolo;

   /// <summary>Funzione del catalogo che serve alla voce: finché non è realizzata la voce è spenta</summary>
   public string? Funzione { get; } = funzione;

   /// <summary>Si può scegliere (anche secondo il documento: per esempio la tavolozza esatta solo con al più 256 colori)</summary>
   [ObservableProperty]
   public partial bool Attiva { get; set; } = OpzioneElenco.NonRealizzata(funzione) is null;

   [ObservableProperty]
   public partial bool Selezionata { get; set; }

   public string? Suggerimento => OpzioneElenco.NonRealizzata(Funzione);

   /// <summary>Quando la voce si può scegliere, secondo le altre opzioni (null: sempre)</summary>
   public Func<bool>? AttivaSe { get; init; }

   internal void AggiornaAttiva() => Attiva = OpzioneElenco.NonRealizzata(Funzione) is null && (AttivaSe?.Invoke() ?? true);

   /// <summary>Gruppo dei pulsanti di opzione: uno per scelta</summary>
   public string Gruppo { get; internal set; } = string.Empty;

   public override string ToString() => Titolo;
}

/// <summary>Una scelta fra più voci: pulsanti di opzione o elenco a discesa</summary>
public sealed partial class OpzioneScelta : Opzione
{
   private bool _aggiornando;

   public OpzioneScelta(string chiave, string titolo, IReadOnlyList<VoceScelta> voci, string predefinita, bool comeElenco = false) : base(chiave, titolo)
   {
      Voci = voci;
      ComeElenco = comeElenco;
      foreach (VoceScelta voce in voci)
      {
         voce.Gruppo = chiave + "_" + GetHashCode().ToString(CultureInfo.InvariantCulture);
         voce.PropertyChanged += (_, e) =>
         {
            if (e.PropertyName == nameof(VoceScelta.Selezionata) && voce.Selezionata && !_aggiornando)
            {
               Scelta = voce;
            }
         };
      }

      Scelta = voci.FirstOrDefault(v => v.Valore == predefinita) ?? voci[0];
   }

   public IReadOnlyList<VoceScelta> Voci { get; }

   /// <summary>Elenco a discesa invece dei pulsanti di opzione</summary>
   public bool ComeElenco { get; }

   [ObservableProperty]
   public partial VoceScelta? Scelta { get; set; }

   public override string Valore
   {
      get => Scelta?.Valore ?? string.Empty;
      set
      {
         if (Voci.FirstOrDefault(v => v.Valore == value && v.Attiva) is VoceScelta voce)
         {
            Scelta = voce;
         }
      }
   }

   partial void OnSceltaChanged(VoceScelta? value)
   {
      _aggiornando = true;
      foreach (VoceScelta voce in Voci)
      {
         voce.Selezionata = voce == value;
      }

      _aggiornando = false;
      AvvisaCambio();
   }

   /// <summary>Se la voce scelta non si può più scegliere, si passa alla prima che si può</summary>
   internal void CorreggiScelta()
   {
      foreach (VoceScelta voce in Voci)
      {
         voce.AggiornaAttiva();
      }

      if (Scelta is { Attiva: false } && Voci.FirstOrDefault(v => v.Attiva) is VoceScelta prima)
      {
         Scelta = prima;
      }
   }
}

/// <summary>Una casella da spuntare</summary>
public sealed partial class OpzioneCasella(string chiave, string titolo, bool predefinita) : Opzione(chiave, titolo)
{
   [ObservableProperty]
   public partial bool Selezionata { get; set; } = predefinita;

   public override string Valore
   {
      get => Selezionata ? "1" : "0";
      set => Selezionata = value == "1";
   }

   partial void OnSelezionataChanged(bool value) => AvvisaCambio();
}

/// <summary>Un testo libero (per esempio la descrizione nel PDF)</summary>
public sealed partial class OpzioneTesto(string chiave, string titolo) : Opzione(chiave, titolo)
{
   [ObservableProperty]
   public partial string Testo { get; set; } = string.Empty;

   public override string Valore
   {
      get => Testo;
      set => Testo = value;
   }

   partial void OnTestoChanged(string value) => AvvisaCambio();
}

/// <summary>
/// Un numero con cursore, campo e (se ci sono) livelli pronti, come la qualità: il livello si sceglie dall'elenco
/// o si scrive il numero, e "Personalizzata" vale per i numeri che non sono un livello
/// </summary>
public sealed partial class OpzioneNumero : Opzione
{
   private bool _aggiornando;

   public OpzioneNumero(string chiave, string titolo, int minimo, int massimo, int predefinito, IReadOnlyList<VoceScelta>? livelli = null) : base(chiave, titolo)
   {
      Minimo = minimo;
      Massimo = massimo;
      Livelli = livelli ?? [];
      Numero = predefinito;
   }

   public int Minimo { get; }

   public int Massimo { get; }

   /// <summary>Livelli pronti (il valore di ogni voce è il numero)</summary>
   public IReadOnlyList<VoceScelta> Livelli { get; }

   public bool HaLivelli => Livelli.Count > 0;

   /// <summary>Scritte sotto gli estremi del cursore ("file più leggero", "file più fedele")</summary>
   public string? EtichettaMinimo { get; init; }

   public string? EtichettaMassimo { get; init; }

   /// <summary>Unità dopo il campo (%), se c'è</summary>
   public string? Unita { get; init; }

   [ObservableProperty]
   public partial int Numero { get; set; }

   /// <summary>Il campo e il cursore lavorano con decimal e double: qui si converte</summary>
   public decimal NumeroCampo
   {
      get => Numero;
      set => Numero = (int)Math.Round(value);
   }

   public double NumeroCursore
   {
      get => Numero;
      set => Numero = (int)Math.Round(value);
   }

   [ObservableProperty]
   public partial VoceScelta? Livello { get; set; }

   public override string Valore
   {
      get => Numero.ToString(CultureInfo.InvariantCulture);
      set
      {
         if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int numero))
         {
            Numero = numero;
         }
      }
   }

   partial void OnNumeroChanged(int value)
   {
      int corretto = Math.Clamp(value, Minimo, Massimo);
      if (corretto != value)
      {
         Numero = corretto;
         return;
      }

      _aggiornando = true;
      Livello = Livelli.FirstOrDefault(l => l.Valore == value.ToString(CultureInfo.InvariantCulture));
      _aggiornando = false;
      OnPropertyChanged(nameof(NumeroCampo));
      OnPropertyChanged(nameof(NumeroCursore));
      AvvisaCambio();
   }

   partial void OnLivelloChanged(VoceScelta? value)
   {
      if (!_aggiornando && value is not null)
      {
         Valore = value.Valore;
      }
   }
}

/// <summary>Un riquadro della finestra con il suo titolo (Compressione, Ordine dei byte...)</summary>
public sealed class GruppoOpzioni(string titolo, params Opzione[] opzioni)
{
   public string Titolo { get; } = titolo;

   public IReadOnlyList<Opzione> Opzioni { get; } = opzioni;
}

/// <summary>
/// Tutte le opzioni di un formato per un salvataggio: i riquadri della finestra, i valori per chi scrive il file
/// e un avviso (per esempio sulla trasparenza che il formato non tiene)
/// </summary>
public sealed partial class OpzioniFormato : ObservableObject
{
   private readonly Dictionary<string, Opzione> _perChiave = [];

   public OpzioniFormato(string titolo, IReadOnlyList<GruppoOpzioni> gruppi)
   {
      Titolo = titolo;
      Gruppi = gruppi;
      foreach (Opzione opzione in gruppi.SelectMany(g => g.Opzioni))
      {
         _perChiave[opzione.Chiave] = opzione;
         opzione.Cambiata += () =>
         {
            AggiornaAttive();
            Cambiate?.Invoke();
         };
      }

      AggiornaAttive();
   }

   /// <summary>Titolo della finestra ("Opzioni TIFF")</summary>
   public string Titolo { get; }

   public IReadOnlyList<GruppoOpzioni> Gruppi { get; }

   /// <summary>Avviso in fondo alla finestra (null: nessuno)</summary>
   public string? Avviso { get; init; }

   public bool HaAvviso => Avviso is not null;

   /// <summary>Un valore è cambiato</summary>
   public event Action? Cambiate;

   public Opzione this[string chiave] => _perChiave[chiave];

   /// <summary>Il valore di una scelta (vuoto se l'opzione non c'è o è spenta)</summary>
   public string Scelta(string chiave) => Leggi(chiave) is (string valore, true) ? valore : string.Empty;

   /// <summary>La casella è spuntata (e attiva)</summary>
   public bool Casella(string chiave) => Leggi(chiave) is ("1", true);

   /// <summary>Il testo scritto (vuoto se l'opzione non c'è)</summary>
   public string Testo(string chiave) => Leggi(chiave) is (string valore, true) ? valore : string.Empty;

   /// <summary>Il numero scelto (anche se l'opzione è spenta; 0 se non c'è)</summary>
   public int Numero(string chiave) =>
      Leggi(chiave) is (string valore, _) && int.TryParse(valore, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : 0;

   /// <summary>
   /// Copia ferma dei valori, per scrivere il file (o stimarne il peso) fuori dal thread dell'interfaccia
   /// mentre nella finestra si continua a cambiare
   /// </summary>
   public OpzioniFormato Istantanea() => new(Titolo, _perChiave.ToDictionary(p => p.Key, p => (p.Value.Valore, p.Value.Attiva)));

   private OpzioniFormato(string titolo, Dictionary<string, (string, bool)> valori)
   {
      Titolo = titolo;
      Gruppi = [];
      _istantanea = valori;
   }

   private readonly Dictionary<string, (string Valore, bool Attiva)>? _istantanea;

   private (string Valore, bool Attiva)? Leggi(string chiave) =>
      _istantanea is not null
         ? _istantanea.TryGetValue(chiave, out (string, bool) v) ? v : null
         : _perChiave.TryGetValue(chiave, out Opzione? o) ? (o.Valore, o.Attiva) : null;

   /// <summary>I valori da ricordare per la prossima volta</summary>
   public Dictionary<string, string> Valori() => _perChiave.ToDictionary(p => p.Key, p => p.Value.Valore);

   /// <summary>Riprende i valori ricordati (quelli che non valgono più si ignorano)</summary>
   public void Applica(IReadOnlyDictionary<string, string>? valori)
   {
      if (valori is null)
      {
         return;
      }

      foreach ((string chiave, string valore) in valori)
      {
         //Un'opzione che aspetta una funzione non ancora realizzata resta al suo valore di partenza
         if (_perChiave.TryGetValue(chiave, out Opzione? opzione) && OpzioneElenco.NonRealizzata(opzione.Funzione) is null)
         {
            opzione.Valore = valore;
         }
      }

      AggiornaAttive();
   }

   private void AggiornaAttive()
   {
      foreach (Opzione opzione in _perChiave.Values)
      {
         opzione.AggiornaAttiva();
         (opzione as OpzioneScelta)?.CorreggiScelta();
      }
   }
}
