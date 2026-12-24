namespace ARPhoto.Modello;

/// <summary>Mostrare e nascondere i livelli: i pixel restano gli stessi, cambia solo se entrano nell'immagine</summary>
public static class VisibilitaLivelli
{
   /// <summary>I livelli indicati diventano visibili o nascosti; se lo erano già lo stato resta lo stesso (nessuna operazione)</summary>
   public static StatoDocumento Imposta(StatoDocumento stato, IReadOnlyCollection<int> indici, bool visibile) =>
      Con(stato, [.. stato.Livelli.Select((l, i) => indici.Contains(i) ? visibile : l.Visibile)]);

   /// <summary>Sono visibili solo i livelli indicati, con il fondo del loro ritaglio e i gruppi che li contengono: senza, non si vedrebbero</summary>
   public static bool Solo(StatoDocumento stato, IReadOnlyCollection<int> indici) => indici.Count > 0 && Con(stato, SoloLoro(stato, indici)) == stato;

   //Quello che un gruppo indicato contiene resta com'è: si vede solo ciò che nel gruppo si vedeva già
   private static bool[] SoloLoro(StatoDocumento stato, IReadOnlyCollection<int> indici)
   {
      int[] suoi = [.. indici.SelectMany(i => GruppiLivelli.Contenitori(stato, i).Append(i))];
      HashSet<int> visti = [.. suoi, .. suoi.Select(i => Fondo(stato, i))], contenuti = [.. visti.Where(i => !suoi.Contains(i) || indici.Contains(i)).SelectMany(i => GruppiLivelli.Contenuto(stato, i))];
      return [.. stato.Livelli.Select((l, i) => visti.Contains(i) || (contenuti.Contains(i) && l.Visibile))];
   }

   /// <summary>Il livello, o il gruppo, che ritaglia quello indicato; lui stesso se non è ritagliato</summary>
   public static int Fondo(StatoDocumento stato, int indice)
   {
      int profondita = stato.Livelli[indice].Profondita;
      while (indice > 0 && stato.Livelli[indice].Ritaglio)
      {
         //Il contenuto di un gruppo si salta: conta il gruppo
         do
         {
            indice--;
         }
         while (indice > 0 && stato.Livelli[indice].Profondita > profondita);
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
         return Con(stato, SoloLoro(stato, indici));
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
