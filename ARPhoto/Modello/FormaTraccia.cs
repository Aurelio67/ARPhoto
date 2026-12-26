using System.Numerics;
using System.Runtime.InteropServices;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>Un numero da 0 a 255 per ogni punto del quadro: quanto è coperto</summary>
public sealed class Copertura(int larghezza, int altezza)
{
   public int Larghezza { get; } = larghezza;

   public int Altezza { get; } = altezza;

   /// <summary>Fermi in memoria: Skia li legge senza copiarli</summary>
   public byte[] Valori { get; } = GC.AllocateUninitializedArray<byte>(larghezza * altezza, pinned: true);

   public Span<byte> Riga(int y) => Valori.AsSpan(y * Larghezza, Larghezza);

   public IntPtr Indirizzo => Marshal.UnsafeAddrOfPinnedArrayElement(Valori, 0);

   /// <summary>I valori come trasparenza di un'immagine, che vale finché esiste questo oggetto</summary>
   public SKImage Immagine() =>
      SKImage.FromPixels(new SKImageInfo(Larghezza, Altezza, SKColorType.Alpha8, SKAlphaType.Premul), Indirizzo, Larghezza);

   /// <summary>La trasparenza di una bitmap a colori</summary>
   public static Copertura Di(SKBitmap pixel)
   {
      Copertura copertura = new(pixel.Width, pixel.Height);
      _ = Parallel.For(0, pixel.Height, y =>
      {
         ReadOnlySpan<byte> da = pixel.GetPixelSpan().Slice(y * pixel.RowBytes, pixel.Width * 4);
         Span<byte> a = copertura.Riga(y);
         for (int x = 0; x < a.Length; x++)
         {
            a[x] = da[(x * 4) + 3];
         }
      });
      return copertura;
   }
}

/// <summary>
/// La forma di una Traccia. <paramref name="Forma"/> è quella del livello, <paramref name="Unione"/> il livello allargato verso fuori, <paramref name="Resto"/> quello
/// ristretto verso dentro: la traccia è la differenza fra gli ultimi due
/// </summary>
public sealed record FormaTraccia(Copertura Forma, Copertura Unione, Copertura Resto)
{
   //Una distanza sta in 16 bit: questo numero è il punto più lontano che la traccia raggiunge
   private const int Limite = 65280;
   private const int RigheMinime = 64;

   /// <summary>La forma di una traccia larga <paramref name="dimensione"/> pixel (anche con decimali, nelle miniature)</summary>
   /// <param name="intorno">Quanto è coperto fuori dal quadro: di solito niente, e la traccia segue anche i bordi del quadro</param>
   public static FormaTraccia Crea(Copertura forma, double dimensione, PosizioneTraccia posizione, byte intorno = 0)
   {
      if (posizione == PosizioneTraccia.Esterna)
      {
         return new(forma, Allarga(forma, dimensione, dentro: false, intorno), forma);
      }

      if (posizione == PosizioneTraccia.Interna)
      {
         return new(forma, forma, Allarga(forma, dimensione, dentro: true, intorno));
      }

      Copertura unione = Allarga(forma, dimensione / 2, dentro: false, intorno), resto = Allarga(forma, dimensione / 2, dentro: true, intorno);
      //Dove la traccia centrata non copre del tutto un punto semitrasparente, il livello ne prende la sua parte
      _ = Parallel.For(0, forma.Altezza, y =>
      {
         ReadOnlySpan<byte> f = forma.Riga(y);
         Span<byte> u = unione.Riga(y), e = resto.Riga(y);
         for (int x = 0; x < f.Length; x++)
         {
            if (f[x] is > 0 and < 255 && u[x] - e[x] is > 0 and < 255 and int tratto)
            {
               e[x] = (byte)((((255 - tratto) * f[x]) + 127) / 255);
               u[x] = (byte)(e[x] + tratto);
            }
         }
      });
      return new(forma, unione, resto);
   }

   /// <summary>Quanto si è avanti, da 0 a 255, andando da fuori a dentro lungo una traccia</summary>
   internal static Copertura Esplosione(Copertura forma, double dimensione, PosizioneTraccia posizione, byte intorno = 0)
   {
      Copertura risultato = new(forma.Larghezza, forma.Altezza);
      bool centrata = posizione == PosizioneTraccia.Centrata;
      double larga = centrata ? dimensione / 2 : dimensione;
      int uno = (int)(Limite / (larga + 1));
      byte[] valori = new byte[ushort.MaxValue + 1];
      if (posizione == PosizioneTraccia.Interna)
      {
         for (int d = 0; d < valori.Length; d++)
         {
            valori[d] = (byte)Math.Min(255, (d + 1) * 255L / Limite);
         }

         Distanze(forma, larga, dentro: true, intorno, valori, risultato.Valori);
         return risultato;
      }

      double tutto = centrata ? 127.5 : 255;
      for (int d = 0; d < valori.Length; d++)
      {
         valori[d] = (byte)Math.Ceiling(tutto * Math.Max(0, Limite - d) / Limite);
      }

      Distanze(forma, larga, dentro: false, intorno, valori, risultato.Valori);
      if (!centrata)
      {
         return risultato;
      }

      //Dentro il livello si continua: il suo primo pixel è a metà strada
      for (int d = 0; d < valori.Length; d++)
      {
         valori[d] = (byte)Math.Ceiling(tutto * (1 + (Math.Clamp(d - uno, 0, Limite) / (double)Limite)));
      }

      Copertura dentro = new(forma.Larghezza, forma.Altezza);
      Distanze(forma, larga, dentro: true, intorno, valori, dentro.Valori);
      _ = Parallel.For(0, forma.Altezza, y =>
      {
         ReadOnlySpan<byte> f = forma.Riga(y), i = dentro.Riga(y);
         Span<byte> a = risultato.Riga(y);
         for (int x = 0; x < f.Length; x++)
         {
            a[x] = f[x] == 255 ? i[x] : a[x];
         }
      });
      return risultato;
   }

   //(Lo usa anche FormaOmbra.) La forma allargata o, con "dentro", quello che ne resta allargando il vuoto intorno.
   //La distanza si misura a passi di 1, √2 e √5 pixel, in due passate; un punto semitrasparente vale una frazione di pixel, così i bordi restano morbidi.
   //Ogni striscia comprende le righe intorno che possono arrivare fino a lei: si calcolano insieme
   internal static Copertura Allarga(Copertura forma, double dimensione, bool dentro, byte intorno)
   {
      Copertura risultato = new(forma.Larghezza, forma.Altezza);
      int uno = (int)(Limite / (dimensione + 1));
      byte[] valori = new byte[ushort.MaxValue + 1];
      for (int d = 0; d < Limite; d++)
      {
         int alfa = (int)Math.Min(255, (((long)(Limite - d) * 255) + uno - 1) / uno);
         valori[d] = (byte)(dentro ? 255 - alfa : alfa);
      }

      valori.AsSpan(Limite).Fill(dentro ? (byte)255 : (byte)0);
      Distanze(forma, dimensione, dentro, intorno, valori, risultato.Valori);
      return risultato;
   }

   /// <summary>
   /// Per ogni punto, il valore che la tabella dà alla sua distanza dalla forma o, con <paramref name="dentro"/>, dal vuoto intorno. Un pixel vale 65280 / (dimensione + 1),
   /// e da 65280 in poi la distanza non è più quella vera
   /// </summary>
   /// <param name="partenze">Da che distanza parte un punto, per ognuno dei 256 valori della forma; null = secondo quanto è coperto</param>
   internal static void Distanze<T>(Copertura forma, double dimensione, bool dentro, byte intorno, T[] valori, T[] risultato, ushort[]? partenze = null) where T : struct
   {
      int larghezza = forma.Larghezza, altezza = forma.Altezza, margine = (int)Math.Ceiling(dimensione) + 2;
      double unita = Limite / (dimensione + 1);
      int uno = (int)unita;
      ushort dritto = (ushort)uno, diagonale = Peso(unita * Math.Sqrt(2)), lungo = Peso(unita * Math.Sqrt(5));
      ushort[] partenza = partenze ?? new ushort[256];
      for (int v = 0; v < 256 && partenze is null; v++)
      {
         int alfa = dentro ? 255 - v : v;
         partenza[v] = alfa == 0 ? ushort.MaxValue : (ushort)Math.Round((255 - alfa) * uno / 255.0);
      }

      ushort fuori = partenza[intorno];
      int righe = Math.Max(RigheMinime, (altezza + Environment.ProcessorCount - 1) / Environment.ProcessorCount);
      _ = Parallel.For(0, (altezza + righe - 1) / righe, n =>
      {
         int prima = n * righe, dopo = Math.Min(altezza, prima + righe), alto = prima - margine, quante = dopo + margine - alto, lato = larghezza + 4;
         ushort[] distanze = GC.AllocateUninitializedArray<ushort>(quante * lato);
         Span<ushort> Riga(int y) => distanze.AsSpan(y * lato, lato);
         for (int y = 0; y < quante; y++)
         {
            Span<ushort> riga = Riga(y);
            int vera = y + alto;
            riga.Fill(fuori);
            if (vera >= 0 && vera < altezza)
            {
               ReadOnlySpan<byte> alfa = forma.Riga(vera);
               for (int x = 0; x < alfa.Length; x++)
               {
                  riga[x + 2] = partenza[alfa[x]];
               }
            }

            if (y >= 2)
            {
               Vicine(riga, Riga(y - 1), Riga(y - 2), dritto, diagonale, lungo);
            }

            int precedente = ushort.MaxValue;
            for (int x = 0; x < riga.Length; x++)
            {
               precedente = Math.Min(riga[x], precedente + uno);
               riga[x] = (ushort)precedente;
            }
         }

         for (int y = quante - 1; y >= prima - alto; y--)
         {
            Span<ushort> riga = Riga(y);
            if (y < quante - 2)
            {
               Vicine(riga, Riga(y + 1), Riga(y + 2), dritto, diagonale, lungo);
            }

            int precedente = ushort.MaxValue;
            for (int x = riga.Length - 1; x >= 0; x--)
            {
               precedente = Math.Min(riga[x], precedente + uno);
               riga[x] = (ushort)precedente;
            }

            int vera = y + alto;
            if (vera < dopo)
            {
               Span<T> uscita = risultato.AsSpan(vera * larghezza, larghezza);
               for (int x = 0; x < uscita.Length; x++)
               {
                  uscita[x] = valori[riga[x + 2]];
               }
            }
         }
      });

      static ushort Peso(double valore) => (ushort)Math.Min(ushort.MaxValue, (int)valore);
   }

   //La distanza più corta passando dalle due righe già calcolate; le prime e le ultime due colonne sono fuori dal quadro
   private static void Vicine(Span<ushort> riga, ReadOnlySpan<ushort> una, ReadOnlySpan<ushort> due, ushort dritto, ushort diagonale, ushort lungo)
   {
      int x = 2, fine = riga.Length - 2, blocco = Vector<ushort>.Count;
      Vector<ushort> d = new(dritto), g = new(diagonale), l = new(lungo);
      for (; x <= fine - blocco; x += blocco)
      {
         Vector<ushort> v = Vector.Min(new Vector<ushort>(riga[x..]), Vector.AddSaturate(new Vector<ushort>(una[x..]), d));
         v = Vector.Min(v, Vector.AddSaturate(Vector.Min(new Vector<ushort>(una[(x - 1)..]), new Vector<ushort>(una[(x + 1)..])), g));
         Vector<ushort> lontane = Vector.Min(Vector.Min(new Vector<ushort>(una[(x - 2)..]), new Vector<ushort>(una[(x + 2)..])), Vector.Min(new Vector<ushort>(due[(x - 1)..]), new Vector<ushort>(due[(x + 1)..])));
         Vector.Min(v, Vector.AddSaturate(lontane, l)).CopyTo(riga[x..]);
      }

      for (; x < fine; x++)
      {
         int v = Math.Min(riga[x], una[x] + dritto);
         v = Math.Min(v, Math.Min(una[x - 1], una[x + 1]) + diagonale);
         riga[x] = (ushort)Math.Min(v, Math.Min(Math.Min(una[x - 2], una[x + 2]), Math.Min(due[x - 1], due[x + 1])) + lungo);
      }
   }
}
