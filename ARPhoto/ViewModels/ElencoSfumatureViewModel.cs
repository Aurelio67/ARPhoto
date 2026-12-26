using System.Collections.ObjectModel;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using Material.Icons;
using SkiaSharp;

namespace ARPhoto.ViewModels;

/// <summary>Una sfumatura dell'elenco, con il nome come si legge</summary>
public sealed partial class VoceSfumatura(Gradiente gradiente) : ObservableObject
{
   public Gradiente Gradiente { get; } = gradiente;

   public string Nome { get; } = NomeDi(gradiente);

   /// <summary>È quella che si sta usando</summary>
   [ObservableProperty]
   public partial bool Scelta { get; set; }

   /// <summary>Risponde alla ricerca</summary>
   [ObservableProperty]
   public partial bool Mostrata { get; set; } = true;

   /// <summary>Il nome di una sfumatura nella lingua del programma; "Personale" se è fatta a mano</summary>
   public static string NomeDi(Gradiente gradiente) =>
      gradiente.Nome.Length == 0 ? Lingua.Istanza.T("sfumature.personale", "Personale")
      : GradientiInclusi.Testo(gradiente.Nome) is (string chiave, string italiano) ? Lingua.Istanza.T(chiave, italiano)
      : gradiente.Nome;
}

/// <summary>Un gruppo dell'elenco, che si apre e si chiude</summary>
/// <param name="nome">Quello scelto dall'utente o la chiave di un gruppo incluso</param>
public sealed partial class CartellaSfumature(string nome, IEnumerable<Gradiente> gradienti) : ObservableObject
{
   public string Nome { get; } = nome;

   public string Titolo { get; } = GradientiInclusi.Testo(nome) is (string chiave, string italiano) ? Lingua.Istanza.T(chiave, italiano) : nome;

   public ObservableCollection<VoceSfumatura> Voci { get; } = [.. gradienti.Select(g => new VoceSfumatura(g))];

   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(Icona))]
   public partial bool Aperta { get; set; } = true;

   /// <summary>Qualcuna delle sue sfumature risponde alla ricerca</summary>
   [ObservableProperty]
   public partial bool Mostrata { get; set; } = true;

   public MaterialIconKind Icona => Aperta ? MaterialIconKind.ChevronDown : MaterialIconKind.ChevronRight;
}

/// <summary>
/// L'elenco delle sfumature, uno per tutto il programma e diviso in gruppi: sceglierne una, aggiungerne, rinominarle, spostarle, eliminarle, leggerle da un file.
/// Le modifiche restano nelle impostazioni; finché non se ne fanno l'elenco è quello incluso
/// </summary>
public sealed partial class ElencoSfumatureViewModel : ObservableObject
{
   //I gruppi chiusi restano chiusi finché l'app è aperta
   private static readonly HashSet<string> _chiusi = [];

   private readonly Impostazioni _impostazioni;
   private readonly Action? _salva;

   public ElencoSfumatureViewModel(Impostazioni impostazioni, Action? salva = null)
   {
      _impostazioni = impostazioni;
      _salva = salva;
      Riempi();
   }

   /// <summary>L'utente ha scelto una sfumatura dall'elenco</summary>
   public event Action<Gradiente>? Scelta;

   public ObservableCollection<CartellaSfumature> Gruppi { get; } = [];

   /// <summary>La voce evidenziata: quella uguale alla sfumatura che si sta usando</summary>
   public VoceSfumatura? Voce
   {
      get;
      private set
      {
         if (field == value)
         {
            return;
         }

         if (field is not null)
         {
            field.Scelta = false;
         }

         field = value;
         if (value is not null)
         {
            value.Scelta = true;
         }

         OnPropertyChanged();
      }
   }

   /// <summary>Una parte del nome: si vedono solo le sfumature che ce l'hanno</summary>
   public string Ricerca
   {
      get;
      set
      {
         if (SetProperty(ref field, value ?? string.Empty))
         {
            Filtra();
         }
      }
   } = string.Empty;

   public bool SenzaRisultati => !Gruppi.Any(g => g.Mostrata);

   public VistaContorni Vista
   {
      get => _impostazioni.VistaSfumature;
      set
      {
         if (value != _impostazioni.VistaSfumature)
         {
            _impostazioni.VistaSfumature = value;
            _salva?.Invoke();
            OnPropertyChanged(string.Empty);
         }
      }
   }

   public bool ConMiniatura => Vista != VistaContorni.SoloTesto;

   public bool ConNome => Vista is VistaContorni.SoloTesto or VistaContorni.ElencoPiccolo or VistaContorni.ElencoGrande;

   /// <summary>Il lato delle miniature</summary>
   public double Lato => Vista is VistaContorni.MiniatureGrandi or VistaContorni.ElencoGrande ? 56 : 30;

   /// <summary>Con il nome le voci stanno una per riga, altrimenti affiancate</summary>
   public double LarghezzaVoce => ConNome ? 262 : Lato;

   /// <summary>Quelle incluse e nient'altro</summary>
   public bool Originale => _impostazioni.Sfumature is null;

   public IEnumerable<VoceSfumatura> Voci => Gruppi.SelectMany(g => g.Voci);

   /// <summary>I colori di primo piano e di sfondo arrivano con gli strumenti: per ora sono sempre nero e bianco</summary>
   public static Gradiente ConAttuali(Gradiente gradiente) => gradiente.ConAttuali(SKColors.Black, SKColors.White);

   /// <summary>L'utente sceglie una voce: vale anche se è quella di prima</summary>
   public void Scegli(VoceSfumatura voce)
   {
      Voce = voce;
      Scelta?.Invoke(ConAttuali(voce.Gradiente));
   }

   /// <summary>Evidenzia la voce con la stessa sfumatura, senza sceglierla</summary>
   public void Evidenzia(Gradiente gradiente) => Voce = Trova(gradiente);

   /// <summary>La voce uguale: prima quella con lo stesso nome, se ce n'è più di una; null se non è nell'elenco</summary>
   public VoceSfumatura? Trova(Gradiente gradiente) =>
      Voci.Where(v => v.Gradiente.Equals(gradiente) || ConAttuali(v.Gradiente).Equals(gradiente)).OrderByDescending(v => v.Gradiente.Nome == gradiente.Nome).ThenByDescending(v => v.Gradiente.Equals(gradiente)).FirstOrDefault();

   public CartellaSfumature? GruppoDi(VoceSfumatura? voce) => voce is null ? null : Gruppi.FirstOrDefault(g => g.Voci.Contains(voce));

   /// <summary>La sfumatura in fondo a un gruppo, con il nome scelto o uno libero che gli somiglia. Senza un gruppo va in quello delle proprie</summary>
   public VoceSfumatura Aggiungi(Gradiente gradiente, string nome, CartellaSfumature? gruppo = null)
   {
      gruppo ??= Gruppi.FirstOrDefault(g => g.Titolo == Mie) ?? NuovoGruppo(Mie);
      gruppo.Aperta = true;
      VoceSfumatura voce = new(gradiente.Con(Libero(nome)));
      gruppo.Voci.Add(voce);
      Ricorda();
      return voce;
   }

   /// <summary>Quelle lette da un file, in un gruppo nuovo in fondo</summary>
   public void AggiungiGruppo(IReadOnlyList<Gradiente> lette, string nome)
   {
      string mancante = Lingua.Istanza.T("sfumature.nuova", "Sfumatura");
      Gruppi.Add(new CartellaSfumature(GruppoLibero(nome), lette.Select(g => g.Nome.Trim().Length == 0 ? g.Con(mancante) : g)));
      Ricorda();
   }

   public CartellaSfumature NuovoGruppo(string nome)
   {
      CartellaSfumature gruppo = new(GruppoLibero(nome), []);
      Gruppi.Add(gruppo);
      Ricorda();
      return gruppo;
   }

   public void Rinomina(VoceSfumatura voce, string nome)
   {
      string pulito = Pulito(nome);
      if (GruppoDi(voce) is not CartellaSfumature gruppo || pulito.Length == 0 || pulito == voce.Nome)
      {
         return;
      }

      VoceSfumatura nuova = new(voce.Gradiente.Con(Libero(pulito, voce)));
      gruppo.Voci[gruppo.Voci.IndexOf(voce)] = nuova;
      if (Voce == voce)
      {
         Voce = nuova;
      }

      Ricorda();
   }

   public void Rinomina(CartellaSfumature gruppo, string nome)
   {
      string pulito = Pulito(nome);
      int posto = Gruppi.IndexOf(gruppo);
      if (posto < 0 || pulito.Length == 0 || pulito == gruppo.Titolo)
      {
         return;
      }

      int scelta = Voce is null ? -1 : gruppo.Voci.IndexOf(Voce);
      CartellaSfumature nuovo = new(GruppoLibero(pulito, gruppo), gruppo.Voci.Select(v => v.Gradiente)) { Aperta = gruppo.Aperta };
      Gruppi[posto] = nuovo;
      if (scelta >= 0)
      {
         Voce = nuovo.Voci[scelta];
      }

      Ricorda();
   }

   /// <summary>Toglie una voce. Gli effetti che usano la sua sfumatura la tengono</summary>
   public void Elimina(VoceSfumatura voce)
   {
      _ = GruppoDi(voce)?.Voci.Remove(voce);
      if (Voce == voce)
      {
         Voce = null;
      }

      Ricorda();
   }

   public void Elimina(CartellaSfumature gruppo)
   {
      if (Voce is not null && gruppo.Voci.Contains(Voce))
      {
         Voce = null;
      }

      _ = Gruppi.Remove(gruppo);
      Ricorda();
   }

   public void Sposta(VoceSfumatura voce, CartellaSfumature gruppo)
   {
      if (GruppoDi(voce) is CartellaSfumature prima && prima != gruppo)
      {
         _ = prima.Voci.Remove(voce);
         gruppo.Voci.Add(voce);
         gruppo.Aperta = true;
         Ricorda();
      }
   }

   /// <summary>L'elenco torna quello incluso</summary>
   public void Ripristina()
   {
      _impostazioni.Sfumature = null;
      _salva?.Invoke();
      Riempi();
      OnPropertyChanged(nameof(Originale));
   }

   /// <summary>Rimette le sfumature incluse che mancano, ognuna nel suo gruppo; restituisce quante erano</summary>
   public int AggiungiIncluse()
   {
      int quante = 0;
      HashSet<string> presenti = [.. Voci.Select(v => v.Gradiente.Nome)];
      foreach (GruppoGradienti incluso in GradientiInclusi.Tutti)
      {
         List<Gradiente> mancano = [.. incluso.Gradienti.Where(g => !presenti.Contains(g.Nome))];
         if (mancano.Count == 0)
         {
            continue;
         }

         quante += mancano.Count;
         if (Gruppi.FirstOrDefault(g => g.Nome == incluso.Nome) is CartellaSfumature gruppo)
         {
            mancano.ForEach(g => gruppo.Voci.Add(new VoceSfumatura(g)));
         }
         else
         {
            Gruppi.Add(new CartellaSfumature(incluso.Nome, mancano));
         }
      }

      if (quante > 0)
      {
         Ricorda();
      }

      return quante;
   }

   /// <summary>Un gruppo si apre o si chiude; con <paramref name="tutti"/> lo fanno anche gli altri</summary>
   public void ApriChiudi(CartellaSfumature gruppo, bool tutti)
   {
      bool apri = !gruppo.Aperta;
      foreach (CartellaSfumature uno in Gruppi.Where(g => tutti || g == gruppo))
      {
         uno.Aperta = apri;
         _ = apri ? _chiusi.Remove(uno.Nome) : _chiusi.Add(uno.Nome);
      }
   }

   private static string Mie => Lingua.Istanza.T("sfumature.mie", "Le mie sfumature");

   private void Riempi()
   {
      Voce = null;
      Gruppi.Clear();
      IEnumerable<GruppoGradienti> gruppi = _impostazioni.Sfumature?.Where(g => g is { Nome: not null, Gradienti: not null }) ?? GradientiInclusi.Tutti;
      foreach (GruppoGradienti gruppo in gruppi)
      {
         Gruppi.Add(new CartellaSfumature(gruppo.Nome, gruppo.Gradienti.Where(g => g is not null)) { Aperta = !_chiusi.Contains(gruppo.Nome) });
      }

      Filtra();
   }

   private void Ricorda()
   {
      _impostazioni.Sfumature = [.. Gruppi.Select(g => new GruppoGradienti(g.Nome, [.. g.Voci.Select(v => v.Gradiente)]))];
      _salva?.Invoke();
      Filtra();
      OnPropertyChanged(nameof(Originale));
   }

   private void Filtra()
   {
      string cercata = Ricerca.Trim();
      foreach (CartellaSfumature gruppo in Gruppi)
      {
         bool tutto = Contiene(gruppo.Titolo, cercata);
         foreach (VoceSfumatura voce in gruppo.Voci)
         {
            voce.Mostrata = tutto || Contiene(voce.Nome, cercata);
         }

         gruppo.Mostrata = tutto || gruppo.Voci.Any(v => v.Mostrata);
      }

      OnPropertyChanged(nameof(SenzaRisultati));
   }

   private static bool Contiene(string testo, string cercata) => testo.Contains(cercata, StringComparison.CurrentCultureIgnoreCase);

   //Un nome che comincia con il segno di quelle incluse sembrerebbe una loro chiave
   private static string Pulito(string nome) => nome.Trim().TrimStart(GradientiInclusi.Segno).Trim();

   private string Libero(string nome, VoceSfumatura? tranne = null) =>
      Libero(nome, Lingua.Istanza.T("sfumature.nuova", "Sfumatura"), Voci.Where(v => v != tranne).Select(v => v.Nome));

   private string GruppoLibero(string nome, CartellaSfumature? tranne = null) =>
      Libero(nome, Lingua.Istanza.T("sfumature.gruppo.nuovo", "Gruppo"), Gruppi.Where(g => g != tranne).Select(g => g.Titolo));

   private static string Libero(string nome, string mancante, IEnumerable<string> usati)
   {
      string pulito = Pulito(nome), scelto = pulito.Length > 0 ? pulito : mancante, libero = scelto;
      HashSet<string> presi = new(usati, StringComparer.CurrentCultureIgnoreCase);
      for (int n = 2; presi.Contains(libero); n++)
      {
         libero = scelto + " " + n;
      }

      return libero;
   }
}
