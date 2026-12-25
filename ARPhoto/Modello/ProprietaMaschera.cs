using System.Globalization;

namespace ARPhoto.Modello;

/// <summary>
/// Pannello Proprietà: densità, sfumatura e inversione delle maschere dei livelli selezionati. Densità e sfumatura non toccano i grigi della maschera, solo come si vede.
/// Chi è bloccato del tutto non cambia
/// </summary>
public static class ProprietaMaschera
{
   /// <summary>La sfumatura più grande, in pixel</summary>
   public const double SfumaturaMassima = 1000;

   /// <summary>Posti dei livelli selezionati con una maschera che può cambiare</summary>
   public static IReadOnlyList<int> Modificabili(StatoDocumento stato) => MascheraLivelli.Eliminabili(stato);

   /// <summary>Le maschere di cui si mostrano i valori: quelle che possono cambiare o, se sono tutte bloccate, loro</summary>
   public static IReadOnlyList<int> Mostrate(StatoDocumento stato) => Modificabili(stato) is { Count: > 0 } libere ? libere : MascheraLivelli.ConMaschera(stato);

   /// <summary>Dà la densità, da 0 a 100 (fuori si usa il limite)</summary>
   public static StatoDocumento Densita(StatoDocumento stato, int densita)
   {
      int valore = Math.Clamp(densita, 0, 100);
      return Cambia(stato, m => m.Densita != valore, m => m with { Densita = valore });
   }

   /// <summary>Dà la sfumatura in pixel, da 0 a <see cref="SfumaturaMassima"/>, con un decimale; OutOfMemoryException se non c'è memoria</summary>
   public static StatoDocumento Sfumatura(StatoDocumento stato, double sfumatura)
   {
      double valore = Arrotonda(sfumatura);
      return Cambia(stato, m => m.Sfumatura != valore, m => m.ConSfumatura(valore));
   }

   /// <summary>I grigi si rovesciano: si vede quello che era nascosto. Densità e sfumatura restano</summary>
   public static StatoDocumento Inverti(StatoDocumento stato) => Cambia(stato, _ => true, MascheraLivelli.Rovesciata);

   /// <summary>Densità piena e nessuna sfumatura: la maschera com'è</summary>
   public static StatoDocumento Ripristina(StatoDocumento stato) => Cambia(stato, Regolata, m => (m with { Densita = 100 }).ConSfumatura(0));

   /// <summary>La maschera ha una densità o una sfumatura sue</summary>
   public static bool Regolata(MascheraLivello maschera) => maschera is { Densita: < 100 } or { Sfumatura: > 0 };

   public static double Arrotonda(double sfumatura) => Math.Round(Math.Clamp(sfumatura, 0, SfumaturaMassima), 1, MidpointRounding.AwayFromZero);

   /// <summary>Legge un numero scritto a mano, con o senza la sua unità: "50%", "7,3 px"; null se non è un numero</summary>
   public static double? Leggi(string? testo)
   {
      string pulito = (testo ?? string.Empty).Trim().ToLowerInvariant().Replace("px", string.Empty).TrimEnd('%').Trim().Replace(',', '.');
      return double.TryParse(pulito, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double valore)
         ? Math.Clamp(valore, -100_000, 100_000) : null;
   }

   private static StatoDocumento Cambia(StatoDocumento stato, Func<MascheraLivello, bool> diversa, Func<MascheraLivello, MascheraLivello> come) =>
      MascheraLivelli.Cambia(stato, [.. Modificabili(stato).Where(i => diversa(stato.Livelli[i].Maschera!))], l => l with { Maschera = come(l.Maschera!) });
}
