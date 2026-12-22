using System.Buffers.Binary;
using System.IO.Compression;
using SkiaSharp;
using static ARPhoto.Servizi.Salvataggio.Opz;

namespace ARPhoto.Servizi.Salvataggio;

/// <summary>
/// PNG scritto in proprio, per usare tutti i core: il filtro di ogni riga si sceglie in parallelo e i dati filtrati
/// si comprimono a blocchi indipendenti, cuciti in un solo flusso zlib (ogni blocco chiude il suo pezzo allineato al byte,
/// come fanno i compressori paralleli). Così anche il file più piccolo si salva in pochi secondi.
/// Interlacciato: i sette passaggi standard (Adam7), filtrati e compressi allo stesso modo.
/// </summary>
internal static class FormatoPng
{
   //Dimensione di un blocco da comprimere: abbastanza grande da non perdere quasi nulla ai bordi
   private const int Blocco = 1 << 21;

   //Massimo per un blocco IDAT nel file
   private const int MassimoIdat = 1 << 23;

   //Passaggi Adam7: colonna e riga di partenza, passo orizzontale e verticale
   private static readonly (int X, int Y, int Dx, int Dy)[] Adam7 =
      [(0, 0, 8, 8), (4, 0, 8, 8), (0, 4, 4, 8), (2, 0, 4, 4), (0, 2, 2, 4), (1, 0, 2, 2), (0, 1, 1, 2)];

   private static readonly uint[] TabellaCrc = CreaTabellaCrc();

   public static OpzioniFormato Opzioni(ImmagineDaSalvare immagine, string percorso)
   {
      OpzioneScelta dimensione = Scelta("dimensione", T("png.dimensione", "Dimensione del file"), "minima",
         V("grande", "png.grande", "File grande (salvataggio più veloce)"),
         V("media", "png.media", "File medio (salvataggio medio)"),
         V("minima", "png.minima", "File più piccolo (salvataggio più lento)"));
      return new OpzioniFormato("PNG",
      [
         new(T("png.dimensione", "Dimensione del file"), dimensione,
            Casella("interlacciato", T("interlacciato", "Interlacciato (si vede mentre si carica)"), false))
      ]);
   }

   public static byte[] Scrivi(ImmagineDaSalvare immagine, OpzioniFormato? opzioni, string percorso)
   {
      bool alfa = immagine.Trasparente;
      int bpp = alfa ? 4 : 3;
      byte[] pixel = alfa ? immagine.Rgba : immagine.Rgb(SKColors.White);
      bool interlacciato = opzioni?.Casella("interlacciato") == true;
      (CompressionLevel livello, bool adattivo) = (opzioni?.Scelta("dimensione") ?? "minima") switch
      {
         "grande" => (CompressionLevel.Fastest, false),
         "media" => (CompressionLevel.Optimal, true),
         _ => (CompressionLevel.SmallestSize, true)
      };

      byte[] filtrati = Filtra(pixel, immagine.Larghezza, immagine.Altezza, bpp, interlacciato, adattivo);
      byte[] compressi = Comprimi(filtrati, livello);

      using MemoryStream file = new(compressi.Length + 1024);
      file.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);

      byte[] ihdr = new byte[13];
      BinaryPrimitives.WriteInt32BigEndian(ihdr, immagine.Larghezza);
      BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4), immagine.Altezza);
      ihdr[8] = 8;
      ihdr[9] = (byte)(alfa ? 6 : 2);
      ihdr[12] = (byte)(interlacciato ? 1 : 0);
      ScriviChunk(file, "IHDR", ihdr);

      //Risoluzione in pixel per metro
      byte[] phys = new byte[9];
      uint perMetro = (uint)Math.Round(immagine.Ppi / 0.0254);
      BinaryPrimitives.WriteUInt32BigEndian(phys, perMetro);
      BinaryPrimitives.WriteUInt32BigEndian(phys.AsSpan(4), perMetro);
      phys[8] = 1;
      ScriviChunk(file, "pHYs", phys);

      for (int inizio = 0; inizio < compressi.Length; inizio += MassimoIdat)
      {
         ScriviChunk(file, "IDAT", compressi.AsSpan(inizio, Math.Min(MassimoIdat, compressi.Length - inizio)));
      }

      ScriviChunk(file, "IEND", []);
      return file.ToArray();
   }

   #region Filtri

   //Le righe di ogni immagine (o di ogni passaggio Adam7), ognuna col suo byte di filtro davanti
   private static byte[] Filtra(byte[] pixel, int larghezza, int altezza, int bpp, bool interlacciato, bool adattivo)
   {
      List<(byte[] Dati, int L, int A)> parti = [];
      if (!interlacciato)
      {
         parti.Add((pixel, larghezza, altezza));
      }
      else
      {
         foreach ((int x0, int y0, int dx, int dy) in Adam7)
         {
            int l = (larghezza - x0 + dx - 1) / dx;
            int a = (altezza - y0 + dy - 1) / dy;
            if (l <= 0 || a <= 0)
            {
               continue;
            }

            byte[] passaggio = new byte[l * a * bpp];
            _ = Parallel.For(0, a, r =>
            {
               int origine = (((y0 + (r * dy)) * larghezza) + x0) * bpp;
               int destinazione = r * l * bpp;
               for (int c = 0; c < l; c++, origine += dx * bpp, destinazione += bpp)
               {
                  Buffer.BlockCopy(pixel, origine, passaggio, destinazione, bpp);
               }
            });
            parti.Add((passaggio, l, a));
         }
      }

      long totale = parti.Sum(p => (long)p.A * (1 + (p.L * bpp)));
      byte[] uscita = new byte[totale];
      long posizione = 0;
      foreach ((byte[] dati, int l, int a) in parti)
      {
         int riga = l * bpp;
         long base_ = posizione;
         _ = Parallel.For(0, a, () => new byte[5 * riga], (r, _, prove) =>
         {
            FiltraRiga(dati, r, riga, bpp, adattivo, prove, uscita.AsSpan((int)(base_ + ((long)r * (riga + 1))), riga + 1));
            return prove;
         }, _ => { });
         posizione += (long)a * (riga + 1);
      }

      return uscita;
   }

   //Prova i cinque filtri e tiene quello con la somma più bassa dei valori (letti con segno): di solito comprime meglio
   private static void FiltraRiga(byte[] dati, int r, int riga, int bpp, bool adattivo, byte[] prove, Span<byte> uscita)
   {
      ReadOnlySpan<byte> corrente = dati.AsSpan(r * riga, riga);
      ReadOnlySpan<byte> sopra = r > 0 ? dati.AsSpan((r - 1) * riga, riga) : default;
      if (!adattivo)
      {
         //Sub: veloce e quasi sempre meglio di nessun filtro
         uscita[0] = 1;
         Applica(1, corrente, sopra, bpp, uscita[1..]);
         return;
      }

      int migliore = 0;
      long somma = long.MaxValue;
      for (int f = 0; f < 5; f++)
      {
         Span<byte> prova = prove.AsSpan(f * riga, riga);
         Applica(f, corrente, sopra, bpp, prova);
         long s = 0;
         foreach (byte b in prova)
         {
            s += b < 128 ? b : 256 - b;
         }

         if (s < somma)
         {
            (somma, migliore) = (s, f);
         }
      }

      uscita[0] = (byte)migliore;
      prove.AsSpan(migliore * riga, riga).CopyTo(uscita[1..]);
   }

   private static void Applica(int filtro, ReadOnlySpan<byte> corrente, ReadOnlySpan<byte> sopra, int bpp, Span<byte> uscita)
   {
      bool haSopra = !sopra.IsEmpty;
      for (int i = 0; i < corrente.Length; i++)
      {
         int a = i >= bpp ? corrente[i - bpp] : 0;
         int b = haSopra ? sopra[i] : 0;
         int c = haSopra && i >= bpp ? sopra[i - bpp] : 0;
         int predetto = filtro switch
         {
            1 => a,
            2 => b,
            3 => (a + b) >> 1,
            4 => Paeth(a, b, c),
            _ => 0
         };
         uscita[i] = (byte)(corrente[i] - predetto);
      }
   }

   private static int Paeth(int a, int b, int c)
   {
      int p = a + b - c;
      int pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
      return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
   }

   #endregion

   #region Compressione

   //Flusso zlib: intestazione, i blocchi compressi in parallelo uno dopo l'altro, controllo Adler-32
   private static byte[] Comprimi(byte[] dati, CompressionLevel livello)
   {
      int blocchi = Math.Max(1, (int)((dati.LongLength + Blocco - 1) / Blocco));
      byte[][] pezzi = new byte[blocchi][];
      _ = Parallel.For(0, blocchi, i =>
      {
         int inizio = i * Blocco;
         int lunghezza = (int)Math.Min(Blocco, dati.LongLength - inizio);
         bool ultimo = i == blocchi - 1;
         using MemoryStream uscita = new();
         DeflateStream deflate = new(uscita, livello, leaveOpen: true);
         deflate.Write(dati, inizio, lunghezza);
         if (ultimo)
         {
            deflate.Dispose();
            pezzi[i] = uscita.ToArray();
         }
         else
         {
            //Svuotamento sincrono: il pezzo finisce allineato al byte e senza blocco finale, pronto per essere seguito da altri
            deflate.Flush();
            pezzi[i] = uscita.ToArray();
            deflate.Dispose();
         }
      });

      long totale = 2 + pezzi.Sum(p => (long)p.Length) + 4;
      byte[] zlib = new byte[totale];
      zlib[0] = 0x78;
      zlib[1] = 0xDA;
      long posizione = 2;
      foreach (byte[] pezzo in pezzi)
      {
         Buffer.BlockCopy(pezzo, 0, zlib, (int)posizione, pezzo.Length);
         posizione += pezzo.Length;
      }

      BinaryPrimitives.WriteUInt32BigEndian(zlib.AsSpan((int)posizione), Adler32(dati));
      return zlib;
   }

   private static uint Adler32(byte[] dati)
   {
      const uint Modulo = 65521;
      uint a = 1, b = 0;
      int i = 0;
      while (i < dati.Length)
      {
         //5552 byte al massimo prima del modulo, perché b non superi 32 bit
         int fine = Math.Min(dati.Length, i + 5552);
         for (; i < fine; i++)
         {
            a += dati[i];
            b += a;
         }

         a %= Modulo;
         b %= Modulo;
      }

      return (b << 16) | a;
   }

   #endregion

   #region Chunk

   private static void ScriviChunk(Stream file, string tipo, ReadOnlySpan<byte> dati)
   {
      Span<byte> testa = stackalloc byte[8];
      BinaryPrimitives.WriteInt32BigEndian(testa, dati.Length);
      for (int i = 0; i < 4; i++)
      {
         testa[4 + i] = (byte)tipo[i];
      }

      file.Write(testa);
      file.Write(dati);
      uint crc = Crc(0xFFFFFFFF, testa[4..]);
      crc = Crc(crc, dati) ^ 0xFFFFFFFF;
      Span<byte> coda = stackalloc byte[4];
      BinaryPrimitives.WriteUInt32BigEndian(coda, crc);
      file.Write(coda);
   }

   private static uint Crc(uint crc, ReadOnlySpan<byte> dati)
   {
      foreach (byte b in dati)
      {
         crc = TabellaCrc[(crc ^ b) & 0xFF] ^ (crc >> 8);
      }

      return crc;
   }

   private static uint[] CreaTabellaCrc()
   {
      uint[] tabella = new uint[256];
      for (uint n = 0; n < 256; n++)
      {
         uint c = n;
         for (int k = 0; k < 8; k++)
         {
            c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
         }

         tabella[n] = c;
      }

      return tabella;
   }

   #endregion
}
