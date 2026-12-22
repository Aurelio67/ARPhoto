namespace ARPhoto.Modello;

/// <summary>
/// Quali livelli sono selezionati: le operazioni valgono su tutti. Sceglierli non cambia l'immagine e non va nella cronologia:
/// questi metodi danno solo i posti nella pila, da passare a <see cref="Documento.SelezionaLivelli"/>.
/// Con <c>mostrati</c> (dal basso, da <see cref="FiltroLivelli.Mostrati"/>) lavorano solo sui livelli che il pannello mostra; senza, su tutti
/// </summary>
public static class SelezioneLivelli
{
   /// <summary>Ctrl+clic: il livello entra nella selezione o, se c'era, ne esce (anche se era l'unico)</summary>
   public static IReadOnlyList<int> Alterna(StatoDocumento stato, int indice) =>
      stato.Selezionati.Contains(indice) ? [.. stato.Selezionati.Where(i => i != indice)] : [.. stato.Selezionati, indice];

   /// <summary>Shift+clic: tutti i livelli fra due, compresi. Con <paramref name="aggiungi"/> (Ctrl+Shift) restano anche quelli già selezionati</summary>
   public static IReadOnlyList<int> Intervallo(StatoDocumento stato, int da, int a, bool aggiungi, IReadOnlyList<int>? mostrati = null)
   {
      IEnumerable<int> fra = Enumerable.Range(Math.Min(da, a), Math.Abs(da - a) + 1).Where(i => mostrati?.Contains(i) != false);
      return [.. aggiungi ? stato.Selezionati.Union(fra) : fra];
   }

   /// <summary>Tutti i livelli tranne lo Sfondo; se c'è solo lo Sfondo la selezione non cambia</summary>
   public static IReadOnlyList<int> Tutti(StatoDocumento stato, IReadOnlyList<int>? mostrati = null)
   {
      int[] tutti = [.. (mostrati ?? TuttiIPosti(stato)).Where(i => !stato.Livelli[i].Sfondo)];
      return tutti.Length > 0 ? tutti : stato.Selezionati;
   }

   /// <summary>
   /// Il livello subito sopra il più alto dei selezionati, o subito sotto il più basso. Dalla cima si ricomincia dal fondo e viceversa;
   /// senza selezione, il primo in fondo o in cima
   /// </summary>
   public static int Vicino(StatoDocumento stato, bool sopra, IReadOnlyList<int>? mostrati = null)
   {
      IReadOnlyList<int> posti = mostrati ?? TuttiIPosti(stato);
      if (posti.Count == 0)
      {
         return -1;
      }

      //Se oltre non c'è niente, o senza selezione, si riparte dall'altro capo
      IEnumerable<int> oltre = stato.Selezionati.Count == 0 ? []
         : sopra ? posti.Where(i => i > stato.Selezionati[^1]) : posti.Reverse().Where(i => i < stato.Selezionati[0]);
      return oltre.FirstOrDefault(sopra ? posti[0] : posti[^1]);
   }

   /// <summary>Aggiunge alla selezione il livello sopra o sotto</summary>
   public static IReadOnlyList<int> Estendi(StatoDocumento stato, bool sopra, IReadOnlyList<int>? mostrati = null) =>
      [.. stato.Selezionati.Append(Vicino(stato, sopra, mostrati)).Distinct()];

   private static int[] TuttiIPosti(StatoDocumento stato) => [.. Enumerable.Range(0, stato.Livelli.Count)];
}
