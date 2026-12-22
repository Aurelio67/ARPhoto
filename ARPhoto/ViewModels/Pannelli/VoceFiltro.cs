using Avalonia;
using Avalonia.Media;
using ARPhoto.Catalogo;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// Una scelta del filtro dei livelli: una voce di un elenco o un pulsante. Quelle che servono a una funzione non ancora realizzata
/// si vedono spente, dicono in che fase arrivano e si accendono da sole con lei
/// </summary>
public sealed partial class VoceFiltro(object valore, string testo, string? idFunzione = null) : ObservableObject
{
   /// <summary>Il criterio, il metodo, l'attributo, il colore o il tipo</summary>
   public object Valore { get; } = valore;

   public string Testo { get; } = testo;

   /// <summary>Cosa fa, se il nome non basta</summary>
   public string? Spiegazione { get; init; }

   public MaterialIconKind Icona { get; init; }

   public bool ConIcona { get; init; }

   /// <summary>Il campione di un colore</summary>
   public IBrush? Tinta { get; init; }

   public bool ConTinta => Tinta is not null;

   /// <summary>Una riga la separa dalle voci sopra</summary>
   public bool InizioGruppo { get; init; }

   public Thickness Bordo => new(0, InizioGruppo ? 1 : 0, 0, 0);

   public bool Disponibile { get; } = idFunzione is null || CatalogoFunzioni.Trova(idFunzione)?.Stato == StatoFunzione.Completata;

   public string? Suggerimento => OpzioneElenco.NonRealizzata(idFunzione) is not string avviso ? Spiegazione
      : Spiegazione is null ? avviso : Spiegazione + Environment.NewLine + avviso;

   /// <summary>Il pulsante è acceso</summary>
   [ObservableProperty]
   public partial bool Scelta { get; set; }

   public IRelayCommand? Comando { get; init; }

   public override string ToString() => Testo;
}
