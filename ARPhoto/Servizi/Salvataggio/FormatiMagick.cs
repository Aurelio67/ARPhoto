using System.Buffers.Binary;
using ImageMagick;
using ImageMagick.Formats;
using SkiaSharp;
using static ARPhoto.Servizi.Salvataggio.Opz;

namespace ARPhoto.Servizi.Salvataggio;

/// <summary>
/// Formati scritti con Magick.NET: JPEG (e i suoi parenti MPO e JPS), WebP, TIFF, JPEG 2000, JPEG XL e AVIF.
/// Per ognuno: le opzioni della finestra e la scrittura secondo quelle opzioni.
/// </summary>
internal static class FormatiMagick
{
   #region JPEG, MPO, JPS

   public static OpzioniFormato OpzioniJpeg(ImmagineDaSalvare immagine, string percorso, string nome, bool stereo = false)
   {
      List<GruppoOpzioni> gruppi =
      [
         new(T("jpeg.immagine", "Opzioni immagine"),
            Mascherino(attivaSe: () => immagine.Trasparente),
            Qualita(SalvataggioImmagini.QualitaPredefinita, 30, 60, 90, 100)),
         new(T("jpeg.formato", "Opzioni formato"),
            Scelta("tipo", T("jpeg.tipo", "Codifica"), "standard",
               V("standard", "jpeg.standard", "Linea di base (standard)"),
               V("ottimizzata", "jpeg.ottimizzata", "Linea di base ottimizzata"),
               V("progressiva", "jpeg.progressiva", "Progressiva (si vede a passate mentre si carica)")),
            Elenco("campionamento", T("jpeg.campionamento", "Campionamento del colore"), "auto",
               V("auto", "jpeg.campionamento.auto", "Secondo la qualità"),
               V("444", "jpeg.campionamento.444", "4:4:4 (colore pieno)"),
               V("422", "jpeg.campionamento.422", "4:2:2"),
               V("420", "jpeg.campionamento.420", "4:2:0 (file più leggero)")))
      ];
      if (stereo)
      {
         gruppi.Add(new(T("jps.stereo", "Coppia stereo"),
            Elenco("disposizione", T("jps.disposizione", "Disposizione delle due viste"), "affiancate",
               V("affiancate", "jps.affiancate", "Affiancate: sinistra | destra"),
               V("incrociate", "jps.incrociate", "Affiancate incrociate: destra | sinistra"),
               V("sopraSotto", "jps.sopraSotto", "Una sopra l'altra: sinistra sopra"))));
      }

      return new OpzioniFormato(nome, gruppi) { Avviso = AvvisoTrasparenza(immagine, nome) };
   }

   public static byte[] ScriviJpeg(ImmagineDaSalvare immagine, OpzioniFormato? opzioni, string percorso)
   {
      int qualita = opzioni?.Numero("qualita") ?? SalvataggioImmagini.QualitaPredefinita;
      using MagickImage jpeg = immagine.Magick(false, ColoreMascherino(opzioni));
      jpeg.Format = MagickFormat.Jpeg;
      jpeg.Quality = (uint)Math.Clamp(qualita, 1, 100);
      string tipo = opzioni?.Scelta("tipo") ?? "standard";
      jpeg.Settings.Interlace = tipo == "progressiva" ? Interlace.Jpeg : Interlace.NoInterlace;
      jpeg.Settings.SetDefines(new JpegWriteDefines
      {
         OptimizeCoding = tipo != "standard",
         SamplingFactor = (opzioni?.Scelta("campionamento") ?? "auto") switch
         {
            "444" => JpegSamplingFactor.Ratio444,
            "422" => JpegSamplingFactor.Ratio422,
            "420" => JpegSamplingFactor.Ratio420,
            _ => qualita >= 90 ? JpegSamplingFactor.Ratio444 : JpegSamplingFactor.Ratio420
         }
      });
      return jpeg.ToByteArray();
   }

   /// <summary>
   /// MPO: un JPEG con il blocco APP2 "MPF" che elenca le immagini del file (qui una, l'immagine principale),
   /// così lo leggono le fotocamere e gli schermi che mostrano le immagini multiple
   /// </summary>
   public static byte[] ScriviMpo(ImmagineDaSalvare immagine, OpzioniFormato? opzioni, string percorso)
   {
      byte[] jpeg = ScriviJpeg(immagine, opzioni, percorso);
      int dopoApp0 = DopoApp0(jpeg);

      //Struttura TIFF in piccolo: intestazione, IFD con versione, numero di immagini e tabella delle immagini
      const int Voci = 3;
      const int InizioIfd = 8;
      const int InizioTabella = InizioIfd + 2 + Voci * 12 + 4;
      byte[] mpf = new byte[InizioTabella + 16];
      "II*\0"u8.CopyTo(mpf);
      BinaryPrimitives.WriteUInt32LittleEndian(mpf.AsSpan(4), InizioIfd);
      Span<byte> ifd = mpf.AsSpan(InizioIfd);
      BinaryPrimitives.WriteUInt16LittleEndian(ifd, Voci);
      Voce(ifd[2..], 0xB000, 7, 4, BinaryPrimitives.ReadUInt32LittleEndian("0100"u8));
      Voce(ifd[14..], 0xB001, 4, 1, 1);
      Voce(ifd[26..], 0xB002, 7, 16, InizioTabella);

      byte[] app2 = new byte[2 + 2 + 4 + mpf.Length];
      app2[0] = 0xFF;
      app2[1] = 0xE2;
      BinaryPrimitives.WriteUInt16BigEndian(app2.AsSpan(2), (ushort)(app2.Length - 2));
      "MPF\0"u8.CopyTo(app2.AsSpan(4));
      mpf.CopyTo(app2.AsSpan(8));

      byte[] risultato = [.. jpeg.AsSpan(0, dopoApp0), .. app2, .. jpeg.AsSpan(dopoApp0)];
      //Tabella: attributi (immagine principale, JPEG di base), lunghezza dell'immagine, posizione (0 per la prima)
      Span<byte> tabella = risultato.AsSpan(dopoApp0 + 8 + InizioTabella);
      BinaryPrimitives.WriteUInt32LittleEndian(tabella, 0x20030000);
      BinaryPrimitives.WriteUInt32LittleEndian(tabella[4..], (uint)risultato.Length);
      return risultato;

      static void Voce(Span<byte> voce, ushort tag, ushort tipo, uint conteggio, uint valore)
      {
         BinaryPrimitives.WriteUInt16LittleEndian(voce, tag);
         BinaryPrimitives.WriteUInt16LittleEndian(voce[2..], tipo);
         BinaryPrimitives.WriteUInt32LittleEndian(voce[4..], conteggio);
         BinaryPrimitives.WriteUInt32LittleEndian(voce[8..], valore);
      }
   }

   /// <summary>
   /// JPS: un JPEG con le due viste nella stessa immagine e il descrittore APP3 "_JPSJPS_" che dice come stanno
   /// (affiancate, incrociate o una sopra l'altra)
   /// </summary>
   public static byte[] ScriviJps(ImmagineDaSalvare immagine, OpzioniFormato? opzioni, string percorso)
   {
      byte[] jpeg = ScriviJpeg(immagine, opzioni, percorso);
      int dopoApp0 = DopoApp0(jpeg);
      string disposizione = opzioni?.Scelta("disposizione") ?? "affiancate";
      //Descrittore: tipo di supporto (1 = stereo), opzioni (0x01 metà altezza, 0x02 metà larghezza, 0x04 sinistra per prima), disposizione
      (byte opzioniViste, byte forma) = disposizione switch
      {
         "incrociate" => ((byte)0x02, (byte)2),
         "sopraSotto" => ((byte)(0x01 | 0x04), (byte)3),
         _ => ((byte)(0x02 | 0x04), (byte)2)
      };
      byte[] commento = "ARPhoto"u8.ToArray();
      byte[] app3 = new byte[2 + 2 + 8 + 2 + 4 + 2 + commento.Length];
      app3[0] = 0xFF;
      app3[1] = 0xE3;
      BinaryPrimitives.WriteUInt16BigEndian(app3.AsSpan(2), (ushort)(app3.Length - 2));
      "_JPSJPS_"u8.CopyTo(app3.AsSpan(4));
      BinaryPrimitives.WriteUInt16BigEndian(app3.AsSpan(12), 4);
      app3[14] = 1;
      app3[15] = opzioniViste;
      app3[16] = forma;
      app3[17] = 0;
      BinaryPrimitives.WriteUInt16BigEndian(app3.AsSpan(18), (ushort)commento.Length);
      commento.CopyTo(app3.AsSpan(20));
      return [.. jpeg.AsSpan(0, dopoApp0), .. app3, .. jpeg.AsSpan(dopoApp0)];
   }

   //Posizione subito dopo l'intestazione JFIF (o dopo FF D8 se non c'è)
   private static int DopoApp0(byte[] jpeg) =>
      jpeg.Length > 6 && jpeg[2] == 0xFF && jpeg[3] == 0xE0 ? 4 + BinaryPrimitives.ReadUInt16BigEndian(jpeg.AsSpan(4)) : 2;

   #endregion

   #region WebP

   public static OpzioniFormato OpzioniWebP(ImmagineDaSalvare immagine, string percorso)
   {
      OpzioneScelta compressione = Compressione();
      OpzioneNumero qualita = Qualita(75, 25, 50, 75, 90, attivaSe: () => compressione.Valore == "perdita", minimo: 0);
      return new OpzioniFormato("WebP",
      [
         new(T("compressione.immagine", "Compressione dell'immagine"), compressione, qualita, Velocita("lenta"),
            Casella("esatto", T("webp.esatto", "Conserva i colori sotto le parti trasparenti"), false)),
         Metadati()
      ]);
   }

   public static byte[] ScriviWebP(ImmagineDaSalvare immagine, OpzioniFormato? opzioni, string percorso)
   {
      using MagickImage webp = immagine.Magick(immagine.Trasparente, SKColors.White);
      webp.Format = MagickFormat.WebP;
      bool senzaPerdita = opzioni?.Scelta("compressione") == "senzaPerdita";
      webp.Quality = (uint)Math.Clamp(opzioni?.Numero("qualita") ?? 75, 0, 100);
      webp.Settings.SetDefines(new WebPWriteDefines
      {
         Lossless = senzaPerdita,
         Method = (opzioni?.Scelta("velocita") ?? "lenta") switch
         {
            "velocissima" => 0,
            "veloce" => 2,
            "media" => 4,
            "lentissima" => 6,
            _ => 5
         },
         Exact = opzioni?.Casella("esatto") == true
      });
      return webp.ToByteArray();
   }

   #endregion

   #region TIFF

   public static OpzioniFormato OpzioniTiff(ImmagineDaSalvare immagine, string percorso)
   {
      OpzioneScelta compressione = Scelta("compressione", T("tiff.compressione", "Compressione dell'immagine"), "lzw",
         V("nessuna", "tiff.nessuna", "Nessuna"),
         V("lzw", "tiff.lzw", "LZW"),
         V("zip", "tiff.zip", "ZIP"),
         V("jpeg", "tiff.jpeg", "JPEG"));
      OpzioneNumero qualita = Qualita(SalvataggioImmagini.QualitaPredefinita, 30, 60, 90, 100, attivaSe: () => compressione.Valore == "jpeg", minimo: 0);
      OpzioneCasella predittore = new("predittore", T("tiff.predittore", "Predittore orizzontale (file più piccolo con LZW e ZIP)"), true)
      {
         AttivaSe = () => compressione.Valore is "lzw" or "zip"
      };
      OpzioneCasella piramide = Casella("piramide", T("tiff.piramide", "Salva piramide di immagini (più risoluzioni nel file)"), false);
      return new OpzioniFormato("TIFF",
      [
         new(T("tiff.compressione", "Compressione dell'immagine"), compressione, qualita, predittore),
         new(T("tiff.ordinePixel", "Ordine dei pixel"),
            Scelta("ordinePixel", T("tiff.ordinePixel", "Ordine dei pixel"), "interfoliato",
               V("interfoliato", "tiff.interfoliato", "Interfoliato (RGBRGB)"),
               V("perCanale", "tiff.perCanale", "Per canale (RRGGBB)"))),
         new(T("tiff.ordineByte", "Ordine dei byte"),
            Scelta("ordineByte", T("tiff.ordineByte", "Ordine dei byte"), "ibm",
               V("ibm", "tiff.ibm", "PC Windows (Intel)"),
               V("mac", "tiff.mac", "Macintosh (Motorola)"))),
         new(T("tiff.altro", "Altro"),
            piramide,
            new OpzioneCasella("trasparenza", T("tiff.trasparenza", "Salva trasparenza"), true) { AttivaSe = () => immagine.Trasparente },
            new OpzioneCasella("bigTiff", T("tiff.bigTiff", "Usa il formato BigTIFF (file oltre 4 GB)"), false) { AttivaSe = () => !piramide.Selezionata }),
         new(T("tiff.livelli", "Compressione dei livelli"),
            Scelta("livelli", T("tiff.livelli", "Compressione dei livelli"), "rle",
               V("rle", "tiff.livelli.rle", "RLE (salvataggio più veloce, file più grande)", "file.format.tiffLayers"),
               V("zip", "tiff.livelli.zip", "ZIP (salvataggio più lento, file più piccolo)", "file.format.tiffLayers"),
               V("scarta", "tiff.livelli.scarta", "Unisci i livelli in un'immagine sola")))
      ]);
   }

   public static byte[] ScriviTiff(ImmagineDaSalvare immagine, OpzioniFormato? opzioni, string percorso)
   {
      bool alfa = immagine.Trasparente && (opzioni is null || opzioni.Casella("trasparenza"));
      using MagickImage tiff = immagine.Magick(alfa, SKColors.White);
      bool piramide = opzioni?.Casella("piramide") == true;
      tiff.Format = piramide ? MagickFormat.Ptif : opzioni?.Casella("bigTiff") == true ? MagickFormat.Tiff64 : MagickFormat.Tiff;
      string compressione = opzioni?.Scelta("compressione") ?? "lzw";
      tiff.Settings.Compression = compressione switch
      {
         "nessuna" => CompressionMethod.NoCompression,
         "zip" => CompressionMethod.Zip,
         "jpeg" => CompressionMethod.JPEG,
         _ => CompressionMethod.LZW
      };
      if (compressione == "jpeg")
      {
         tiff.Quality = (uint)Math.Clamp(opzioni?.Numero("qualita") ?? SalvataggioImmagini.QualitaPredefinita, 1, 100);
      }

      tiff.Settings.Interlace = opzioni?.Scelta("ordinePixel") == "perCanale" ? Interlace.Plane : Interlace.NoInterlace;
      tiff.Settings.SetDefines(new TiffWriteDefines
      {
         Endian = opzioni?.Scelta("ordineByte") == "mac" ? Endian.MSB : Endian.LSB,
         Predictor = compressione is "lzw" or "zip" && (opzioni is null || opzioni.Casella("predittore")) ? 2 : null,
         Alpha = alfa ? TiffAlpha.Unassociated : null
      });
      return tiff.ToByteArray();
   }

   #endregion

   #region JPEG 2000

   public static OpzioniFormato OpzioniJpeg2000(ImmagineDaSalvare immagine, string percorso)
   {
      OpzioneCasella senzaPerdita = Casella("senzaPerdita", T("j2k.senzaPerdita", "Senza perdita"), false);
      OpzioneNumero qualita = Qualita(50, 25, 50, 75, 90, attivaSe: () => !senzaPerdita.Selezionata, minimo: 1);
      return new OpzioniFormato("JPEG 2000",
      [
         new(T("j2k.immagine", "Impostazioni immagine"), senzaPerdita,
            Casella("veloce", T("j2k.veloce", "Modo veloce (meno livelli di risoluzione)"), false), qualita,
            Elenco("ordine", T("j2k.ordine", "Ordine di caricamento"), "miniatura",
               V("miniatura", "j2k.miniatura", "Miniatura che cresce (per risoluzione)"),
               V("qualita", "j2k.progressiva", "Progressivo (per qualità)"),
               V("colore", "j2k.colore", "Per componente di colore"),
               V("posizione", "j2k.posizione", "Per posizione"))),
         new(T("j2k.includi", "Includi"),
            new OpzioneCasella("trasparenza", T("j2k.trasparenza", "Includi trasparenza"), true) { AttivaSe = () => immagine.Trasparente },
            new OpzioneCasella("jp2", T("j2k.jp2", "Compatibile con JP2 (il file si legge con ogni lettore JPEG 2000)"), true)
            {
               AttivaSe = () => false,
               SuggerimentoBase = T("j2k.jp2.sempre", "ARPhoto scrive sempre file compatibili")
            },
            new OpzioneCasella("xml", T("j2k.xml", "Includi metadati XML"), false) { Funzione = "file.info" },
            new OpzioneCasella("xmp", T("metadati.xmp", "Includi metadati XMP"), false) { Funzione = "file.info" },
            new OpzioneCasella("exif", T("metadati.exif", "Includi metadati EXIF"), false) { Funzione = "file.info" },
            new OpzioneCasella("icc", T("profiloIcc", "Includi profilo ICC"), false) { Funzione = "edit.colorSettings" })
      ]);
   }

   public static byte[] ScriviJpeg2000(ImmagineDaSalvare immagine, OpzioniFormato? opzioni, string percorso)
   {
      bool alfa = immagine.Trasparente && (opzioni is null || opzioni.Casella("trasparenza"));
      using MagickImage j2k = immagine.Magick(alfa, SKColors.White);
      string estensione = Path.GetExtension(percorso).TrimStart('.').ToLowerInvariant();
      j2k.Format = estensione is "j2c" or "j2k" or "jpc" ? MagickFormat.J2c : MagickFormat.Jp2;
      bool senzaPerdita = opzioni?.Casella("senzaPerdita") == true;
      j2k.Quality = senzaPerdita ? 100 : DecibelJpeg2000(opzioni?.Numero("qualita") ?? 50);
      j2k.Settings.SetDefines(new Jp2WriteDefines
      {
         NumberResolutions = opzioni?.Casella("veloce") == true ? 3 : null,
         ProgressionOrder = (opzioni?.Scelta("ordine") ?? "miniatura") switch
         {
            "qualita" => Jp2ProgressionOrder.LRCP,
            "colore" => Jp2ProgressionOrder.CPRL,
            "posizione" => Jp2ProgressionOrder.PCRL,
            _ => Jp2ProgressionOrder.RLCP
         }
      });
      return j2k.ToByteArray();
   }

   /// <summary>
   /// Per il JPEG 2000 Magick legge la qualità come rapporto segnale/rumore in decibel: la scala da 1 a 99
   /// diventa da 20 dB (molto compresso) a quasi 60 dB (quasi senza perdita)
   /// </summary>
   public static uint DecibelJpeg2000(int qualita) => (uint)Math.Round(20 + Math.Clamp(qualita, 1, 99) * 0.4);

   #endregion

   #region JPEG XL e AVIF

   public static OpzioniFormato OpzioniJpegXl(ImmagineDaSalvare immagine, string percorso)
   {
      (OpzioneScelta compressione, OpzioneNumero qualita) = CompressioneEQualita();
      return new OpzioniFormato("JPEG XL",
      [
         new(T("compressione.colore", "Compressione del colore"), compressione, qualita),
         Metadati(),
         new(T("velocita", "Velocità"), Velocita("media"))
      ]);
   }

   public static byte[] ScriviJpegXl(ImmagineDaSalvare immagine, OpzioniFormato? opzioni, string percorso)
   {
      using MagickImage jxl = immagine.Magick(immagine.Trasparente, SKColors.White);
      jxl.Format = MagickFormat.Jxl;
      jxl.Quality = opzioni?.Scelta("compressione") == "senzaPerdita" ? 100 : (uint)Math.Clamp(opzioni?.Numero("qualita") ?? 75, 1, 99);
      jxl.Settings.SetDefines(new JxlWriteDefines
      {
         Effort = (opzioni?.Scelta("velocita") ?? "media") switch
         {
            "velocissima" => 1,
            "veloce" => 3,
            "lenta" => 8,
            "lentissima" => 9,
            _ => 7
         }
      });
      return jxl.ToByteArray();
   }

   public static OpzioniFormato OpzioniAvif(ImmagineDaSalvare immagine, string percorso)
   {
      (OpzioneScelta compressione, OpzioneNumero qualita) = CompressioneEQualita();
      return new OpzioniFormato("AVIF",
      [
         new(T("compressione.colore", "Compressione del colore"), compressione, qualita),
         new(T("avif.fedelta", "Fedeltà del colore"),
            Elenco("croma", T("avif.formato", "Formato"), "444",
               V("444", "avif.444", "Alta (4:4:4)"),
               V("422", "avif.422", "Media (4:2:2)"),
               V("420", "avif.420", "Bassa (4:2:0)"))),
         Metadati(),
         new(T("velocita", "Velocità"), Velocita("veloce"))
      ]);
   }

   public static byte[] ScriviAvif(ImmagineDaSalvare immagine, OpzioniFormato? opzioni, string percorso)
   {
      using MagickImage avif = immagine.Magick(immagine.Trasparente, SKColors.White);
      avif.Format = MagickFormat.Avif;
      bool senzaPerdita = opzioni?.Scelta("compressione") == "senzaPerdita";
      avif.Quality = senzaPerdita ? 100 : (uint)Math.Clamp(opzioni?.Numero("qualita") ?? 75, 1, 99);
      avif.Settings.SetDefine(MagickFormat.Heic, "chroma", senzaPerdita ? "444" : opzioni?.Scelta("croma") is { Length: > 0 } croma ? croma : "444");
      avif.Settings.SetDefine(MagickFormat.Heic, "speed", ((opzioni?.Scelta("velocita") ?? "veloce") switch
      {
         "velocissima" => 9,
         "media" => 6,
         "lenta" => 4,
         "lentissima" => 2,
         _ => 8
      }).ToString());
      return avif.ToByteArray();
   }

   //Compressione senza perdita o con perdita, e la qualità che vale solo con perdita
   private static (OpzioneScelta, OpzioneNumero) CompressioneEQualita()
   {
      OpzioneScelta compressione = Compressione();
      OpzioneNumero qualita = Qualita(75, 25, 50, 75, 90, () => compressione.Valore == "perdita");
      return (compressione, qualita);
   }

   #endregion
}
