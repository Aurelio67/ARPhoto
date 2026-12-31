using System.Numerics;
using System.Runtime.InteropServices;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Un quadrato di grana che si ripete senza giunte. Ci sono due grane: quella fine è un rumore senza macchie (la differenza fra due sfocature), quella morbida un rumore appena sfocato. Vengono dagli stessi
/// numeri a caso, che dipendono solo dal seme: lo stesso seme dà sempre gli stessi punti, su ogni computer
/// </summary>
internal sealed class TesseraGrana
{
   //I due lati sono diversi: insieme le due grane si ripetono solo ogni 7168 punti
   private const int LatoFine = 1024, LatoMorbida = 896;

   //La diagonale dell'immagine a cui la dimensione non cambia niente: in quelle più grandi i punti crescono, in quelle più piccole calano
   private const double DiagonaleFerma = 603, GrandezzaMassima = 60;

   private const int InMemoria = 12, NumeriInMemoria = 4;

   //Per ogni grandezza quanto è forte la grana e quanto è sfocata, in punti. Quella fine è la differenza di due sfocature
   private static readonly double[] _grandezze = [-0.46, -0.241, -0.1205, 0, 0.121, 0.257, 0.423, 0.6, 0.845, 1.2, 1.501, 1.967, 2.403, 2.582, 3.442, 4.18, 4.805, 6.147, 7.518, 9.397, 13.819];

   private static readonly double[] _forzaMorbida = [0.201, 0.2027, 0.2052, 0.2098, 0.2153, 0.2219, 0.2303, 0.2396, 0.2527, 0.2719, 0.2891, 0.3195, 0.3494, 0.3627, 0.4288, 0.4872, 0.5424, 0.6574, 0.7703, 0.9519, 1.3493],
      _sfocaMorbida = [0.2866, 0.3286, 0.3657, 0.4027, 0.4407, 0.4814, 0.5299, 0.5831, 0.659, 0.7719, 0.8705, 1.0282, 1.1757, 1.2385, 1.5403, 1.7994, 2.0187, 2.5003, 2.9956, 3.6745, 5.2556],
      _forzaFine = [1.0186, 0.7495, 0.6141, 0.5144, 0.4956, 0.493, 0.5072, 0.5257, 0.5497, 0.5908, 0.6248, 0.685, 0.7514, 0.76, 0.8184, 0.8851, 0.9457, 1.094, 1.2567, 1.5123, 2.0919],
      _sfocaFine = [0.3734, 0.3757, 0.3692, 0.3627, 0.3917, 0.4282, 0.4748, 0.5255, 0.5976, 0.7079, 0.8036, 0.9557, 1.098, 1.1515, 1.4083, 1.6287, 1.8154, 2.2196, 2.6366, 3.2082, 4.5711],
      _sfocaDiPiu = [0.5259, 0.5828, 0.6319, 0.681, 0.7241, 0.7724, 0.8292, 0.8924, 0.9813, 1.1041, 1.2084, 1.3783, 1.5372, 1.612, 1.9717, 2.2803, 2.5416, 3.1074, 3.6913, 4.4915, 6.3995];

   private static readonly List<((int Seme, double Grandezza, bool Fine) Chiave, Lazy<TesseraGrana> Tessera)> _pronte = [];
   private static readonly List<((int Seme, bool Fine) Chiave, Lazy<float[]> Numeri)> _numeri = [];

   private readonly int _lato;
   private readonly float[] _valori;
   private readonly Dictionary<int, SKImage> _ridotte = [];

   private TesseraGrana(int lato, float[] valori) => (_lato, _valori) = (lato, valori);

   /// <summary>Quanto sono grandi i punti con quella dimensione, in un'immagine di quelle misure</summary>
   public static double Grandezza(int dimensione, int larghezza, int altezza) =>
      Math.Clamp(dimensione / (double)GranaImmagine.Massimo * (Math.Sqrt(((double)larghezza * larghezza) + ((double)altezza * altezza)) - DiagonaleFerma) / 1000, _grandezze[0], GrandezzaMassima);

   /// <summary>La tessera di quel disegno. Le ultime restano pronte: cambiando quantità o ruvidità non si rifà niente</summary>
   public static TesseraGrana Di(int seme, double grandezza, bool fine) => Tieni(_pronte, (seme, grandezza, fine), InMemoria, () => Prepara(seme, grandezza, fine));

   /// <summary>La tessera ridotta di un numero intero di volte (una potenza di due), con la media dei punti; e quante sono</summary>
   /// <param name="volte">Quanti punti dell'immagine stanno in uno di quelli da disegnare</param>
   public (SKImage Immagine, int Volte) Ridotta(double volte)
   {
      int quante = 1;
      while (quante * 1.5 < volte && _lato / (quante * 2) >= 1 && _lato % (quante * 2) == 0)
      {
         quante *= 2;
      }

      lock (_ridotte)
      {
         if (!_ridotte.TryGetValue(quante, out SKImage? immagine))
         {
            _ridotte[quante] = immagine = Immagine(quante);
         }

         return (immagine, quante);
      }
   }

   //Quello che serve più spesso sta in cima; l'ultimo della fila lascia il posto. Chi arriva insieme a un altro aspetta che finisca, invece di rifare gli stessi conti
   private static T Tieni<TChiave, T>(List<(TChiave Chiave, Lazy<T> Cosa)> fila, TChiave chiave, int quanti, Func<T> prepara) where TChiave : IEquatable<TChiave>
   {
      Lazy<T> cosa;
      lock (fila)
      {
         int posto = fila.FindIndex(f => f.Chiave.Equals(chiave));
         cosa = posto >= 0 ? fila[posto].Cosa : new(prepara);
         if (posto >= 0)
         {
            fila.RemoveAt(posto);
         }
         else if (fila.Count >= quanti)
         {
            fila.RemoveAt(fila.Count - 1);
         }

         fila.Insert(0, (chiave, cosa));
      }

      return cosa.Value;
   }

   private static TesseraGrana Prepara(int seme, double grandezza, bool fine)
   {
      int lato = fine ? LatoFine : LatoMorbida;
      float[] numeri = Tieni(_numeri, (seme, fine), NumeriInMemoria, () => ACaso(seme, fine, lato));
      if (!fine)
      {
         return new(lato, Sfocata(numeri, lato, Fra(_sfocaMorbida, grandezza), Fra(_forzaMorbida, grandezza)));
      }

      double forza = Fra(_forzaFine, grandezza);
      float[] poco = Sfocata(numeri, lato, Fra(_sfocaFine, grandezza), forza), tanto = Sfocata(numeri, lato, Fra(_sfocaDiPiu, grandezza), forza);
      for (int i = 0; i < poco.Length; i++)
      {
         poco[i] -= tanto[i];
      }

      return new(lato, poco);
   }

   //Oltre l'ultima grandezza misurata si continua dritti
   private static double Fra(double[] valori, double grandezza)
   {
      int i = Math.Clamp(Array.FindLastIndex(_grandezze, g => g <= grandezza), 0, _grandezze.Length - 2);
      return valori[i] + ((valori[i + 1] - valori[i]) * (grandezza - _grandezze[i]) / (_grandezze[i + 1] - _grandezze[i]));
   }

   //Numeri con la media a zero e lo scarto a uno, distribuiti a campana. Ogni riga ha un inizio suo, così si fanno insieme
   private static float[] ACaso(int seme, bool fine, int lato)
   {
      float[] numeri = new float[lato * lato];
      _ = Parallel.For(0, lato, y =>
      {
         ulong stato = Mescola(((ulong)(uint)seme << 32) | ((ulong)(uint)y << 1) | (fine ? 1UL : 0UL));
         Span<float> riga = numeri.AsSpan(y * lato, lato);
         for (int x = 0; x < lato; x += 2)
         {
            double raggio = Math.Sqrt(-2 * Math.Log(1 - Prossimo(ref stato))), angolo = 2 * Math.PI * Prossimo(ref stato);
            (riga[x], riga[x + 1]) = ((float)(raggio * Math.Cos(angolo)), (float)(raggio * Math.Sin(angolo)));
         }
      });
      return numeri;

      static double Prossimo(ref ulong stato)
      {
         stato += 0x9E3779B97F4A7C15;
         return (Mescola(stato) >> 11) / (double)(1UL << 53);
      }

      static ulong Mescola(ulong z)
      {
         z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9;
         z = (z ^ (z >> 27)) * 0x94D049BB133111EB;
         return z ^ (z >> 31);
      }
   }

   //Una sfocatura che ai bordi continua dall'altra parte, prima per righe e poi per colonne
   private static float[] Sfocata(float[] numeri, int lato, double quanto, double forza)
   {
      int raggio = Math.Min((int)Math.Ceiling(quanto * 4) + 1, (lato / 2) - 1);
      double[] pesi = [.. Enumerable.Range(-raggio, (2 * raggio) + 1).Select(i => Math.Exp(-i * i / (2 * quanto * quanto)))];
      double somma = pesi.Sum(), volte = Math.Sqrt(forza);
      float[] nucleo = [.. pesi.Select(p => (float)(p * volte / somma))], mezza = new float[numeri.Length], tutta = new float[numeri.Length];
      _ = Parallel.For(0, lato, y =>
      {
         float[] lunga = new float[lato + (2 * raggio)];
         ReadOnlySpan<float> riga = numeri.AsSpan(y * lato, lato);
         riga[^raggio..].CopyTo(lunga);
         riga.CopyTo(lunga.AsSpan(raggio));
         riga[..raggio].CopyTo(lunga.AsSpan(raggio + lato));
         Span<float> esce = mezza.AsSpan(y * lato, lato);
         for (int k = 0; k < nucleo.Length; k++)
         {
            Somma(esce, lunga.AsSpan(k, lato), nucleo[k]);
         }
      });
      _ = Parallel.For(0, lato, y =>
      {
         Span<float> esce = tutta.AsSpan(y * lato, lato);
         for (int k = 0; k < nucleo.Length; k++)
         {
            Somma(esce, mezza.AsSpan((y + k - raggio + lato) % lato * lato, lato), nucleo[k]);
         }
      });
      return tutta;

      static void Somma(Span<float> esce, ReadOnlySpan<float> entra, float peso)
      {
         Span<Vector<float>> grandi = MemoryMarshal.Cast<float, Vector<float>>(esce);
         ReadOnlySpan<Vector<float>> altri = MemoryMarshal.Cast<float, Vector<float>>(entra);
         for (int i = 0; i < grandi.Length; i++)
         {
            grandi[i] += altri[i] * peso;
         }

         for (int i = grandi.Length * Vector<float>.Count; i < esce.Length; i++)
         {
            esce[i] += entra[i] * peso;
         }
      }
   }

   private SKImage Immagine(int volte)
   {
      int lato = _lato / volte;
      Half[] punti = new Half[lato * lato];
      _ = Parallel.For(0, lato, y =>
      {
         for (int x = 0; x < lato; x++)
         {
            float somma = 0;
            for (int riga = 0; riga < volte; riga++)
            {
               foreach (float v in _valori.AsSpan((((y * volte) + riga) * _lato) + (x * volte), volte))
               {
                  somma += v;
               }
            }

            punti[(y * lato) + x] = (Half)(somma / (volte * volte));
         }
      });
      SKImageInfo info = new(lato, lato, SKColorType.AlphaF16, SKAlphaType.Premul);
      using SKData dati = SKData.CreateCopy(MemoryMarshal.AsBytes(punti.AsSpan()));
      return SKImage.FromPixels(info, dati, info.RowBytes);
   }
}
