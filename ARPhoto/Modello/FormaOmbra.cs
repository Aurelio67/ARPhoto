using System.Numerics;

namespace ARPhoto.Modello;

/// <summary>
/// La forma di un'ombra, sfumata e non ancora spostata: così cambiando angolo e distanza non si rifà. È più grande del quadro di <paramref name="Margine"/> punti
/// per lato, dove la sfumatura esce; oltre, vale quanto sul bordo
/// </summary>
public sealed record FormaOmbra(Copertura Valori, int Margine)
{
   private const int RigheMinime = 64;

   /// <summary>L'ombra di una forma. Prima si allarga di una parte della dimensione, poi si sfuma con quello che ne resta</summary>
   /// <param name="estensione">La parte che allarga, da 0 a 1</param>
   /// <param name="dentro">L'ombra interna: quella di tutto ciò che sta fuori dalla forma</param>
   /// <param name="intorno">Quanto la forma è coperta fuori dal quadro</param>
   public static FormaOmbra Crea(Copertura forma, double dimensione, double estensione, bool dentro, byte intorno = 0)
   {
      int allarga = Intero(dimensione * estensione), sfuma = Math.Max(0, Intero(dimensione) - allarga), margine = allarga + sfuma + 2;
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

      return new(sfuma > 0 ? Sfuma(valori, Math.Max(2, sfuma), fuori) : valori, margine);

      static int Intero(double valore) => (int)Math.Round(valore, MidpointRounding.AwayFromZero);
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
   private static Copertura Sfuma(Copertura forma, int lato, byte fuori)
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

      Copertura risultato = new(larghezza, altezza);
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
            Avanza(somma, passo, Riga(y + lato), Riga(y), Riga(y - lato), risultato.Riga(y), scala);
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
}
