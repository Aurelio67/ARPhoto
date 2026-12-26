using System.Collections.ObjectModel;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;

namespace ARPhoto.ViewModels;

/// <summary>Un contorno dell'elenco, con il nome come si legge</summary>
public sealed class VoceContorno(Contorno contorno)
{
   public Contorno Contorno { get; } = contorno;

   public string Nome { get; } = NomeDi(contorno);

   /// <summary>Il nome di un contorno nella lingua del programma; "Personale" se la curva è fatta a mano</summary>
   public static string NomeDi(Contorno contorno) =>
      contorno.Nome.Length == 0 ? Lingua.Istanza.T("contorno.personale", "Personale")
      : ContorniInclusi.Testo(contorno.Nome) is (string chiave, string italiano) ? Lingua.Istanza.T(chiave, italiano)
      : contorno.Nome;
}

/// <summary>
/// L'elenco dei contorni, uno per tutto il programma: sceglierne uno, aggiungerne, rinominarli, eliminarli, leggerli da un file e salvarli.
/// Le modifiche restano nelle impostazioni; finché non se ne fanno l'elenco è quello incluso
/// </summary>
public sealed partial class ElencoContorniViewModel : ObservableObject
{
   private readonly Impostazioni _impostazioni;
   private readonly Action? _salva;
   private bool _aggiorna;

   public ElencoContorniViewModel(Impostazioni impostazioni, Action? salva = null)
   {
      _impostazioni = impostazioni;
      _salva = salva;
      Riempi();
   }

   /// <summary>L'utente ha scelto un contorno dall'elenco</summary>
   public event Action<Contorno>? Scelto;

   public ObservableCollection<VoceContorno> Voci { get; } = [];

   /// <summary>La voce evidenziata: quella con la curva che si sta usando</summary>
   public VoceContorno? Voce
   {
      get;
      set
      {
         if (SetProperty(ref field, value) && value is not null && !_aggiorna)
         {
            Scelto?.Invoke(value.Contorno);
         }
      }
   }

   public VistaContorni Vista
   {
      get => _impostazioni.VistaContorni;
      set
      {
         if (value != _impostazioni.VistaContorni)
         {
            _impostazioni.VistaContorni = value;
            _salva?.Invoke();
            OnPropertyChanged(nameof(Vista));
            OnPropertyChanged(nameof(ConMiniatura));
            OnPropertyChanged(nameof(ConNome));
            OnPropertyChanged(nameof(Lato));
            OnPropertyChanged(nameof(LarghezzaVoce));
         }
      }
   }

   public bool ConMiniatura => Vista != VistaContorni.SoloTesto;

   public bool ConNome => Vista is VistaContorni.SoloTesto or VistaContorni.ElencoPiccolo or VistaContorni.ElencoGrande;

   /// <summary>Il lato delle miniature</summary>
   public double Lato => Vista is VistaContorni.MiniatureGrandi or VistaContorni.ElencoGrande ? 56 : 28;

   /// <summary>Con il nome le voci stanno una per riga, altrimenti affiancate</summary>
   public double LarghezzaVoce => ConNome ? 240 : Lato;

   /// <summary>Quelli inclusi e nient'altro</summary>
   public bool Originale => _impostazioni.Contorni is null;

   /// <summary>Evidenzia la voce con la stessa curva, senza sceglierla</summary>
   public void Evidenzia(Contorno contorno) => SenzaScegliere(() => Voce = Trova(contorno));

   /// <summary>La voce con la stessa curva: prima quella con lo stesso nome, se ce n'è più di una; null se la curva non è nell'elenco</summary>
   public VoceContorno? Trova(Contorno contorno) => Voci.Where(v => v.Contorno.Equals(contorno)).OrderByDescending(v => v.Contorno.Nome == contorno.Nome).FirstOrDefault();

   /// <summary>Il contorno in fondo all'elenco, con il nome scelto o uno libero che gli somiglia</summary>
   public VoceContorno Aggiungi(Contorno contorno, string nome)
   {
      VoceContorno voce = new(contorno.Con(Libero(nome)));
      Voci.Add(voce);
      Ricorda();
      return voce;
   }

   /// <summary>Quelli letti da un file, in fondo all'elenco o, con <paramref name="sostituisci"/>, al posto di tutti</summary>
   public void Aggiungi(IReadOnlyList<Contorno> letti, bool sostituisci) => SenzaScegliere(() =>
   {
      if (sostituisci)
      {
         Voci.Clear();
      }

      foreach (Contorno contorno in letti)
      {
         Voci.Add(new VoceContorno(contorno.Con(Libero(contorno.Nome))));
      }

      Ricorda();
   });

   public void Rinomina(VoceContorno voce, string nome)
   {
      int posto = Voci.IndexOf(voce);
      string pulito = Pulito(nome);
      if (posto < 0 || pulito.Length == 0 || pulito == voce.Nome)
      {
         return;
      }

      bool scelta = Voce == voce;
      VoceContorno nuova = new(voce.Contorno.Con(Libero(pulito, voce)));
      SenzaScegliere(() =>
      {
         Voci[posto] = nuova;
         if (scelta)
         {
            Voce = nuova;
         }
      });
      Ricorda();
   }

   /// <summary>Toglie una voce dall'elenco. Gli effetti che usano la sua curva la tengono</summary>
   public void Elimina(VoceContorno voce)
   {
      SenzaScegliere(() => Voci.Remove(voce));
      Ricorda();
   }

   /// <summary>L'elenco torna quello incluso</summary>
   public void Ripristina()
   {
      _impostazioni.Contorni = null;
      _salva?.Invoke();
      Riempi();
      OnPropertyChanged(nameof(Originale));
   }

   /// <summary>Rimette in fondo quelli inclusi che mancano; restituisce quanti erano</summary>
   public int AggiungiInclusi()
   {
      Contorno[] mancano = [.. ContorniInclusi.Tutti.Where(c => !Voci.Any(v => v.Contorno.Nome == c.Nome))];
      foreach (Contorno contorno in mancano)
      {
         Voci.Add(new VoceContorno(contorno));
      }

      if (mancano.Length > 0)
      {
         Ricorda();
      }

      return mancano.Length;
   }

   private void Riempi() => SenzaScegliere(() =>
   {
      Voci.Clear();
      foreach (Contorno contorno in _impostazioni.Contorni?.Where(c => c is not null) ?? ContorniInclusi.Tutti)
      {
         Voci.Add(new VoceContorno(contorno));
      }
   });

   private void Ricorda()
   {
      _impostazioni.Contorni = [.. Voci.Select(v => v.Contorno)];
      _salva?.Invoke();
      OnPropertyChanged(nameof(Originale));
   }

   private void SenzaScegliere(Action azione)
   {
      _aggiorna = true;
      azione();
      _aggiorna = false;
   }

   //Un nome che comincia con il segno dei contorni inclusi sembrerebbe una loro chiave
   private static string Pulito(string nome) => nome.Trim().TrimStart(ContorniInclusi.Segno).Trim();

   private string Libero(string nome, VoceContorno? tranne = null)
   {
      string scelto = Pulito(nome) is { Length: > 0 } scritto ? scritto : Lingua.Istanza.T("contorno.nuovo", "Contorno");
      string libero = scelto;
      for (int n = 2; Voci.Any(v => v != tranne && v.Nome.Equals(libero, StringComparison.CurrentCultureIgnoreCase)); n++)
      {
         libero = scelto + " " + n;
      }

      return libero;
   }
}
