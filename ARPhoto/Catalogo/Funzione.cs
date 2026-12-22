using ARPhoto.Localizzazione;

namespace ARPhoto.Catalogo;

/// <summary>A che punto è una funzione</summary>
public enum StatoFunzione
{
   /// <summary>Ancora da studiare</summary>
   DaAnalizzare,

   /// <summary>Analizzata e in fase di realizzazione (o presente solo come telaio)</summary>
   InSviluppo,

   Completata
}

/// <summary>
/// Una funzione dell'applicazione: voce di menu, strumento o pannello.
/// L'Id è il nome del comando (es. "file.new"): lo stesso comando servirà a menu, scorciatoie,
/// azioni registrate, script ed estensioni personali. È anche la chiave della traduzione del titolo.
/// </summary>
public sealed class Funzione : ObservableObject
{
   public required string Id { get; init; }

   /// <summary>Titolo italiano scritto nel catalogo: vale quando la lingua scelta non ha la traduzione</summary>
   public required string TitoloBase { get; init; }

   /// <summary>Titolo nella lingua in uso</summary>
   public string Titolo => Lingua.Istanza.T(Id, TitoloBase);

   /// <summary>Dove si trova (es. "File › Esporta") nella lingua in uso</summary>
   public string Percorso => string.Join(" › ", Gruppi.Select(g => g.Titolo));

   /// <summary>Menu e sottomenu che la contengono, dal più esterno</summary>
   internal IReadOnlyList<GruppoCatalogo> Gruppi { get; set; } = [];

   public MaterialIconKind? Icona { get; init; }

   /// <summary>Scorciatoia nel formato di Avalonia (es. "Ctrl+Shift+S")</summary>
   public string? Scorciatoia { get; init; }

   /// <summary>Fase della roadmap in cui verrà realizzata</summary>
   public int Fase { get; init; }

   public StatoFunzione Stato
   {
      get;
      set
      {
         if (SetProperty(ref field, value))
         {
            OnPropertyChanged(nameof(TestoStato));
         }
      }
   }

   public FaseRoadmap FaseRoadmap => CatalogoFunzioni.Fase(Fase);

   public string TestoStato => Lingua.Istanza.T("stato." + Stato);

   /// <summary>Lingua cambiata: i testi calcolati vanno riletti</summary>
   internal void AggiornaTesti()
   {
      OnPropertyChanged(nameof(Titolo));
      OnPropertyChanged(nameof(Percorso));
      OnPropertyChanged(nameof(TestoStato));
   }
}

/// <summary>Una fase della roadmap: titolo e descrizione tradotti con le chiavi fase.N.titolo e fase.N.descrizione</summary>
public sealed class FaseRoadmap(int numero, string titoloBase, string descrizioneBase)
{
   public int Numero { get; } = numero;

   public string TitoloBase { get; } = titoloBase;

   public string DescrizioneBase { get; } = descrizioneBase;

   public string Titolo => Lingua.Istanza.T($"fase.{Numero}.titolo", TitoloBase);

   public string Descrizione => Lingua.Istanza.T($"fase.{Numero}.descrizione", DescrizioneBase);

   public string TitoloCompleto => Lingua.Istanza.F("fase.numero", Numero) + " · " + Titolo;
}

/// <summary>Elemento di un menu del catalogo: funzione, separatore o sottomenu</summary>
public abstract class VoceCatalogo;

public sealed class VoceFunzione(Funzione funzione) : VoceCatalogo
{
   public Funzione Funzione { get; } = funzione;
}

public sealed class SeparatoreCatalogo : VoceCatalogo
{
   public static SeparatoreCatalogo Istanza { get; } = new();
}

/// <summary>Menu o sottomenu: l'Id (es. "menu.file.esporta") è calcolato dal catalogo ed è la chiave della traduzione</summary>
public sealed class GruppoCatalogo(string titoloBase, MaterialIconKind? icona, IReadOnlyList<VoceCatalogo> voci) : VoceCatalogo
{
   public string Id { get; internal set; } = string.Empty;

   public string TitoloBase { get; } = titoloBase;

   public string Titolo => Lingua.Istanza.T(Id, TitoloBase);

   public MaterialIconKind? Icona { get; } = icona;

   public IReadOnlyList<VoceCatalogo> Voci { get; } = voci;

   /// <summary>Prima funzione del gruppo (per gli strumenti: quella in vista all'avvio)</summary>
   public IEnumerable<Funzione> Funzioni => Voci.OfType<VoceFunzione>().Select(v => v.Funzione);
}
