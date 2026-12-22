using ARPhoto.Catalogo;
using ARPhoto.Localizzazione;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Una fase con le sue funzioni, per il pannello Roadmap</summary>
public sealed class FaseConFunzioni(FaseRoadmap fase, IReadOnlyList<Funzione> funzioni)
{
   public FaseRoadmap Fase { get; } = fase;

   public IReadOnlyList<Funzione> Funzioni { get; } = funzioni;

   public int Completate => Funzioni.Count(f => f.Stato == StatoFunzione.Completata);

   public string Conteggio => $"{Completate} / {Funzioni.Count}";

   public double Avanzamento => Funzioni.Count == 0 ? 0 : 100.0 * Completate / Funzioni.Count;
}

/// <summary>
/// Pannello Roadmap: tutte le funzioni del catalogo raggruppate per fase, con il loro stato. Si filtra per testo.
/// </summary>
public sealed partial class RoadmapViewModel : PannelloViewModel
{
   public RoadmapViewModel()
   {
      Aggiorna();
   }

   [ObservableProperty]
   public partial string Filtro { get; set; } = string.Empty;

   [ObservableProperty]
   public partial IReadOnlyList<FaseConFunzioni> Fasi { get; set; } = [];

   [ObservableProperty]
   public partial string Riepilogo { get; set; } = string.Empty;

   partial void OnFiltroChanged(string value) => Aggiorna();

   public override void AggiornaTesti()
   {
      base.AggiornaTesti();
      Aggiorna();
   }

   private void Aggiorna()
   {
      string filtro = Filtro.Trim();
      IEnumerable<Funzione> funzioni = CatalogoFunzioni.Tutte;
      if (filtro.Length > 0)
      {
         funzioni = funzioni.Where(f => f.Titolo.Contains(filtro, StringComparison.CurrentCultureIgnoreCase)
                                        || f.Percorso.Contains(filtro, StringComparison.CurrentCultureIgnoreCase)
                                        || f.Id.Contains(filtro, StringComparison.OrdinalIgnoreCase));
      }

      List<Funzione> elenco = [.. funzioni];
      Fasi = [.. CatalogoFunzioni.Fasi
         .Select(fase => new FaseConFunzioni(fase, [.. elenco.Where(f => f.Fase == fase.Numero)]))
         .Where(f => f.Funzioni.Count > 0)];

      int totale = CatalogoFunzioni.Tutte.Count;
      int completate = CatalogoFunzioni.Tutte.Count(f => f.Stato == StatoFunzione.Completata);
      Riepilogo = Lingua.Istanza.F("roadmap.riepilogo", totale, completate, CatalogoFunzioni.Fasi.Count);
   }
}
