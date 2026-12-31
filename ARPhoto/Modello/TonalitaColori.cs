using System.Runtime.InteropServices;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Tonalità/saturazione: gira le tinte, accende o spegne i colori e li porta verso il bianco o il nero, tutti insieme (<see cref="Tutte"/>) o solo quelli di una delle sei fasce della ruota
/// (<see cref="Bande"/>). Con <see cref="Colora"/> l'immagine prende una tinta sola (<see cref="Unica"/>), e gli altri valori restano da parte.
/// I conti sono a numeri interi, da 0 a 255 per canale, con la ruota divisa in 1530 posti: 255 per ognuno dei sei tratti fra un colore pieno e il successivo
/// </summary>
public sealed record TonalitaColori : RegolazioneLivello
{
   public const int QuanteBande = 6;

   //La ruota dei colori: quanti posti, e quanti per ogni grado dei limiti di una fascia
   private const int Ruota = 1530;
   private const double PostiPerGrado = 4.25904;

   //Il guadagno della saturazione: 256 lascia com'è
   private const int Fermo = 256, GuadagnoMassimo = 32767;

   private const int TintaColora = 30, SaturazioneColora = 25;

   public bool Colora { get; init; }

   /// <summary>La tinta che prende tutta l'immagine con <see cref="Colora"/></summary>
   public ValoriTinta Unica { get; init; } = new(TintaColora, SaturazioneColora, 0);

   /// <summary>Quello che vale per tutte le tinte</summary>
   public ValoriTinta Tutte { get; init; }

   /// <summary>Le sei fasce, nell'ordine di <see cref="FasciaTinte"/>: rossi, gialli, verdi, cianici, blu e magenta</summary>
   public IReadOnlyList<BandaTinte> Bande { get; init; } = BandeDiPartenza;

   public static IReadOnlyList<BandaTinte> BandeDiPartenza { get; } = [.. Enumerable.Range(0, QuanteBande).Select(i => BandaTinte.Intorno(i * ValoriTinta.Giro / QuanteBande))];

   //Dopo le fasce: le usa
   public static TonalitaColori Neutri { get; } = new();

   public override bool Neutra => !Colora && Tutte.Neutri && Bande.All(b => b.Valori.Neutri);

   public override RegolazioneLivello Ripristinata => Neutri;

   public bool Equals(TonalitaColori? altra) => altra is not null && Colora == altra.Colora && Unica == altra.Unica && Tutte == altra.Tutte && Bande.SequenceEqual(altra.Bande);

   public override int GetHashCode() => Bande.Aggregate(HashCode.Combine(Colora, Unica, Tutte), HashCode.Combine);

   public TonalitaColori NeiLimiti() => this with { Unica = Unica.PerColora(), Tutte = Tutte.NeiLimiti(), Bande = [.. Bande.Select(b => b.NeiLimiti())] };

   /// <summary>Gli stessi valori, con quelli che adesso non cambiano niente come all'inizio. Non è una proprietà: il testo del record la scriverebbe senza finire mai</summary>
   public TonalitaColori InUso() => Colora ? new() { Colora = true, Unica = Unica } : this with { Unica = Neutri.Unica };

   #region Una parte alla volta

   /// <summary>La fascia; null per tutte le tinte</summary>
   public BandaTinte? Banda(FasciaTinte fascia) => fascia == FasciaTinte.Tutte ? null : Bande[(int)fascia - 1];

   /// <summary>I valori di una parte; con <see cref="Colora"/> ce n'è una sola</summary>
   public ValoriTinta Valori(FasciaTinte fascia) => Colora ? Unica : Banda(fascia)?.Valori ?? Tutte;

   public TonalitaColori Con(FasciaTinte fascia, ValoriTinta valori) => Colora ? this with { Unica = valori.PerColora() }
      : Banda(fascia) is BandaTinte banda ? Con(fascia, banda with { Valori = valori.NeiLimiti() }) : this with { Tutte = valori.NeiLimiti() };

   public TonalitaColori Con(FasciaTinte fascia, BandaTinte banda) => this with { Bande = [.. Bande.Select((b, i) => i == (int)fascia - 1 ? banda : b)] };

   /// <summary>La parte non è più com'era all'inizio</summary>
   public bool Modificata(FasciaTinte fascia) => Banda(fascia) is BandaTinte banda ? banda != BandeDiPartenza[(int)fascia - 1] : !Tutte.Neutri;

   /// <summary>La fascia che prende di più quella tinta</summary>
   public FasciaTinte FasciaDi(int tinta)
   {
      int migliore = Enumerable.Range(0, QuanteBande).MaxBy(i => (Peso(Bande[i].Tinte, Posto(tinta)), -Lontano(Bande[i].Tinte.Centro, tinta)));
      return (FasciaTinte)(migliore + 1);

      static double Lontano(double uno, double altro)
      {
         double d = Math.Abs(uno - altro) % ValoriTinta.Giro;
         return Math.Min(d, ValoriTinta.Giro - d);
      }
   }

   /// <summary>I valori di una fascia con cui il suo colore di partenza diventa un altro</summary>
   public TonalitaColori ConDopo(FasciaTinte fascia, SKColor dopo)
   {
      if (Banda(fascia) is not BandaTinte banda)
      {
         return this;
      }

      //Il conto della regolazione al contrario: prima quanto schiarire o scurire, poi quanto accendere, e la tinta è la differenza
      SKColor prima = banda.Prima.Colore;
      (int alto, int basso) = Estremi(prima);
      (int altoDopo, int bassoDopo) = Estremi(dopo);
      double largo = alto - basso, somma = altoDopo + bassoDopo - alto - basso;
      double luce = largo <= 0 ? 0 : Math.Clamp(somma / largo, -1, 1), resto = largo * (1 - Math.Abs(luce)), volte = resto <= 0 ? 1 : (altoDopo - bassoDopo) / resto;
      int saturazione = (int)Math.Round((volte <= 1 ? volte - 1 : 1 - (1 / volte)) * ValoriTinta.Massimo);
      int gira = TintaHsl.TintaDi(dopo) is int tinta ? IntervalloTinte.Gradi(tinta - banda.Prima.Tinta) : 0;
      return Con(fascia, new ValoriTinta(gira > ValoriTinta.TonalitaMassima ? gira - ValoriTinta.Giro : gira, saturazione, (int)Math.Round(luce * ValoriTinta.Massimo)));

      static (int Alto, int Basso) Estremi(SKColor c) => (Math.Max(c.Red, Math.Max(c.Green, c.Blue)), Math.Min(c.Red, Math.Min(c.Green, c.Blue)));
   }

   #endregion

   #region Come cambiano i colori

   //Di quanti posti gira la ruota
   private static int Giri(int gradi) => (int)Math.Floor((gradi * 4.25) + 0.5);

   //Una fascia che gira molto all'indietro va un posto più in là
   private static int GiriDiFascia(int gradi) => Giri(gradi) + (gradi < -60 ? 1 : 0);

   private static int Posto(double gradi) => (int)Math.Floor((gradi * PostiPerGrado) + 0.5) % Ruota;

   private static int Lungo(int da, int a) => (((a - da) % Ruota) + Ruota) % Ruota;

   //Quanto vale una fascia in un posto della ruota, da 0 a 1
   private static double Peso(IntervalloTinte tinte, int posto)
   {
      int inizio = Posto(tinte.Inizio), qui = Lungo(inizio, posto), pieno = Lungo(inizio, Posto(tinte.Pieno)), finePieno = Lungo(inizio, Posto(tinte.FinePieno)), fine = Lungo(inizio, Posto(tinte.Fine));
      return qui < pieno ? qui / (double)pieno : qui <= finePieno ? 1 : qui < fine ? (fine - qui) / (double)(fine - finePieno) : 0;
   }

   //Per quanto si moltiplica la distanza fra il canale più chiaro e il più scuro, in 256 parti
   private static int Guadagno(int saturazione) => saturazione <= 0 ? Fermo - (Fermo * -saturazione / 100) : Math.Min(GuadagnoMassimo, 65280 / (255 - (254 * saturazione / 100)));

   //Quanto resta del colore quando si va verso il bianco o il nero, da 0 a 255
   private static int Resta(int luminosita) => 255 - (255 * Math.Abs(luminosita) / 100);

   //Tutto fra 0 e 255: "alto" e "basso" sono il canale più chiaro e il più scuro, "posto" la tinta sulla ruota. I margini poco sotto il mezzo arrotondano i mezzi esatti in giù
   private const string Comune = """
      float3 toni(half4 c) {
         return floor(clamp(float3(c.rgb) / max(float(c.a), 0.001), 0.0, 1.0) * 255.0 + 0.5);
      }

      float3 schiarito(float3 x, float verso, float resta) {
         return verso == 0.0 ? x : verso < 0.0 ? floor(x * resta / 255.0 + 0.5) : 255.0 - floor((255.0 - x) * resta / 255.0 + 0.5);
      }
      """;

   private const string InizioConto = """
      uniform float gira;
      uniform float verso;
      uniform float resta;
      """;

   private const string InizioFasce = "uniform shader fasce;";

   //Quello che danno le fasce dipende solo dalla tinta: è già nella tabella, un posto della ruota per punto (di quanto gira, per quanto si moltiplica, quanta luce)
   private const string ContoFasce = """
         float3 fascia = fasce.eval(float2(mod(posto, 1530.0) + 0.5, 0.5)).rgb;
         float quanto = floor((alto - basso) * min(abs(fascia.z), 255.0) / 255.0 + 0.5);
         if (fascia.z < 0.0) {
            alto -= quanto;
         } else {
            basso += quanto;
         }
         posto += fascia.x;
         float volte = fascia.y;
      """;

   private const string Conto = """
      half4 main(half4 c) {
         float3 x = schiarito(toni(c), verso, resta);
         float alto = max(x.r, max(x.g, x.b)), basso = min(x.r, min(x.g, x.b)), largo = alto - basso;
         float dove = largo <= 0.0 ? 0.0 : floor((x.r + x.g + x.b - alto - 2.0 * basso) * 255.0 / largo + 0.5), posto;
         if (alto == x.r && basso == x.b) {
            posto = dove;
         } else if (alto == x.g) {
            posto = basso == x.b ? 510.0 - dove : 510.0 + dove;
         } else if (alto == x.b) {
            posto = basso == x.r ? 1020.0 - dove : 1020.0 + dove;
         } else {
            posto = 1530.0 - dove;
         }
         VOLTE
         posto += gira;
         float somma = alto + basso;
         largo = alto - basso;
         if (volte != 256.0) {
            largo = min(floor(largo * volte / 256.0 + 0.499), volte < 256.0 ? 255.0 : min(somma, 510.0 - somma));
         }
         basso = floor((somma - largo) / 2.0);
         float3 giro = mod(float3(posto) + float3(255.0, 1275.0, 765.0), 1530.0);
         float3 sale = max(float3(0.0), mix(giro - 1275.0, 765.0 - giro, float3(lessThan(giro, float3(765.0)))));
         float3 fuori = basso + mix(floor(sale * largo / 256.0 + 0.499), float3(largo), float3(lessThan(giro, float3(510.0))));
         return half4(half3(fuori / 255.0), 1.0);
      }
      """;

   private const string ContoColora = """
      uniform float verso;
      uniform float resta;
      uniform float satura;
      uniform float3 parti;

      half4 main(half4 c) {
         float3 x = toni(c);
         float chiaro = floor((max(x.r, max(x.g, x.b)) + min(x.r, min(x.g, x.b))) / 2.0);
         chiaro = schiarito(float3(chiaro), verso, resta).r;
         float spazio = chiaro < 128.0 ? 2.0 * chiaro : 510.0 - 2.0 * chiaro;
         float largo = min(255.0, floor(spazio * satura / 254.0 + 0.001));
         float basso = min(chiaro - floor(largo / 2.0), 255.0 - largo);
         return half4(half3((basso + floor(largo * parti / 255.0 + 0.5)) / 255.0), 1.0);
      }
      """;

   //Chi regola solo tutte le tinte non aspetta le fasce
   private static readonly Lazy<SKRuntimeEffect> _tutte = new(() => Compila(Comune + "\n" + InizioConto + "\n" + "uniform float accende;\n" + Conto.Replace("VOLTE", "float volte = accende;")));
   private static readonly Lazy<SKRuntimeEffect> _conFasce = new(() => Compila(Comune + "\n" + InizioConto + "\n" + InizioFasce + "\n" + Conto.Replace("VOLTE", ContoFasce)));
   private static readonly Lazy<SKRuntimeEffect> _colora = new(() => Compila(Comune + "\n" + ContoColora));

   private static readonly byte[] _uguali = [.. Enumerable.Range(0, 256).Select(v => (byte)v)];
   private static readonly byte[] _piena = [.. Enumerable.Repeat(byte.MaxValue, 256)];

   private static SKRuntimeEffect Compila(string testo) => SKRuntimeEffect.CreateColorFilter(testo, out string errori) ?? throw new InvalidOperationException(errori);

   public override SKColorFilter Filtro()
   {
      TonalitaColori valori = NeiLimiti();
      if (valori.Neutra)
      {
         return SKColorFilter.CreateTable(_piena, _uguali, _uguali, _uguali);
      }

      return valori.Colora ? FiltroColora(valori.Unica) : FiltroFasce(valori.Tutte, [.. valori.Bande.Where(b => !b.Valori.Neutri)]);
   }

   private static SKColorFilter FiltroFasce(ValoriTinta tutte, BandaTinte[] bande)
   {
      SKRuntimeEffect programma = bande.Length > 0 ? _conFasce.Value : _tutte.Value;
      using SKRuntimeEffectUniforms numeri = new(programma)
      {
         ["gira"] = (float)Giri(tutte.Tonalita),
         ["verso"] = (float)Math.Sign(tutte.Luminosita),
         ["resta"] = (float)Resta(tutte.Luminosita)
      };
      if (bande.Length == 0)
      {
         numeri["accende"] = (float)Guadagno(tutte.Saturazione);
         return programma.ToColorFilter(numeri);
      }

      using SKImage tabella = Tabella(bande, Guadagno(tutte.Saturazione));
      using SKShader posti = tabella.ToRawShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp);
      using SKRuntimeEffectChildren figli = new(programma) { ["fasce"] = posti };
      return programma.ToColorFilter(numeri, figli);
   }

   //Per ogni posto della ruota, quello che danno tutte le fasce insieme
   private static SKImage Tabella(BandaTinte[] bande, int accende)
   {
      float[] punti = new float[4 * Ruota];
      foreach (BandaTinte banda in bande)
      {
         int inizio = Posto(banda.Tinte.Inizio), pieno = Lungo(inizio, Posto(banda.Tinte.Pieno)), finePieno = Lungo(inizio, Posto(banda.Tinte.FinePieno)), fine = Lungo(inizio, Posto(banda.Tinte.Fine));
         int gira = GiriDiFascia(banda.Valori.Tonalita), piu = Guadagno(banda.Valori.Saturazione) - Fermo;
         float luce = 2.55f * banda.Valori.Luminosita;
         for (int qui = 0; qui <= fine; qui++)
         {
            Span<float> punto = punti.AsSpan(4 * ((inizio + qui) % Ruota), 3);
            if (qui < pieno)
            {
               punto[0] += Math.Sign(gira) * Parte(Math.Abs(gira), qui, pieno);
               punto[1] += Parte(piu, qui, pieno);
               punto[2] += luce * qui / pieno;
            }
            else if (qui <= finePieno)
            {
               punto[0] += gira;
               punto[1] += piu;
               punto[2] += luce;
            }
            else
            {
               //In discesa si arrotonda quello che si toglie
               punto[0] += gira - (Math.Sign(gira) * Parte(Math.Abs(gira), qui - finePieno, fine - finePieno));
               punto[1] += piu - Parte(piu, qui - finePieno, fine - finePieno);
               punto[2] += luce * (fine - qui) / (fine - finePieno);
            }
         }
      }

      for (int i = 0; i < punti.Length; i += 4)
      {
         punti[i + 1] = Math.Clamp(MathF.Floor((accende * (Fermo + punti[i + 1]) / Fermo) + 0.5f), 0, GuadagnoMassimo);
         punti[i + 3] = 1;
      }

      return SKImage.FromPixelCopy(new SKImageInfo(Ruota, 1, SKColorType.RgbaF32, SKAlphaType.Opaque), MemoryMarshal.AsBytes(punti.AsSpan()), 4 * Ruota * sizeof(float));

      static float Parte(int valore, int qui, int lungo) => MathF.Floor((qui * (float)valore / lungo) + 0.5f);
   }

   #endregion

   #region Colora

   //Quanto vale il canale di mezzo lungo un tratto fra due colori pieni: la ruota è divisa in 256 tinte, 43 per tratto, e la salita va un po' più in fretta vicino ai colori pieni
   private static readonly byte[] _tratto =
   [
      0, 7, 14, 21, 28, 34, 40, 47, 53, 59, 65, 71, 76, 82, 88, 93, 99, 104, 110, 115, 121, 126, 132, 137, 142, 148, 153, 159, 165, 170, 176, 182, 187, 193, 199, 205, 211, 218, 224, 231, 237, 244, 255
   ];

   private static SKColorFilter FiltroColora(ValoriTinta valori)
   {
      using SKRuntimeEffectUniforms numeri = new(_colora.Value)
      {
         ["verso"] = (float)Math.Sign(valori.Luminosita),
         ["resta"] = (float)Resta(valori.Luminosita),
         ["satura"] = (float)(255 * valori.Saturazione / 100),
         ["parti"] = Parti(valori.Tonalita)
      };
      return _colora.Value.ToColorFilter(numeri);
   }

   //Quanto prende ogni canale, da 0 a 255, con quella tinta piena. Le tinte si contano dal rosso nei due versi, e i mezzi si perdono
   private static float[] Parti(int gradi)
   {
      gradi = IntervalloTinte.Gradi(gradi);
      int tinta = gradi > ValoriTinta.TonalitaMassima ? 256 - ((((ValoriTinta.Giro - gradi) * 256) - 1) / ValoriTinta.Giro) : gradi * 256 / ValoriTinta.Giro,
         tratto = tinta / _tratto.Length, dove = tinta % _tratto.Length;
      byte mezzo = _tratto[tratto % 2 == 0 ? dove : _tratto.Length - 1 - dove];
      return tratto switch
      {
         0 => [255, mezzo, 0],
         1 => [mezzo, 255, 0],
         2 => [0, 255, mezzo],
         3 => [0, mezzo, 255],
         4 => [mezzo, 0, 255],
         _ => [255, 0, mezzo]
      };
   }

   #endregion

   #region Automatica e valori pronti

   /// <summary>
   /// La saturazione che porta i colori a metà strada fra come sono e un'intensità media giusta; tinte, luminosità e fasce tornano a zero. Un'immagine quasi senza colori resta com'è
   /// </summary>
   /// <param name="intensita">Quanto pesano i punti di ogni intensità di colore, da 0 (grigio) a 255 (pieno), con la luce già resa lineare</param>
   public static TonalitaColori Automatica(IReadOnlyList<double> intensita)
   {
      const double Giusta = 0.62, SenzaColori = 0.03;
      const int Meno = -40, Piu = 30;
      double somma = intensita.Sum(), media = somma <= 0 ? 0 : Enumerable.Range(0, intensita.Count).Sum(i => intensita[i] * i) / (somma * (intensita.Count - 1));
      if (media < SenzaColori)
      {
         return Neutri;
      }

      double verso = (media + Giusta) / 2, quanto = verso > media ? 1 - (media / verso) : (verso / media) - 1;
      return Neutri with { Tutte = new(0, Math.Clamp((int)Math.Round(quanto * ValoriTinta.Massimo), Meno, Piu), 0) };
   }

   /// <summary>I valori pronti, con la chiave del loro nome</summary>
   public static IReadOnlyList<(string Chiave, TonalitaColori Valori)> Predefiniti { get; } =
   [
      ("cianotipia", Unico(215, 25)),
      ("piuSaturazione", Tutto(0, 10)),
      ("moltaSaturazione", Tutto(0, 30)),
      ("saturazioneForte", Tutto(0, 50)),
      ("stileAntico", Tutto(0, -40, 5)),
      ("accendiRossi", Tutto(-5, 20)),
      ("accendiGialli", Tutto(5, 20)),
      ("seppia", Unico(35, 25))
   ];

   private static TonalitaColori Unico(int tinta, int saturazione) => new() { Colora = true, Unica = new(tinta, saturazione, 0) };

   private static TonalitaColori Tutto(int tinta, int saturazione, int luminosita = 0) => new() { Tutte = new(tinta, saturazione, luminosita) };

   #endregion
}
