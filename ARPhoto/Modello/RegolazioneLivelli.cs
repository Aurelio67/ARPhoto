using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>I livelli di regolazione selezionati: quali si possono cambiare, e i valori automatici presi da quello che hanno sotto</summary>
public static class RegolazioneLivelli
{
   //Quanto basta per un istogramma: oltre si riduce
   private const int LatoIstogramma = 1024;

   /// <summary>Posti dei livelli selezionati con una regolazione dello stesso tipo della più alta, anche se bloccati</summary>
   public static IReadOnlyList<int> Selezionate(StatoDocumento stato)
   {
      int[] posti = [.. stato.Selezionati.Where(i => stato.Livelli[i].Contenuto is RegolazioneLivello)];
      return posti.Length == 0 ? [] : [.. posti.Where(i => stato.Livelli[i].Contenuto!.GetType() == stato.Livelli[posti[^1]].Contenuto!.GetType())];
   }

   /// <summary>Fra queste, quelle che non sono bloccate del tutto</summary>
   public static IReadOnlyList<int> Modificabili(StatoDocumento stato) => [.. Selezionate(stato).Where(i => !BlocchiLivelli.Vale(stato, i, BlocchiLivello.Tutto))];

   /// <summary>Ogni livello indicato prende i valori automatici per quello che ha sotto</summary>
   public static StatoDocumento Automatiche(StatoDocumento stato, IReadOnlyCollection<int> indici)
   {
      //Dal basso: una regolazione più alta guarda anche quello che ha fatto la più bassa
      foreach (int indice in indici.Order())
      {
         if (stato.Livelli[indice].Contenuto is LuminositaContrasto valori)
         {
            double[] istogramma = Istogramma(stato, indice);
            stato = RiempimentoLivelli.Cambia(stato, [indice], _ => LuminositaContrasto.Automatica(istogramma, valori.ModoPrecedente));
         }
      }

      return stato;
   }

   /// <summary>I grigi di quello che il livello ha sotto, dove la sua maschera lascia vedere: per ogni tono, quanto pesa</summary>
   public static double[] Istogramma(StatoDocumento stato, int indice)
   {
      const int Toni = 256;
      double scala = Math.Min(1, (double)LatoIstogramma / Math.Max(stato.Larghezza, stato.Altezza));
      using SKBitmap sotto = StatoDocumento.NuovaBitmap(Math.Max(1, (int)(stato.Larghezza * scala)), Math.Max(1, (int)(stato.Altezza * scala)));
      if (scala < 1)
      {
         Fusione.Riduci(Sotto(stato, indice), sotto);
      }
      else
      {
         Fusione.Componi(Sotto(stato, indice), sotto);
      }

      MascheraLivello? maschera = MascheraLivelli.Attiva(stato.Livelli[indice]);
      SKBitmap? grigi = maschera?.Visti;
      double[] istogramma = new double[Toni];
      ReadOnlySpan<byte> pixel = sotto.GetPixelSpan(), velo = grigi is null ? default : grigi.GetPixelSpan();
      for (int y = 0; y < sotto.Height; y++)
      {
         for (int x = 0; x < sotto.Width; x++)
         {
            ReadOnlySpan<byte> punto = pixel.Slice((y * sotto.RowBytes) + (x * 4), 4);
            if (punto[3] == 0)
            {
               continue;
            }

            double peso = punto[3];
            if (grigi is not null)
            {
               byte grigio = velo[(y * grigi.Height / sotto.Height * grigi.RowBytes) + (x * grigi.Width / sotto.Width)];
               peso *= maschera!.Densi is byte[] densi ? densi[grigio] : grigio;
            }

            //I colori sono premoltiplicati
            double tono = ((0.3 * punto[2]) + (0.59 * punto[1]) + (0.11 * punto[0])) * (Toni - 1) / punto[3];
            istogramma[(int)Math.Clamp(Math.Round(tono), 0, Toni - 1)] += peso;
         }
      }

      return istogramma;
   }

   //La pila com'è appena sotto il livello. Dentro un gruppo che si unisce da solo conta solo il suo contenuto, e di un livello ritagliato solo il suo fondo con i ritagliati più bassi
   private static List<Livello> Sotto(StatoDocumento stato, int indice)
   {
      HashSet<int> contenitori = [.. GruppiLivelli.Contenitori(stato, indice)];
      int da = 0;
      if (stato.Livelli[indice].Ritaglio)
      {
         int fondo = indice;
         while (fondo > 0 && (stato.Livelli[fondo].Ritaglio || stato.Livelli[fondo].Profondita != stato.Livelli[indice].Profondita))
         {
            fondo--;
         }

         da = GruppiLivelli.Inizio(stato.Livelli, fondo);
      }
      else if (contenitori.Where(i => stato.Livelli[i].Metodo != MetodoFusione.Attraversa).DefaultIfEmpty(-1).Min() is >= 0 and int chiuso)
      {
         da = GruppiLivelli.Inizio(stato.Livelli, chiuso);
      }

      return [.. stato.Livelli.Select((l, i) => contenitori.Contains(i)
         ? l with { Visibile = true, Opacita = 1, Riempimento = 1, Maschera = null, Effetti = EffettiLivello.Nessuno, Avanzata = FusioneAvanzata.Predefinita }
         : i >= da && i < indice ? l : l with { Visibile = false })];
   }
}
