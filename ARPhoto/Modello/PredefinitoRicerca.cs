namespace ARPhoto.Modello;

/// <summary>Una tabella di Ricerca colore salvata dall'utente con un nome, e come si usa. Nelle impostazioni della tabella c'è solo il riferimento: null se il suo file non c'è più</summary>
public sealed record PredefinitoRicerca(string Nome, TabellaColori? Tabella, bool Dithering, bool DatiBgr, bool TabellaRgb)
{
   //Non un altro costruttore: con due il file delle impostazioni non si rileggerebbe
   public static PredefinitoRicerca Di(string nome, RicercaColore v) => new(nome, v.Tabella, v.Dithering, v.DatiBgr, v.TabellaRgb);

   /// <summary>null se la tabella non c'è più</summary>
   public RicercaColore? Valori() => Tabella is null ? null : new(Tabella, Dithering, DatiBgr, TabellaRgb);
}
