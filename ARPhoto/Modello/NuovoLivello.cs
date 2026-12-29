using System.Globalization;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>Le scelte della finestra Nuovo livello, che è anche quella di Nuovo gruppo</summary>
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
   /// Lo stato con il livello nuovo, che diventa l'attivo: in cima al gruppo selezionato, se è aperto, altrimenti accanto ai selezionati. Sotto lo Sfondo non si può andare: in quel caso va sopra.
   /// In mezzo a livelli già ritagliati il nuovo entra nel ritaglio, altrimenti quelli sopra cambierebbero fondo
   /// </summary>
   /// <param name="contenuto">Per un livello di riempimento (<see cref="RiempimentoLivelli.Nuovo"/>)</param>
   public static StatoDocumento Aggiungi(StatoDocumento stato, OpzioniNuovoLivello opzioni, RiempimentoLivello? contenuto = null, MascheraLivello? maschera = null)
   {
      AlberoLivelli albero = AlberoLivelli.Da(stato);
      (NodoLivello padre, int posto) = albero.PostoNuovo(stato, opzioni.Sotto);
      SKBitmap pixel = (contenuto is RegolazioneLivello ? RegolazioneLivello.Pronti(stato) : null) ?? contenuto?.Dipingi(stato.Larghezza, stato.Altezza, maschera) ?? Vuota(stato, opzioni);
      Livello nuovo = new(opzioni.Nome, pixel, Sfondo: false)
      {
         Ritaglio = posto > 0 && (opzioni.Ritaglio || DentroRitaglio(padre, posto)),
         Colore = opzioni.Colore,
         Metodo = opzioni.Metodo,
         Opacita = Math.Clamp(opzioni.Opacita, 0, 1),
         Contenuto = contenuto,
         Maschera = maschera
      };

      NodoLivello nodo = new(nuovo, -1);
      padre.Inserisci(posto, [nodo]);
      return albero.Stato(stato, [nodo]);
   }

   //Trasparente, o piena del colore neutro del metodo
   private static SKBitmap Vuota(StatoDocumento stato, OpzioniNuovoLivello opzioni)
   {
      SKBitmap pixel = StatoDocumento.NuovaBitmap(stato.Larghezza, stato.Altezza);
      pixel.Erase(opzioni.RiempiNeutro ? Fusione.ColoreNeutro(opzioni.Metodo) ?? SKColors.Transparent : SKColors.Transparent);
      return pixel;
   }

   /// <summary>Il livello nuovo capita fra un fondo e i suoi ritagliati (o fra due ritagliati): sarà ritagliato anche lui</summary>
   public static bool DentroRitaglio(StatoDocumento stato, bool sotto)
   {
      (NodoLivello padre, int posto) = AlberoLivelli.Da(stato).PostoNuovo(stato, sotto);
      return DentroRitaglio(padre, posto);
   }

   internal static bool DentroRitaglio(NodoLivello padre, int posto) => posto > 0 && posto < padre.Figli.Count && padre.Figli[posto].Livello.Ritaglio;

   /// <summary>Si può ritagliare: serve un livello, o un gruppo, sotto nello stesso gruppo</summary>
   public static bool PuoRitagliare(StatoDocumento stato, bool sotto) => AlberoLivelli.Da(stato).PostoNuovo(stato, sotto).Indice > 0;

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
}
