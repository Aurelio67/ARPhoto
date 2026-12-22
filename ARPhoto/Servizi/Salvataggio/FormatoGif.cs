using System.Buffers.Binary;
using ImageMagick;
using SkiaSharp;
using static ARPhoto.Servizi.Salvataggio.Opz;

namespace ARPhoto.Servizi.Salvataggio;

/// <summary>
/// GIF: conversione in colore indicizzato (tavolozza, colori forzati, trasparenza, mascherino, retinatura) e scrittura
/// con la compressione LZW, anche interlacciata
/// </summary>
internal static class FormatoGif
{
   //Ultima tavolozza usata, per la voce "Precedente"
   private static SKColor[]? _precedente;

   public static OpzioniFormato Opzioni(ImmagineDaSalvare immagine, string percorso)
   {
      int colori = ContaColori(immagine, 257);
      bool esattaPossibile = colori <= (immagine.Trasparente ? 255 : 256);
      OpzioneScelta tavolozza = Elenco("tavolozza", T("gif.tavolozza", "Tavolozza"), esattaPossibile ? "esatta" : "localeSelettiva",
         V("esatta", "gif.esatta", "Esatta", attivaSe: () => esattaPossibile),
         V("sistemaMac", "gif.sistemaMac", "Sistema (Mac OS)"),
         V("sistemaWindows", "gif.sistemaWindows", "Sistema (Windows)"),
         V("web", "gif.web", "Web"),
         V("uniforme", "gif.uniforme", "Uniforme"),
         V("localePercettiva", "gif.localePercettiva", "Locale (percettiva)"),
         V("localeSelettiva", "gif.localeSelettiva", "Locale (selettiva)"),
         V("localeAdattiva", "gif.localeAdattiva", "Locale (adattiva)"),
         V("masterPercettiva", "gif.masterPercettiva", "Principale (percettiva)", "file.automate.batch"),
         V("masterSelettiva", "gif.masterSelettiva", "Principale (selettiva)", "file.automate.batch"),
         V("masterAdattiva", "gif.masterAdattiva", "Principale (adattiva)", "file.automate.batch"),
         V("personale", "gif.personale", "Personale…", "image.mode.tabellaColori"),
         V("precedente", "gif.precedente", "Precedente", attivaSe: () => _precedente is not null));
      bool locale() => tavolozza.Valore is "uniforme" or "localePercettiva" or "localeSelettiva" or "localeAdattiva";
      OpzioneNumero numero = new("colori", T("gif.colori", "Colori"), 2, 256, 256) { AttivaSe = locale };
      OpzioneCasella trasparenza = new("trasparenza", T("gif.trasparenza", "Trasparenza"), true) { AttivaSe = () => immagine.Trasparente };
      bool nonEsatta() => tavolozza.Valore != "esatta";
      OpzioneScelta retinatura = new("retinatura", T("gif.retinatura", "Retinatura"),
      [
         V("nessuna", "gif.nessuna", "Nessuna"),
         V("diffusione", "gif.diffusione", "Diffusione"),
         V("pattern", "gif.pattern", "Pattern"),
         V("disturbo", "gif.disturbo", "Disturbo")
      ], "diffusione", comeElenco: true) { AttivaSe = nonEsatta };
      return new OpzioniFormato("GIF",
      [
         new(T("gif.conversione", "Tavolozza"), tavolozza, numero,
            new OpzioneScelta("forzati", T("gif.forzati", "Colori forzati"),
            [
               V("nessuno", "gif.forzati.nessuno", "Nessuno"),
               V("biancoNero", "gif.forzati.biancoNero", "Bianco e nero"),
               V("primari", "gif.forzati.primari", "Primari"),
               V("web", "gif.forzati.web", "Web"),
               V("personale", "gif.forzati.personale", "Personale…", "image.mode.tabellaColori")
            ], "biancoNero", comeElenco: true) { AttivaSe = nonEsatta },
            trasparenza),
         new(T("gif.opzioni", "Opzioni"),
            Mascherino(conNessuno: true, conGrigioWeb: true, attivaSe: () => immagine.Trasparente),
            retinatura,
            new OpzioneNumero("quantita", T("gif.quantita", "Quantità"), 0, 100, 75) { Unita = "%", AttivaSe = () => nonEsatta() && retinatura.Valore == "diffusione" },
            new OpzioneCasella("conservaEsatti", T("gif.conservaEsatti", "Conserva i colori esatti"), false) { AttivaSe = () => nonEsatta() && retinatura.Valore == "diffusione" },
            Casella("interlacciato", T("interlacciato", "Interlacciato (si vede mentre si carica)"), false))
      ])
      {
         Avviso = colori > 256
            ? T("gif.piuDi256", "Il documento ha più di 256 colori: la tavolozza li riduce.")
            : Localizzazione.Lingua.Istanza.F("formati.gif.coloriEsatti", colori)
      };
   }

   public static byte[] Scrivi(ImmagineDaSalvare immagine, OpzioniFormato? opzioni, string percorso)
   {
      int l = immagine.Larghezza;
      int a = immagine.Altezza;
      if (l > ushort.MaxValue || a > ushort.MaxValue)
      {
         throw new ImmagineNonSalvataException(T("gif.troppoGrande", "un GIF non supera i 65535 pixel per lato"));
      }

      //1. Pixel coprenti e trasparenti secondo la trasparenza e il mascherino
      bool trasparenza = immagine.Trasparente && (opzioni is null || opzioni.Casella("trasparenza"));
      string mascherino = opzioni?.Scelta("mascherino") ?? "nessuno";
      SKColor fondo = ColoreMascherino(opzioni);
      byte[] rgba = immagine.Rgba;
      byte[] rgb = new byte[l * a * 3];
      bool[] vuoto = new bool[l * a];
      for (int i = 0; i < l * a; i++)
      {
         int alfa = rgba[i * 4 + 3];
         if (trasparenza && (alfa == 0 || (mascherino == "nessuno" && alfa < 128)))
         {
            vuoto[i] = true;
            continue;
         }

         if (mascherino == "nessuno" && trasparenza)
         {
            alfa = 255;
         }

         for (int c = 0; c < 3; c++)
         {
            int fondoC = c == 0 ? fondo.Red : c == 1 ? fondo.Green : fondo.Blue;
            rgb[i * 3 + c] = (byte)((rgba[i * 4 + c] * alfa + fondoC * (255 - alfa) + 127) / 255);
         }
      }

      //2. Tavolozza
      int massimo = trasparenza ? 255 : 256;
      string tipo = opzioni?.Scelta("tavolozza") is { Length: > 0 } t ? t : "localeSelettiva";
      SKColor[] forzati = (opzioni?.Scelta("forzati") ?? "nessuno") switch
      {
         "biancoNero" => [SKColors.Black, SKColors.White],
         "primari" => [SKColors.Black, SKColors.White, new(255, 0, 0), new(0, 255, 0), new(0, 0, 255), new(0, 255, 255), new(255, 0, 255), new(255, 255, 0)],
         "web" => Cubo(6),
         _ => []
      };
      if (tipo == "esatta")
      {
         forzati = [];
      }

      int richiesti = Math.Clamp(opzioni?.Numero("colori") ?? 256, 2, massimo);
      SKColor[] tavolozza = tipo switch
      {
         "esatta" => ColoriEsatti(rgb, vuoto, massimo) ?? Adattiva(rgb, vuoto, massimo, ColorSpace.sRGB),
         "sistemaMac" => TavolozzaMac(),
         "sistemaWindows" => TavolozzaWindows(),
         "web" => Cubo(6),
         "uniforme" => Uniforme(richiesti),
         "precedente" when _precedente is not null => _precedente,
         "localePercettiva" => Adattiva(rgb, vuoto, Math.Max(1, richiesti - forzati.Length), ColorSpace.Lab),
         "localeAdattiva" => Adattiva(rgb, vuoto, Math.Max(1, richiesti - forzati.Length), ColorSpace.sRGB),
         _ => Selettiva(Adattiva(rgb, vuoto, Math.Max(1, richiesti - forzati.Length), ColorSpace.Lab))
      };
      tavolozza = [.. forzati.Concat(tavolozza).Distinct().Take(massimo)];
      _precedente = tavolozza;

      //3. Indici, con la retinatura
      byte[] indici = Indicizza(rgb, vuoto, l, a, tavolozza, tipo == "esatta" ? "nessuna" : opzioni?.Scelta("retinatura") ?? "diffusione",
         (opzioni?.Numero("quantita") ?? 75) / 100.0, opzioni?.Casella("conservaEsatti") == true, trasparenza ? tavolozza.Length : -1);
      int colori = tavolozza.Length + (trasparenza ? 1 : 0);
      return Codifica(l, a, tavolozza, indici, trasparenza ? tavolozza.Length : -1, opzioni?.Casella("interlacciato") == true, colori);
   }

   #region Tavolozze

   /// <summary>Quanti colori diversi ha il documento (si ferma a <paramref name="limite"/>)</summary>
   private static int ContaColori(ImmagineDaSalvare immagine, int limite)
   {
      HashSet<int> colori = [];
      byte[] p = immagine.Rgba;
      for (int i = 0; i < p.Length; i += 4)
      {
         if (p[i + 3] == 0)
         {
            continue;
         }

         if (colori.Add((p[i] << 16) | (p[i + 1] << 8) | p[i + 2]) && colori.Count >= limite)
         {
            break;
         }
      }

      return colori.Count;
   }

   private static SKColor[]? ColoriEsatti(byte[] rgb, bool[] vuoto, int massimo)
   {
      HashSet<int> colori = [];
      for (int i = 0; i < vuoto.Length; i++)
      {
         if (!vuoto[i] && colori.Add((rgb[i * 3] << 16) | (rgb[i * 3 + 1] << 8) | rgb[i * 3 + 2]) && colori.Count > massimo)
         {
            return null;
         }
      }

      return colori.Count == 0 ? [SKColors.White] : [.. colori.Order().Select(c => new SKColor((byte)(c >> 16), (byte)(c >> 8), (byte)c))];
   }

   //Tavolozza ottimizzata sull'immagine (quantizzazione di Magick su un campione di al più un milione di pixel)
   private static SKColor[] Adattiva(byte[] rgb, bool[] vuoto, int colori, ColorSpace spazio)
   {
      int passo = Math.Max(1, (int)Math.Sqrt(vuoto.Length / 1_000_000.0));
      List<byte> campione = [];
      for (int i = 0; i < vuoto.Length; i += passo)
      {
         if (!vuoto[i])
         {
            campione.Add(rgb[i * 3]);
            campione.Add(rgb[i * 3 + 1]);
            campione.Add(rgb[i * 3 + 2]);
         }
      }

      if (campione.Count == 0)
      {
         return [SKColors.White];
      }

      int pixel = campione.Count / 3;
      using MagickImage immagine = new();
      immagine.ReadPixels([.. campione], new PixelReadSettings((uint)pixel, 1, StorageType.Char, PixelMapping.RGB));
      _ = immagine.Quantize(new QuantizeSettings { Colors = (uint)Math.Clamp(colori, 1, 256), ColorSpace = spazio, DitherMethod = DitherMethod.No });
      if (immagine.ColorSpace != ColorSpace.sRGB)
      {
         //La quantizzazione in Lab lascia i pixel in Lab: si torna in RGB prima di leggere i colori
         immagine.ColorSpace = ColorSpace.sRGB;
      }

      HashSet<SKColor> risultato = [];
      using IPixelCollection<byte> valori = immagine.GetPixels();
      byte[] dati = valori.ToByteArray(PixelMapping.RGB) ?? [];
      for (int i = 0; i + 2 < dati.Length; i += 3)
      {
         _ = risultato.Add(new SKColor(dati[i], dati[i + 1], dati[i + 2]));
      }

      return [.. risultato];
   }

   //Selettiva: come l'adattiva, ma i colori molto vicini a un colore web diventano quel colore (restano esatti nei browser)
   private static SKColor[] Selettiva(SKColor[] tavolozza) =>
   [
      .. tavolozza.Select(c =>
      {
         byte Web(byte v)
         {
            int vicino = (int)Math.Round(v / 51.0) * 51;
            return Math.Abs(vicino - v) <= 6 ? (byte)vicino : v;
         }

         return new SKColor(Web(c.Red), Web(c.Green), Web(c.Blue));
      }).Distinct()
   ];

   //Cubo di colori con n livelli per canale (6 livelli: i 216 colori web)
   private static SKColor[] Cubo(int livelli)
   {
      List<SKColor> colori = [];
      for (int r = 0; r < livelli; r++)
      {
         for (int g = 0; g < livelli; g++)
         {
            for (int b = 0; b < livelli; b++)
            {
               colori.Add(new SKColor(Livello(r), Livello(g), Livello(b)));
            }
         }
      }

      return [.. colori];
      byte Livello(int i) => (byte)Math.Round(i * 255.0 / (livelli - 1));
   }

   //Uniforme: il cubo più grande che sta nel numero di colori
   private static SKColor[] Uniforme(int colori)
   {
      int livelli = 2;
      while ((livelli + 1) * (livelli + 1) * (livelli + 1) <= colori)
      {
         livelli++;
      }

      return Cubo(livelli);
   }

   //Tavolozza di sistema del Mac a 8 bit: il cubo web dal bianco al nero e quattro rampe di 10 toni (rosso, verde, blu, grigio)
   private static SKColor[] TavolozzaMac()
   {
      List<SKColor> colori = [.. Cubo(6).Reverse()];
      byte[] toni = [0xEE, 0xDD, 0xBB, 0xAA, 0x88, 0x77, 0x55, 0x44, 0x22, 0x11];
      colori.AddRange(toni.Select(v => new SKColor(v, 0, 0)));
      colori.AddRange(toni.Select(v => new SKColor(0, v, 0)));
      colori.AddRange(toni.Select(v => new SKColor(0, 0, v)));
      colori.AddRange(toni.Select(v => new SKColor(v, v, v)));
      return [.. colori];
   }

   //Tavolozza di sistema di Windows: i 20 colori fissi, il cubo web e i grigi che mancano per arrivare a 256
   private static SKColor[] TavolozzaWindows()
   {
      uint[] fissi =
      [
         0x000000, 0x800000, 0x008000, 0x808000, 0x000080, 0x800080, 0x008080, 0xC0C0C0, 0xC0DCC0, 0xA6CAF0,
         0xFFFBF0, 0xA0A0A4, 0x808080, 0xFF0000, 0x00FF00, 0xFFFF00, 0x0000FF, 0xFF00FF, 0x00FFFF, 0xFFFFFF
      ];
      List<SKColor> colori = [.. fissi.Select(c => new SKColor((byte)(c >> 16), (byte)(c >> 8), (byte)c))];
      colori.AddRange(Cubo(6).Where(c => !colori.Contains(c)));
      for (int g = 8; colori.Count < 256 && g < 256; g += 8)
      {
         SKColor grigio = new((byte)g, (byte)g, (byte)g);
         if (!colori.Contains(grigio))
         {
            colori.Add(grigio);
         }
      }

      return [.. colori.Take(256)];
   }

   #endregion

   #region Indici e retinatura

   private static byte[] Indicizza(byte[] rgb, bool[] vuoto, int l, int a, SKColor[] tavolozza, string retinatura, double quantita,
      bool conservaEsatti, int indiceVuoto)
   {
      Dictionary<int, byte> esatti = [];
      for (int i = 0; i < tavolozza.Length; i++)
      {
         _ = esatti.TryAdd((tavolozza[i].Red << 16) | (tavolozza[i].Green << 8) | tavolozza[i].Blue, (byte)i);
      }

      //Colore più vicino, con una tabella a 6 bit per canale riempita man mano
      short[] tabella = new short[64 * 64 * 64];
      Array.Fill(tabella, (short)-1);
      byte Vicino(int r, int g, int b)
      {
         r = Math.Clamp(r, 0, 255);
         g = Math.Clamp(g, 0, 255);
         b = Math.Clamp(b, 0, 255);
         if (esatti.TryGetValue((r << 16) | (g << 8) | b, out byte esatto))
         {
            return esatto;
         }

         int chiave = ((r >> 2) << 12) | ((g >> 2) << 6) | (b >> 2);
         if (tabella[chiave] >= 0)
         {
            return (byte)tabella[chiave];
         }

         int migliore = 0;
         long distanza = long.MaxValue;
         int cr = (r & ~3) + 2, cg = (g & ~3) + 2, cb = (b & ~3) + 2;
         for (int i = 0; i < tavolozza.Length; i++)
         {
            int dr = tavolozza[i].Red - cr, dg = tavolozza[i].Green - cg, db = tavolozza[i].Blue - cb;
            long d = (2L * dr * dr) + (4L * dg * dg) + (3L * db * db);
            if (d < distanza)
            {
               distanza = d;
               migliore = i;
            }
         }

         tabella[chiave] = (short)migliore;
         return (byte)migliore;
      }

      byte[] indici = new byte[l * a];
      int[,] bayer = { { 0, 32, 8, 40, 2, 34, 10, 42 }, { 48, 16, 56, 24, 50, 18, 58, 26 }, { 12, 44, 4, 36, 14, 46, 6, 38 }, { 60, 28, 52, 20, 62, 30, 54, 22 },
         { 3, 35, 11, 43, 1, 33, 9, 41 }, { 51, 19, 59, 27, 49, 17, 57, 25 }, { 15, 47, 7, 39, 13, 45, 5, 37 }, { 63, 31, 55, 23, 61, 29, 53, 21 } };
      Random caso = new(1);
      float[] errore = retinatura == "diffusione" ? new float[(l + 2) * 2 * 3] : [];
      for (int y = 0; y < a; y++)
      {
         if (errore.Length > 0)
         {
            //Due righe di errore: quella corrente e la successiva
            Array.Copy(errore, (l + 2) * 3, errore, 0, (l + 2) * 3);
            Array.Clear(errore, (l + 2) * 3, (l + 2) * 3);
         }

         for (int x = 0; x < l; x++)
         {
            int i = y * l + x;
            if (vuoto[i])
            {
               indici[i] = (byte)indiceVuoto;
               continue;
            }

            int r = rgb[i * 3], g = rgb[i * 3 + 1], b = rgb[i * 3 + 2];
            switch (retinatura)
            {
               case "pattern":
               {
                  int soglia = bayer[y & 7, x & 7] - 32;
                  indici[i] = Vicino(r + soglia, g + soglia, b + soglia);
                  break;
               }

               case "disturbo":
                  indici[i] = Vicino(r + caso.Next(-24, 25), g + caso.Next(-24, 25), b + caso.Next(-24, 25));
                  break;

               case "diffusione":
               {
                  if (conservaEsatti && esatti.TryGetValue((r << 16) | (g << 8) | b, out byte esatto))
                  {
                     indici[i] = esatto;
                     break;
                  }

                  int e = (x + 1) * 3;
                  float fr = r + errore[e], fg = g + errore[e + 1], fb = b + errore[e + 2];
                  byte scelto = Vicino((int)Math.Round(fr), (int)Math.Round(fg), (int)Math.Round(fb));
                  indici[i] = scelto;
                  float[] resto = [(float)((fr - tavolozza[scelto].Red) * quantita), (float)((fg - tavolozza[scelto].Green) * quantita), (float)((fb - tavolozza[scelto].Blue) * quantita)];
                  int sotto = (l + 2) * 3;
                  for (int c = 0; c < 3; c++)
                  {
                     errore[e + 3 + c] += resto[c] * 7 / 16;
                     errore[sotto + e - 3 + c] += resto[c] * 3 / 16;
                     errore[sotto + e + c] += resto[c] * 5 / 16;
                     errore[sotto + e + 3 + c] += resto[c] * 1 / 16;
                  }

                  break;
               }

               default:
                  indici[i] = Vicino(r, g, b);
                  break;
            }
         }
      }

      return indici;
   }

   #endregion

   #region Scrittura GIF

   private static byte[] Codifica(int l, int a, SKColor[] tavolozza, byte[] indici, int trasparente, bool interlacciato, int colori)
   {
      int bit = 1;
      while ((1 << bit) < colori)
      {
         bit++;
      }

      using MemoryStream file = new();
      file.Write("GIF89a"u8);
      Span<byte> schermo = stackalloc byte[7];
      BinaryPrimitives.WriteUInt16LittleEndian(schermo, (ushort)l);
      BinaryPrimitives.WriteUInt16LittleEndian(schermo[2..], (ushort)a);
      schermo[4] = (byte)(0x80 | ((bit - 1) << 4) | (bit - 1));
      file.Write(schermo);
      for (int i = 0; i < 1 << bit; i++)
      {
         SKColor c = i < tavolozza.Length ? tavolozza[i] : SKColors.Black;
         file.WriteByte(c.Red);
         file.WriteByte(c.Green);
         file.WriteByte(c.Blue);
      }

      if (trasparente >= 0)
      {
         file.Write([0x21, 0xF9, 0x04, 0x01, 0x00, 0x00, (byte)trasparente, 0x00]);
      }

      Span<byte> descrittore = stackalloc byte[10];
      descrittore[0] = 0x2C;
      BinaryPrimitives.WriteUInt16LittleEndian(descrittore[5..], (ushort)l);
      BinaryPrimitives.WriteUInt16LittleEndian(descrittore[7..], (ushort)a);
      descrittore[9] = (byte)(interlacciato ? 0x40 : 0);
      file.Write(descrittore);

      byte[] ordinati = interlacciato ? Interlaccia(indici, l, a) : indici;
      int minimo = Math.Max(2, bit);
      file.WriteByte((byte)minimo);
      Lzw(file, ordinati, minimo);
      file.WriteByte(0x3B);
      return file.ToArray();
   }

   //Righe nell'ordine delle quattro passate: ogni 8 da 0, ogni 8 da 4, ogni 4 da 2, ogni 2 da 1
   private static byte[] Interlaccia(byte[] indici, int l, int a)
   {
      byte[] risultato = new byte[indici.Length];
      int destinazione = 0;
      foreach ((int inizio, int passo) in new[] { (0, 8), (4, 8), (2, 4), (1, 2) })
      {
         for (int y = inizio; y < a; y += passo)
         {
            Array.Copy(indici, y * l, risultato, destinazione, l);
            destinazione += l;
         }
      }

      return risultato;
   }

   //Compressione LZW del GIF a lunghezza di codice variabile, in blocchi di al più 255 byte
   private static void Lzw(Stream file, byte[] dati, int minimo)
   {
      int pulisci = 1 << minimo;
      int fine = pulisci + 1;
      Dictionary<int, int> dizionario = new(5000);
      int prossimo = fine + 1;
      int lunghezza = minimo + 1;
      byte[] blocco = new byte[256];
      int inBlocco = 0;
      int accumulo = 0;
      int bitAccumulati = 0;

      void Emetti(int codice)
      {
         accumulo |= codice << bitAccumulati;
         bitAccumulati += lunghezza;
         while (bitAccumulati >= 8)
         {
            blocco[1 + inBlocco++] = (byte)accumulo;
            accumulo >>= 8;
            bitAccumulati -= 8;
            if (inBlocco == 255)
            {
               blocco[0] = 255;
               file.Write(blocco, 0, 256);
               inBlocco = 0;
            }
         }
      }

      Emetti(pulisci);
      if (dati.Length == 0)
      {
         Emetti(fine);
      }
      else
      {
         int corrente = dati[0];
         for (int i = 1; i < dati.Length; i++)
         {
            int chiave = (corrente << 8) | dati[i];
            if (dizionario.TryGetValue(chiave, out int codice))
            {
               corrente = codice;
               continue;
            }

            Emetti(corrente);
            if (prossimo < 4096)
            {
               dizionario[chiave] = prossimo++;
               if (prossimo > (1 << lunghezza) && lunghezza < 12)
               {
                  lunghezza++;
               }
            }
            else
            {
               Emetti(pulisci);
               dizionario.Clear();
               prossimo = fine + 1;
               lunghezza = minimo + 1;
            }

            corrente = dati[i];
         }

         Emetti(corrente);
         Emetti(fine);
      }

      if (bitAccumulati > 0)
      {
         blocco[1 + inBlocco++] = (byte)accumulo;
      }

      if (inBlocco > 0)
      {
         blocco[0] = (byte)inBlocco;
         file.Write(blocco, 0, inBlocco + 1);
      }

      file.WriteByte(0);
   }

   #endregion
}
