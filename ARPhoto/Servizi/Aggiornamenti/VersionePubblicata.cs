namespace ARPhoto.Servizi.Aggiornamenti;

/// <summary>L'ultima versione pubblicata, con il file per il sistema in uso</summary>
/// <param name="Versione">Numero a tre cifre</param>
/// <param name="Novita">Che cosa cambia, in testo semplice</param>
/// <param name="Pagina">Pagina della versione, per scaricarla a mano</param>
/// <param name="Indirizzo">File per questo sistema; null se non è stato pubblicato</param>
/// <param name="Dimensione">Byte da scaricare</param>
/// <param name="Impronta">SHA-256 del file, in esadecimale; null se manca: allora non si installa da sola</param>
public sealed record VersionePubblicata(Version Versione, string Novita, Uri Pagina, Uri? Indirizzo, long Dimensione, string? Impronta);
