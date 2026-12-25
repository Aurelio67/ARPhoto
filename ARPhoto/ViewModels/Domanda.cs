using ARPhoto.Enums;

namespace ARPhoto.ViewModels;

/// <summary>Una domanda prima di un'operazione: una o due risposte, e Annulla</summary>
/// <param name="Titolo">Titolo della finestra: il nome dell'operazione</param>
/// <param name="Testo">La domanda</param>
/// <param name="Prima">La risposta proposta: la dà anche Invio</param>
/// <param name="Seconda">L'altra risposta; null = ce n'è una sola</param>
/// <param name="Spegnibile">C'è la casella "Non chiedere più"</param>
public sealed record Domanda(string Titolo, string Testo, string Prima, string? Seconda = null, bool Spegnibile = false);

/// <summary>La risposta a una <see cref="Domanda"/>, e se non va più fatta</summary>
public sealed record RispostaDomanda(SceltaDomanda Scelta, bool NonChiederePiu);
