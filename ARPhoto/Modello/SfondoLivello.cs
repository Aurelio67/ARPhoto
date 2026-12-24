using System.Globalization;
using System.Runtime.InteropServices;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>Trasforma un livello nello Sfondo e lo Sfondo in un livello</summary>
public static class SfondoLivello
{
   /// <summary>Il livello attivo può diventare lo Sfondo: non dev'essere un gruppo e il documento non deve averne già uno</summary>
   public static bool PuoDiventareSfondo(StatoDocumento stato) => stato.LivelloAttivo is { Gruppo: false } && !HaSfondo(stato);

   /// <summary>Il documento ha uno Sfondo da trasformare, anche se il livello attivo è un altro</summary>
   public static bool HaSfondo(StatoDocumento stato) => IndiceSfondo(stato) >= 0;

   /// <summary>
   /// Il livello attivo diventa lo Sfondo e va in fondo alla pila, fuori dal suo gruppo: visibile, normale, senza etichetta e non più collegato. Lo Sfondo non ha trasparenza:
   /// metodo, opacità e riempimento si applicano sul colore indicato, che riempie anche le parti vuote. Un livello ritagliato si libera;
   /// i livelli ritagliati su quello attivo scendono con lui
   /// </summary>
   public static StatoDocumento DaLivello(StatoDocumento stato, string nome, SKColor colore)
   {
      if (!PuoDiventareSfondo(stato))
      {
         return stato;
      }

      AlberoLivelli albero = AlberoLivelli.Da(stato);
      NodoLivello nodo = albero.Nodi[stato.IndiceAttivo];
      List<NodoLivello> scendono = [nodo, .. nodo.Fondo is null ? AlberoLivelli.RitagliatiSopra(nodo) : []];
      scendono.ForEach(n => n.Togli());
      albero.Radice.Inserisci(0, scendono);
      nodo.Livello = new Livello(nome, Riempi(nodo.Livello, colore), Sfondo: true);
      return albero.Stato(stato, [nodo]);
   }

   /// <summary>Lo Sfondo diventa un livello con le scelte della finestra (nome, colore, metodo, opacità): visibile, attivo, con gli stessi pixel</summary>
   public static StatoDocumento DaSfondo(StatoDocumento stato, OpzioniNuovoLivello opzioni)
   {
      int indice = IndiceSfondo(stato);
      if (indice < 0)
      {
         return stato;
      }

      Livello livello = new(opzioni.Nome, stato.Livelli[indice].Pixel, Sfondo: false)
      {
         Colore = opzioni.Colore,
         Metodo = opzioni.Metodo,
         Opacita = Math.Clamp(opzioni.Opacita, 0, 1),
         Collegamento = stato.Livelli[indice].Collegamento,
         CollegamentoDisattivato = stato.Livelli[indice].CollegamentoDisattivato
      };
      return stato.ConLivelli([.. stato.Livelli.Select((l, i) => i == indice ? livello : l)], indice);
   }

   /// <summary>Nome proposto per lo Sfondo che diventa livello: il modello ("Livello {0}") con il primo numero libero da 0</summary>
   public static string NomeProposto(StatoDocumento stato, string modello)
   {
      HashSet<string> nomi = [.. stato.Livelli.Select(l => l.Nome)];
      return Enumerable.Range(0, nomi.Count + 1).Select(n => string.Format(CultureInfo.CurrentCulture, modello, n)).First(n => !nomi.Contains(n));
   }

   private static int IndiceSfondo(StatoDocumento stato)
   {
      for (int i = 0; i < stato.Livelli.Count; i++)
      {
         if (stato.Livelli[i].Sfondo)
         {
            return i;
         }
      }

      return -1;
   }

   //Un livello già pieno e normale tiene la sua bitmap: non serve altra memoria
   private static SKBitmap Riempi(Livello livello, SKColor colore)
   {
      if (livello is { Metodo: MetodoFusione.Normale or MetodoFusione.Dissolvi, Opacita: >= 1, Riempimento: >= 1 } && Pieno(livello.Pixel))
      {
         return livello.Pixel;
      }

      SKBitmap risultato = StatoDocumento.NuovaBitmap(livello.Pixel.Width, livello.Pixel.Height);
      try
      {
         using SKBitmap fondo = StatoDocumento.NuovaBitmap(livello.Pixel.Width, livello.Pixel.Height);
         fondo.Erase(colore.WithAlpha(255));
         Fusione.Componi([new Livello(string.Empty, fondo, Sfondo: true), livello with { Visibile = true, Ritaglio = false }], risultato);
         return risultato;
      }
      catch
      {
         risultato.Dispose();
         throw;
      }
   }

   private static bool Pieno(SKBitmap bitmap) => Parallel.For(0, bitmap.Height, (y, giro) =>
   {
      ReadOnlySpan<byte> riga = bitmap.GetPixelSpan().Slice(y * bitmap.RowBytes, bitmap.Width * 4);
      foreach (uint valore in MemoryMarshal.Cast<byte, uint>(riga))
      {
         if (valore < 0xFF000000)
         {
            giro.Stop();
            return;
         }
      }
   }).IsCompleted;
}
