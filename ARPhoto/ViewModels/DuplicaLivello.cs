using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.ViewModels;

/// <summary>Quello che serve alla finestra Duplica livelli (e Copia livelli nel documento)</summary>
/// <param name="Titolo">Titolo della finestra: il comando da cui si arriva</param>
/// <param name="Origine">Documento dei livelli</param>
/// <param name="Livelli">Livelli da copiare, dal basso</param>
/// <param name="Documenti">I documenti fra cui scegliere la destinazione</param>
/// <param name="Iniziale">Destinazione già scelta (null = documento nuovo)</param>
/// <param name="NomeProposto">Nome della copia secondo la destinazione (null = documento nuovo); con più livelli non si usa, ognuno ha il suo</param>
/// <param name="NomeDocumento">Nome che prende un documento nuovo se non se ne scrive uno</param>
public sealed record RichiestaDuplica(string Titolo, DocumentoViewModel Origine, IReadOnlyList<Livello> Livelli, IReadOnlyList<DocumentoViewModel> Documenti,
   DocumentoViewModel? Iniziale, Func<DocumentoViewModel?, string> NomeProposto, string NomeDocumento);

/// <summary>Le scelte della finestra Duplica livello</summary>
public sealed record SceltaDuplica(string Nome)
{
   /// <summary>Documento che riceve la copia (null = uno nuovo)</summary>
   public DocumentoViewModel? Destinazione { get; init; }

   /// <summary>Nome del documento nuovo (vuoto = il prossimo "Senza titolo")</summary>
   public string? NomeDocumento { get; init; }

   /// <summary>In un documento di altre dimensioni: al centro invece che dallo stesso angolo in alto a sinistra</summary>
   public bool AlCentro { get; init; }

   /// <summary>Dopo la copia mostra il documento di destinazione</summary>
   public bool Passa { get; init; }
}
