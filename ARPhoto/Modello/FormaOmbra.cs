using System.Numerics;
using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>
/// La forma di un'ombra, di un bagliore o della finitura lucida, sfumata e non ancora spostata: così cambiando angolo e distanza non si rifà. È più grande del quadro di
/// <paramref name="Margine"/> punti per lato, dove la sfumatura esce; oltre, vale quanto sul bordo
/// </summary>
/// <param name="Quanto">Dove può arrivare la grana: verso la fine della sfumatura ce n'è meno. Senza contorno lo dicono i <paramref name="Valori"/></param>
/// <param name="Finestra">Per i colori di una sfumatura fuori dal livello: quanto se ne può vedere, perché anche loro finiscano senza un gradino</param>
public sealed record FormaOmbra(Copertura Valori, int Margine, Copertura? Quanto = null, Copertura? Finestra = null)
{
   private const int RigheMinime = 64;
   private const int Tutto = 255 * 257;
   private const int Limite = 65280;

   //Fuori dal livello un contorno che non parte da zero finirebbe con un gradino: dove la sfumatura è sotto il 12% non passa oltre questa rampa
   internal const float Rampa = 25f / 3;

   /// <summary>L'ombra di una forma. Prima si allarga di una parte della dimensione, poi si sfuma con quello che ne resta</summary>
   /// <param name="estensione">La parte che allarga, da 0 a 1</param>
   /// <param name="dentro">L'ombra interna: quella di tutto ciò che sta fuori dalla forma</param>
   /// <param name="intorno">Quanto la forma è coperta fuori dal quadro</param>
   public static FormaOmbra Crea(Copertura forma, double dimensione, double estensione, bool dentro, byte intorno = 0)
   {
      (Copertura valori, int margine, int sfuma, byte fuori) = Allargata(forma, dimensione, estensione, dentro, intorno);
      return new(sfuma > 0 ? Sfuma(valori, Math.Max(2, sfuma), fuori) : valori, margine);
   }

   /// <summary>La sfumatura con 16 bit per punto, da passare poi a <see cref="Contorna"/>: un contorno, o un intervallo piccolo, ne allarga le differenze</summary>
   internal static Fine CreaFine(Copertura forma, double dimensione, double estensione, bool dentro, byte intorno, TecnicaBagliore tecnica)
   {
      (Copertura valori, int margine, int sfuma, byte fuori) = Allargata(forma, dimensione, estensione, dentro, intorno);
      if (sfuma > 0 && tecnica == TecnicaBagliore.Preciso)
      {
         return new(Misura(valori, sfuma, margine - 2 - sfuma > 0, fuori), valori.Larghezza, valori.Altezza, margine);
      }

      ushort[] fini = GC.AllocateUninitializedArray<ushort>(valori.Valori.Length);
      if (sfuma > 0)
      {
         _ = Sfuma(valori, Math.Max(2, sfuma), fuori, fini);
      }
      else
      {
         _ = Parallel.For(0, valori.Altezza, y =>
         {
            ReadOnlySpan<byte> da = valori.Riga(y);
            Span<ushort> a = fini.AsSpan(y * da.Length, da.Length);
            for (int x = 0; x < a.Length; x++)
            {
               a[x] = (ushort)(da[x] * 257);
            }
         });
      }

      return new(fini, valori.Larghezza, valori.Altezza, margine);
   }

   /// <summary>Quanti livelli, su 255, tocca un pixel di un bagliore: tutti divisi per i pixel, contati interi, in cui la parte scelta dall'intervallo svanisce. Zero se non arrivano a uno</summary>
   internal static double PerPixel(double dimensione, double estensione, int intervallo)
   {
      double pixel = Math.Round(2 * Larga(dimensione, estensione).Sfuma * Pieno(intervallo) / 255, MidpointRounding.AwayFromZero);
      return pixel > 0 ? 255 / pixel : 0;
   }

   //Il livello che l'intervallo porta a 255 quando i valori scelgono un colore
   private static double Pieno(int intervallo) => (double)Math.Round(intervallo * 2.55m, MidpointRounding.AwayFromZero);

   //Di quanti pixel si allarga la forma, e su quanti poi svanisce
   private static (int Allarga, int Sfuma) Larga(double dimensione, double estensione)
   {
      int allarga = Intero(dimensione * estensione);
      return (allarga, Math.Max(0, Intero(dimensione) - allarga));

      static int Intero(double valore) => (int)Math.Round(valore, MidpointRounding.AwayFromZero);
   }

   /// <summary>Quello che si vede di una sfumatura: l'intervallo ne prende una parte, e il contorno dice quanto vale ogni livello</summary>
   /// <param name="intervallo">Da 1 a 100</param>
   /// <param name="centro">Al contrario: si parte da dove la sfumatura non arriva</param>
   /// <param name="rampa">Un effetto esterno: dove la sfumatura finisce il contorno non lascia un gradino</param>
   /// <param name="conQuanto">Serve anche dove può arrivare la grana</param>
   /// <param name="conSfumatura">I valori scelgono un colore, invece di dire quanto si vede: la rampa resta a parte, nella <see cref="Finestra"/></param>
   internal static FormaOmbra Contorna(Fine fine, Contorno contorno, int intervallo, bool antiAlias, bool centro, bool rampa, bool conQuanto, bool conSfumatura = false)
   {
      Copertura? finestra = conSfumatura && rampa ? new(fine.Larghezza, fine.Altezza) : null;
      byte[]? aperta = finestra is null ? null : [.. Enumerable.Range(0, Tutto + 1).Select(v => (byte)Math.Min(255, (Rampa * v / 257) + 0.5f))];
      rampa &= !conSfumatura;
      Copertura risultato = new(fine.Larghezza, fine.Altezza);
      Copertura? quanto = conQuanto ? new(fine.Larghezza, fine.Altezza) : null;
      float[] uscite = new float[Tutto + 1], tetto = new float[Tutto + 1];
      byte[] subito = new byte[Tutto + 1], prima = new byte[Tutto + 1];
      IReadOnlyList<float> tabella = contorno.Tabella;
      //Con un colore solo 50 dà 127, con una sfumatura 128
      double pieno = conSfumatura ? Pieno(intervallo) : Math.Round(intervallo * 2.55, MidpointRounding.AwayFromZero);
      bool daZero = tabella[0] <= 0, soglia = daZero && intervallo < 100;
      for (int v = 0; v <= Tutto; v++)
      {
         double livello = Math.Min(Tutto, Math.Round(v * 255 / pieno));
         float x = (float)(centro ? Tutto - livello : livello) / 257;
         int i = Math.Min(254, (int)x);
         uscite[v] = soglia && x < 1 ? 0 : tabella[i] + ((tabella[i + 1] - tabella[i]) * (x - i));
         tetto[v] = daZero || !rampa ? 255 : Rampa * v / 257;
         subito[v] = (byte)(Math.Min(uscite[v], tetto[v]) + 0.5f);
         prima[v] = rampa ? (byte)((v + 128) / 257) : subito[v] > 0 ? (byte)255 : (byte)0;
      }

      int lato = fine.Larghezza;
      _ = Parallel.For(0, fine.Altezza, y =>
      {
         ReadOnlySpan<ushort> qui = fine.Riga(y), sotto = fine.Riga(Math.Min(y + 1, fine.Altezza - 1));
         Span<byte> a = risultato.Riga(y);
         if (finestra is not null)
         {
            Span<byte> f = finestra.Riga(y);
            for (int x = 0; x < f.Length; x++)
            {
               f[x] = aperta![qui[x]];
            }
         }

         if (quanto is not null)
         {
            Span<byte> q = quanto.Riga(y);
            for (int x = 0; x < q.Length; x++)
            {
               q[x] = prima[qui[x]];
            }
         }

         if (!antiAlias)
         {
            for (int x = 0; x < a.Length; x++)
            {
               a[x] = subito[qui[x]];
            }

            return;
         }

         for (int x = 0; x < a.Length; x++)
         {
            int dopo = Math.Min(x + 1, lato - 1);
            if (qui[x] == qui[dopo] && qui[x] == sotto[x] && qui[x] == sotto[dopo])
            {
               a[x] = subito[qui[x]];
               continue;
            }

            a[x] = (byte)(Math.Min(Nove(uscite, qui[x], qui[dopo], sotto[x], sotto[dopo]), tetto[qui[x]]) + 0.5f);
         }
      });
      return new(risultato, fine.Margine, quanto, finestra);
   }

   /// <summary>Una sfumatura passata dal contorno, sempre con 16 bit per punto: la differenza fra due punti vicini può essere piccola</summary>
   internal static Fine Passata(Fine fine, Contorno contorno, bool antiAlias)
   {
      if (contorno.SenzaCambiamenti)
      {
         return fine;
      }

      float[] uscite = new float[Tutto + 1];
      IReadOnlyList<float> tabella = contorno.Tabella;
      for (int v = 0; v <= Tutto; v++)
      {
         float x = v / 257f;
         int i = Math.Min(254, (int)x);
         uscite[v] = (tabella[i] + ((tabella[i + 1] - tabella[i]) * (x - i))) * 257;
      }

      int lato = fine.Larghezza;
      ushort[] valori = GC.AllocateUninitializedArray<ushort>(fine.Valori.Length);
      _ = Parallel.For(0, fine.Altezza, y =>
      {
         ReadOnlySpan<ushort> qui = fine.Riga(y), sotto = fine.Riga(Math.Min(y + 1, fine.Altezza - 1));
         Span<ushort> a = valori.AsSpan(y * lato, lato);
         for (int x = 0; x < a.Length; x++)
         {
            int dopo = Math.Min(x + 1, lato - 1);
            a[x] = (ushort)((antiAlias && !(qui[x] == qui[dopo] && qui[x] == sotto[x] && qui[x] == sotto[dopo]) ? Nove(uscite, qui[x], qui[dopo], sotto[x], sotto[dopo]) : uscite[qui[x]]) + 0.5f);
         }
      });
      return fine with { Valori = valori };
   }

   /// <summary>
   /// La finitura lucida: quanto sono diverse due copie della stessa forma, una spostata di (<paramref name="spostaX"/>, <paramref name="spostaY"/>) e l'altra al contrario.
   /// È grande come il quadro: si vede solo sui pixel del livello
   /// </summary>
   /// <param name="inverti">Quanto sono uguali</param>
   internal static FormaOmbra Lucida(Fine fine, int spostaX, int spostaY, bool inverti)
   {
      int larghezza = fine.Larghezza - (fine.Margine * 2), altezza = fine.Altezza - (fine.Margine * 2);
      Copertura risultato = new(larghezza, altezza);
      _ = Parallel.For(0, altezza, () => (new ushort[larghezza], new ushort[larghezza]), (y, _, righe) =>
      {
         ReadOnlySpan<ushort> a = Spostata(righe.Item1, spostaX, y - spostaY), b = Spostata(righe.Item2, -spostaX, y + spostaY);
         Span<byte> uscita = risultato.Riga(y);
         int x = 0, blocco = Vector<ushort>.Count;
         ushort contrario = inverti ? ushort.MaxValue : (ushort)0;
         Vector<ushort> xor = new(contrario);
         Span<byte> otto = stackalloc byte[Vector<byte>.Count];
         for (; x <= uscita.Length - blocco; x += blocco)
         {
            Vector<ushort> uno = new(a[x..]), due = new(b[x..]), v = (Vector.Max(uno, due) - Vector.Min(uno, due)) ^ xor;
            //Diviso 257, senza resto
            v = (v - (v >>> 8)) >>> 8;
            Vector.Narrow(v, v).CopyTo(otto);
            otto[..blocco].CopyTo(uscita[x..]);
         }

         for (; x < uscita.Length; x++)
         {
            uscita[x] = (byte)((Math.Abs(a[x] - b[x]) ^ contrario) / 257);
         }

         return righe;
      }, _ => { });
      return new(risultato, 0);

      //La riga del quadro di una copia; oltre il margine vale quanto sul bordo
      ReadOnlySpan<ushort> Spostata(ushort[] riga, int sposta, int y)
      {
         ReadOnlySpan<ushort> da = fine.Riga(Math.Clamp(y + fine.Margine, 0, fine.Altezza - 1));
         int inizio = fine.Margine - sposta;
         if (inizio >= 0 && inizio + larghezza <= da.Length)
         {
            return da.Slice(inizio, larghezza);
         }

         for (int x = 0; x < riga.Length; x++)
         {
            riga[x] = da[Math.Clamp(inizio + x, 0, da.Length - 1)];
         }

         return riga;
      }
   }

   //La media di nove uscite prese fra il punto, quello a destra e quelli sotto, a un terzo di pixel l'una dall'altra
   internal static float Nove(float[] uscite, int l1, int l2, int l3, int l4)
   {
      float somma = 0;
      for (int i = 0; i < 3; i++)
      {
         int sinistra = (l1 * (3 - i)) + (l3 * i), destra = (l2 * (3 - i)) + (l4 * i);
         somma += uscite[sinistra / 3] + uscite[((sinistra * 2) + destra) / 9] + uscite[(sinistra + (destra * 2)) / 9];
      }

      return somma / 9;
   }

   /// <summary>Una sfumatura con 16 bit per punto</summary>
   internal sealed record Fine(ushort[] Valori, int Larghezza, int Altezza, int Margine)
   {
      public ReadOnlySpan<ushort> Riga(int y) => Valori.AsSpan(y * Larghezza, Larghezza);
   }

   private static (Copertura Valori, int Margine, int Sfuma, byte Fuori) Allargata(Copertura forma, double dimensione, double estensione, bool dentro, byte intorno)
   {
      (int allarga, int sfuma) = Larga(dimensione, estensione);
      int margine = allarga + sfuma + 2;
      byte fuori = dentro ? (byte)(255 - intorno) : intorno;
      Copertura valori = new(forma.Larghezza + (margine * 2), forma.Altezza + (margine * 2));
      _ = Parallel.For(0, valori.Altezza, y =>
      {
         Span<byte> a = valori.Riga(y);
         int vera = y - margine;
         if (vera < 0 || vera >= forma.Altezza)
         {
            a.Fill(fuori);
            return;
         }

         a[..margine].Fill(fuori);
         a[^margine..].Fill(fuori);
         ReadOnlySpan<byte> da = forma.Riga(vera);
         Span<byte> dove = a.Slice(margine, da.Length);
         if (dentro)
         {
            Contrario(da, dove);
         }
         else
         {
            da.CopyTo(dove);
         }
      });
      if (allarga > 0)
      {
         valori = FormaTraccia.Allarga(valori, allarga, dentro: false, fuori);
      }

      return (valori, margine, sfuma, fuori);
   }

   //La sfumatura che cala in linea retta con la distanza dal bordo: metà sul bordo, zero dopo "sfuma" pixel. Dove la forma era stata allargata continua a salire verso dentro
   private static ushort[] Misura(Copertura forma, int sfuma, bool ancheDentro, byte fuori)
   {
      const double Meta = Tutto / 2.0;
      ushort[] risultato = GC.AllocateUninitializedArray<ushort>(forma.Valori.Length), valori = new ushort[ushort.MaxValue + 1];
      for (int d = 0; d < Limite; d++)
      {
         valori[d] = (ushort)Math.Round(Meta * (Limite - d) / Limite);
      }

      FormaTraccia.Distanze(forma, sfuma, dentro: false, fuori, valori, risultato);
      if (!ancheDentro)
      {
         return risultato;
      }

      int uno = Limite / (sfuma + 2);
      for (int d = 0; d <= ushort.MaxValue; d++)
      {
         valori[d] = d >= Limite ? (ushort)Tutto : (ushort)Math.Min(Tutto, Math.Round(Meta + (Meta * Math.Max(0, d - uno) / ((double)uno * (sfuma + 1)))));
      }

      ushort[] interni = GC.AllocateUninitializedArray<ushort>(forma.Valori.Length);
      FormaTraccia.Distanze(forma, sfuma + 1, dentro: true, fuori, valori, interni);
      _ = Parallel.For(0, forma.Altezza, y =>
      {
         ReadOnlySpan<byte> f = forma.Riga(y);
         Span<ushort> a = risultato.AsSpan(y * f.Length, f.Length), i = interni.AsSpan(y * f.Length, f.Length);
         for (int x = 0; x < f.Length; x++)
         {
            if (f[x] == 255)
            {
               a[x] = i[x];
            }
         }
      });
      return risultato;
   }

   private static void Contrario(ReadOnlySpan<byte> da, Span<byte> a)
   {
      for (int x = 0; x < da.Length; x++)
      {
         a[x] = (byte)(255 - da[x]);
      }
   }

   //Due medie di fila larghe "lato", prima in orizzontale e poi in verticale: insieme danno a ogni punto intorno un peso che cala in linea retta.
   //La somma pesata di un punto si ricava da quella del precedente, quindi il tempo non dipende dalla dimensione. Si arrotonda solo alla fine:
   //la prima passata tiene 16 bit, e le somme stanno sempre in 32
   private static Copertura Sfuma(Copertura forma, int lato, byte fuori) => Sfuma(forma, lato, fuori, null)!;

   //Con "fini" il risultato va lì, con 16 bit per punto
   internal static Copertura? Sfuma(Copertura forma, int lato, byte fuori, ushort[]? fini)
   {
      int larghezza = forma.Larghezza, altezza = forma.Altezza;
      float area = lato * lato;
      ushort[] mezzo = GC.AllocateUninitializedArray<ushort>(larghezza * altezza);
      _ = Parallel.For(0, altezza, () => new byte[larghezza + (lato * 3)], (y, _, lunga) =>
      {
         ReadOnlySpan<byte> da = forma.Riga(y);
         Span<ushort> a = mezzo.AsSpan(y * larghezza, larghezza);
         byte primo = da[0];
         if (da.IndexOfAnyExcept(primo) < 0 && primo == fuori)
         {
            a.Fill((ushort)(primo * 257));
            return lunga;
         }

         int bordo = lato * 2;
         lunga.AsSpan(0, bordo).Fill(fuori);
         da.CopyTo(lunga.AsSpan(bordo));
         lunga.AsSpan(bordo + larghezza).Fill(fuori);
         //Si parte dal punto che non vede ancora il quadro; "passo" è di quanto cambia la somma nel punto dopo
         int somma = fuori * lato * lato, passo = da[0] - fuori;
         float scala = 257 / area;
         for (int x = 1 - lato; x < larghezza; x++)
         {
            somma += passo;
            passo += lunga[bordo + x + lato] - (2 * lunga[bordo + x]) + lunga[bordo + x - lato];
            if (x >= 0)
            {
               a[x] = (ushort)((somma * scala) + 0.5f);
            }
         }

         return lunga;
      }, _ => { });

      Copertura? risultato = fini is null ? new(larghezza, altezza) : null;
      int righe = Math.Max(RigheMinime, (altezza + Environment.ProcessorCount - 1) / Environment.ProcessorCount);
      ushort[] vuota = new ushort[larghezza];
      vuota.AsSpan().Fill((ushort)(fuori * 257));
      _ = Parallel.For(0, (altezza + righe - 1) / righe, n =>
      {
         int prima = n * righe, dopo = Math.Min(altezza, prima + righe);
         uint[] somma = new uint[larghezza], passo = new uint[larghezza];
         ReadOnlySpan<ushort> Riga(int y) => y < 0 || y >= altezza ? vuota : mezzo.AsSpan(y * larghezza, larghezza);
         //Ogni striscia parte da una somma fatta per intero
         for (int k = -lato; k < lato; k++)
         {
            Aggiungi(somma, passo, Riga(prima - 1 + k), Riga(prima + k), (uint)(lato - Math.Abs(k)));
         }

         float scala = 1 / (257 * area);
         for (int y = prima; y < dopo; y++)
         {
            if (risultato is null)
            {
               AvanzaFine(somma, passo, Riga(y + lato), Riga(y), Riga(y - lato), fini.AsSpan(y * larghezza, larghezza), 1 / area);
            }
            else
            {
               Avanza(somma, passo, Riga(y + lato), Riga(y), Riga(y - lato), risultato.Riga(y), scala);
            }
         }
      });
      return risultato;
   }

   //"somma" è quella del punto prima della striscia; "passo" la differenza con quella del primo punto
   private static void Aggiungi(uint[] somma, uint[] passo, ReadOnlySpan<ushort> prima, ReadOnlySpan<ushort> questa, uint peso)
   {
      int x = 0, quanti = Vector<uint>.Count, blocco = Vector<ushort>.Count;
      Span<uint> s = somma, p = passo;
      for (; x <= s.Length - blocco; x += blocco)
      {
         Vector.Widen(new Vector<ushort>(prima[x..]), out Vector<uint> a1, out Vector<uint> a2);
         Vector.Widen(new Vector<ushort>(questa[x..]), out Vector<uint> b1, out Vector<uint> b2);
         (new Vector<uint>(s[x..]) + (a1 * peso)).CopyTo(s[x..]);
         (new Vector<uint>(s[(x + quanti)..]) + (a2 * peso)).CopyTo(s[(x + quanti)..]);
         (new Vector<uint>(p[x..]) + ((b1 - a1) * peso)).CopyTo(p[x..]);
         (new Vector<uint>(p[(x + quanti)..]) + ((b2 - a2) * peso)).CopyTo(p[(x + quanti)..]);
      }

      for (; x < somma.Length; x++)
      {
         somma[x] += prima[x] * peso;
         passo[x] += (questa[x] - (uint)prima[x]) * peso;
      }
   }

   private static void Avanza(uint[] somma, uint[] passo, ReadOnlySpan<ushort> avanti, ReadOnlySpan<ushort> qui, ReadOnlySpan<ushort> dietro, Span<byte> uscita, float scala)
   {
      int x = 0, quanti = Vector<uint>.Count, blocco = Vector<ushort>.Count;
      Vector<float> k = new(scala), mezzo = new(0.5f);
      Span<uint> s = somma, p = passo;
      Span<byte> otto = stackalloc byte[Vector<byte>.Count];
      for (; x <= somma.Length - blocco; x += blocco)
      {
         Vector.Widen(new Vector<ushort>(avanti[x..]), out Vector<uint> a1, out Vector<uint> a2);
         Vector.Widen(new Vector<ushort>(qui[x..]), out Vector<uint> q1, out Vector<uint> q2);
         Vector.Widen(new Vector<ushort>(dietro[x..]), out Vector<uint> d1, out Vector<uint> d2);
         Vector<uint> p1 = new(p[x..]), p2 = new(p[(x + quanti)..]), s1 = new Vector<uint>(s[x..]) + p1, s2 = new Vector<uint>(s[(x + quanti)..]) + p2;
         s1.CopyTo(s[x..]);
         s2.CopyTo(s[(x + quanti)..]);
         (p1 + a1 - q1 - q1 + d1).CopyTo(p[x..]);
         (p2 + a2 - q2 - q2 + d2).CopyTo(p[(x + quanti)..]);
         Vector<uint> v1 = Vector.ConvertToUInt32((Vector.ConvertToSingle(s1) * k) + mezzo), v2 = Vector.ConvertToUInt32((Vector.ConvertToSingle(s2) * k) + mezzo);
         Vector<ushort> v = Vector.Narrow(v1, v2);
         Vector.Narrow(v, v).CopyTo(otto);
         otto[..blocco].CopyTo(uscita[x..]);
      }

      for (; x < somma.Length; x++)
      {
         s[x] += p[x];
         p[x] = p[x] + avanti[x] - (2u * qui[x]) + dietro[x];
         uscita[x] = (byte)((s[x] * scala) + 0.5f);
      }
   }

   //Come Avanza, con 16 bit in uscita
   private static void AvanzaFine(uint[] somma, uint[] passo, ReadOnlySpan<ushort> avanti, ReadOnlySpan<ushort> qui, ReadOnlySpan<ushort> dietro, Span<ushort> uscita, float scala)
   {
      int x = 0, quanti = Vector<uint>.Count, blocco = Vector<ushort>.Count;
      Vector<float> k = new(scala), mezzo = new(0.5f);
      Span<uint> s = somma, p = passo;
      for (; x <= somma.Length - blocco; x += blocco)
      {
         Vector.Widen(new Vector<ushort>(avanti[x..]), out Vector<uint> a1, out Vector<uint> a2);
         Vector.Widen(new Vector<ushort>(qui[x..]), out Vector<uint> q1, out Vector<uint> q2);
         Vector.Widen(new Vector<ushort>(dietro[x..]), out Vector<uint> d1, out Vector<uint> d2);
         Vector<uint> p1 = new(p[x..]), p2 = new(p[(x + quanti)..]), s1 = new Vector<uint>(s[x..]) + p1, s2 = new Vector<uint>(s[(x + quanti)..]) + p2;
         s1.CopyTo(s[x..]);
         s2.CopyTo(s[(x + quanti)..]);
         (p1 + a1 - q1 - q1 + d1).CopyTo(p[x..]);
         (p2 + a2 - q2 - q2 + d2).CopyTo(p[(x + quanti)..]);
         Vector<uint> v1 = Vector.ConvertToUInt32((Vector.ConvertToSingle(s1) * k) + mezzo), v2 = Vector.ConvertToUInt32((Vector.ConvertToSingle(s2) * k) + mezzo);
         Vector.Narrow(v1, v2).CopyTo(uscita[x..]);
      }

      for (; x < somma.Length; x++)
      {
         s[x] += p[x];
         p[x] = p[x] + avanti[x] - (2u * qui[x]) + dietro[x];
         uscita[x] = (ushort)((s[x] * scala) + 0.5f);
      }
   }
}
