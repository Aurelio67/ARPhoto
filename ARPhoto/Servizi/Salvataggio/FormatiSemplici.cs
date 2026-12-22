using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using SkiaSharp;
using static ARPhoto.Servizi.Salvataggio.Opz;

namespace ARPhoto.Servizi.Salvataggio;

/// <summary>
/// Formati semplici scritti a mano, byte per byte: BMP, Targa, PCX, Portable Bit Map (PBM, PGM, PPM, PNM, PFM, PAM),
/// Pixar, Scitex CT e IFF (Amiga e animazione 3D)
/// </summary>
internal static class FormatiSemplici
{
   #region BMP

   public static OpzioniFormato OpzioniBmp(ImmagineDaSalvare immagine, string percorso)
   {
      OpzioneScelta sistema = Scelta("sistema", T("bmp.sistema", "Formato del file"), "windows",
         V("windows", "bmp.windows", "Windows"),
         V("os2", "bmp.os2", "OS/2"));
      bool windows() => sistema.Valore == "windows";
      OpzioneScelta profondita = Scelta("profondita", T("bmp.profondita", "Profondità"), immagine.Trasparente ? "32" : "24",
         V("1", "bmp.1", "1 bit", "image.mode.bitmap"),
         V("4", "bmp.4", "4 bit", "image.mode.coloreIndicizzato"),
         V("8", "bmp.8", "8 bit", "image.mode.coloreIndicizzato"),
         V("16", "bmp.16", "16 bit", attivaSe: windows),
         V("24", "bmp.24", "24 bit"),
         V("32", "bmp.32", "32 bit", attivaSe: windows));
      return new OpzioniFormato("BMP",
      [
         new(T("bmp.sistema", "Formato del file"), sistema),
         new(T("bmp.profondita", "Profondità"), profondita,
            new OpzioneCasella("rle", T("bmp.rle", "Comprimi (RLE)"), false) { AttivaSe = () => profondita.Valore is "4" or "8" },
            new OpzioneCasella("capovolgi", T("bmp.capovolgi", "Righe dall'alto (ordine capovolto)"), false) { AttivaSe = windows }),
         new(T("bmp.avanzati", "Modi avanzati"),
            new OpzioneScelta("modo16", T("bmp.modo16", "16 bit"),
            [
               V("x1r5g5b5", "bmp.x1r5g5b5", "X1 R5 G5 B5"),
               V("a1r5g5b5", "bmp.a1r5g5b5", "A1 R5 G5 B5 (con trasparenza)"),
               V("r5g6b5", "bmp.r5g6b5", "R5 G6 B5"),
               V("x4r4g4b4", "bmp.x4r4g4b4", "X4 R4 G4 B4"),
               V("a4r4g4b4", "bmp.a4r4g4b4", "A4 R4 G4 B4 (con trasparenza)")
            ], "x1r5g5b5", comeElenco: true) { AttivaSe = () => profondita.Valore == "16" },
            new OpzioneScelta("modo32", T("bmp.modo32", "32 bit"),
            [
               V("a8r8g8b8", "bmp.a8r8g8b8", "A8 R8 G8 B8 (con trasparenza)"),
               V("x8r8g8b8", "bmp.x8r8g8b8", "X8 R8 G8 B8")
            ], "a8r8g8b8", comeElenco: true) { AttivaSe = () => profondita.Valore == "32" })
      ]);
   }

   public static byte[] ScriviBmp(ImmagineDaSalvare immagine, OpzioniFormato? opzioni, string percorso)
   {
      int l = immagine.Larghezza;
      int a = immagine.Altezza;
      bool os2 = opzioni?.Scelta("sistema") == "os2";
      string profondita = os2 ? "24" : opzioni?.Scelta("profondita") is { Length: > 0 } p ? p : immagine.Trasparente ? "32" : "24";
      string modo = profondita switch
      {
         "16" => opzioni?.Scelta("modo16") is { Length: > 0 } m16 ? m16 : "x1r5g5b5",
         "32" => opzioni?.Scelta("modo32") is { Length: > 0 } m32 ? m32 : "a8r8g8b8",
         _ => "r8g8b8"
      };
      bool alfa = modo.StartsWith('a');
      int bit = int.Parse(profondita, CultureInfo.InvariantCulture);
      int riga = (l * bit / 8 + 3) & ~3;
      bool dallAlto = !os2 && opzioni?.Casella("capovolgi") == true;
      if (os2 && (l > ushort.MaxValue || a > ushort.MaxValue))
      {
         throw new ImmagineNonSalvataException(T("bmp.troppoGrande", "un BMP per OS/2 non supera i 65535 pixel per lato"));
      }

      //Maschere dei canali: per i modi a 16 bit diversi da X1R5G5B5 e per il 32 bit con alfa servono i bitfield
      (uint r, uint g, uint b, uint alfaM) = modo switch
      {
         "a1r5g5b5" => (0x7C00u, 0x03E0u, 0x001Fu, 0x8000u),
         "r5g6b5" => (0xF800u, 0x07E0u, 0x001Fu, 0u),
         "x4r4g4b4" => (0x0F00u, 0x00F0u, 0x000Fu, 0u),
         "a4r4g4b4" => (0x0F00u, 0x00F0u, 0x000Fu, 0xF000u),
         "a8r8g8b8" => (0x00FF0000u, 0x0000FF00u, 0x000000FFu, 0xFF000000u),
         _ => (0u, 0u, 0u, 0u)
      };
      bool bitfield = r != 0;
      int intestazione = os2 ? 12 : bitfield ? 108 : 40;
      int inizioPixel = 14 + intestazione;
      byte[] file = new byte[inizioPixel + (long)riga * a > int.MaxValue ? throw new ImmagineNonSalvataException(T("troppoGrande", "l'immagine è troppo grande per questo formato")) : inizioPixel + riga * a];
      "BM"u8.CopyTo(file);
      BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(2), (uint)file.Length);
      BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(10), (uint)inizioPixel);
      Span<byte> info = file.AsSpan(14);
      BinaryPrimitives.WriteUInt32LittleEndian(info, (uint)intestazione);
      if (os2)
      {
         BinaryPrimitives.WriteUInt16LittleEndian(info[4..], (ushort)l);
         BinaryPrimitives.WriteUInt16LittleEndian(info[6..], (ushort)a);
         BinaryPrimitives.WriteUInt16LittleEndian(info[8..], 1);
         BinaryPrimitives.WriteUInt16LittleEndian(info[10..], 24);
      }
      else
      {
         uint perMetro = (uint)Math.Round(immagine.Ppi / 0.0254);
         BinaryPrimitives.WriteInt32LittleEndian(info[4..], l);
         BinaryPrimitives.WriteInt32LittleEndian(info[8..], dallAlto ? -a : a);
         BinaryPrimitives.WriteUInt16LittleEndian(info[12..], 1);
         BinaryPrimitives.WriteUInt16LittleEndian(info[14..], (ushort)bit);
         BinaryPrimitives.WriteUInt32LittleEndian(info[16..], bitfield ? 3u : 0u);
         BinaryPrimitives.WriteUInt32LittleEndian(info[20..], (uint)(riga * a));
         BinaryPrimitives.WriteUInt32LittleEndian(info[24..], perMetro);
         BinaryPrimitives.WriteUInt32LittleEndian(info[28..], perMetro);
         if (bitfield)
         {
            BinaryPrimitives.WriteUInt32LittleEndian(info[40..], r);
            BinaryPrimitives.WriteUInt32LittleEndian(info[44..], g);
            BinaryPrimitives.WriteUInt32LittleEndian(info[48..], b);
            BinaryPrimitives.WriteUInt32LittleEndian(info[52..], alfaM);
            "BGRs"u8.CopyTo(info[56..]);
         }
      }

      byte[] pixel = immagine.Rgba4(alfa, SKColors.White);
      for (int y = 0; y < a; y++)
      {
         int sorgente = (dallAlto ? y : a - 1 - y) * l * 4;
         Span<byte> destinazione = file.AsSpan(inizioPixel + y * riga);
         for (int x = 0; x < l; x++)
         {
            int i = sorgente + x * 4;
            (int pr, int pg, int pb, int pa) = (pixel[i], pixel[i + 1], pixel[i + 2], pixel[i + 3]);
            switch (bit)
            {
               case 24:
                  destinazione[x * 3] = (byte)pb;
                  destinazione[x * 3 + 1] = (byte)pg;
                  destinazione[x * 3 + 2] = (byte)pr;
                  break;
               case 32:
                  destinazione[x * 4] = (byte)pb;
                  destinazione[x * 4 + 1] = (byte)pg;
                  destinazione[x * 4 + 2] = (byte)pr;
                  destinazione[x * 4 + 3] = alfa ? (byte)pa : (byte)0;
                  break;
               default:
                  ushort valore = modo switch
                  {
                     "r5g6b5" => (ushort)(((pr >> 3) << 11) | ((pg >> 2) << 5) | (pb >> 3)),
                     "x4r4g4b4" => (ushort)(((pr >> 4) << 8) | ((pg >> 4) << 4) | (pb >> 4)),
                     "a4r4g4b4" => (ushort)(((pa >> 4) << 12) | ((pr >> 4) << 8) | ((pg >> 4) << 4) | (pb >> 4)),
                     "a1r5g5b5" => (ushort)((pa >= 128 ? 0x8000 : 0) | ((pr >> 3) << 10) | ((pg >> 3) << 5) | (pb >> 3)),
                     _ => (ushort)(((pr >> 3) << 10) | ((pg >> 3) << 5) | (pb >> 3))
                  };
                  BinaryPrimitives.WriteUInt16LittleEndian(destinazione[(x * 2)..], valore);
                  break;
            }
         }
      }

      return file;
   }

   #endregion

   #region Targa

   public static OpzioniFormato OpzioniTarga(ImmagineDaSalvare immagine, string percorso) => new("Targa",
   [
      new(T("tga.risoluzione", "Bit per pixel"),
         Scelta("bit", T("tga.risoluzione", "Bit per pixel"), immagine.Trasparente ? "32" : "24",
            V("16", "tga.16", "16 bit/pixel (5 bit per canale)"),
            V("24", "tga.24", "24 bit/pixel"),
            V("32", "tga.32", "32 bit/pixel (con trasparenza)")),
         Casella("rle", T("bmp.rle", "Comprimi (RLE)"), false))
   ]);

   public static byte[] ScriviTarga(ImmagineDaSalvare immagine, OpzioniFormato? opzioni, string percorso)
   {
      int l = immagine.Larghezza;
      int a = immagine.Altezza;
      if (l > ushort.MaxValue || a > ushort.MaxValue)
      {
         throw new ImmagineNonSalvataException(T("tga.troppoGrande", "un file Targa non supera i 65535 pixel per lato"));
      }

      int bit = int.Parse(opzioni?.Scelta("bit") is { Length: > 0 } b ? b : immagine.Trasparente ? "32" : "24", CultureInfo.InvariantCulture);
      bool rle = opzioni?.Casella("rle") == true;
      int perPixel = bit / 8;
      byte[] pixel = immagine.Rgba4(bit == 32, SKColors.White);
      using MemoryStream file = new();
      Span<byte> testa = stackalloc byte[18];
      testa[2] = (byte)(rle ? 10 : 2);
      BinaryPrimitives.WriteUInt16LittleEndian(testa[12..], (ushort)l);
      BinaryPrimitives.WriteUInt16LittleEndian(testa[14..], (ushort)a);
      testa[16] = (byte)bit;
      testa[17] = (byte)(bit == 32 ? 8 : 0);
      file.Write(testa);

      byte[] riga = new byte[l * perPixel];
      for (int y = a - 1; y >= 0; y--)
      {
         for (int x = 0; x < l; x++)
         {
            int i = (y * l + x) * 4;
            int j = x * perPixel;
            if (bit == 16)
            {
               ushort valore = (ushort)(((pixel[i] >> 3) << 10) | ((pixel[i + 1] >> 3) << 5) | (pixel[i + 2] >> 3));
               BinaryPrimitives.WriteUInt16LittleEndian(riga.AsSpan(j), valore);
            }
            else
            {
               riga[j] = pixel[i + 2];
               riga[j + 1] = pixel[i + 1];
               riga[j + 2] = pixel[i];
               if (bit == 32)
               {
                  riga[j + 3] = pixel[i + 3];
               }
            }
         }

         if (rle)
         {
            ScriviRigaRleTarga(file, riga, perPixel);
         }
         else
         {
            file.Write(riga);
         }
      }

      //Piè di pagina della versione 2 del formato: lo riconoscono i lettori moderni
      file.Write(new byte[8]);
      file.Write("TRUEVISION-XFILE.\0"u8);
      return file.ToArray();
   }

   //Pacchetti RLE del Targa: 0x80 | (n - 1) seguito da un pixel ripetuto n volte, oppure (n - 1) seguito da n pixel diversi
   private static void ScriviRigaRleTarga(Stream file, byte[] riga, int perPixel)
   {
      int pixel = riga.Length / perPixel;
      int x = 0;
      while (x < pixel)
      {
         int uguali = 1;
         while (x + uguali < pixel && uguali < 128 && riga.AsSpan((x + uguali) * perPixel, perPixel).SequenceEqual(riga.AsSpan(x * perPixel, perPixel)))
         {
            uguali++;
         }

         if (uguali > 1)
         {
            file.WriteByte((byte)(0x80 | (uguali - 1)));
            file.Write(riga, x * perPixel, perPixel);
            x += uguali;
            continue;
         }

         int diversi = 1;
         while (x + diversi < pixel && diversi < 128 &&
            !(x + diversi + 1 < pixel && riga.AsSpan((x + diversi) * perPixel, perPixel).SequenceEqual(riga.AsSpan((x + diversi + 1) * perPixel, perPixel))))
         {
            diversi++;
         }

         file.WriteByte((byte)(diversi - 1));
         file.Write(riga, x * perPixel, diversi * perPixel);
         x += diversi;
      }
   }

   #endregion

   #region PCX

   public static byte[] ScriviPcx(ImmagineDaSalvare immagine, OpzioniFormato? opzioni, string percorso)
   {
      int l = immagine.Larghezza;
      int a = immagine.Altezza;
      if (l > ushort.MaxValue || a > ushort.MaxValue)
      {
         throw new ImmagineNonSalvataException(T("pcx.troppoGrande", "un file PCX non supera i 65535 pixel per lato"));
      }

      int perRiga = (l + 1) & ~1;
      byte[] rgb = immagine.Rgb(SKColors.White);
      using MemoryStream file = new();
      byte[] testa = new byte[128];
      testa[0] = 0x0A;
      testa[1] = 5;
      testa[2] = 1;
      testa[3] = 8;
      BinaryPrimitives.WriteUInt16LittleEndian(testa.AsSpan(8), (ushort)(l - 1));
      BinaryPrimitives.WriteUInt16LittleEndian(testa.AsSpan(10), (ushort)(a - 1));
      ushort dpi = (ushort)Math.Clamp(Math.Round(immagine.Ppi), 1, ushort.MaxValue);
      BinaryPrimitives.WriteUInt16LittleEndian(testa.AsSpan(12), dpi);
      BinaryPrimitives.WriteUInt16LittleEndian(testa.AsSpan(14), dpi);
      for (int i = 0; i < 16; i++)
      {
         testa[16 + i * 3] = testa[17 + i * 3] = testa[18 + i * 3] = (byte)i;
      }

      testa[65] = 3;
      BinaryPrimitives.WriteUInt16LittleEndian(testa.AsSpan(66), (ushort)perRiga);
      BinaryPrimitives.WriteUInt16LittleEndian(testa.AsSpan(68), 1);
      file.Write(testa);

      byte[] piano = new byte[perRiga];
      for (int y = 0; y < a; y++)
      {
         for (int c = 0; c < 3; c++)
         {
            for (int x = 0; x < l; x++)
            {
               piano[x] = rgb[(y * l + x) * 3 + c];
            }

            ScriviRigaRlePcx(file, piano);
         }
      }

      return file.ToArray();
   }

   //RLE del PCX: un byte 0xC0 | n seguito dal valore (n fino a 63); i valori da 0xC0 in su vanno sempre in un pacchetto
   private static void ScriviRigaRlePcx(Stream file, byte[] riga)
   {
      int x = 0;
      while (x < riga.Length)
      {
         byte valore = riga[x];
         int n = 1;
         while (x + n < riga.Length && n < 63 && riga[x + n] == valore)
         {
            n++;
         }

         if (n > 1 || valore >= 0xC0)
         {
            file.WriteByte((byte)(0xC0 | n));
         }

         file.WriteByte(valore);
         x += n;
      }
   }

   #endregion

   #region Portable Bit Map

   public static OpzioniFormato OpzioniPnm(ImmagineDaSalvare immagine, string percorso)
   {
      string estensione = Estensione(percorso);
      return new OpzioniFormato(T("pnm.nome", "Portable Bit Map"),
      [
         new(T("pnm.codifica", "Codifica"),
            new OpzioneScelta("codifica", T("pnm.codifica", "Codifica"),
            [
               V("binaria", "pnm.binaria", "Binaria (file più piccolo)"),
               V("testo", "pnm.testo", "Testo (numeri leggibili)")
            ], "binaria") { AttivaSe = () => estensione is not ("pam" or "pfm") }),
         new(T("pnm.tipo", "Tipo"), new OpzioneScelta("tipo", T("pnm.tipo", "Tipo"),
         [
            V("pbm", "pnm.pbm", "Bianco e nero (.pbm)", attivaSe: () => estensione == "pbm"),
            V("pgm", "pnm.pgm", "Scala di grigi (.pgm)", attivaSe: () => estensione == "pgm"),
            V("ppm", "pnm.ppm", "Colori RGB (.ppm, .pnm)", attivaSe: () => estensione is "ppm" or "pnm"),
            V("pam", "pnm.pam", "Colori con trasparenza (.pam)", attivaSe: () => estensione == "pam"),
            V("pfm", "pnm.pfm", "Colori in virgola mobile (.pfm)", attivaSe: () => estensione == "pfm")
         ], estensione is "pnm" ? "ppm" : estensione)
         {
            SuggerimentoBase = T("pnm.tipo.suggerimento", "Il tipo segue l'estensione del nome del file")
         })
      ])
      {
         Avviso = estensione is "pam" ? null : AvvisoTrasparenza(immagine, estensione.ToUpperInvariant())
      };
   }

   public static byte[] ScriviPnm(ImmagineDaSalvare immagine, OpzioniFormato? opzioni, string percorso)
   {
      string estensione = Estensione(percorso);
      bool testo = opzioni?.Scelta("codifica") == "testo";
      int l = immagine.Larghezza;
      int a = immagine.Altezza;
      using MemoryStream file = new();
      void Testo(string s) => file.Write(Encoding.ASCII.GetBytes(s));

      switch (estensione)
      {
         case "pam":
         {
            bool alfa = immagine.Trasparente;
            Testo($"P7\nWIDTH {l}\nHEIGHT {a}\nDEPTH {(alfa ? 4 : 3)}\nMAXVAL 255\nTUPLTYPE {(alfa ? "RGB_ALPHA" : "RGB")}\nENDHDR\n");
            file.Write(alfa ? immagine.Rgba : immagine.Rgb(SKColors.White));
            break;
         }

         case "pfm":
         {
            Testo($"PF\n{l} {a}\n-1.0\n");
            byte[] rgb = immagine.Rgb(SKColors.White);
            byte[] riga = new byte[l * 12];
            for (int y = a - 1; y >= 0; y--)
            {
               for (int x = 0; x < l * 3; x++)
               {
                  BinaryPrimitives.WriteSingleLittleEndian(riga.AsSpan(x * 4), rgb[y * l * 3 + x] / 255f);
               }

               file.Write(riga);
            }

            break;
         }

         case "pbm":
         {
            byte[] grigi = Grigi(immagine.Rgb(SKColors.White));
            Testo($"{(testo ? "P1" : "P4")}\n{l} {a}\n");
            if (testo)
            {
               ScriviNumeri(file, grigi, g => g < 128 ? "1" : "0", l);
            }
            else
            {
               byte[] riga = new byte[(l + 7) / 8];
               for (int y = 0; y < a; y++)
               {
                  Array.Clear(riga);
                  for (int x = 0; x < l; x++)
                  {
                     if (grigi[y * l + x] < 128)
                     {
                        riga[x >> 3] |= (byte)(0x80 >> (x & 7));
                     }
                  }

                  file.Write(riga);
               }
            }

            break;
         }

         case "pgm":
         {
            byte[] grigi = Grigi(immagine.Rgb(SKColors.White));
            Testo($"{(testo ? "P2" : "P5")}\n{l} {a}\n255\n");
            if (testo)
            {
               ScriviNumeri(file, grigi, g => g.ToString(CultureInfo.InvariantCulture), l);
            }
            else
            {
               file.Write(grigi);
            }

            break;
         }

         default:
         {
            byte[] rgb = immagine.Rgb(SKColors.White);
            Testo($"{(testo ? "P3" : "P6")}\n{l} {a}\n255\n");
            if (testo)
            {
               ScriviNumeri(file, rgb, g => g.ToString(CultureInfo.InvariantCulture), l * 3);
            }
            else
            {
               file.Write(rgb);
            }

            break;
         }
      }

      return file.ToArray();
   }

   //Grigio dalla luminanza (Rec. 601, come la conversione in scala di grigi)
   private static byte[] Grigi(byte[] rgb)
   {
      byte[] grigi = new byte[rgb.Length / 3];
      for (int i = 0; i < grigi.Length; i++)
      {
         grigi[i] = (byte)((rgb[i * 3] * 299 + rgb[i * 3 + 1] * 587 + rgb[i * 3 + 2] * 114 + 500) / 1000);
      }

      return grigi;
   }

   //Numeri separati da spazi, righe di al più 70 caratteri, come vuole il formato a testo
   private static void ScriviNumeri(Stream file, byte[] valori, Func<byte, string> testo, int perRiga)
   {
      StringBuilder riga = new();
      for (int i = 0; i < valori.Length; i++)
      {
         string numero = testo(valori[i]);
         if (riga.Length + numero.Length + 1 > 70 || (i > 0 && i % perRiga == 0))
         {
            _ = riga.Append('\n');
            file.Write(Encoding.ASCII.GetBytes(riga.ToString()));
            _ = riga.Clear();
         }

         _ = riga.Append(riga.Length > 0 ? " " : string.Empty).Append(numero);
      }

      _ = riga.Append('\n');
      file.Write(Encoding.ASCII.GetBytes(riga.ToString()));
   }

   #endregion

   #region Pixar

   /// <summary>Formato delle stazioni grafiche Pixar: intestazione di 1024 byte, pixel RGB in un riquadro solo, file a blocchi di 512 byte</summary>
   public static byte[] ScriviPixar(ImmagineDaSalvare immagine, OpzioniFormato? opzioni, string percorso)
   {
      int l = immagine.Larghezza;
      int a = immagine.Altezza;
      if (l > ushort.MaxValue || a > ushort.MaxValue)
      {
         throw new ImmagineNonSalvataException(T("pxr.troppoGrande", "un file Pixar non supera i 65535 pixel per lato"));
      }

      byte[] rgb = immagine.Rgb(SKColors.White);
      const int Inizio = 1024;
      int lunghezza = (Inizio + rgb.Length + 511) / 512 * 512;
      byte[] file = new byte[lunghezza];
      BinaryPrimitives.WriteUInt32LittleEndian(file, 0xE880);
      BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(4), 1);
      Span<byte> dimensioni = file.AsSpan(0x1A0);
      BinaryPrimitives.WriteUInt16LittleEndian(dimensioni, (ushort)a);
      BinaryPrimitives.WriteUInt16LittleEndian(dimensioni[2..], (ushort)l);
      BinaryPrimitives.WriteUInt16LittleEndian(dimensioni[4..], (ushort)a);
      BinaryPrimitives.WriteUInt16LittleEndian(dimensioni[6..], (ushort)l);
      BinaryPrimitives.WriteUInt16LittleEndian(dimensioni[8..], 14);
      BinaryPrimitives.WriteUInt16LittleEndian(dimensioni[10..], 2);
      BinaryPrimitives.WriteUInt16LittleEndian(dimensioni[12..], 0x0400);
      BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(0x200), Inizio);
      BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(0x204), (uint)rgb.Length);
      rgb.CopyTo(file, Inizio);
      return file;
   }

   #endregion

   #region Scitex CT

   /// <summary>
   /// Scitex CT, dei sistemi di prestampa: intestazione di 2048 byte con nome, canali, misure in pollici e in pixel scritte come testo,
   /// poi per ogni riga i tre canali uno dopo l'altro
   /// </summary>
   public static byte[] ScriviScitex(ImmagineDaSalvare immagine, OpzioniFormato? opzioni, string percorso)
   {
      int l = immagine.Larghezza;
      int a = immagine.Altezza;
      int perRiga = (l + 1) & ~1;
      const int Inizio = 2048;
      byte[] file = new byte[Inizio + (long)perRiga * 3 * a > int.MaxValue
         ? throw new ImmagineNonSalvataException(T("troppoGrande", "l'immagine è troppo grande per questo formato"))
         : Inizio + perRiga * 3 * a];
      string nome = Path.GetFileNameWithoutExtension(percorso);
      byte[] nomeAscii = Encoding.ASCII.GetBytes(nome.Length > 80 ? nome[..80] : nome.PadRight(80));
      nomeAscii.CopyTo(file, 0);
      "CT"u8.CopyTo(file.AsSpan(80));
      file[0x400] = 1;
      file[0x401] = 3;
      file[0x402] = 0;
      file[0x403] = 7;
      string misure = Esponenziale(a / immagine.Ppi) + Esponenziale(l / immagine.Ppi) +
         "+" + a.ToString("D11", CultureInfo.InvariantCulture) + "+" + l.ToString("D11", CultureInfo.InvariantCulture);
      Encoding.ASCII.GetBytes(misure).CopyTo(file, 0x404);

      byte[] rgb = immagine.Rgb(SKColors.White);
      for (int y = 0; y < a; y++)
      {
         for (int c = 0; c < 3; c++)
         {
            int riga = Inizio + (y * 3 + c) * perRiga;
            for (int x = 0; x < l; x++)
            {
               file[riga + x] = rgb[(y * l + x) * 3 + c];
            }
         }
      }

      return file;
   }

   //Numero nella forma "+.10500000E+02" (otto cifre di mantissa, troncate)
   private static string Esponenziale(double valore)
   {
      decimal v = (decimal)valore;
      int esponente = 0;
      while (v >= 1)
      {
         v /= 10;
         esponente++;
      }

      while (v > 0 && v < 0.1m)
      {
         v *= 10;
         esponente--;
      }

      long cifre = (long)decimal.Truncate(v * 100_000_000m);
      return "+." + cifre.ToString("D8", CultureInfo.InvariantCulture) + "E" + (esponente < 0 ? "-" : "+") + Math.Abs(esponente).ToString("D2", CultureInfo.InvariantCulture);
   }

   #endregion

   #region IFF

   public static OpzioniFormato OpzioniIff(ImmagineDaSalvare immagine, string percorso) => new("IFF",
   [
      new(T("iff.piattaforma", "Piattaforma"),
         Scelta("piattaforma", T("iff.piattaforma", "Piattaforma"), "amiga",
            V("amiga", "iff.amiga", "Amiga (ILBM a 24 bit)"),
            V("3d", "iff.3d", "Animazione 3D (riquadri RGBA, con trasparenza)")))
   ]);

   public static byte[] ScriviIff(ImmagineDaSalvare immagine, OpzioniFormato? opzioni, string percorso) =>
      opzioni?.Scelta("piattaforma") == "3d" ? ScriviIff3d(immagine) : ScriviIlbm(immagine);

   //ILBM "profondo": 24 piani di bit per riga (8 per il rosso, poi verde e blu), ogni piano compresso con ByteRun1
   private static byte[] ScriviIlbm(ImmagineDaSalvare immagine)
   {
      int l = immagine.Larghezza;
      int a = immagine.Altezza;
      if (l > ushort.MaxValue || a > ushort.MaxValue)
      {
         throw new ImmagineNonSalvataException(T("iff.troppoGrande", "un file IFF non supera i 65535 pixel per lato"));
      }

      byte[] rgb = immagine.Rgb(SKColors.White);
      int perPiano = (l + 15) / 16 * 2;
      using MemoryStream corpo = new();
      byte[] piano = new byte[perPiano];
      for (int y = 0; y < a; y++)
      {
         for (int c = 0; c < 3; c++)
         {
            for (int b = 0; b < 8; b++)
            {
               Array.Clear(piano);
               for (int x = 0; x < l; x++)
               {
                  if ((rgb[(y * l + x) * 3 + c] & (1 << b)) != 0)
                  {
                     piano[x >> 3] |= (byte)(0x80 >> (x & 7));
                  }
               }

               ByteRun1(corpo, piano);
            }
         }
      }

      byte[] bmhd = new byte[20];
      BinaryPrimitives.WriteUInt16BigEndian(bmhd, (ushort)l);
      BinaryPrimitives.WriteUInt16BigEndian(bmhd.AsSpan(2), (ushort)a);
      bmhd[8] = 24;
      bmhd[10] = 1;
      bmhd[14] = 1;
      bmhd[15] = 1;
      BinaryPrimitives.WriteUInt16BigEndian(bmhd.AsSpan(16), (ushort)l);
      BinaryPrimitives.WriteUInt16BigEndian(bmhd.AsSpan(18), (ushort)a);

      using MemoryStream file = new();
      file.Write("FORM"u8);
      file.Write(new byte[4]);
      file.Write("ILBM"u8);
      Blocco(file, "BMHD"u8, bmhd, 2);
      Blocco(file, "BODY"u8, corpo.ToArray(), 2);
      byte[] risultato = file.ToArray();
      BinaryPrimitives.WriteUInt32BigEndian(risultato.AsSpan(4), (uint)(risultato.Length - 8));
      return risultato;
   }

   //ByteRun1: n da 0 a 127 = n + 1 byte copiati; n da -1 a -127 = il byte seguente ripetuto 1 - n volte
   private static void ByteRun1(Stream file, byte[] riga)
   {
      int x = 0;
      while (x < riga.Length)
      {
         int uguali = 1;
         while (x + uguali < riga.Length && uguali < 128 && riga[x + uguali] == riga[x])
         {
            uguali++;
         }

         if (uguali >= 3)
         {
            file.WriteByte((byte)(sbyte)(1 - uguali));
            file.WriteByte(riga[x]);
            x += uguali;
            continue;
         }

         int diversi = 1;
         while (x + diversi < riga.Length && diversi < 128 &&
            !(x + diversi + 2 < riga.Length && riga[x + diversi] == riga[x + diversi + 1] && riga[x + diversi] == riga[x + diversi + 2]))
         {
            diversi++;
         }

         file.WriteByte((byte)(diversi - 1));
         file.Write(riga, x, diversi);
         x += diversi;
      }
   }

   //IFF per l'animazione 3D: blocchi allineati a 4 byte, riquadri di 64 × 64 pixel RGBA non compressi (canali al contrario, righe dal basso)
   private static byte[] ScriviIff3d(ImmagineDaSalvare immagine)
   {
      const int Lato = 64;
      int l = immagine.Larghezza;
      int a = immagine.Altezza;
      int colonne = (l + Lato - 1) / Lato;
      int righe = (a + Lato - 1) / Lato;
      if (l > ushort.MaxValue || a > ushort.MaxValue || colonne * righe > ushort.MaxValue)
      {
         throw new ImmagineNonSalvataException(T("iff.troppoGrande", "un file IFF non supera i 65535 pixel per lato"));
      }

      byte[] rgba = immagine.Rgba;
      using MemoryStream riquadri = new();
      riquadri.Write("TBMP"u8);
      for (int ry = 0; ry < righe; ry++)
      {
         for (int rx = 0; rx < colonne; rx++)
         {
            int x1 = rx * Lato;
            int y1 = ry * Lato;
            int x2 = Math.Min(l, x1 + Lato) - 1;
            int y2 = Math.Min(a, y1 + Lato) - 1;
            int tl = x2 - x1 + 1;
            int ta = y2 - y1 + 1;
            byte[] dati = new byte[8 + tl * ta * 4];
            BinaryPrimitives.WriteUInt16BigEndian(dati, (ushort)x1);
            BinaryPrimitives.WriteUInt16BigEndian(dati.AsSpan(2), (ushort)y1);
            BinaryPrimitives.WriteUInt16BigEndian(dati.AsSpan(4), (ushort)x2);
            BinaryPrimitives.WriteUInt16BigEndian(dati.AsSpan(6), (ushort)y2);
            int k = 8;
            for (int y = y1; y <= y2; y++)
            {
               int sorgente = (a - 1 - y) * l;
               for (int x = x1; x <= x2; x++)
               {
                  int i = (sorgente + x) * 4;
                  dati[k++] = rgba[i + 3];
                  dati[k++] = rgba[i + 2];
                  dati[k++] = rgba[i + 1];
                  dati[k++] = rgba[i];
               }
            }

            Blocco(riquadri, "RGBA"u8, dati, 4);
         }
      }

      byte[] tbhd = new byte[32];
      BinaryPrimitives.WriteUInt32BigEndian(tbhd, (uint)l);
      BinaryPrimitives.WriteUInt32BigEndian(tbhd.AsSpan(4), (uint)a);
      BinaryPrimitives.WriteUInt16BigEndian(tbhd.AsSpan(8), 1);
      BinaryPrimitives.WriteUInt16BigEndian(tbhd.AsSpan(10), 1);
      BinaryPrimitives.WriteUInt32BigEndian(tbhd.AsSpan(12), 3);
      BinaryPrimitives.WriteUInt16BigEndian(tbhd.AsSpan(18), (ushort)(colonne * righe));

      using MemoryStream file = new();
      file.Write("FOR4"u8);
      file.Write(new byte[4]);
      file.Write("CIMG"u8);
      Blocco(file, "TBHD"u8, tbhd, 4);
      byte[] contenuto = riquadri.ToArray();
      file.Write("FOR4"u8);
      Span<byte> lunghezza = stackalloc byte[4];
      BinaryPrimitives.WriteUInt32BigEndian(lunghezza, (uint)contenuto.Length);
      file.Write(lunghezza);
      file.Write(contenuto);
      byte[] risultato = file.ToArray();
      BinaryPrimitives.WriteUInt32BigEndian(risultato.AsSpan(4), (uint)(risultato.Length - 8));
      return risultato;
   }

   //Blocco IFF: tipo, lunghezza (big endian), dati, riempimento fino all'allineamento
   private static void Blocco(Stream file, ReadOnlySpan<byte> tipo, byte[] dati, int allineamento)
   {
      file.Write(tipo);
      Span<byte> lunghezza = stackalloc byte[4];
      BinaryPrimitives.WriteUInt32BigEndian(lunghezza, (uint)dati.Length);
      file.Write(lunghezza);
      file.Write(dati);
      int resto = dati.Length % allineamento;
      if (resto != 0)
      {
         file.Write(new byte[allineamento - resto]);
      }
   }

   #endregion

   private static string Estensione(string percorso) => Path.GetExtension(percorso).TrimStart('.').ToLowerInvariant();
}
