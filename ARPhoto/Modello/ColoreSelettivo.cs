using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Colore selettivo: aggiunge o toglie inchiostro (ciano, magenta, giallo e nero) solo ai colori di un gruppo, e gli altri restano come sono. Ogni punto appartiene un po' alla tinta del suo canale più chiaro,
/// un po' a quella fra due canali e, secondo quanto è chiaro, ai bianchi, ai neutri o ai neri. I conti sono a numeri interi, da 0 a 255 per canale
/// </summary>
/// <param name="Assoluto">L'inchiostro si somma così com'è; altrimenti è in proporzione a quello che nel punto c'è già, e un bianco puro non cambia</param>
public sealed record ColoreSelettivo(InchiostriColore Rossi, InchiostriColore Gialli, InchiostriColore Verdi, InchiostriColore Cianici, InchiostriColore Blu, InchiostriColore Magenta,
   InchiostriColore Bianchi, InchiostriColore Neutri, InchiostriColore Neri, bool Assoluto = false) : RegolazioneLivello
{
   private const int Toni = 256, Canali = 3, Uno = byte.MaxValue, Quanti = 9, QuanteTinte = 6;

   public static ColoreSelettivo Iniziale { get; } = new(default, default, default, default, default, default, default, default, default);

   public override bool Neutra => Gruppi.All(g => g == default);

   public override RegolazioneLivello Ripristinata => Iniziale;

   public ColoreSelettivo NeiLimiti() => new(Rossi.NeiLimiti(), Gialli.NeiLimiti(), Verdi.NeiLimiti(), Cianici.NeiLimiti(), Blu.NeiLimiti(), Magenta.NeiLimiti(),
      Bianchi.NeiLimiti(), Neutri.NeiLimiti(), Neri.NeiLimiti(), Assoluto);

   #region I gruppi di colori

   /// <summary>Gli inchiostri dei nove gruppi, nell'ordine di <see cref="GruppoColori"/></summary>
   public IReadOnlyList<InchiostriColore> Gruppi => [Rossi, Gialli, Verdi, Cianici, Blu, Magenta, Bianchi, Neutri, Neri];

   public InchiostriColore Di(GruppoColori gruppo) => Gruppi[(int)gruppo];

   public ColoreSelettivo Con(GruppoColori gruppo, InchiostriColore inchiostri)
   {
      InchiostriColore nuovi = inchiostri.NeiLimiti();
      return gruppo switch
      {
         GruppoColori.Rossi => this with { Rossi = nuovi },
         GruppoColori.Gialli => this with { Gialli = nuovi },
         GruppoColori.Verdi => this with { Verdi = nuovi },
         GruppoColori.Cianici => this with { Cianici = nuovi },
         GruppoColori.Blu => this with { Blu = nuovi },
         GruppoColori.Magenta => this with { Magenta = nuovi },
         GruppoColori.Bianchi => this with { Bianchi = nuovi },
         GruppoColori.Neutri => this with { Neutri = nuovi },
         _ => this with { Neri = nuovi }
      };
   }

   /// <summary>Con quei nove gruppi, nell'ordine di <see cref="GruppoColori"/></summary>
   public static ColoreSelettivo Da(IReadOnlyList<InchiostriColore> g, bool assoluto) => new(g[0], g[1], g[2], g[3], g[4], g[5], g[6], g[7], g[8], assoluto);

   /// <summary>Quanto un colore appartiene a ogni gruppo, da 0 a 255</summary>
   public static int[] Pesi(SKColor colore)
   {
      int r = colore.Red, g = colore.Green, b = colore.Blue, alto = Math.Max(r, Math.Max(g, b)), basso = Math.Min(r, Math.Min(g, b)), mezzo = r + g + b - alto - basso;
      int[] pesi = new int[Quanti];
      pesi[(int)(r == alto ? GruppoColori.Rossi : g == alto ? GruppoColori.Verdi : GruppoColori.Blu)] = alto - mezzo;
      pesi[(int)(b == basso ? GruppoColori.Gialli : r == basso ? GruppoColori.Cianici : GruppoColori.Magenta)] = mezzo - basso;
      pesi[(int)GruppoColori.Bianchi] = Math.Max((2 * basso) - Uno, 0);
      pesi[(int)GruppoColori.Neri] = Math.Max(Uno - (2 * alto), 0);
      pesi[(int)GruppoColori.Neutri] = Uno - ((Math.Abs((2 * alto) - Uno) + Math.Abs((2 * basso) - Uno)) / 2);
      return pesi;
   }

   /// <summary>Il gruppo da cambiare per cambiare quel colore: la tinta che pesa di più o, per i colori quasi grigi, i bianchi, i neutri o i neri</summary>
   /// <param name="conToni">Sempre uno degli ultimi tre, anche per un colore vivo</param>
   public static GruppoColori Prevalente(SKColor colore, bool conToni = false)
   {
      const int Vivo = 24;
      int[] pesi = Pesi(colore);
      bool tinta = !conToni && pesi.Take(QuanteTinte).Sum() >= Vivo;
      return (GruppoColori)(tinta ? Enumerable.Range(0, QuanteTinte) : Enumerable.Range(QuanteTinte, Quanti - QuanteTinte)).MaxBy(i => pesi[i]);
   }

   #endregion

   #region Come cambiano i colori

   //Di quanto cambia un canale con tutto il peso su un gruppo: (inchiostro che c'è × N, con il segno) / H, o N e basta con l'inchiostro assoluto
   private static (int N, int H) Passo(int coperto, bool assoluto)
   {
      int quanto = Math.Abs(coperto);
      if (assoluto)
      {
         int fisso = ((quanto * Uno) + 50) / 100;
         return (coperto > 0 ? -fisso : fisso, 1);
      }

      if (coperto <= 0)
      {
         return (((quanto * Uno) + 49) / 100, Uno);
      }

      //L'inchiostro con cui il canale arriva a zero
      int pieno = ((2 * Uno * 100) + 100 + coperto) / (2 * (100 + coperto));
      return (pieno - Uno, pieno);
   }

   private static int Mosso(int tono, (int N, int H) passo, bool assoluto)
   {
      int inchiostro = Uno - tono, fino = ((2 * (assoluto ? 1 : inchiostro) * Math.Abs(passo.N)) + passo.H - 1) / (2 * passo.H);
      return Math.Clamp(passo.N < 0 ? -fino : fino, -tono, inchiostro);
   }

   /// <summary>Che cosa diventa un colore</summary>
   public SKColor Cambiato(SKColor colore)
   {
      ColoreSelettivo valori = NeiLimiti();
      int[] pesi = Pesi(colore);
      return new SKColor(Canale(0, colore.Red), Canale(1, colore.Green), Canale(2, colore.Blue));

      byte Canale(int canale, int tono)
      {
         int somma = 0;
         for (int g = 0; g < Quanti; g++)
         {
            somma += pesi[g] == 0 ? 0 : pesi[g] * Mosso(tono, Passo(valori.Gruppi[g].Coperto(canale), Assoluto), Assoluto);
         }

         int quanto = ((2 * Math.Abs(somma)) + Uno) / (2 * Uno);
         return (byte)Math.Clamp(tono + (somma < 0 ? -quanto : quanto), 0, Uno);
      }
   }

   //Le stesse formule di Cambiato, ma un gruppo sceglie i suoi numeri prima del conto: così se ne fanno quattro invece di nove. Prima di togliere la virgola i risultati non sono mai vicini a un numero intero, dove
   //potrebbe sbagliare, e per lo stesso motivo i negativi si troncano verso il basso con un'aggiunta diversa
   private const string Conto = """
      uniform float3 n[9];
      uniform float3 o[9];
      uniform float2 modo;

      half4 main(half4 c) {
         float3 x = floor(clamp(float3(c.rgb) / max(float(c.a), 0.001), 0.0, 1.0) * 255.0 + 0.5);
         float3 w = 255.0 - x, k = w * modo.x + modo.y;
         float alto = max(x.r, max(x.g, x.b)), basso = min(x.r, min(x.g, x.b)), mezzo = x.r + x.g + x.b - alto - basso;
         float3 s = float3(0.0);
         TINTE
         TONI
         return half4(half3(clamp(floor(x + s / 255.0 + 0.5), 0.0, 255.0) / 255.0), 1.0);
      }
      """;

   private const string ContoTinte = """
         s += (alto - mezzo) * clamp(floor(k * (x.r == alto ? n[0] : x.g == alto ? n[2] : n[4]) + (x.r == alto ? o[0] : x.g == alto ? o[2] : o[4])), -x, w)
            + (mezzo - basso) * clamp(floor(k * (x.b == basso ? n[1] : x.r == basso ? n[3] : n[5]) + (x.b == basso ? o[1] : x.r == basso ? o[3] : o[5])), -x, w);
      """;

   private const string ContoToni = """
         bool scuro = basso < 128.0;
         s += max(scuro ? 255.0 - 2.0 * alto : 2.0 * basso - 255.0, 0.0) * clamp(floor(k * (scuro ? n[8] : n[6]) + (scuro ? o[8] : o[6])), -x, w)
            + (255.0 - (abs(2.0 * alto - 255.0) + abs(2.0 * basso - 255.0)) / 2.0) * clamp(floor(k * n[7] + o[7]), -x, w);
      """;

   //Se cambiano solo le tinte, o solo bianchi, neutri e neri, l'altra metà del conto non serve
   private static readonly Lazy<SKRuntimeEffect> _tutto = new(() => Compila(ContoTinte, ContoToni)), _tinte = new(() => Compila(ContoTinte, string.Empty)), _toni = new(() => Compila(string.Empty, ContoToni));

   private static SKRuntimeEffect Compila(string tinte, string toni) => SKRuntimeEffect.CreateColorFilter(Conto.Replace("TINTE", tinte).Replace("TONI", toni), out string errori) ?? throw new InvalidOperationException(errori);

   private static readonly byte[] _piena = [.. Enumerable.Repeat(byte.MaxValue, Toni)];
   private static readonly byte[] _uguale = [.. Enumerable.Range(0, Toni).Select(v => (byte)v)];

   public override SKColorFilter Filtro()
   {
      ColoreSelettivo valori = NeiLimiti();
      if (valori.Neutra)
      {
         return SKColorFilter.CreateTable(_piena, _uguale, _uguale, _uguale);
      }

      (int N, int H)[] passi = [.. valori.Gruppi.SelectMany(g => Enumerable.Range(0, Canali).Select(c => Passo(g.Coperto(c), Assoluto)))];
      SKRuntimeEffect programma = (valori.Gruppi.Take(QuanteTinte).All(g => g == default) ? _toni : valori.Gruppi.Skip(QuanteTinte).All(g => g == default) ? _tinte : _tutto).Value;
      using SKRuntimeEffectUniforms numeri = new(programma)
      {
         ["n"] = passi.Select(p => (float)p.N / p.H).ToArray(),
         ["o"] = passi.Select(p => (float)(p.N < 0 ? (p.H + 0.5) / (2 * p.H) : (p.H - 0.5) / (2 * p.H))).ToArray(),
         ["modo"] = Assoluto ? new float[] { 0, 1 } : new float[] { 1, 0 }
      };
      return programma.ToColorFilter(numeri);
   }

   #endregion

   #region Automatica e valori pronti

   /// <summary>
   /// Toglie la dominante dai grigi: gli inchiostri di neri, neutri e bianchi con cui il colore medio dei punti quasi grigi, un po' per fascia di toni, diventa un grigio. Le sei tinte e il metodo restano come sono.
   /// Una fascia con pochi di quei punti resta ferma
   /// </summary>
   /// <param name="grigi">Il colore medio dei punti quasi grigi scuri, di mezzo e chiari; null = ce ne sono troppo pochi</param>
   public static ColoreSelettivo Automatica(IReadOnlyList<SKColor?> grigi, ColoreSelettivo adesso)
   {
      const int Giri = 3;
      ColoreSelettivo valori = adesso with { Bianchi = default, Neutri = default, Neri = default };
      //Ogni gruppo cambia un po' anche i toni degli altri: dopo qualche giro si fermano tutti
      for (int giro = 0; giro < Giri; giro++)
      {
         foreach ((int fascia, GruppoColori gruppo) in new[] { (0, GruppoColori.Neri), (2, GruppoColori.Bianchi), (1, GruppoColori.Neutri) })
         {
            if (grigi[fascia] is SKColor colore)
            {
               ColoreSelettivo senza = valori.Con(gruppo, default);
               valori = Scarto(senza.Cambiato(colore)) <= 1 ? senza : senza.Pareggia(gruppo, colore);
            }
         }
      }

      return valori;
   }

   private static int Scarto(SKColor c) => Math.Max(c.Red, Math.Max(c.Green, c.Blue)) - Math.Min(c.Red, Math.Min(c.Green, c.Blue));

   //Ogni canale dipende solo dal suo inchiostro: si cerca quello che lo porta più vicino alla luce che il punto ha già, e fra due uguali il più piccolo
   private ColoreSelettivo Pareggia(GruppoColori gruppo, SKColor colore)
   {
      const int Limite = 40;
      SKColor adesso = Cambiato(colore);
      double luce = (0.30 * adesso.Red) + (0.59 * adesso.Green) + (0.11 * adesso.Blue);
      SKColor[] prove = [.. Enumerable.Range(-Limite, (2 * Limite) + 1).Select(v => Con(gruppo, new(v, v, v, 0)).Cambiato(colore))];
      return Con(gruppo, new(Migliore(c => c.Red), Migliore(c => c.Green), Migliore(c => c.Blue), 0));

      int Migliore(Func<SKColor, byte> canale) => Enumerable.Range(0, prove.Length).MinBy(i => (Math.Abs(canale(prove[i]) - luce), Math.Abs(i - Limite))) - Limite;
   }

   /// <summary>I valori pronti, con la chiave del loro nome</summary>
   public static IReadOnlyList<(string Chiave, ColoreSelettivo Valori)> Predefiniti { get; } =
   [
      ("cieloProfondo", Iniziale with { Cianici = new(30, 5, -10, 10), Blu = new(40, 15, -30, 15) }),
      ("mareTurchese", Iniziale with { Cianici = new(25, -30, 5, 0), Blu = new(20, -40, 0, 0) }),
      ("verdiNaturali", Iniziale with { Gialli = new(15, 0, 5, 5), Verdi = new(20, 15, 25, 15) }),
      ("autunno", Iniziale with { Gialli = new(-30, 25, 10, 0), Verdi = new(-90, 40, 20, 0) }),
      ("pelleMenoRossa", Iniziale with { Rossi = new(12, -18, -10, -8), Gialli = new(0, -6, -8, 0) }),
      ("tramonto", Iniziale with { Rossi = new(-20, 10, 30, 0), Gialli = new(-20, 15, 25, 0), Neutri = new(-6, 0, 12, 0) }),
      ("cinema", Iniziale with { Rossi = new(-10, 0, 15, 0), Bianchi = new(-8, 0, 12, 0), Neri = new(12, 0, -12, 0) }),
      ("bianchiPuliti", Iniziale with { Bianchi = new(0, 0, 0, -40) }),
      ("neriProfondi", Iniziale with { Neutri = new(0, 0, 0, 5), Neri = new(0, 0, 0, 35) }),
      ("neriSbiaditi", Iniziale with { Neri = new(0, 0, 0, -20), Assoluto = true })
   ];

   #endregion
}
