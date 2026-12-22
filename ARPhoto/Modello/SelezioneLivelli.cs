namespace ARPhoto.Modello;

/// <summary>
/// Quali livelli sono selezionati: le operazioni valgono su tutti. Sceglierli non cambia l'immagine e non va nella cronologia:
/// questi metodi danno solo i posti nella pila, da passare a <see cref="Documento.SelezionaLivelli"/>
/// </summary>
public static class SelezioneLivelli
{
   /// <summary>Ctrl+clic: il livello entra nella selezione o, se c'era, ne esce (anche se era l'unico)</summary>
   public static IReadOnlyList<int> Alterna(StatoDocumento stato, int indice) =>
      stato.Selezionati.Contains(indice) ? [.. stato.Selezionati.Where(i => i != indice)] : [.. stato.Selezionati, indice];

   /// <summary>Shift+clic: tutti i livelli fra due, compresi. Con <paramref name="aggiungi"/> (Ctrl+Shift) restano anche quelli già selezionati</summary>
   public static IReadOnlyList<int> Intervallo(StatoDocumento stato, int da, int a, bool aggiungi)
   {
      IEnumerable<int> fra = Enumerable.Range(Math.Min(da, a), Math.Abs(da - a) + 1);
      return [.. aggiungi ? stato.Selezionati.Union(fra) : fra];
   }

   /// <summary>Tutti i livelli tranne lo Sfondo; se c'è solo lo Sfondo la selezione non cambia</summary>
   public static IReadOnlyList<int> Tutti(StatoDocumento stato)
   {
      int[] tutti = [.. Enumerable.Range(0, stato.Livelli.Count).Where(i => !stato.Livelli[i].Sfondo)];
      return tutti.Length > 0 ? tutti : stato.Selezionati;
   }

   /// <summary>
   /// Il livello subito sopra il più alto dei selezionati, o subito sotto il più basso. Dalla cima si ricomincia dal fondo e viceversa;
   /// senza selezione, il primo in fondo o in cima
   /// </summary>
   public static int Vicino(StatoDocumento stato, bool sopra)
   {
      int quanti = stato.Livelli.Count;
      return quanti == 0 ? -1
         : stato.Selezionati.Count == 0 ? (sopra ? 0 : quanti - 1)
         : sopra ? (stato.Selezionati[^1] + 1) % quanti : (stato.Selezionati[0] - 1 + quanti) % quanti;
   }

   /// <summary>Aggiunge alla selezione il livello sopra o sotto</summary>
   public static IReadOnlyList<int> Estendi(StatoDocumento stato, bool sopra) => [.. stato.Selezionati.Append(Vicino(stato, sopra)).Distinct()];
}
