using System.Collections.ObjectModel;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using Material.Icons;

namespace ARPhoto.ViewModels;

/// <summary>Una voce di un elenco a gruppi, con il nome come si legge</summary>
public abstract partial class VoceElenco(string nome) : ObservableObject
{
   public string Nome { get; } = nome;

   /// <summary>Quello che si legge fermandosi sulla voce</summary>
   public virtual string Suggerimento => Nome;

   /// <summary>È una di quelle del programma: tolta dall'elenco, si può riprendere</summary>
   public abstract bool Inclusa { get; }

   /// <summary>È quella che si sta usando</summary>
   [ObservableProperty]
   public partial bool Scelta { get; set; }

   /// <summary>Risponde alla ricerca</summary>
   [ObservableProperty]
   public partial bool Mostrata { get; set; } = true;

   /// <summary>La stessa con un altro nome</summary>
   public abstract VoceElenco Con(string nome);
}

/// <summary>Un gruppo dell'elenco, che si apre e si chiude</summary>
/// <param name="nome">Quello scelto dall'utente o la chiave di un gruppo incluso</param>
/// <param name="titolo">Il nome come si legge</param>
public sealed partial class CartellaElenco(string nome, string titolo, IEnumerable<VoceElenco> voci) : ObservableObject
{
   public string Nome { get; } = nome;

   public string Titolo { get; } = titolo;

   public ObservableCollection<VoceElenco> Voci { get; } = [.. voci];

   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(Icona))]
   public partial bool Aperta { get; set; } = true;

   /// <summary>Qualcuna delle sue voci risponde alla ricerca</summary>
   [ObservableProperty]
   public partial bool Mostrata { get; set; } = true;

   public MaterialIconKind Icona => Aperta ? MaterialIconKind.ChevronDown : MaterialIconKind.ChevronRight;
}

/// <summary>
/// Un elenco diviso in gruppi, uno per tutto il programma (le sfumature, i pattern): scegliere una voce, aggiungerne, rinominarle, spostarle, eliminarle, leggerle da un file.
/// Le modifiche restano nelle impostazioni; finché non se ne fanno l'elenco è quello incluso
/// </summary>
/// <param name="testi">Come cominciano le chiavi dei suoi testi</param>
public abstract partial class ElencoGruppiViewModel(string testi, Impostazioni impostazioni, Action? salva) : ObservableObject
{
   //I gruppi chiusi restano chiusi finché l'app è aperta
   private static readonly HashSet<string> _chiusi = [];

   protected Impostazioni Impostazioni { get; } = impostazioni;

   public ObservableCollection<CartellaElenco> Gruppi { get; } = [];

   /// <summary>La voce evidenziata: quella uguale a quello che si sta usando</summary>
   public VoceElenco? Voce
   {
      get;
      protected set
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

   /// <summary>Una parte del nome: si vedono solo le voci che ce l'hanno</summary>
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
      get => VistaSalvata;
      set
      {
         if (value != VistaSalvata)
         {
            VistaSalvata = value;
            salva?.Invoke();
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
   public abstract bool Originale { get; }

   public IEnumerable<VoceElenco> Voci => Gruppi.SelectMany(g => g.Voci);

   public string TestoCerca => Testo("cerca");

   public string TestoMenu => Testo("menu");

   public string TestoNessuna => Testo("nessuna");

   public string TestoNuovoGruppo => Testo("gruppo.nuovo.titolo");

   /// <summary>Una frase per riga: dentro una tendina un suggerimento di più righe perde l'ultima</summary>
   public IReadOnlyList<string> TestoGruppo => Testo("gruppo.descrizione").Split(" · ");

   protected abstract VistaContorni VistaSalvata { get; set; }

   /// <summary>I gruppi scelti dall'utente; null se non ha cambiato niente</summary>
   protected abstract IEnumerable<CartellaElenco>? Salvati { get; }

   protected abstract IEnumerable<CartellaElenco> Inclusi { get; }

   /// <summary>Un testo di questo elenco</summary>
   public string Testo(string chiave) => Lingua.Istanza.T(testi + "." + chiave, chiave);

   public string Testo(string chiave, params object[] valori) => Lingua.Istanza.F(testi + "." + chiave, valori);

   /// <summary>L'utente sceglie una voce: vale anche se è quella di prima</summary>
   public void Scegli(VoceElenco voce)
   {
      Voce = voce;
      Usa(voce);
   }

   public CartellaElenco? GruppoDi(VoceElenco? voce) => voce is null ? null : Gruppi.FirstOrDefault(g => g.Voci.Contains(voce));

   public CartellaElenco NuovoGruppo(string nome)
   {
      CartellaElenco gruppo = Cartella(GruppoLibero(nome), []);
      Gruppi.Add(gruppo);
      Ricorda();
      return gruppo;
   }

   public void Rinomina(VoceElenco voce, string nome)
   {
      string pulito = Pulito(nome);
      if (GruppoDi(voce) is not CartellaElenco gruppo || pulito.Length == 0 || pulito == voce.Nome)
      {
         return;
      }

      VoceElenco nuova = voce.Con(Libero(pulito, voce));
      gruppo.Voci[gruppo.Voci.IndexOf(voce)] = nuova;
      if (Voce == voce)
      {
         Voce = nuova;
      }

      Ricorda();
   }

   public void Rinomina(CartellaElenco gruppo, string nome)
   {
      string pulito = Pulito(nome);
      int posto = Gruppi.IndexOf(gruppo);
      if (posto < 0 || pulito.Length == 0 || pulito == gruppo.Titolo)
      {
         return;
      }

      Gruppi[posto] = new(GruppoLibero(pulito, gruppo), GruppoLibero(pulito, gruppo), gruppo.Voci) { Aperta = gruppo.Aperta };
      Ricorda();
   }

   /// <summary>Toglie una voce. Gli effetti che la usano la tengono</summary>
   public void Elimina(VoceElenco voce)
   {
      _ = GruppoDi(voce)?.Voci.Remove(voce);
      if (Voce == voce)
      {
         Voce = null;
      }

      Ricorda();
   }

   public void Elimina(CartellaElenco gruppo)
   {
      if (Voce is not null && gruppo.Voci.Contains(Voce))
      {
         Voce = null;
      }

      _ = Gruppi.Remove(gruppo);
      Ricorda();
   }

   public void Sposta(VoceElenco voce, CartellaElenco gruppo)
   {
      if (GruppoDi(voce) is CartellaElenco prima && prima != gruppo)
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
      Registra(null);
      salva?.Invoke();
      Riempi();
      OnPropertyChanged(nameof(Originale));
   }

   /// <summary>Rimette le voci incluse che mancano, ognuna nel suo gruppo; restituisce quante erano</summary>
   public int AggiungiIncluse()
   {
      int quante = 0;
      HashSet<string> presenti = [.. Voci.Where(v => v.Inclusa).Select(v => v.Nome)];
      foreach (CartellaElenco incluso in Inclusi)
      {
         List<VoceElenco> mancano = [.. incluso.Voci.Where(v => !presenti.Contains(v.Nome))];
         if (mancano.Count == 0)
         {
            continue;
         }

         quante += mancano.Count;
         if (Gruppi.FirstOrDefault(g => g.Nome == incluso.Nome) is CartellaElenco gruppo)
         {
            mancano.ForEach(gruppo.Voci.Add);
         }
         else
         {
            Gruppi.Add(Cartella(incluso.Nome, mancano));
         }
      }

      if (quante > 0)
      {
         Ricorda();
      }

      return quante;
   }

   /// <summary>Un gruppo si apre o si chiude; con <paramref name="tutti"/> lo fanno anche gli altri</summary>
   public void ApriChiudi(CartellaElenco gruppo, bool tutti)
   {
      bool apri = !gruppo.Aperta;
      foreach (CartellaElenco uno in Gruppi.Where(g => tutti || g == gruppo))
      {
         uno.Aperta = apri;
         _ = apri ? _chiusi.Remove(testi + uno.Nome) : _chiusi.Add(testi + uno.Nome);
      }
   }

   /// <summary>La voce scelta va all'effetto</summary>
   protected abstract void Usa(VoceElenco voce);

   /// <summary>Mette i gruppi nelle impostazioni; null = quelli inclusi</summary>
   protected abstract void Registra(IReadOnlyList<CartellaElenco>? gruppi);

   /// <summary>Il nome di un gruppo come si legge</summary>
   protected abstract string Titolo(string gruppo);

   protected CartellaElenco Cartella(string nome, IEnumerable<VoceElenco> voci) => new(nome, Titolo(nome), voci);

   /// <summary>Una voce in fondo a un gruppo, con il nome scelto o uno libero che gli somiglia. Senza un gruppo va in quello delle proprie</summary>
   protected VoceElenco Aggiungi(VoceElenco voce, string nome, CartellaElenco? gruppo)
   {
      gruppo ??= Gruppi.FirstOrDefault(g => g.Titolo == Testo("mie")) ?? NuovoGruppo(Testo("mie"));
      gruppo.Aperta = true;
      voce = voce.Con(Libero(nome));
      gruppo.Voci.Add(voce);
      Ricorda();
      return voce;
   }

   /// <summary>Quelle lette da un file, in un gruppo nuovo in fondo</summary>
   protected void AggiungiGruppo(IEnumerable<VoceElenco> lette, string nome)
   {
      Gruppi.Add(Cartella(GruppoLibero(nome), lette));
      Ricorda();
   }

   protected void Riempi()
   {
      Voce = null;
      Gruppi.Clear();
      foreach (CartellaElenco gruppo in Salvati ?? Inclusi)
      {
         gruppo.Aperta = !_chiusi.Contains(testi + gruppo.Nome);
         Gruppi.Add(gruppo);
      }

      Filtra();
   }

   private void Ricorda()
   {
      Registra(Gruppi);
      salva?.Invoke();
      Filtra();
      OnPropertyChanged(nameof(Originale));
   }

   private void Filtra()
   {
      string cercata = Ricerca.Trim();
      foreach (CartellaElenco gruppo in Gruppi)
      {
         bool tutto = Contiene(gruppo.Titolo, cercata);
         foreach (VoceElenco voce in gruppo.Voci)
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

   private string Libero(string nome, VoceElenco? tranne = null) => Libero(nome, Testo("nuova"), Voci.Where(v => v != tranne).Select(v => v.Nome));

   private string GruppoLibero(string nome, CartellaElenco? tranne = null) => Libero(nome, Testo("gruppo.nuovo"), Gruppi.Where(g => g != tranne).Select(g => g.Titolo));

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
