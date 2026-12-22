using System.Globalization;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>Le scelte della finestra Nuovo livello</summary>
public sealed record OpzioniNuovoLivello(string Nome)
{
   /// <summary>Il livello si vede solo dov'è il livello sotto (maschera di ritaglio)</summary>
   public bool Ritaglio { get; init; }

   public ColoreLivello Colore { get; init; }

   public MetodoFusione Metodo { get; init; }

   /// <summary>Opacità da 0 a 1</summary>
   public double Opacita { get; init; } = 1;

   /// <summary>Pieno del colore neutro del metodo invece che vuoto</summary>
   public bool RiempiNeutro { get; init; }

   /// <summary>Sotto il livello attivo invece che sopra</summary>
   public bool Sotto { get; init; }
}

/// <summary>Aggiunge un livello alla pila, accanto a quello attivo</summary>
public static class NuovoLivello
{
   /// <summary>
   /// Lo stato con il livello nuovo, che diventa l'attivo. Sotto lo Sfondo non si può andare: in quel caso va sopra.
   /// In mezzo a livelli già ritagliati il nuovo entra nel ritaglio, altrimenti quelli sopra cambierebbero fondo
   /// </summary>
   public static StatoDocumento Aggiungi(StatoDocumento stato, OpzioniNuovoLivello opzioni)
   {
      int posto = Posto(stato, opzioni.Sotto);
      SKBitmap pixel = StatoDocumento.NuovaBitmap(stato.Larghezza, stato.Altezza);
      pixel.Erase(opzioni.RiempiNeutro ? Fusione.ColoreNeutro(opzioni.Metodo) ?? SKColors.Transparent : SKColors.Transparent);
      Livello nuovo = new(opzioni.Nome, pixel, Sfondo: false)
      {
         Ritaglio = posto > 0 && (opzioni.Ritaglio || DentroRitaglio(stato, opzioni.Sotto)),
         Colore = opzioni.Colore,
         Metodo = opzioni.Metodo,
         Opacita = Math.Clamp(opzioni.Opacita, 0, 1)
      };

      List<Livello> livelli = [.. stato.Livelli];
      livelli.Insert(posto, nuovo);
      return stato.ConLivelli(livelli, posto);
   }

   /// <summary>Il livello nuovo capita fra un fondo e i suoi ritagliati (o fra due ritagliati): sarà ritagliato anche lui</summary>
   public static bool DentroRitaglio(StatoDocumento stato, bool sotto)
   {
      int posto = Posto(stato, sotto);
      return posto > 0 && posto < stato.Livelli.Count && stato.Livelli[posto].Ritaglio;
   }

   /// <summary>Si può ritagliare: serve un livello sotto</summary>
   public static bool PuoRitagliare(StatoDocumento stato, bool sotto) => Posto(stato, sotto) > 0;

   /// <summary>Si può mettere sotto i livelli selezionati: non se fra loro c'è lo Sfondo</summary>
   public static bool PuoStareSotto(StatoDocumento stato) => stato.Selezionati.Count > 0 && !stato.Livelli[stato.Selezionati[0]].Sfondo;

   /// <summary>Nome proposto: il modello ("Livello {0}") con il numero dopo il più alto già usato</summary>
   public static string NomeProposto(StatoDocumento stato, string modello)
   {
      string[] parti = modello.Split("{0}", 2);
      int massimo = 0;
      foreach (string nome in stato.Livelli.Select(l => l.Nome))
      {
         if (parti.Length == 2 && nome.Length > parti[0].Length + parti[1].Length && nome.StartsWith(parti[0], StringComparison.CurrentCulture)
             && nome.EndsWith(parti[1], StringComparison.CurrentCulture)
             && int.TryParse(nome.AsSpan(parti[0].Length, nome.Length - parti[0].Length - parti[1].Length), NumberStyles.None, CultureInfo.InvariantCulture, out int numero))
         {
            massimo = Math.Max(massimo, numero);
         }
      }

      return string.Format(CultureInfo.CurrentCulture, modello, massimo == int.MaxValue ? massimo : massimo + 1);
   }

   /// <summary>Dove va: sopra il più alto dei selezionati, o sotto il più basso; senza selezione, in cima</summary>
   public static int Posto(StatoDocumento stato, bool sotto) =>
      stato.Selezionati.Count == 0 ? stato.Livelli.Count : sotto && PuoStareSotto(stato) ? stato.Selezionati[0] : stato.IndiceAttivo + 1;
}
