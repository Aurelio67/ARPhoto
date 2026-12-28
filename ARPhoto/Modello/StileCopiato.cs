using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>Lo stile di un livello messo da parte con Copia stile livello: le opzioni di fusione e gli effetti, senza nome, maschera, blocchi e ritaglio. Vale per ogni documento</summary>
public sealed record StileCopiato(MetodoFusione Metodo, double Opacita, double Riempimento, FusioneAvanzata Avanzata, EffettiLivello Effetti, bool DaGruppo)
{
   public static StileCopiato Di(Livello livello) => new(livello.Metodo, livello.Opacita, livello.Riempimento, livello.Avanzata, livello.Effetti, livello.Gruppo);

   /// <summary>
   /// Il livello con questo stile. Le opzioni di fusione si sostituiscono tutte, gli effetti si uniscono ai suoi (<see cref="Unisci"/>).
   /// Un gruppo che attraversa e un livello in Normale si corrispondono: solo un gruppo già in Normale lo resta anche con lo stile di un livello
   /// </summary>
   public Livello Su(Livello livello) => livello with
   {
      Metodo = Metodo == MetodoFusione.Attraversa || (Metodo == MetodoFusione.Normale && !DaGruppo && livello.Metodo != MetodoFusione.Normale) ? MetodoIniziale(livello) : Metodo,
      Opacita = Opacita, Riempimento = Riempimento, Avanzata = Avanzata, Effetti = Unisci(livello.Effetti, Effetti)
   };

   /// <summary>
   /// Gli effetti copiati sopra quelli che un livello ha già. Di ogni tipo, la prima copia accesa prende il posto della prima, la seconda della seconda e così via; una spenta non sostituisce niente.
   /// Un livello senza effetti li prende tutti, con i loro occhi
   /// </summary>
   public static EffettiLivello Unisci(EffettiLivello suoi, EffettiLivello copiati)
   {
      if (suoi.Vuoto || copiati.Vuoto)
      {
         return suoi.Vuoto ? copiati : suoi;
      }

      List<EffettoLivello> nuovi = [];
      foreach (TipoEffetto tipo in Enum.GetValues<TipoEffetto>())
      {
         EffettoLivello[] prima = [.. suoi.Elenco.Where(e => e.Tipo == tipo)];
         EffettoLivello[] copie = [.. copiati.Elenco.Where(e => e.Tipo == tipo)];
         for (int i = 0; i < Math.Max(prima.Length, copie.Length); i++)
         {
            if ((copie.ElementAtOrDefault(i) is { Acceso: true } copia ? copia : prima.ElementAtOrDefault(i)) is EffettoLivello scelto)
            {
               nuovi.Add(scelto);
            }
         }
      }

      return suoi with { Elenco = nuovi };
   }

   internal static MetodoFusione MetodoIniziale(Livello livello) => livello.Gruppo ? MetodoFusione.Attraversa : MetodoFusione.Normale;
}
