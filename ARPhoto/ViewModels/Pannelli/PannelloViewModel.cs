using ARPhoto.Catalogo;
using ARPhoto.Localizzazione;
using Dock.Model.Mvvm.Controls;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// Pannello agganciabile (Tool del Dock). Finché non viene realizzato mostra un segnaposto con cosa conterrà.
/// Titolo, descrizione e contenuti si traducono con le chiavi
/// pannello.ID, pannello.ID.descrizione, pannello.ID.cN (N = 1, 2...).
/// </summary>
public partial class PannelloViewModel : Tool
{
   /// <summary>Esegue una funzione del catalogo per ID (lo imposta la finestra principale)</summary>
   public Action<string>? Comando { get; set; }

   public required MaterialIconKind Icona { get; init; }

   public required string TitoloBase { get; init; }

   public string DescrizioneBase { get; init; } = string.Empty;

   public IReadOnlyList<string> ContenutiBase { get; init; } = [];

   /// <summary>Fase della roadmap in cui il pannello diventa vero</summary>
   public int Fase { get; init; }

   public string Descrizione => Lingua.Istanza.T($"pannello.{Id}.descrizione", DescrizioneBase);

   public IReadOnlyList<string> Contenuti => [.. ContenutiBase.Select((c, i) => Lingua.Istanza.T($"pannello.{Id}.c{i + 1}", c))];

   public string TestoFase => CatalogoFunzioni.Fase(Fase).TitoloCompleto;

   public string TestoDaFare => Lingua.Istanza.T("pannello.daRealizzare");

   /// <summary>Voce di un menu del pannello per una funzione del catalogo; se non è ancora realizzata resta spenta e dice in che fase arriva</summary>
   protected VoceMenu Voce(string id, bool attiva = true, string? titolo = null)
   {
      Funzione? funzione = CatalogoFunzioni.Trova(id);
      bool pronta = funzione is { Stato: StatoFunzione.Completata };
      return new VoceMenu
      {
         Titolo = titolo ?? funzione?.Titolo ?? id,
         Funzione = funzione,
         Icona = funzione?.Icona,
         Comando = new RelayCommand(() => Comando?.Invoke(id)),
         Attiva = attiva && pronta,
         Suggerimento = pronta || funzione is null ? null : Lingua.Istanza.F("menu.suggerimentoFase", funzione.FaseRoadmap.TitoloCompleto)
      };
   }

   /// <summary>Lingua cambiata: titolo della scheda e testi del segnaposto</summary>
   public virtual void AggiornaTesti()
   {
      Title = Lingua.Istanza.T($"pannello.{Id}", TitoloBase);
      OnPropertyChanged(nameof(Descrizione));
      OnPropertyChanged(nameof(Contenuti));
      OnPropertyChanged(nameof(TestoFase));
      OnPropertyChanged(nameof(TestoDaFare));
   }
}
