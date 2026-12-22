namespace ARPhoto.Modello;

/// <summary>Mostrare e nascondere i livelli: i pixel restano gli stessi, cambia solo se entrano nell'immagine</summary>
public static class VisibilitaLivelli
{
   /// <summary>I livelli indicati diventano visibili o nascosti; se lo erano già lo stato resta lo stesso (nessuna operazione)</summary>
   public static StatoDocumento Imposta(StatoDocumento stato, IReadOnlyCollection<int> indici, bool visibile) =>
      Con(stato, [.. stato.Livelli.Select((l, i) => indici.Contains(i) ? visibile : l.Visibile)]);

   /// <summary>Sono visibili solo i livelli indicati (con il fondo del loro ritaglio: senza, non si vedrebbero)</summary>
   public static bool Solo(StatoDocumento stato, IReadOnlyCollection<int> indici)
   {
      HashSet<int> visti = ConFondi(stato, indici);
      return visti.Count > 0 && stato.Livelli.Select((l, i) => l.Visibile == visti.Contains(i)).All(uguale => uguale);
   }

   private static HashSet<int> ConFondi(StatoDocumento stato, IReadOnlyCollection<int> indici) => [.. indici, .. indici.Select(i => Fondo(stato, i))];

   /// <summary>Il livello che ritaglia quello indicato; lui stesso se non è ritagliato</summary>
   public static int Fondo(StatoDocumento stato, int indice)
   {
      while (indice > 0 && stato.Livelli[indice].Ritaglio)
      {
         indice--;
      }

      return indice;
   }

   /// <summary>
   /// Mostra solo i livelli indicati; se sono già i soli visibili tornano gli altri: com'erano (<paramref name="prima"/>)
   /// o, se non si sa o la pila è cambiata, tutti
   /// </summary>
   public static StatoDocumento SoloQuesti(StatoDocumento stato, IReadOnlyCollection<int> indici, IReadOnlyList<bool>? prima)
   {
      if (indici.Count == 0)
      {
         return stato;
      }

      if (!Solo(stato, indici))
      {
         HashSet<int> visti = ConFondi(stato, indici);
         return Con(stato, [.. stato.Livelli.Select((_, i) => visti.Contains(i))]);
      }

      return Con(stato, prima?.Count == stato.Livelli.Count
         ? [.. prima.Select((v, i) => v || indici.Contains(i))]
         : [.. stato.Livelli.Select(_ => true)]);
   }

   private static StatoDocumento Con(StatoDocumento stato, bool[] visibili) =>
      stato.Livelli.Select((l, i) => l.Visibile == visibili[i]).All(uguale => uguale)
         ? stato
         : stato.ConLivelli([.. stato.Livelli.Select((l, i) => l.Visibile == visibili[i] ? l : l with { Visibile = visibili[i] })]);
}
