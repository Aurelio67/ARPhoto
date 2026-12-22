namespace ARPhoto.ViewModels;

/// <summary>Risposta a una domanda che si può spegnere: confermata, e da non fare più</summary>
public sealed record RispostaConferma(bool Conferma, bool NonChiederePiu);
