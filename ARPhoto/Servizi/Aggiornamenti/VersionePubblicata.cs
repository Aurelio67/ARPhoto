using ARPhoto.Localizzazione;

namespace ARPhoto.Servizi.Aggiornamenti;

/// <summary>L'ultima versione pubblicata, con il file per il sistema in uso</summary>
/// <param name="Versione">Numero a tre cifre</param>
/// <param name="NovitaItaliano">Che cosa cambia, in testo semplice</param>
/// <param name="NovitaInglese">Lo stesso in inglese; vuoto nelle pagine che non ce l'hanno</param>
/// <param name="Pagina">Pagina della versione, per scaricarla a mano</param>
/// <param name="Indirizzo">File per questo sistema; null se non è stato pubblicato</param>
/// <param name="Dimensione">Byte da scaricare</param>
/// <param name="Impronta">SHA-256 del file, in esadecimale; null se manca: allora non si installa da sola</param>
public sealed record VersionePubblicata(Version Versione, string NovitaItaliano, string NovitaInglese, Uri Pagina, Uri? Indirizzo, long Dimensione, string? Impronta)
{
   /// <summary>Le novità per chi usa ARPhoto in questa lingua: l'inglese vale per tutte tranne l'italiano, e se una manca c'è l'altra</summary>
   public string Novita(string lingua) => (lingua == Lingua.Italiano && NovitaItaliano.Length > 0) || NovitaInglese.Length == 0 ? NovitaItaliano : NovitaInglese;
}
