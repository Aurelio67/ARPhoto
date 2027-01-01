using ARPhoto.Enums;
using ARPhoto.Modello.Ocio;
using ARPhoto.Servizi;

namespace ARPhoto.Modello;

/// <summary>
/// Una trasformazione OpenColorIO salvata con un nome, nelle impostazioni o in un file. Della configurazione c'è solo il riferimento: il nome se è inclusa, altrimenti dove sta il suo file
/// </summary>
/// <param name="Cdl">Pendenza, somma e potenza dei tre canali, e la saturazione: dieci numeri</param>
public sealed record PredefinitoOcio(string Nome, string Configurazione, TipoTrasformazione Tipo, string? Ingresso, string? Uscita, string? SpazioSchermo, string? Schermo, string? Visione, bool SchermoContrario,
   string? SpazioCdl, double[]? Cdl, string? Nominata, bool NominataContraria, bool Dithering)
{
   private const int Numeri = 10;

   //Non un altro costruttore: con due il file delle impostazioni non si rileggerebbe
   public static PredefinitoOcio Di(string nome, TrasformazioneOcio t)
   {
      (Colore p, Colore s, Colore e) = (t.Cdl.Pendenza, t.Cdl.Somma, t.Cdl.Potenza);
      return new(nome, FileConfigurazioni.Riferimento(t.Configurazione), t.Tipo, t.Ingresso, t.Uscita, t.SpazioSchermo, t.Schermo, t.Visione, t.SchermoContrario, t.SpazioCdl,
         [p.R, p.G, p.B, s.R, s.G, s.B, e.R, e.G, e.B, t.Cdl.Saturazione], t.Nominata, t.NominataContraria, t.Dithering);
   }

   /// <summary>null se la configurazione non c'è più</summary>
   public TrasformazioneOcio? Valori() => FileConfigurazioni.Trova(Configurazione) is ConfigurazioneColore c ? Valori(c) : null;

   public TrasformazioneOcio Valori(ConfigurazioneColore configurazione)
   {
      TrasformazioneOcio partenza = TrasformazioneOcio.Nuova(configurazione);
      return partenza with
      {
         Tipo = Enum.IsDefined(Tipo) ? Tipo : default, Ingresso = Ingresso ?? string.Empty, Uscita = Uscita ?? string.Empty, SpazioSchermo = Pieno(SpazioSchermo, partenza.SpazioSchermo), Schermo = Schermo ?? string.Empty,
         Visione = Visione ?? string.Empty, SchermoContrario = SchermoContrario, SpazioCdl = Pieno(SpazioCdl, partenza.SpazioCdl), Nominata = Nominata ?? string.Empty, NominataContraria = NominataContraria, Dithering = Dithering,
         Cdl = Cdl is { Length: Numeri } n ? new ValoriCdl(new(n[0], n[1], n[2]), new(n[3], n[4], n[5]), new(n[6], n[7], n[8]), n[9]).NeiLimiti() : ValoriCdl.Neutri
      };

      static string Pieno(string? nome, string altrimenti) => string.IsNullOrEmpty(nome) ? altrimenti : nome;
   }
}
