namespace ARPhoto.Modello;

/// <summary>Un filtro fotografico salvato dall'utente con un nome: colore, densità e se la luminosità resta</summary>
public sealed record PredefinitoFiltro(string Nome, double Chiarezza, double A, double B, int Densita, bool MantieniLuminosita)
{
   //Non un altro costruttore: con due il file delle impostazioni non si rileggerebbe
   public static PredefinitoFiltro Di(string nome, FiltroFotografico v) => new(nome, v.Chiarezza, v.A, v.B, v.Densita, v.MantieniLuminosita);

   /// <summary>I valori dentro i limiti: il file delle impostazioni si può scrivere a mano</summary>
   public FiltroFotografico Valori() => new FiltroFotografico(Chiarezza, A, B, Densita, MantieniLuminosita).NeiLimiti();
}
