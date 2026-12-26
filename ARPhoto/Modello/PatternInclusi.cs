using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>Una cartella dell'elenco dei pattern. Il nome è quello scelto dall'utente o la chiave di una di quelle incluse</summary>
public sealed record GruppoPattern(string Nome, IReadOnlyList<Pattern> Pattern);

/// <summary>
/// I pattern con cui parte l'elenco, divisi in gruppi. Non ci sono file: ognuno è una formula o pochi tratti, e si disegna la prima volta che serve.
/// Il loro nome è una chiave che comincia con <see cref="Segno"/>: quello che si legge viene dai testi della lingua (<c>patternIncluso.*</c> e <c>patterns.gruppo.*</c>)
/// </summary>
public static class PatternInclusi
{
   public const char Segno = GradientiInclusi.Segno;

   private static readonly Dictionary<string, (string Chiave, string Italiano)> _nomi = [];
   private static readonly Dictionary<string, Pattern> _tutti = [];

   public static IReadOnlyList<GruppoPattern> Tutti { get; } =
   [
      Gruppo("tessuti", "Tessuti",
         Punti("tela", "Tela", 32, 32, (x, y) =>
         {
            //Un filo sopra e uno sotto, a turno
            bool sopra = ((x / 4) + (y / 4)) % 2 == 0;
            double filo = Math.Sin(((sopra ? y : x) % 4 + 0.5) / 4 * Math.PI);
            return Grigio((sopra ? 150 : 128) + (70 * filo) + (14 * Nube(x, y, 32, 32, 16, 3)), 1, 0.985, 0.95);
         }),
         Punti("lino", "Lino", 128, 128, (x, y) =>
            Grigio(196 + (46 * (Nube(x, y, 128, 128, 4, 64, 11) - 0.5)) + (46 * (Nube(x, y, 128, 128, 64, 4, 12) - 0.5)) + (22 * (Caso(x, y, 13) - 0.5)), 1, 0.97, 0.9)),
         Punti("spigato", "Spigato", 32, 16, (x, y) =>
         {
            int lungo = x < 16 ? x + y : 31 - x + y;
            return Grigio((lungo % 8 < 4 ? 92 : 158) + (18 * (Caso(x, y, 21) - 0.5)), 1, 0.98, 0.95);
         }),
         Punti("scozzese", "Scozzese", 96, 96, (x, y) =>
         {
            return (x + y) % 4 < 2 ? Fascia(x) : Fascia(y);

            static SKColor Fascia(int posto) => posto switch { < 28 => new(158, 27, 38), < 32 => new(240, 200, 70), < 44 => new(24, 50, 88), < 52 => new(20, 74, 52), < 64 => new(24, 50, 88), < 68 => new(240, 200, 70), _ => new(158, 27, 38) };
         }),
         Punti("denim", "Denim", 96, 96, (x, y) =>
         {
            double filo = (x + (y * 2)) % 6 < 2 ? 1 : 0;
            return Misto(new(38, 62, 104), new(148, 172, 206), (0.42 * filo) + (0.34 * Nube(x, y, 96, 96, 48, 5, 31)) + (0.14 * Caso(x, y, 32)) - 0.06);
         }),
         Punti("maglia", "Maglia", 24, 20, (x, y) =>
         {
            //Ogni punto è una V: due gocce inclinate
            int colonna = x % 12, meta = colonna < 6 ? colonna : 11 - colonna;
            double alto = (((y - (meta * 1.1)) % 10) + 10) % 10, tondo = Math.Sin((meta + 0.6) / 6.6 * Math.PI) * Math.Sin((alto + 0.5) / 10 * Math.PI);
            return Misto(new(96, 40, 48), new(214, 104, 104), Math.Clamp((tondo * 1.25) - 0.08, 0, 1));
         })),
      Gruppo("geometrici", "Geometrici",
         Punti("scacchiera", "Scacchiera", 32, 32, (x, y) => (x < 16) == (y < 16) ? new(40, 44, 52) : new(238, 238, 234)),
         Punti("quadretti", "Quadretti", 32, 32, (x, y) => Misto(SKColors.White, new(196, 40, 56), ((x < 16 ? 0.5 : 0) + (y < 16 ? 0.5 : 0)) * 0.94)),
         Punti("righe", "Righe", 24, 24, (_, y) => y < 12 ? new(28, 60, 110) : new(244, 244, 240)),
         Tratti("diagonali", "Diagonali", 32, 32, new(250, 206, 60), tela =>
         {
            using SKPaint nero = Pennello(new(34, 34, 38));
            tela.DrawPath(Poligono(0, 0, 16, 0, 0, 16), nero);
            tela.DrawPath(Poligono(32, 0, 32, 16, 16, 32, 0, 32), nero);
         }),
         Tratti("pois", "Pois", 40, 40, new(236, 84, 96), tela =>
         {
            using SKPaint bianco = Pennello(SKColors.White);
            tela.DrawCircle(10, 10, 6.5f, bianco);
            tela.DrawCircle(30, 30, 6.5f, bianco);
         }),
         Tratti("zigzag", "Zigzag", 40, 24, new(248, 246, 240), tela =>
         {
            using SKPaint verde = Tratto(new(24, 122, 120), 6);
            tela.DrawPath(Linea(-20, 6, 0, 18, 20, 6, 40, 18, 60, 6), verde);
         }),
         Tratti("onde", "Onde", 48, 24, new(214, 236, 244), tela =>
         {
            using SKPaint blu = Tratto(new(38, 104, 168), 4);
            using SKPath onda = new();
            onda.MoveTo(-12, 12);
            onda.CubicTo(-4, 0, 4, 0, 12, 12);
            onda.CubicTo(20, 24, 28, 24, 36, 12);
            onda.CubicTo(44, 0, 52, 0, 60, 12);
            tela.DrawPath(onda, blu);
         }),
         Tratti("esagoni", "Esagoni", 42, 72, new(246, 190, 64), tela =>
         {
            using SKPaint miele = Tratto(new(150, 84, 12), 3);
            tela.DrawPath(Linea(0, 12, 21, 0, 42, 12, 42, 36, 21, 48, 0, 36, 0, 12), miele);
            tela.DrawLine(21, 48, 21, 72, miele);
         }),
         Tratti("triangoli", "Triangoli", 48, 42, new(236, 240, 242), tela =>
         {
            using SKPaint scuro = Pennello(new(52, 78, 104)), chiaro = Pennello(new(126, 172, 190));
            tela.DrawPath(Poligono(0, 21, 12, 0, 24, 21), scuro);
            tela.DrawPath(Poligono(24, 21, 36, 0, 48, 21), chiaro);
            tela.DrawPath(Poligono(12, 42, 24, 21, 36, 42), chiaro);
            tela.DrawPath(Poligono(36, 42, 48, 21, 60, 42), scuro);
         }),
         Tratti("cubi", "Cubi", 42, 72, new(232, 228, 218), tela =>
         {
            using SKPaint medio = Pennello(new(176, 132, 96)), scuro = Pennello(new(96, 62, 48));
            tela.DrawPath(Poligono(0, 12, 21, 24, 21, 48, 0, 36), medio);
            tela.DrawPath(Poligono(42, 12, 21, 24, 21, 48, 42, 36), scuro);
            tela.DrawPath(Poligono(21, 48, 42, 60, 42, 84, 21, 72), medio);
            tela.DrawPath(Poligono(21, 48, 0, 60, 0, 84, 21, 72), scuro);
         }),
         Punti("squame", "Squame", 40, 20, (x, y) =>
         {
            //Ogni fila copre la parte alta di quella sotto: di una squama si vede solo il bordo di fondo. Sedici prove per pixel, perché i bordi siano lisci
            double rosso = 0, verde = 0, blu = 0;
            for (int i = 0; i < 16; i++)
            {
               SKColor colore = Squama(x + (((i % 4) + 0.5) / 4), y + (((i / 4) + 0.5) / 4));
               (rosso, verde, blu) = (rosso + colore.Red, verde + colore.Green, blu + colore.Blue);
            }

            return new((byte)(rosso / 16), (byte)(verde / 16), (byte)(blu / 16));

            static SKColor Squama(double x, double y)
            {
               for (int fila = (int)Math.Floor(y / 10) - 2; ; fila++)
               {
                  double lato = ((((x - (fila % 2 == 0 ? 0 : 20)) % 40) + 60) % 40) - 20, raggio = Math.Sqrt((lato * lato) + ((y - (fila * 10)) * (y - (fila * 10))));
                  if (raggio <= 20)
                  {
                     return raggio > 18.4 ? new(18, 78, 88) : Misto(new(196, 232, 212), new(48, 146, 146), (raggio - 6) / 12);
                  }
               }
            }
         })),
      Gruppo("superfici", "Superfici",
         Punti("mattoni", "Mattoni", 96, 64, (x, y) =>
         {
            int fila = y / 16, sposta = fila % 2 * 24, lungo = (x + sposta) % 48, alto = y % 16;
            double grana = 0.24 * (Nube(x, y, 96, 64, 24, 16, 41) - 0.5);
            return lungo < 3 || alto < 3 ? Misto(new(170, 162, 150), new(212, 206, 194), 0.5 + grana)
               : Misto(new(122, 48, 34), new(188, 92, 64), (0.7 * Caso((x + sposta) % 96 / 48, fila, 42)) + 0.15 + grana + (alto < 5 || lungo < 5 ? 0.18 : 0) - (alto > 14 || lungo > 46 ? 0.2 : 0));
         }),
         Punti("piastrelle", "Piastrelle", 64, 64, (x, y) =>
         {
            int bordo = Math.Min(Math.Min(x, y), Math.Min(63 - x, 63 - y));
            return bordo < 2 ? new(176, 182, 184) : Misto(new(120, 176, 190), new(222, 240, 242), 0.35 + (0.3 * (126 - x - y) / 126) + (bordo < 5 ? (x + y < 63 ? 0.28 : -0.2) : 0) + (0.08 * Nube(x, y, 64, 64, 8, 8, 44)));
         }),
         Punti("assi", "Assi di legno", 256, 128, (x, y) =>
         {
            int asse = y / 32, alto = y % 32, posto = (x + (asse * 104)) % 256;
            double vena = Nube(posto, y, 256, 128, 4, 64, 51 + asse) + (0.5 * Nube(posto, y, 256, 128, 8, 64, 61 + asse));
            double righe = Math.Abs(Math.Sin((vena * 9) + (alto * 0.18)));
            return alto < 1 || posto < 1 ? new(58, 36, 22) : Misto(new(122, 78, 44), new(204, 152, 98), (0.6 * righe) + (0.24 * Caso(asse, 7, 52)) + (0.12 * Caso(x, y, 53)));
         }),
         Punti("carta", "Carta ruvida", 128, 128, (x, y) => Grigio(232 + (26 * (Fitta(x, y, 128, 16, 3, 71) - 0.5)) + (12 * (Caso(x, y, 72) - 0.5)), 1, 0.99, 0.965)),
         Punti("cemento", "Cemento", 256, 256, (x, y) => Grigio(150 + (70 * (Fitta(x, y, 256, 4, 6, 81) - 0.5)) + (16 * (Caso(x, y, 82) - 0.5)) - (Caso(x / 2, y / 2, 83) > 0.996 ? 40 : 0), 1, 0.995, 0.98)),
         Punti("marmo", "Marmo", 256, 256, (x, y) =>
         {
            double piega = Fitta(x, y, 256, 4, 5, 91), vena = Math.Abs(Math.Sin(((x + y) / 256.0 * Math.PI * 2) + (piega * 9)));
            return Misto(new(118, 124, 134), new(246, 246, 244), Math.Pow(vena, 0.35) - (0.12 * Fitta(x, y, 256, 8, 4, 92)));
         }),
         Punti("metallo", "Metallo spazzolato", 256, 128, (x, y) => Grigio(170 + (56 * (Nube(x, y, 256, 128, 4, 128, 101) - 0.5)) + (30 * (Nube(x, y, 256, 128, 16, 128, 102) - 0.5)), 0.97, 0.985, 1)),
         Punti("pelle", "Pelle", 128, 128, (x, y) =>
         {
            (double vicino, double secondo) = Celle(x, y, 128, 16, 111);
            return Misto(new(66, 34, 22), new(156, 92, 58), Math.Clamp((secondo - vicino) * 1.5, 0, 0.75) + (0.25 * Fitta(x, y, 128, 8, 3, 112)));
         })),
      Gruppo("natura", "Natura",
         Punti("sabbia", "Sabbia", 128, 128, (x, y) =>
            Misto(new(176, 136, 88), new(242, 218, 172), 0.5 + (0.32 * Math.Sin((y / 16.0 * Math.PI) + (4 * Fitta(x, y, 128, 2, 3, 121)))) + (0.4 * (Caso(x, y, 122) - 0.5)))),
         Tratti("prato", "Prato", 96, 96, new(44, 92, 36), tela =>
         {
            for (int i = 0; i < 420; i++)
            {
               float x = (float)(Caso(i, 1, 131) * 96), y = (float)(Caso(i, 2, 131) * 96), alto = 8 + (float)(Caso(i, 3, 131) * 12), piega = (float)(Caso(i, 4, 131) - 0.5) * 12;
               using SKPaint filo = Tratto(Misto(new(38, 88, 30), new(154, 200, 84), Caso(i, 5, 131)), 1.6f);
               using SKPath stelo = new();
               stelo.MoveTo(x, y);
               stelo.QuadTo(x, y - (alto / 2), x + piega, y - alto);
               tela.DrawPath(stelo, filo);
            }
         }),
         Punti("acqua", "Acqua", 128, 128, (x, y) =>
         {
            double mossoX = x + (10 * Math.Sin(y / 128.0 * Math.Tau * 2)), mossoY = y + (8 * Math.Sin(x / 128.0 * Math.Tau * 2));
            (double vicino, double secondo) = Celle(mossoX, mossoY, 128, 5, 141);
            return Misto(new(18, 104, 156), new(214, 244, 250), Math.Pow(1 - Math.Clamp((secondo - vicino) * 1.5, 0, 1), 5) + (0.22 * vicino));
         }),
         Tratti("foglie", "Foglie", 80, 80, new(236, 238, 222), tela =>
         {
            foreach ((float x, float y, float giro, SKColor colore) in new[]
            {
               (20f, 22f, 35f, new SKColor(70, 122, 72)), (60f, 18f, -50f, new SKColor(140, 172, 96)), (42f, 48f, 95f, new SKColor(38, 88, 66)),
               (12f, 62f, -20f, new SKColor(168, 186, 110)), (68f, 66f, 20f, new SKColor(86, 142, 98))
            })
            {
               using SKPaint verde = Pennello(colore), nervo = Tratto(new(236, 238, 222), 1.2f);
               using SKPath foglia = new();
               foglia.MoveTo(0, -17);
               foglia.CubicTo(12, -8, 11, 8, 0, 17);
               foglia.CubicTo(-11, 8, -12, -8, 0, -17);
               _ = tela.Save();
               tela.Translate(x, y);
               tela.RotateDegrees(giro);
               tela.DrawPath(foglia, verde);
               tela.DrawLine(0, -12, 0, 21, nervo);
               tela.Restore();
            }
         }),
         Punti("nuvole", "Nuvole", 256, 256, (x, y) => Misto(new(86, 148, 210), SKColors.White, Math.Clamp((Fitta(x, y, 256, 3, 6, 151) - 0.38) * 3, 0, 1))),
         Punti("ghiaia", "Ghiaia", 160, 160, (x, y) =>
         {
            (double vicino, double secondo) = Celle(x, y, 160, 10, 161);
            return Misto(new(54, 52, 50), new(196, 190, 180), Math.Clamp((secondo - vicino) * 2.2, 0, 0.85) + (0.2 * (Fitta(x, y, 160, 16, 3, 162) - 0.5)));
         })),
      Gruppo("trasparenti", "Trasparenti",
         Tratti("puntini", "Puntini", 12, 12, null, tela =>
         {
            using SKPaint nero = Pennello(SKColors.Black);
            tela.DrawCircle(3, 3, 1.8f, nero);
            tela.DrawCircle(9, 9, 1.8f, nero);
         }),
         Punti("righine", "Righine", 4, 4, (_, y) => y < 2 ? SKColors.Black : SKColor.Empty),
         Punti("griglia", "Griglia", 20, 20, (x, y) => x == 0 || y == 0 ? SKColors.Black : SKColor.Empty),
         Tratti("tratteggio", "Tratteggio", 12, 12, null, tela =>
         {
            using SKPaint nero = Tratto(SKColors.Black, 1.4f);
            tela.DrawLine(-3, 15, 15, -3, nero);
         }),
         Tratti("incrociato", "Tratteggio incrociato", 14, 14, null, tela =>
         {
            using SKPaint nero = Tratto(SKColors.Black, 1.2f);
            tela.DrawLine(-3, 17, 17, -3, nero);
            tela.DrawLine(-3, -3, 17, 17, nero);
         }),
         Tratti("crocette", "Crocette", 24, 24, null, tela =>
         {
            using SKPaint bianco = Tratto(SKColors.White, 2);
            tela.DrawLine(3, 6, 9, 6, bianco);
            tela.DrawLine(6, 3, 6, 9, bianco);
            tela.DrawLine(15, 18, 21, 18, bianco);
            tela.DrawLine(18, 15, 18, 21, bianco);
         }),
         Tratti("stelle", "Stelle", 48, 48, null, tela =>
         {
            using SKPaint bianco = Pennello(SKColors.White);
            tela.DrawPath(Stella(12, 14, 8), bianco);
            tela.DrawPath(Stella(36, 38, 8), bianco);
         }),
         Punti("scintille", "Scintille", 128, 128, (x, y) => Caso(x, y, 171) is > 0.985 and double caso ? SKColors.White.WithAlpha((byte)(90 + ((caso - 0.985) / 0.015 * 165))) : SKColor.Empty))
   ];

   /// <summary>Quello di un effetto appena creato</summary>
   public static Pattern Iniziale { get; } = _tutti[Segno + "tela"];

   /// <summary>Il pattern incluso con questa chiave; null se non è una di loro</summary>
   public static Pattern? Trova(string nome) => nome.StartsWith(Segno) ? _tutti.GetValueOrDefault(nome) : null;

   /// <summary>La chiave del testo e il nome italiano di un pattern incluso, o di un gruppo incluso; null se il nome l'ha scelto l'utente</summary>
   public static (string Chiave, string Italiano)? Testo(string nome) => nome.StartsWith(Segno) && _nomi.TryGetValue(nome, out (string, string) testo) ? testo : null;

   private static GruppoPattern Gruppo(string chiave, string italiano, params Pattern[] pattern)
   {
      _nomi[Segno + "gruppo." + chiave] = ("patterns.gruppo." + chiave, italiano);
      return new(Segno + "gruppo." + chiave, pattern);
   }

   private static Pattern Nuovo(string chiave, string italiano, Func<Mattonella> disegno)
   {
      Pattern pattern = new(Segno + chiave, disegno);
      _nomi[pattern.Nome] = ("patternIncluso." + chiave, italiano);
      return _tutti[pattern.Nome] = pattern;
   }

   //Un colore per ogni punto: i conti devono dare lo stesso da un bordo e da quello opposto
   private static Pattern Punti(string chiave, string italiano, int larghezza, int altezza, Func<int, int, SKColor> colore) => Nuovo(chiave, italiano, () =>
   {
      uint[] colori = new uint[larghezza * altezza];
      _ = Parallel.For(0, altezza, y =>
      {
         for (int x = 0; x < larghezza; x++)
         {
            colori[(y * larghezza) + x] = (uint)colore(x, y);
         }
      });
      if (colori.AsSpan().ContainsAnyExceptInRange(0xFF000000, uint.MaxValue))
      {
         Pattern.SenzaAloni(colori, larghezza, altezza);
      }

      return new(larghezza, altezza, colori);
   });

   //Quello che esce da un bordo rientra dall'altro
   private static Pattern Tratti(string chiave, string italiano, int larghezza, int altezza, SKColor? fondo, Action<SKCanvas> disegna) => Nuovo(chiave, italiano, () =>
   {
      using SKBitmap immagine = StatoDocumento.NuovaBitmap(larghezza, altezza);
      using (SKCanvas tela = new(immagine))
      {
         tela.Clear(fondo ?? SKColors.Transparent);
         for (int i = 0; i < 9; i++)
         {
            _ = tela.Save();
            tela.Translate(((i % 3) - 1) * larghezza, ((i / 3) - 1) * altezza);
            disegna(tela);
            tela.Restore();
         }
      }

      return Pattern.Da(string.Empty, immagine).Disegno;
   });

   private static SKPaint Pennello(SKColor colore) => new() { Color = colore, IsAntialias = true };

   private static SKPaint Tratto(SKColor colore, float largo) => new() { Color = colore, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = largo, StrokeJoin = SKStrokeJoin.Miter };

   private static SKPath Poligono(params float[] punti)
   {
      SKPath forma = Linea(punti);
      forma.Close();
      return forma;
   }

   private static SKPath Linea(params float[] punti)
   {
      SKPath linea = new();
      linea.MoveTo(punti[0], punti[1]);
      for (int i = 2; i < punti.Length; i += 2)
      {
         linea.LineTo(punti[i], punti[i + 1]);
      }

      return linea;
   }

   private static SKPath Stella(float x, float y, float raggio) => Poligono([.. Enumerable.Range(0, 10).SelectMany(i =>
   {
      double angolo = (i * Math.PI / 5) - (Math.PI / 2), quanto = i % 2 == 0 ? raggio : raggio * 0.42;
      return new[] { x + (float)(quanto * Math.Cos(angolo)), y + (float)(quanto * Math.Sin(angolo)) };
   })]);

   private static SKColor Grigio(double valore, double rosso, double verde, double blu) => new(Byte(valore * rosso), Byte(valore * verde), Byte(valore * blu));

   private static SKColor Misto(SKColor da, SKColor a, double quanto)
   {
      double q = Math.Clamp(quanto, 0, 1);
      return new(Byte(da.Red + ((a.Red - da.Red) * q)), Byte(da.Green + ((a.Green - da.Green) * q)), Byte(da.Blue + ((a.Blue - da.Blue) * q)));
   }

   private static byte Byte(double valore) => (byte)Math.Round(Math.Clamp(valore, 0, 255));

   //Un numero fra 0 e 1 che sembra a caso ma per lo stesso posto è sempre lo stesso
   private static double Caso(int x, int y, int seme)
   {
      uint n = ((uint)x * 0x9E3779B1) ^ ((uint)y * 0x85EBCA77) ^ ((uint)seme * 0xC2B2AE3D);
      n = (n ^ (n >> 15)) * 0x2C1B3C6D;
      n = (n ^ (n >> 12)) * 0x297A2D39;
      return (n ^ (n >> 15)) / 4294967296.0;
   }

   private static double Nube(int x, int y, int larghezza, int altezza, int celle, int seme) => Nube(x, y, larghezza, altezza, celle, celle, seme);

   //Valori a caso agli incroci di una griglia, con un passaggio morbido in mezzo; l'ultima cella si unisce alla prima
   private static double Nube(int x, int y, int larghezza, int altezza, int celleX, int celleY, int seme)
   {
      double u = (double)x * celleX / larghezza, v = (double)y * celleY / altezza;
      int x0 = (int)u, y0 = (int)v;
      double a = Morbido(u - x0), b = Morbido(v - y0);
      return Fra(Fra(Uno(x0, y0), Uno(x0 + 1, y0), a), Fra(Uno(x0, y0 + 1), Uno(x0 + 1, y0 + 1), a), b);

      double Uno(int cx, int cy) => Caso(cx % celleX, cy % celleY, seme);

      static double Morbido(double t) => t * t * (3 - (2 * t));

      static double Fra(double da, double a, double t) => da + ((a - da) * t);
   }

   //Nubi sempre più fitte e più leggere, una sull'altra; da 0 a 1
   private static double Fitta(int x, int y, int lato, int celle, int volte, int seme)
   {
      double somma = 0, peso = 1, tutto = 0;
      for (int i = 0; i < volte && celle <= lato; i++, celle *= 2, peso /= 2)
      {
         somma += peso * Nube(x, y, lato, lato, celle, seme + i);
         tutto += peso;
      }

      return somma / tutto;
   }

   //La distanza dal punto più vicino e dal secondo, con un punto a caso in ogni cella; in celle
   private static (double Vicino, double Secondo) Celle(double x, double y, int lato, int celle, int seme)
   {
      double u = x * celle / lato, v = y * celle / lato, primo = double.MaxValue, secondo = double.MaxValue;
      int x0 = (int)Math.Floor(u), y0 = (int)Math.Floor(v);
      for (int cy = y0 - 1; cy <= y0 + 1; cy++)
      {
         for (int cx = x0 - 1; cx <= x0 + 1; cx++)
         {
            int dx = ((cx % celle) + celle) % celle, dy = ((cy % celle) + celle) % celle;
            double lontano = Math.Sqrt(Math.Pow(cx + Caso(dx, dy, seme) - u, 2) + Math.Pow(cy + Caso(dx, dy, seme + 1) - v, 2));
            if (lontano < primo)
            {
               (primo, secondo) = (lontano, primo);
            }
            else if (lontano < secondo)
            {
               secondo = lontano;
            }
         }
      }

      return (primo, secondo);
   }
}
