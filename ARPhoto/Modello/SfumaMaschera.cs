using System.Numerics;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Ammorbidisce i bordi di una maschera: tre medie mobili di seguito, prima lungo le righe e poi lungo le colonne, che insieme danno una sfocatura gaussiana.
/// Il tempo non dipende dal raggio. Oltre i bordi del quadro continuano i grigi del bordo: una maschera uniforme resta com'è, qualunque sia il suo grigio esterno
/// </summary>
internal static class SfumaMaschera
{
   private const int Passate = 3;

   //Righe o colonne sfumate insieme, con le istruzioni vettoriali: un multiplo dei loro 4, 8 o 16 numeri
   private const int Blocco = 32;

   /// <summary>Una bitmap nuova con i grigi sfumati; <paramref name="raggio"/> è la deviazione della gaussiana, in pixel. OutOfMemoryException se non c'è memoria</summary>
   public static SKBitmap Crea(SKBitmap maschera, double raggio)
   {
      int larghezza = maschera.Width, altezza = maschera.Height;
      Media media = new(raggio);
      SKBitmap risultato = MascheraLivello.NuovaBitmap(larghezza, altezza, 0);
      try
      {
         //Fra le due direzioni i grigi hanno 16 bit: arrotondare due volte a 8 farebbe gradini
         ushort[] mezzo = GC.AllocateUninitializedArray<ushort>(checked(larghezza * altezza));
         _ = Parallel.For(0, (altezza + Blocco - 1) / Blocco, () => new Linee(media, larghezza), (n, _, linee) =>
         {
            int inizio = n * Blocco, quante = Math.Min(Blocco, altezza - inizio);
            ReadOnlySpan<byte> tutti = maschera.GetPixelSpan();
            byte primo = tutti[inizio * maschera.RowBytes];
            Span<float> righe = linee.Contenuto;
            bool uniforme = true;
            for (int i = 0; i < quante; i++)
            {
               ReadOnlySpan<byte> da = tutti.Slice((inizio + i) * maschera.RowBytes, larghezza);
               uniforme = uniforme && !da.ContainsAnyExcept(primo);
               for (int x = 0; x < da.Length; x++)
               {
                  righe[(x * Blocco) + i] = da[x];
               }
            }

            if (uniforme)
            {
               mezzo.AsSpan(inizio * larghezza, quante * larghezza).Fill((ushort)(primo * 257));
               return linee;
            }

            linee.Sfuma();
            righe = linee.Contenuto;
            for (int i = 0; i < quante; i++)
            {
               Span<ushort> a = mezzo.AsSpan((inizio + i) * larghezza, larghezza);
               for (int x = 0; x < a.Length; x++)
               {
                  a[x] = (ushort)((Math.Clamp(righe[(x * Blocco) + i], 0, 255) * 257) + 0.5f);
               }
            }

            return linee;
         }, _ => { });

         _ = Parallel.For(0, (larghezza + Blocco - 1) / Blocco, () => new Linee(media, altezza), (n, _, linee) =>
         {
            int inizio = n * Blocco, quante = Math.Min(Blocco, larghezza - inizio);
            Span<float> colonne = linee.Contenuto;
            for (int y = 0; y < altezza; y++)
            {
               ReadOnlySpan<ushort> da = mezzo.AsSpan((y * larghezza) + inizio, quante);
               for (int x = 0; x < quante; x++)
               {
                  colonne[(y * Blocco) + x] = da[x] / 257f;
               }
            }

            linee.Sfuma();
            colonne = linee.Contenuto;
            Span<byte> tutti = risultato.GetPixelSpan();
            for (int y = 0; y < altezza; y++)
            {
               Span<byte> a = tutti.Slice((y * risultato.RowBytes) + inizio, quante);
               for (int x = 0; x < quante; x++)
               {
                  a[x] = (byte)(Math.Clamp(colonne[(y * Blocco) + x], 0, 255) + 0.5f);
               }
            }

            return linee;
         }, _ => { });
         return risultato;
      }
      catch
      {
         risultato.Dispose();
         throw;
      }
   }

   /// <summary>Una media mobile larga anche un numero non intero di punti: 2 × Raggio + 1 interi, più uno per parte che pesa <see cref="Bordo"/></summary>
   private readonly struct Media
   {
      public Media(double raggio)
      {
         //Ognuna delle tre medie ha un terzo della varianza della gaussiana
         double varianza = raggio * raggio / Passate;
         int n = 0;
         while ((n + 1.0) * (n + 2) / 3 <= varianza)
         {
            n++;
         }

         double quadrati = n * (n + 1.0) * ((2 * n) + 1) / 3;
         Raggio = n;
         Bordo = ((varianza * ((2 * n) + 1)) - quadrati) / (2 * (((n + 1.0) * (n + 1)) - varianza));
      }

      public int Raggio { get; }

      public double Bordo { get; }
   }

   /// <summary>Lo spazio di lavoro di un'attività: linee affiancate, con attorno i punti oltre il quadro che entrano nelle medie: ripetono il primo e l'ultimo di ogni linea</summary>
   private sealed class Linee(Media media, int lunghezza)
   {
      private readonly int _margine = (media.Raggio + 1) * Passate;
      private readonly float[] _somme = new float[Blocco];
      private float[] _da = new float[(lunghezza + ((media.Raggio + 1) * Passate * 2)) * Blocco];
      private float[] _a = new float[(lunghezza + ((media.Raggio + 1) * Passate * 2)) * Blocco];

      /// <summary>I punti dentro il quadro: per ogni punto, uno di seguito all'altro, i valori delle linee</summary>
      public Span<float> Contenuto => _da.AsSpan(_margine * Blocco, lunghezza * Blocco);

      //In tutti e due: a ogni passata i punti più esterni non si calcolano, e restano questi
      private void Prolunga()
      {
         ReadOnlySpan<float> prima = Contenuto[..Blocco], ultima = Contenuto[^Blocco..];
         for (int p = 0; p < _margine; p++)
         {
            int dopo = _margine + lunghezza + p;
            prima.CopyTo(_da.AsSpan(p * Blocco));
            prima.CopyTo(_a.AsSpan(p * Blocco));
            ultima.CopyTo(_da.AsSpan(dopo * Blocco));
            ultima.CopyTo(_a.AsSpan(dopo * Blocco));
         }
      }

      public void Sfuma()
      {
         int raggio = media.Raggio, punti = _da.Length / Blocco;
         Prolunga();
         float bordo = (float)media.Bordo, parte = (float)(1 / ((2 * raggio) + 1 + (2 * media.Bordo)));
         for (int passata = 0; passata < Passate; passata++)
         {
            //I punti ai due estremi non si calcolano: restano il grigio del bordo
            Array.Clear(_somme);
            for (int p = 1; p <= (2 * raggio) + 1; p++)
            {
               for (int i = 0; i < Blocco; i += Vector<float>.Count)
               {
                  (new Vector<float>(_somme, i) + new Vector<float>(_da, (p * Blocco) + i)).CopyTo(_somme, i);
               }
            }

            for (int centro = raggio + 1; centro < punti - raggio - 1; centro++)
            {
               int prima = (centro - raggio - 1) * Blocco, dopo = (centro + raggio + 1) * Blocco, a = centro * Blocco;
               for (int i = 0; i < Blocco; i += Vector<float>.Count)
               {
                  Vector<float> somma = new(_somme, i), entra = new(_da, dopo + i);
                  ((somma + ((new Vector<float>(_da, prima + i) + entra) * bordo)) * parte).CopyTo(_a, a + i);
                  (somma + entra - new Vector<float>(_da, prima + Blocco + i)).CopyTo(_somme, i);
               }
            }

            (_da, _a) = (_a, _da);
         }
      }
   }
}
