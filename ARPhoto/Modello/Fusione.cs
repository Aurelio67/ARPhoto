using System.Collections.Concurrent;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// I metodi di fusione: il colore neutro di ognuno e la composizione della pila dei livelli.
/// Le formule lavorano in virgola mobile con programmi Skia (SkSL), uno per metodo, preparati la prima volta che servono.
/// </summary>
public static partial class Fusione
{
   //Righe disegnate da ogni attività: le strisce si compongono in parallelo
   private const int RigheStriscia = 256;

   private static readonly ConcurrentDictionary<(MetodoFusione Metodo, bool Ritaglio), SKBlender> _fusori = new();

   //Con un riempimento sotto il 100% questi metodi ammorbidiscono il colore del livello, invece di renderlo trasparente
   private static readonly HashSet<MetodoFusione> _conRiempimento =
   [
      MetodoFusione.ColoreBrucia, MetodoFusione.LineareBrucia, MetodoFusione.ColoreScherma, MetodoFusione.LineareScherma,
      MetodoFusione.LuceVivida, MetodoFusione.LuceLineare, MetodoFusione.MiscelaDura, MetodoFusione.Differenza
   ];

   private static readonly ConcurrentDictionary<(MetodoFusione Metodo, bool Ritaglio), SKRuntimeEffect> _fusoriRiempimento = new();
   private static readonly ConcurrentDictionary<Sorteggio, SKRuntimeEffect> _dissolvi = new();

   //Funzioni comuni. meta() porta il grigio 128 esattamente a metà: riempire con il grigio neutro non cambia niente
   private const string Comuni = """
      float3 meta(float3 s) { float3 v = s * 255.0; return mix(v / 256.0, (v - 128.0) / 254.0 + 0.5, step(127.5, v)); }
      float lum(float3 c) { return dot(c, float3(0.3, 0.59, 0.11)); }
      float sat(float3 c) { return max(c.r, max(c.g, c.b)) - min(c.r, min(c.g, c.b)); }
      float3 conLum(float3 c, float l) {
         c += l - lum(c);
         float n = min(c.r, min(c.g, c.b));
         float x = max(c.r, max(c.g, c.b));
         if (n < 0.0) { c = l + (c - l) * l / max(l - n, 0.00001); }
         if (x > 1.0) { c = l + (c - l) * (1.0 - l) / max(x - l, 0.00001); }
         return c;
      }
      float3 conSat(float3 c, float s) {
         float n = min(c.r, min(c.g, c.b));
         float d = max(c.r, max(c.g, c.b)) - n;
         return d <= 0.0 ? float3(0.0) : (c - n) * s / d;
      }
      float brucia(float b, float s) { return b >= 1.0 ? 1.0 : (s <= 0.0 ? 0.0 : 1.0 - min(1.0, (1.0 - b) / s)); }
      float scherma(float b, float s) { return b <= 0.0 ? 0.0 : (s >= 1.0 ? 1.0 : min(1.0, b / (1.0 - s))); }
      float vivida(float b, float s) { return s <= 0.0 ? 0.0 : s >= 1.0 ? 1.0 : s < 0.5 ? brucia(b, 2.0 * s) : scherma(b, 2.0 * s - 1.0); }
      float soffusa(float b, float s) {
         float chiaro = b <= 0.25 ? ((16.0 * b - 12.0) * b + 4.0) * b : sqrt(b);
         return s < 0.5 ? b - (1.0 - 2.0 * s) * b * (1.0 - b) : b + (2.0 * s - 1.0) * (chiaro - b);
      }
      float dura(float b, float s) { return b + s > (s < 0.5 ? 0.999 : 1.001) ? 1.0 : 0.0; }
      float dividi(float b, float s) { return s <= 0.0 ? (b <= 0.0 ? 0.0 : 1.0) : b / s; }
      float3 intensa(float3 b, float3 s) { return mix(2.0 * b * s, 1.0 - 2.0 * (1.0 - b) * (1.0 - s), step(0.5, s)); }

      """;

   //Puntini a caso ma sempre uguali nello stesso punto. I sorteggi sono quattro, che escono da un calcolo solo: con uno solo i puntini di un livello cadrebbero tutti sotto quelli di un altro.
   //x è per l'opacità dei livelli, y per il riempimento e per gli effetti, z per la trasparenza e la maschera dei livelli, w per i gruppi semplici: opacità, trasparenza e maschera insieme
   private const string Sorteggi = """
      float4 casi(float2 p) {
         float3 q = fract(float3((floor(p) + origine).xyx) * 0.1031);
         q += dot(q, q.yzx + 33.33);
         return fract(float4((q.x + q.y) * q.z, 2.0 * q.x * q.y, 2.0 * q.y * q.y, (q.y + 7.31) * q.x * 1.618));
      }

      """;
   private const string Dissolvenza = """
      uniform shader immagine;
      uniform float opacita;
      uniform float pieno;
      uniform float2 origine;

      """ + Sorteggi + """
      half4 main(float2 p) {
         float4 c = float4(immagine.eval(p)), n = casi(p);
         return SCELTA ? half4(half3(c.rgb / c.a), 1.0) : half4(0.0);
      }
      """;

   //Un gruppo che attraversa e ha una maschera: dove è grigia si vede una via di mezzo fra prima e dopo il gruppo
   private const string FraPrimaEDopo = """
      uniform shader prima;
      uniform shader dopo;
      uniform shader maschera;
      uniform float forza;
      half4 main(float2 p) { return mix(prima.eval(p), dopo.eval(p), maschera.eval(p).a * forza); }
      """;

   private static readonly Lazy<SKRuntimeEffect> _fraPrimaEDopo = new(() =>
      SKRuntimeEffect.CreateShader(FraPrimaEDopo, out string errori) ?? throw new InvalidOperationException(errori));

   /// <summary>Il colore che con quel metodo non cambia i livelli sotto; null se il metodo non ne ha</summary>
   public static SKColor? ColoreNeutro(MetodoFusione metodo) => metodo switch
   {
      MetodoFusione.Scurisci or MetodoFusione.Moltiplica or MetodoFusione.ColoreBrucia or MetodoFusione.LineareBrucia
         or MetodoFusione.ColorePiuScuro or MetodoFusione.Dividi => SKColors.White,
      MetodoFusione.Schiarisci or MetodoFusione.Scolora or MetodoFusione.ColoreScherma or MetodoFusione.LineareScherma
         or MetodoFusione.ColorePiuChiaro or MetodoFusione.Differenza or MetodoFusione.Esclusione or MetodoFusione.Sottrai => SKColors.Black,
      MetodoFusione.Sovrapponi or MetodoFusione.LuceSoffusa or MetodoFusione.LuceIntensa or MetodoFusione.LuceVivida
         or MetodoFusione.LuceLineare or MetodoFusione.LucePuntiforme => new SKColor(128, 128, 128),
      _ => null
   };

   /// <summary>Compone i livelli visibili, dal basso, su una bitmap grande quanto il documento</summary>
   public static void Componi(IReadOnlyList<Livello> livelli, SKBitmap risultato)
   {
      using Pronti pronti = Prepara(livelli, risultato.Info.Size, inPiccolo: false);
      int larghezza = risultato.Width, altezza = risultato.Height, passo = risultato.RowBytes;
      IntPtr pixel = risultato.GetPixels();
      bool conSuperfici = ConSuperfici(pronti);
      _ = Parallel.For(0, (altezza + RigheStriscia - 1) / RigheStriscia, n =>
      {
         int alto = n * RigheStriscia;
         SKImageInfo info = new(larghezza, Math.Min(RigheStriscia, altezza - alto), risultato.ColorType, risultato.AlphaType);
         using SKSurface striscia = SKSurface.Create(info, pixel + ((nint)alto * passo), passo);
         striscia.Canvas.Clear(SKColors.Transparent);
         striscia.Canvas.Translate(0, -alto);
         using Mescolati mescolati = [];
         DisegnaTutto(new Foglio(striscia, conSuperfici, pronti.Sagome, mescolati), pronti.Livelli, null);
      });
   }

   /// <summary>Compone i livelli visibili già ridotti alla grandezza della bitmap (miniature)</summary>
   public static void Riduci(IReadOnlyList<Livello> livelli, SKBitmap risultato)
   {
      using Pronti pronti = Prepara(livelli, risultato.Info.Size, inPiccolo: true);
      using SKSurface superficie = SKSurface.Create(risultato.Info, risultato.GetPixels(), risultato.RowBytes);
      superficie.Canvas.Clear(SKColors.Transparent);
      using Mescolati mescolati = [];
      DisegnaTutto(new Foglio(superficie, ConSuperfici(pronti), pronti.Sagome, mescolati), pronti.Livelli, SKRect.Create(risultato.Width, risultato.Height));
   }

   //Per la maschera di un gruppo che attraversa, per una regolazione e per le opzioni di fusione avanzate, bisogna rileggere quello che c'era prima: gli strati della tela non lo permettono
   private static bool ConSuperfici(Pronti pronti)
   {
      //Un effetto che si disegna prima del livello non ha bisogno di niente
      IReadOnlyList<Livello> livelli = pronti.Sagome.Count == 0 ? pronti.Livelli : [.. pronti.Livelli.Select(l => pronti.Sagome.GetValueOrDefault(l) is { Bordo: null } ? SenzaEsterni(l) : l)];
      return livelli.Any(l => l.Visibile && (Regola(l) || !Semplice(l) || !l.Avanzata.RitagliatiInsieme
         || (l is { Gruppo: true, Metodo: MetodoFusione.Attraversa } && (MascheraLivelli.Attiva(l) is not null || VelaGruppo(l) || l.Effetti.SiVedono || livelli.Any(r => r.Ritaglio)))));
   }

   /// <summary>Dove si disegna: la tela e, sotto, la sua superficie. Uno strato si disegna a parte e poi entra nell'immagine con un pennello</summary>
   private sealed class Foglio(SKSurface superficie, bool conSuperfici, Dictionary<Livello, Sagome> sagome, Mescolati mescolati, VelaturaTraccia? velatura = null, ColoriDelGruppo? colori = null)
   {
      /// <summary>Sul foglio di un gruppo che attraversa, le soglie di sotto che velano la traccia del livello che si sta disegnando</summary>
      public VelaturaTraccia? Velatura(Livello livello) => velatura is not null && _originali.TryGetValue(livello, out Livello? originale) && ReferenceEquals(originale, velatura.Livello) ? velatura : null;

      /// <summary>Sul foglio di un gruppo che attraversa, quello che serve per mescolare la traccia e il livello che si sta disegnando</summary>
      public ColoriDelGruppo? Colori(Livello livello) => colori is { DaSolo: true } ? Regola(livello) && !livello.Ritaglio ? colori : null : colori is not null && _originali.TryGetValue(livello, out Livello? originale) && ReferenceEquals(originale, colori.Livello) ? colori : null;

      /// <summary>Quello che c'è sotto al gruppo che attraversa, se sul foglio c'è il gruppo da solo e una sua regolazione vi disegna i suoi effetti</summary>
      public SKImage? SottoAlGruppo => colori is { DaSolo: true } ? colori.Sotto : null;

      public bool GruppoVuoto => colori is { Vuoto: true };

      /// <summary>Lo stesso foglio per altri livelli, che con quella regolazione non c'entrano</summary>
      public Foglio SenzaRegolazione => colori is { DaSolo: true } ? new(superficie, conSuperfici, sagome, mescolati, velatura) : this;

      /// <summary>I colori dei gruppi che attraversano già mescolati con quello che c'è sotto</summary>
      public Mescolati Mescolati => mescolati;

      /// <summary>Le forme della traccia e delle ombre del livello, se ne ha da unire qui</summary>
      public Sagome? Sagome(Livello livello) => sagome.GetValueOrDefault(_originali.TryGetValue(livello, out Livello? originale) ? originale : livello);

      public SKCanvas Tela => superficie.Canvas;

      /// <summary>Lo strato parte vuoto o, con <paramref name="conSotto"/>, da quello che c'è già</summary>
      public void Strato(SKPaint pennello, bool conSotto, Action<Foglio> contenuto)
      {
         if (!conSuperfici)
         {
            _ = Tela.SaveLayer(new SKCanvasSaveLayerRec { Paint = pennello, Flags = conSotto ? SKCanvasSaveLayerRecFlags.InitializeWithPrevious : SKCanvasSaveLayerRecFlags.None });
            contenuto(this);
            Tela.Restore();
            return;
         }

         using SKImage? sotto = conSotto ? Adesso() : null;
         using SKImage strato = AParte(sotto, contenuto);
         SenzaMatrice(t => t.DrawImage(strato, 0, 0, pennello));
      }

      /// <summary>Quello che si disegna su una superficie nuova, grande come questa e con la stessa matrice, vuota o con un'immagine già sotto</summary>
      public SKImage AParte(SKImage? sotto, Action<Foglio> contenuto, VelaturaTraccia? conVelatura = null, ColoriDelGruppo? conColori = null)
      {
         SKRectI zona = Tela.DeviceClipBounds;
         using SKSurface nuova = SKSurface.Create(new SKImageInfo(zona.Right, zona.Bottom, SKColorType.Bgra8888, SKAlphaType.Premul));
         nuova.Canvas.Clear(SKColors.Transparent);
         if (sotto is not null)
         {
            nuova.Canvas.DrawImage(sotto, 0, 0);
         }

         nuova.Canvas.SetMatrix(Tela.TotalMatrix);
         contenuto(new Foglio(nuova, conSuperfici, sagome, mescolati, conVelatura ?? velatura, conColori ?? colori));
         return nuova.Snapshot();
      }

      /// <summary>L'immagine com'è adesso: finché non si disegna altro è sempre lo stesso oggetto, da liberare una volta sola</summary>
      public SKImage Adesso() => superficie.Snapshot();

      /// <summary>Come <see cref="Adesso"/>, ma un oggetto suo: può durare mentre altri leggono e liberano l'immagine di adesso</summary>
      public SKImage Copia()
      {
         using SKImage adesso = Adesso();
         return AParte(adesso, _ => { });
      }

      /// <summary>Disegna contando i pixel della superficie, non quelli del documento</summary>
      public void SenzaMatrice(Action<SKCanvas> come)
      {
         _ = Tela.Save();
         Tela.ResetMatrix();
         come(Tela);
         Tela.Restore();
      }
   }

   //Il tratto della pila da un posto a un altro (escluso), con i livelli e i gruppi che stanno a quella profondità. Con "destinazione" ogni livello è ridotto
   //a quel rettangolo. Un livello ritagliato si vede solo dov'è il primo livello, o gruppo, non ritagliato sotto di lui, e sparisce se quello è nascosto
   private static void Disegna(Foglio tela, IReadOnlyList<Livello> livelli, int da, int a, int profondita, SKRect? destinazione, Fori fori)
   {
      tela = tela.SenzaRegolazione;
      SKImage? gia = null;
      int fino = da;
      for (int i = da; i < a;)
      {
         int inizio = i, posto = Prossimo(i);
         Livello fondo = livelli[posto];
         List<Livello> ritagliati = [];
         i = posto + 1;
         while (i < a && livelli[i] is { Ritaglio: true } ritagliato && ritagliato.Profondita == profondita)
         {
            if (Presente(ritagliato, conRitagliati: false))
            {
               ritagliati.Add(ritagliato);
            }

            i++;
         }

         if (!Presente(fondo, ritagliati.Count > 0))
         {
            continue;
         }

         if (fori.Base is not null && GuardaIlFoglio(fondo))
         {
            bool comeSeAttraversasse = ComeSeAttraversasse(livelli, posto);
            SulFoglio(tela, fondo, fori.Base, GiaDisegnato(tela), destinazione, diretto: !comeSeAttraversasse && (ritagliati.Count == 0 || fondo.Avanzata.RitagliatiInsieme), (t, libero, nelGruppo) => Tutto(t, libero, nelGruppo || comeSeAttraversasse ? fori : Fori.Nessuno));
            continue;
         }

         if (fori.Base is not null && Regola(fondo))
         {
            RegolaIlGruppo(tela, fondo, fori.Base, GiaDisegnato(tela), vuoto: !fori.ConLivelli && !ConLivelliPrima(livelli, da, inizio), t => Tutto(t, fondo, fori with { Superficiale = null, Profondo = null }));
            continue;
         }

         Tutto(tela, fondo, fori);

         //Quello che il gruppo ha già, da solo: i livelli prima di questo, aggiunti a quelli dell'ultima volta
         SKImage GiaDisegnato(Foglio dove)
         {
            if (gia is null || fino < inizio)
            {
               SKImage piu = dove.AParte(gia ?? fori.Dentro, t => Disegna(t, livelli, fino, inizio, profondita, destinazione, Fori.Nessuno));
               gia?.Dispose();
               (gia, fino) = (piu, inizio);
            }

            return gia;
         }

         //Il fondo con i suoi ritagliati e i suoi effetti
         void Tutto(Foglio tela, Livello fondo, Fori fori)
         {
            if (tela.Sagome(fondo) is not { Bordo: null } sagome)
            {
               Insieme(tela, fondo, fori);
               return;
            }

            if (fondo.Opacita >= 1)
            {
               ConOmbra(tela);
               return;
            }

            //L'opacità vale per il livello con la sua ombra: una via di mezzo fra prima e dopo
            using SKBlender mescola = SKBlender.CreateArithmetic(0, (float)fondo.Opacita, (float)(1 - fondo.Opacita), 0, true);
            using SKPaint via = new() { Blender = mescola };
            tela.Strato(via, conSotto: true, ConOmbra);

            void ConOmbra(Foglio dove)
            {
               DisegnaOmbre(dove, sagome.Esterne, ritaglio: false);
               Insieme(dove, SenzaEsterni(fondo) with { Opacita = 1 }, fori);
            }
         }

         //Il fondo con i suoi ritagliati
         void Insieme(Foglio tela, Livello fondo, Fori fori)
         {
            //Attraversare conta solo se un metodo guarda quello che c'è sotto il gruppo: con tutto in Normale unirsi da solo dà lo stesso risultato, molto più in fretta.
            //Riempimento e opacità del gruppo allora sono la stessa cosa
            if (fondo is { Gruppo: true, Metodo: MetodoFusione.Attraversa } && (ritagliati.Count > 0 || VelaGruppo(fondo) || fondo.Effetti.SiVedono) && TuttoNormale(livelli, inizio, posto, ritagliati))
            {
               fondo = fondo with { Metodo = MetodoFusione.Normale, Opacita = fondo.Opacita * fondo.Riempimento, Riempimento = 1 };
            }

            if (fori.Base is SKImage sotto && ComeSeAttraversasse(livelli, posto) && !TuttoNormale(livelli, inizio, posto - 1, []))
            {
               SullaBase(tela, livelli, fondo, inizio, posto, destinazione, fori, sotto);
               return;
            }

            //Con un gruppo che attraversa non c'è un'unione a parte: anche i ritagliati si mescolano con quello che c'è sotto
            if (!Semplice(fondo) || (ritagliati.Count > 0 && Regola(fondo)) || VelaGruppo(fondo) || (fondo.Metodo == MetodoFusione.Attraversa && (fondo.Effetti.SiVedono || ((HaRitagliati(livelli, posto) || livelli[posto].Avanzata.ConSoglie) && !TuttoNormale(livelli, inizio, posto, ritagliati)))) || (ritagliati.Count > 0 && (fondo.Metodo == MetodoFusione.Attraversa || !fondo.Avanzata.RitagliatiInsieme || ritagliati.Exists(l => !Semplice(l)))))
            {
               Avanzato(tela, livelli, fondo, inizio, posto, ritagliati, destinazione, fori);
               return;
            }

            if (ritagliati.Count == 0)
            {
               using SKColorFilter? tinta = Tinta(fondo);
               Elemento(tela, fondo, fondo.Metodo, fondo.Opacita, fondo.Riempimento, tinta, fori);
               return;
            }

            //Il fondo e i suoi ritagliati si uniscono fra loro, poi entrano nell'immagine con il metodo, l'opacità e il riempimento del fondo
            bool dissolvi = fondo.Metodo == MetodoFusione.Dissolvi;
            using SKPaint insieme = Pennello(dissolvi ? MetodoFusione.Normale : fondo.Metodo, dissolvi ? 1 : fondo.Opacita, dissolvi ? 1 : fondo.Riempimento, ritaglio: false);
            //Gli effetti del fondo coprono anche i ritagliati
            using SKColorFilter? tintaInsieme = Tinta(fondo);
            insieme.ColorFilter = tintaInsieme;
            tela.Strato(insieme, conSotto: false, t =>
            {
               Elemento(t, fondo, dissolvi ? MetodoFusione.Dissolvi : MetodoFusione.Normale, dissolvi ? fondo.Opacita : 1, dissolvi ? fondo.Riempimento : 1, null, fori);
               foreach (Livello livello in ritagliati)
               {
                  using SKColorFilter? tinta = Tinta(livello);
                  Livello(t, livello, destinazione, livello.Metodo, livello.Opacita, livello.Riempimento, ritaglio: true, tinta);
               }
            });
         }

         void Elemento(Foglio dove, Livello livello, MetodoFusione metodo, double opacita, double riempimento, SKColorFilter? tinta, Fori fori)
         {
            if (livello.Gruppo)
            {
               //Il contenuto di un gruppo che attraversa continua sullo stesso foglio
               SKImage? dentro = metodo == MetodoFusione.Attraversa && fori.Base is not null && livelli.Skip(inizio).Take(posto - inizio).Any(l => GuardaIlFoglio(l) || (l.Visibile && Regola(l))) ? GiaDisegnato(dove) : null;
               Gruppo(dove, t => DisegnaGruppo(t, livelli, inizio, posto, destinazione, metodo == MetodoFusione.Attraversa ? fori with { Dentro = dentro, ConLivelli = fori.ConLivelli || ConLivelliPrima(livelli, da, inizio) } : null), metodo, opacita, riempimento, MascheraLivelli.Attiva(livello), destinazione, tinta, ConSorteggioSuo(livello, ritagliati.Count > 0));
            }
            else
            {
               Livello(dove, livello, destinazione, metodo, opacita, riempimento, ritaglio: Regola(livello), tinta);
            }
         }
      }

      gia?.Dispose();

      //Il livello o il gruppo di questa profondità che comincia qui: il contenuto di un gruppo viene prima di lui
      int Prossimo(int i)
      {
         while (i < a - 1 && livelli[i].Profondita > profondita)
         {
            i++;
         }

         return i;
      }
   }

   /// <summary>
   /// Un gruppo che attraversa mescola i suoi livelli direttamente con quello che c'è sotto; con meno del 100% si vede una via di mezzo fra prima e dopo.
   /// Con gli altri metodi il contenuto si unisce da solo, e poi entra nell'immagine come un livello. La maschera del gruppo vale per tutto l'insieme
   /// </summary>
   private static void Gruppo(Foglio foglio, Action<Foglio> contenuto, MetodoFusione metodo, double opacita, double riempimento, MascheraLivello? maschera, SKRect? destinazione, SKColorFilter? tinta = null, bool sorteggioSuo = false)
   {
      double insieme = opacita * riempimento;
      if (metodo == MetodoFusione.Attraversa && maschera is not null)
      {
         using SKImage prima = foglio.Adesso(), dopo = foglio.AParte(prima, contenuto);
         using SKShader sotto = prima.ToShader(), sopra = dopo.ToShader(), grigi = Grigi(maschera, destinazione, foglio.Tela.TotalMatrix);
         using SKRuntimeEffectUniforms valori = new(_fraPrimaEDopo.Value) { ["forza"] = (float)insieme };
         using SKRuntimeEffectChildren figli = new(_fraPrimaEDopo.Value) { ["prima"] = sotto, ["dopo"] = sopra, ["maschera"] = grigi };
         using SKShader mezzo = _fraPrimaEDopo.Value.ToShader(valori, figli);
         using SKPaint copia = new() { Shader = mezzo, BlendMode = SKBlendMode.Src };
         foglio.SenzaMatrice(t => t.DrawRect(SKRect.Create(dopo.Width, dopo.Height), copia));
         return;
      }

      if (metodo == MetodoFusione.Attraversa && insieme >= 1)
      {
         contenuto(foglio);
         return;
      }

      if (metodo == MetodoFusione.Attraversa)
      {
         using SKBlender mescola = SKBlender.CreateArithmetic(0, (float)insieme, (float)(1 - insieme), 0, true);
         using SKPaint via = new() { Blender = mescola };
         foglio.Strato(via, conSotto: true, contenuto);
         return;
      }

      if (metodo != MetodoFusione.Dissolvi)
      {
         using SKPaint pennello = Pennello(metodo, opacita, riempimento, ritaglio: false);
         pennello.ColorFilter = tinta;
         foglio.Strato(pennello, conSotto: false, Mascherato);
         return;
      }

      //I puntini si scelgono sul contenuto già unito, che si disegna a parte; la posizione è quella nel documento, uguale in ogni striscia
      SKMatrix inversa = foglio.Tela.TotalMatrix.Invert();
      using SKImage unito = foglio.AParte(null, Mascherato);
      using SKShader originale = unito.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, SKSamplingOptions.Default, inversa);
      Puntini(foglio.Tela, originale, inversa.MapRect(SKRect.Create(unito.Width, unito.Height)), opacita, ritaglio: false, sorteggioSuo ? Sorteggio.Gruppo : Sorteggio.Livello, riempimento);

      void Mascherato(Foglio dove)
      {
         contenuto(dove);
         if (maschera is not null)
         {
            using SKShader grigi = Grigi(maschera, destinazione, SKMatrix.Identity);
            using SKPaint forma = new() { Shader = grigi, BlendMode = SKBlendMode.DstIn };
            dove.Tela.DrawRect(destinazione ?? SKRect.Create(maschera.Pixel.Width, maschera.Pixel.Height), forma);
         }
      }
   }

   //La maschera come trasparenza, ridotta come i livelli
   private static SKShader Grigi(MascheraLivello maschera, SKRect? destinazione, SKMatrix matrice)
   {
      using SKPixmap mappa = maschera.Visti.PeekPixels();
      using SKImage immagine = SKImage.FromPixels(mappa);
      SKShader grigi = immagine.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, Campionamento(destinazione), destinazione is SKRect rettangolo
         ? matrice.PreConcat(SKMatrix.CreateScale(rettangolo.Width / immagine.Width, rettangolo.Height / immagine.Height)) : matrice);
      if (maschera.Densi is not byte[] densi)
      {
         return grigi;
      }

      //Conta solo l'alfa: una tabella dà il grigio che si vede per ognuno, secondo la densità
      using (grigi)
      using (SKColorFilter densita = SKColorFilter.CreateTable(densi, densi, densi, densi))
      {
         return grigi.WithColorFilter(densita);
      }
   }

   private static SKSamplingOptions Campionamento(SKRect? destinazione) =>
      destinazione is null ? SKSamplingOptions.Default : new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);

   //Senza riempimento il contenuto non cambia niente, con nessun metodo, ma il livello può ancora bucare quelli sotto o dare la forma ai ritagliati che si
   //mescolano da soli. Gli effetti si vedono lo stesso, se non fanno parte dei suoi pixel
   private static bool Presente(Livello livello, bool conRitagliati) => livello is { Visibile: true, Opacita: > 0 }
      && (livello.Riempimento > 0 || (livello.Effetti.SiVedono && (!livello.Avanzata.EffettiInsieme || ConSagome(livello))) || livello.Avanzata.Foratura != Foratura.Nessuna || (conRitagliati && !livello.Avanzata.RitagliatiInsieme));

   //Una regolazione prende i colori da "sotto" o, se manca, da quello che c'è adesso
   private static void Livello(Foglio foglio, Livello livello, SKRect? destinazione, MetodoFusione metodo, double opacita, double riempimento, bool ritaglio, SKColorFilter? tinta = null, SKImage? sotto = null)
   {
      SKCanvas tela = foglio.Tela;
      MascheraLivello? maschera = MascheraLivelli.Attiva(livello);
      if (livello.Contenuto is RegolazioneLivello regolazione)
      {
         using SKImage? adesso = sotto is null ? foglio.Adesso() : null;
         SKRect quadro = destinazione ?? SKRect.Create(livello.Pixel.Width, livello.Pixel.Height);
         using SKShader regolati = Regolati(sotto ?? adesso!, regolazione, tela.TotalMatrix, quadro);
         Riempi(regolati, quadro);
         return;
      }

      //L'immagine legge direttamente i pixel del livello, senza copiarli
      using SKPixmap mappa = livello.Pixel.PeekPixels();
      using SKImage immagine = SKImage.FromPixels(mappa);
      SKSamplingOptions campionamento = Campionamento(destinazione);
      SKRect rettangolo = destinazione ?? SKRect.Create(immagine.Width, immagine.Height);
      if (metodo != MetodoFusione.Dissolvi && maschera is null)
      {
         using SKPaint pennello = Pennello(metodo, opacita, riempimento, ritaglio);
         pennello.ColorFilter = tinta;
         tela.DrawImage(immagine, rettangolo, campionamento, pennello);
         return;
      }

      using SKShader originale = immagine.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, campionamento,
         SKMatrix.CreateScale(rettangolo.Width / immagine.Width, rettangolo.Height / immagine.Height));
      Riempi(originale, rettangolo);

      void Riempi(SKShader originale, SKRect rettangolo)
      {
         using SKShader? grigi = maschera is null ? null : Grigi(maschera, destinazione, SKMatrix.Identity);
         using SKShader? mascherato = grigi is null ? null : SKShader.CreateCompose(originale, grigi, SKBlendMode.DstIn);
         if (metodo == MetodoFusione.Dissolvi)
         {
            Puntini(tela, mascherato ?? originale, rettangolo, opacita, ritaglio, Sorteggio.Livello, riempimento);
            return;
         }

         using SKPaint aRiempire = Pennello(metodo, opacita, riempimento, ritaglio);
         aRiempire.Shader = mascherato ?? originale;
         aRiempire.ColorFilter = tinta;
         tela.DrawRect(rettangolo, aRiempire);
      }
   }

   //Un gruppo in Dissolvi sceglie i puntini con numeri suoi; con il riempimento sotto 100, gli effetti, i ritagliati, una foratura o le soglie fa invece come un livello
   private static bool ConSorteggioSuo(Livello livello, bool conRitagliati) => !conRitagliati && livello is { Gruppo: true, Riempimento: >= 1, Effetti.SiVedono: false, Avanzata: { Foratura: Foratura.Nessuna, ConSoglie: false } };

   /// <summary>Che cosa si disegna a puntini, e quindi con quali numeri</summary>
   private enum Sorteggio
   {
      Livello,
      Gruppo,
      Effetto
   }

   private static void Puntini(SKCanvas tela, SKShader originale, SKRect rettangolo, double opacita, bool ritaglio, Sorteggio sorteggio, double riempimento = 1)
   {
      SKRuntimeEffect dissolvi = _dissolvi.GetOrAdd(sorteggio, s => SKRuntimeEffect.CreateShader(Dissolvenza.Replace("SCELTA", s switch
      {
         Sorteggio.Livello => "c.a > n.z && opacita > n.x && pieno > n.y",
         Sorteggio.Gruppo => "c.a * opacita > n.w && pieno > n.y",
         _ => "c.a * opacita > n.y"
      }), out string errori) ?? throw new InvalidOperationException(errori));
      using SKRuntimeEffectUniforms valori = new(dissolvi) { ["opacita"] = (float)opacita, ["pieno"] = (float)riempimento, ["origine"] = new[] { 0f, 0f } };
      using SKRuntimeEffectChildren figli = new(dissolvi) { ["immagine"] = originale };
      using SKShader puntini = dissolvi.ToShader(valori, figli);
      using SKPaint aPuntini = Pennello(MetodoFusione.Normale, 1, 1, ritaglio);
      aPuntini.Shader = puntini;
      tela.DrawRect(rettangolo, aPuntini);
   }

   private static SKPaint Pennello(MetodoFusione metodo, double opacita, double riempimento, bool ritaglio)
   {
      if (riempimento < 1 && _conRiempimento.Contains(metodo))
      {
         SKRuntimeEffect effetto = _fusoriRiempimento.GetOrAdd((metodo, ritaglio), chiave => Compila(chiave.Metodo, chiave.Ritaglio, conRiempimento: true));
         using SKRuntimeEffectUniforms valori = new(effetto) { ["pieno"] = (float)riempimento };
         return new SKPaint { Color = SKColors.White.WithAlpha((byte)Math.Round(opacita * 255)), Blender = effetto.ToBlender(valori) };
      }

      SKPaint pennello = new() { Color = SKColors.White.WithAlpha((byte)Math.Round(opacita * riempimento * 255)) };
      if (metodo is not (MetodoFusione.Normale or MetodoFusione.Attraversa))
      {
         pennello.Blender = _fusori.GetOrAdd((metodo, ritaglio), chiave => Fusore(chiave.Metodo, chiave.Ritaglio));
      }
      else if (ritaglio)
      {
         pennello.BlendMode = SKBlendMode.SrcATop;
      }

      return pennello;
   }

   //b = colore sotto, s = colore del livello, da 0 a 1 e non premoltiplicati
   private static string Formula(MetodoFusione metodo) => metodo switch
   {
      MetodoFusione.Scurisci => "min(b, s)",
      MetodoFusione.Moltiplica => "b * s",
      MetodoFusione.ColoreBrucia => "float3(brucia(b.r, s.r), brucia(b.g, s.g), brucia(b.b, s.b))",
      MetodoFusione.LineareBrucia => "b + s - 1.0",
      MetodoFusione.ColorePiuScuro => "lum(s) < lum(b) ? s : b",
      MetodoFusione.Schiarisci => "max(b, s)",
      MetodoFusione.Scolora => "b + s - b * s",
      MetodoFusione.ColoreScherma => "float3(scherma(b.r, s.r), scherma(b.g, s.g), scherma(b.b, s.b))",
      MetodoFusione.LineareScherma => "b + s",
      MetodoFusione.ColorePiuChiaro => "lum(s) > lum(b) ? s : b",
      MetodoFusione.Sovrapponi => "intensa(meta(s), b)",
      MetodoFusione.LuceSoffusa => "float3(soffusa(b.r, meta(s).r), soffusa(b.g, meta(s).g), soffusa(b.b, meta(s).b))",
      MetodoFusione.LuceIntensa => "intensa(b, meta(s))",
      MetodoFusione.LuceVivida => "float3(vivida(b.r, meta(s).r), vivida(b.g, meta(s).g), vivida(b.b, meta(s).b))",
      MetodoFusione.LuceLineare => "b + 2.0 * meta(s) - 1.0",
      MetodoFusione.LucePuntiforme => "mix(min(b, 2.0 * meta(s)), max(b, 2.0 * meta(s) - 1.0), step(0.5, meta(s)))",
      MetodoFusione.MiscelaDura => "float3(dura(b.r, s.r), dura(b.g, s.g), dura(b.b, s.b))",
      MetodoFusione.Differenza => "abs(b - s)",
      MetodoFusione.Esclusione => "b + s - 2.0 * b * s",
      MetodoFusione.Sottrai => "b - s",
      MetodoFusione.Dividi => "float3(dividi(b.r, s.r), dividi(b.g, s.g), dividi(b.b, s.b))",
      MetodoFusione.Tonalita => "conLum(conSat(s, sat(b)), lum(b))",
      MetodoFusione.Saturazione => "conLum(conSat(b, sat(s)), lum(b))",
      MetodoFusione.Colore => "conLum(s, lum(b))",
      MetodoFusione.Luminosita => "conLum(b, lum(s))",
      _ => "s"
   };

   //Come Formula, con il colore del livello portato verso quello neutro del metodo: "pieno" è il riempimento, da 0 a 1 (1 escluso)
   private static string FormulaRiempimento(MetodoFusione metodo) => metodo switch
   {
      MetodoFusione.ColoreBrucia => "float3(brucia(b.r, piena(s).r), brucia(b.g, piena(s).g), brucia(b.b, piena(s).b))",
      MetodoFusione.LineareBrucia => "b + piena(s) - 1.0",
      MetodoFusione.ColoreScherma => "float3(scherma(b.r, pieno * s.r), scherma(b.g, pieno * s.g), scherma(b.b, pieno * s.b))",
      MetodoFusione.LineareScherma => "b + pieno * s",
      MetodoFusione.LuceVivida => "float3(vivida(b.r, media(s).r), vivida(b.g, media(s).g), vivida(b.b, media(s).b))",
      MetodoFusione.LuceLineare => "b + 2.0 * media(s) - 1.0",
      MetodoFusione.MiscelaDura => "(b - pieno * (1.0 - s)) / (1.0 - pieno)",
      MetodoFusione.Differenza => "abs(b - pieno * s)",
      _ => throw new ArgumentOutOfRangeException(nameof(metodo), metodo, null)
   };

   private const string FunzioniRiempimento = "float3 piena(float3 s) { return 1.0 - pieno * (1.0 - s); }\nfloat3 media(float3 s) { return 0.5 + pieno * (meta(s) - 0.5); }\n";

   private static SKBlender Fusore(MetodoFusione metodo, bool ritaglio)
   {
      using SKRuntimeEffect effetto = Compila(metodo, ritaglio, conRiempimento: false);
      return effetto.ToBlender();
   }

   //Dove i due livelli si incontrano vale la formula, altrove il colore di quello che c'è. Con il ritaglio la trasparenza resta quella del fondo
   //Con il riempimento il livello da solo è più trasparente, ma sull'altro la formula vale per intero: ci pensa già il colore
   private static SKRuntimeEffect Compila(MetodoFusione metodo, bool ritaglio, bool conRiempimento)
   {
      string valore = conRiempimento
         ? "uniform float pieno;\n" + FunzioniRiempimento
         : "const float pieno = 1.0;\n";
      string programma = Comuni + valore + $$"""
         half4 main(half4 sopra, half4 sotto) {
            if (sopra.a <= 0.0) { return sotto; }
            if (sotto.a <= 0.0) { return {{(ritaglio ? "sotto" : "sopra * half(pieno)")}}; }
            float3 s = clamp(float3(sopra.rgb) / sopra.a, 0.0, 1.0);
            float3 b = clamp(float3(sotto.rgb) / sotto.a, 0.0, 1.0);
            float3 r = clamp({{(conRiempimento ? FormulaRiempimento(metodo) : Formula(metodo))}}, 0.0, 1.0);
            float3 insieme = r * sopra.a * sotto.a + sotto.rgb * (1.0 - sopra.a);
            return {{(ritaglio
               ? "half4(half3(insieme), sotto.a)"
               : "half4(half3(insieme + sopra.rgb * pieno * (1.0 - sotto.a)), sotto.a + sopra.a * pieno * (1.0 - sotto.a))")}};
         }
         """;
      return SKRuntimeEffect.CreateBlender(programma, out string errori) ?? throw new InvalidOperationException($"{metodo}: {errori}");
   }
}
