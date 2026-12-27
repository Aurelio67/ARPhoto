using System.Collections.Concurrent;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// La composizione dei livelli con opzioni di fusione avanzate (<see cref="FusioneAvanzata"/>): canali esclusi, foratura, soglie di Fondi se e ritagliati che si mescolano
/// da soli. Ogni elemento si prepara a parte e un programma lo unisce a quello che c'è sotto, punto per punto; gli altri livelli non passano da qui
/// </summary>
public static partial class Fusione
{
   private static readonly ConcurrentDictionary<(MetodoFusione Metodo, bool ConRiempimento, bool Ritaglio, bool ConSoglie), SKRuntimeEffect> _avanzati = new();
   private static readonly ConcurrentDictionary<(MetodoFusione Metodo, bool ConRiempimento, bool Ritaglio, bool ConSoglie), SKRuntimeEffect> _pieni = new();
   private static readonly ConcurrentDictionary<bool, SKRuntimeEffect> _pieniAPuntini = new();
   private static readonly Lazy<SKRuntimeEffect> _gruppoPieno = new(() => CompilaAvanzato(GruppoPieno));
   private static readonly Lazy<SKRuntimeEffect> _conForma = new(() => CompilaAvanzato(ConForma));

   /// <summary>Quello che si vede attraverso una foratura; null = trasparente</summary>
   private sealed record Fori(SKImage? Superficiale, SKImage? Profondo)
   {
      public static Fori Nessuno { get; } = new(null, null);

      public SKImage? Di(Foratura foratura) => foratura == Foratura.Profonda ? Profondo : Superficiale;
   }

   //"livello" e "dietro" sono le soglie di Fondi se: grigio, rosso, verde e blu, ognuna con nero (da, a) e bianco (da, a)
   private const string InizioAvanzato = """
      uniform shader sopra;
      uniform shader sotto;
      uniform shader fondo;
      uniform shader forma;
      uniform shader pixel;
      uniform float opacita;
      uniform float pieno;
      uniform float3 canali;
      uniform float buca;
      uniform float puntini;
      uniform float gruppo;
      uniform float totale;
      uniform float incontro;
      uniform float coperto;
      uniform float2 origine;
      uniform float4 livello[4];
      uniform float4 dietro[4];

      float soglia(float v, float4 t) {
         float nero = clamp((v - t.x + 1.0) / (t.y - t.x + 1.0), 0.0, 1.0);
         float bianco = clamp((t.w - v + 1.0) / (t.w - t.z + 1.0), 0.0, 1.0);
         nero = floor(nero * 255.0 + 0.001) / 255.0;
         bianco = floor(bianco * 255.0 + 0.001) / 255.0;
         //Con il nero oltre il bianco spariscono i colori in mezzo, invece di quelli fuori
         return t.x > t.w ? max(nero, bianco) : min(nero, bianco);
      }
      float soglie(float3 c, float4 t[4]) {
         float3 v = floor(c * 255.0 + 0.5);
         float grigio = floor((dot(v, float3(4915.0, 9667.0, 1802.0)) + 8192.0) / 16384.0);
         return soglia(grigio, t[0]) * soglia(v.r, t[1]) * soglia(v.g, t[2]) * soglia(v.b, t[3]);
      }
      float3 colore(float4 c) { return c.a <= 0.0 ? float3(0.0) : clamp(c.rgb / c.a, 0.0, 1.0); }
      //Dove sotto non c'è niente le sue soglie non nascondono; dentro un gruppo di ritaglio la trasparenza del fondo non conta
      float mostrato(float4 s) { return s.a <= 0.0 ? 1.0 : soglie(colore(s), livello); }
      float dietroVisibile(float4 d, bool dentro) { return mix(1.0, soglie(colore(d), dietro), dentro ? 1.0 : d.a); }
      float visibile(float4 s, float4 d, bool dentro) { return mostrato(s) * dietroVisibile(d, dentro); }
      //I canali esclusi restano com'erano, e con loro quanto è coperto il punto
      float4 finale(float4 d, float4 r) { return float4(mix(d.rgb, r.rgb, canali), min(canali.r, min(canali.g, canali.b)) < 1.0 ? max(d.a, r.a) : r.a); }

      """ + Sorteggi + """
      //In Dissolvi: quanto deve valere la forma perché il punto si veda. L'opacità di un livello ha un sorteggio suo, quella di un gruppo conta insieme alla forma
      float minimo(float4 n) { return gruppo > 0.0 ? n.w / max(opacita, 0.00001) : opacita > n.x ? n.z : 2.0; }

      """;

   //Un elemento con i suoi pixel. Con la foratura si mescola con il fondo che si scopre, e il risultato prende il posto di quello che c'era
   //dov'è la sua forma: le soglie del livello nascondono i suoi pixel, non il buco
   private const string Elemento = """
      half4 main(float2 p) {
         float4 d = float4(sotto.eval(p)), k = float4(fondo.eval(p)), s = float4(sopra.eval(p));
         float f = float(forma.eval(p).a);
         float quanto = opacita * visibile(s, d, ritagliato);
         float4 r;
         if (puntini > 0.0) {
            float4 n = casi(p);
            bool scelto = f > minimo(n), suo = scelto && min(s.a / f, 1.0) * pieno > n.y;
            //Le soglie non scelgono i puntini: velano quelli scelti. Il riempimento li ha già scelti, e "mescola" non deve velarli di nuovo
            float4 c = float4(colore(s), 1.0) * (suo ? (buca > 0.0 ? mostrato(s) : visibile(s, d, ritagliato)) : 0.0) / max(pieno, 0.00001);
            //Anche la foratura è a puntini, gli stessi della forma
            r = buca <= 0.0 ? mescola(c, d) : scelto ? mix(d, mescola(c, k), dietroVisibile(d, ritagliato)) : d;
         } else if (buca > 0.0) {
            r = f <= 0.0 ? d : mix(d, mescola(min(s / f, 1.0) * mostrato(s), k), f * opacita * dietroVisibile(d, ritagliato));
         } else {
            r = mescola(s * quanto, d);
         }
         return half4(finale(d, r));
      }
      """;

   //Lo stesso con i metodi in cui il riempimento ammorbidisce il colore: le soglie del livello agiscono come lui, quelle di sotto come l'opacità.
   //Agisce come lui anche la trasparenza che non dà la forma: dove la dà, "s.a / f" è 1
   private const string ElementoConSoglie = """
      half4 main(float2 p) {
         float4 d = float4(sotto.eval(p)), k = float4(fondo.eval(p)), s = float4(sopra.eval(p));
         float f = float(forma.eval(p).a), quanto = opacita * dietroVisibile(d, ritagliato);
         if (f <= 0.0) { return half4(d); }
         float copre = min(s.a / f, 1.0), parte = pieno * mostrato(s) * copre;
         float4 c = float4(colore(s), 1.0);
         float4 r = buca <= 0.0 ? mescola((copre < 1.0 ? c * f : s) * quanto, d, parte) : mix(d, mescola(c, k, parte), f * quanto);
         return half4(finale(d, r));
      }
      """;

   //Il fondo di un insieme, o un livello con gli effetti, mescolato con quello che c'è sotto come se non avesse bordi: la sua forma si applica alla fine, a tutto l'insieme.
   //"coperto" dice che sopra ci sono gli effetti: le soglie del livello nascondono solo i suoi pixel, quelle di sotto anche gli effetti, quindi arrivano alla fine
   private const string LivelloPieno = """
      half4 main(float2 p) {
         float4 k = float4(fondo.eval(p)), s = float4(sopra.eval(p));
         float f = float(forma.eval(p).a);
         return half4(f <= 0.0 ? k : mescola(min(s / f, 1.0) * (coperto > 0.0 ? mostrato(s) : visibile(s, float4(sotto.eval(p)), ritagliato)), k));
      }
      """;

   //Lo stesso, come in "ElementoConSoglie"
   private const string LivelloPienoConSoglie = """
      half4 main(float2 p) {
         float4 k = float4(fondo.eval(p)), s = float4(sopra.eval(p));
         float f = float(forma.eval(p).a);
         return half4(f <= 0.0 ? k : mescola(float4(colore(s), 1.0) * (coperto > 0.0 ? 1.0 : dietroVisibile(float4(sotto.eval(p)), ritagliato)), k, pieno * mostrato(s) * min(s.a / f, 1.0)));
      }
      """;

   //Lo stesso in Dissolvi: i puntini dell'opacità e della trasparenza valgono per tutto l'insieme e li sceglie "ConForma" o la traccia.
   //Qui il riempimento sceglie i suoi, solo del livello, senza contare i suoi bordi, che arrivano alla fine, e le soglie li velano
   private const string PienoAPuntini = """
      half4 main(float2 p) {
         float4 k = float4(fondo.eval(p)), s = float4(sopra.eval(p));
         float f = float(forma.eval(p).a);
         if (f <= 0.0) { return half4(k); }
         if (min(s.a / f, 1.0) * pieno <= casi(p).y) { return half4(k); }
         float visto = coperto > 0.0 ? mostrato(s) : visibile(s, float4(sotto.eval(p)), ritagliato);
         float4 c = float4(colore(s), 1.0) * (ritagliato ? k.a : 1.0);
         return half4(visto < 1.0 ? mix(k, c, visto) : c);
      }
      """;

   //Lo stesso per un gruppo che attraversa: "sopra" è il suo contenuto già mescolato con quello che c'è sotto, e "forma" lo stesso contenuto da solo. I bordi si tolgono,
   //e dove il gruppo copre in parte il risultato sta a metà fra i due ("incontro"), tranne che con i soli canali esclusi. "puntini" qui dice che la trasparenza non dà la forma: dove il gruppo non copre si vede il fondo
   private const string GruppoPieno = """
      half4 main(float2 p) {
         float4 k = float4(fondo.eval(p)), r = float4(sopra.eval(p)), d = float4(sotto.eval(p)), g = float4(forma.eval(p));
         float f = g.a;
         if (f <= 0.0) { return half4(k); }
         float4 x = clamp((r - d * (1.0 - f)) / f, 0.0, 1.0);
         float altro = incontro * (1.0 - f);
         x = (float4(min(x.rgb, x.aaa), x.a) + altro * min(g / f, 1.0)) / (1.0 + altro);
         return half4(mix(k, x, (puntini > 0.0 ? f : 1.0) * (totale > 0.0 ? 1.0 : pieno * visibile(float4(pixel.eval(p)), d, false))));
      }
      """;

   //L'insieme prende il posto di quello che c'era dov'è la forma del fondo, secondo la sua opacità.
   //Con un gruppo che attraversa riempimento e soglie valgono per tutto ("totale"): "fondo" è quello che si scopre, "pixel" il suo contenuto
   private const string ConForma = """
      half4 main(float2 p) {
         float4 d = float4(sotto.eval(p));
         float4 r = float4(sopra.eval(p));
         if (totale > 0.0) { r = mix(float4(fondo.eval(p)), r, pieno * visibile(float4(pixel.eval(p)), d, false)); }
         float f = float(forma.eval(p).a), visto = coperto > 0.0 ? dietroVisibile(d, coperto > 1.0) : 1.0;
         float quanto = puntini > 0.0 ? (f > minimo(casi(p)) ? visto : 0.0) : f * opacita * visto;
         return half4(finale(d, mix(d, r, quanto)));
      }
      """;

   /// <summary>Il livello si compone come sempre: nessun canale escluso, nessuna foratura, nessuna soglia, e gli effetti sono solo una tinta dei suoi pixel. Se la trasparenza non dà la forma, in Dissolvi i puntini sono altri e con i metodi in cui il riempimento ammorbidisce il colore lo fa anche lei</summary>
   private static bool Semplice(Livello livello) =>
      SoloTinta(livello) && livello.Avanzata is { Canali: CanaliFusione.Tutti, Foratura: Foratura.Nessuna } avanzata && !avanzata.ConSoglie
      && (avanzata.TrasparenzaForma || (!_conRiempimento.Contains(livello.Metodo) && (livello.Metodo != MetodoFusione.Dissolvi || ConSorteggioSuo(livello, conRitagliati: false))));

   //Il riempimento di un gruppo che attraversa vela il suo contenuto, non l'insieme come fa l'opacità: si vede solo con i metodi diversi da Normale
   private static bool VelaGruppo(Livello livello) => livello is { Gruppo: true, Metodo: MetodoFusione.Attraversa, Riempimento: < 1 };

   //Il gruppo al posto indicato, il suo contenuto e i suoi ritagliati si mescolano tutti in Normale e senza opzioni avanzate
   private static bool TuttoNormale(IReadOnlyList<Livello> livelli, int da, int posto, List<Livello> ritagliati)
   {
      return livelli.Skip(da).Take(posto + 1 - da).Where(l => l.Visibile).All(Normale) && ritagliati.TrueForAll(l => Normale(l));

      static bool Normale(Livello l) => Semplice(l) && l.Avanzata.RitagliatiInsieme && (l.Metodo == MetodoFusione.Normale || l is { Gruppo: true, Metodo: MetodoFusione.Attraversa });
   }

   //Tutta la pila. Fuori dai gruppi le due forature sono uguali: arrivano allo Sfondo, se si vede
   private static void DisegnaTutto(Foglio foglio, IReadOnlyList<Livello> livelli, SKRect? destinazione)
   {
      if (!livelli.Any(l => l.Visibile && l.Avanzata.Foratura != Foratura.Nessuna) || livelli[0] is not { Sfondo: true, Visibile: true } sfondo)
      {
         Disegna(foglio, livelli, 0, livelli.Count, 0, destinazione, Fori.Nessuno);
         return;
      }

      using SKImage fondo = foglio.AParte(null, t => Livello(t.Tela, sfondo, destinazione, MetodoFusione.Normale, 1, 1, ritaglio: false));
      Disegna(foglio, livelli, 0, livelli.Count, 0, destinazione, new Fori(fondo, fondo));
   }

   //Il contenuto del gruppo al posto indicato. Se attraversa ("fori" sono quelli di fuori) una foratura superficiale arriva a quello che c'è adesso, una profonda più giù;
   //un gruppo che si unisce da solo si buca fino alla trasparenza, e di lì si vede quello che ha sotto
   private static void DisegnaGruppo(Foglio foglio, IReadOnlyList<Livello> livelli, int da, int posto, SKRect? destinazione, Fori? fori)
   {
      bool fora = fori is not null && livelli.Skip(da).Take(posto - da).Any(l => l.Visibile && l.Avanzata.Foratura == Foratura.Superficiale);
      using SKImage? adesso = fora ? foglio.Copia() : null;
      Disegna(foglio, livelli, da, posto, livelli[posto].Profondita + 1, destinazione, fori is null ? Fori.Nessuno : new Fori(adesso, fori.Profondo));
   }

   //Il livello o il gruppo al posto indicato, con i suoi ritagliati
   private static void Avanzato(Foglio foglio, IReadOnlyList<Livello> livelli, Livello fondo, int da, int posto, List<Livello> ritagliati, SKRect? destinazione, Fori fori)
   {
      MascheraLivello? maschera = MascheraLivelli.Attiva(fondo);
      bool attraversa = fondo is { Gruppo: true, Metodo: MetodoFusione.Attraversa }, dissolvi = fondo.Metodo == MetodoFusione.Dissolvi, insieme = fondo.Avanzata.RitagliatiInsieme || ritagliati.Count == 0;
      SKImage? scoperto = fondo.Avanzata.Foratura == Foratura.Nessuna ? null : fori.Di(fondo.Avanzata.Foratura);
      Sagome? sagome = foglio.Sagome(fondo);
      bool effettiSopra = fondo.Effetti.SiVedono && (!fondo.Avanzata.EffettiInsieme || sagome is { OmbreInterne.Count: > 0 } or { Rilievo.Count: > 0 });
      //La trasparenza che non dà la forma conta solo per la foratura, per gli effetti, per i ritagliati che si mescolano da soli, per i puntini e con i metodi in cui il riempimento ammorbidisce il colore
      bool daiPixel = fondo.Avanzata.TrasparenzaForma || (!_conRiempimento.Contains(fondo.Metodo) && (!dissolvi || ConSorteggioSuo(fondo, ritagliati.Count > 0)) && insieme && fondo.Avanzata.Foratura == Foratura.Nessuna && !effettiSopra && sagome is null);
      //Le soglie di sotto velano anche i ritagliati che si mescolano da soli, quindi arrivano alla fine
      int coperto = effettiSopra || (!insieme && fondo.Avanzata.ConSoglie) ? 1 : 0;
      SKImage? partenzaInsieme = null;
      using SKImage prima = foglio.Adesso(), solo = foglio.AParte(null, t =>
      {
         Solo(t);
         if (!insieme)
         {
            EffettiDentro(t);
         }
      });
      if (insieme && !attraversa)
      {
         using SKImage unito = ritagliati.Count == 0 && !fondo.Avanzata.EffettiInsieme ? solo : foglio.AParte(solo, t =>
         {
            Ritagliati(t);
            EffettiDentro(t);
         });
         using SKImage forma = Forma();
         Unisci(foglio, fondo, prima, unito, scoperto, forma, destinazione, ritaglio: false, conRitagliati: ritagliati.Count > 0);
         return;
      }

      //L'insieme si mescola direttamente con quello che c'è sotto, o con quello che si scopre; opacità e canali del fondo valgono poi per tutto, riempimento e soglie solo per lui
      using Ombrato? ombrato = ConOmbre(foglio, fondo, prima, ritaglio: false);
      using SKImage? doppia = ombrato is null ? null : ConOmbraDoppia(foglio, fondo, ombrato, ritaglio: false);
      SKImage dietro = doppia ?? Dietro(prima, ombrato);
      using SKImage formaInsieme = Forma(), partenza = fondo.Avanzata.Foratura == Foratura.Nessuna ? dietro : foglio.AParte(scoperto, t => OmbreNelBuco(t, fondo, ritaglio: false));
      partenzaInsieme = partenza;
      using SKImage pieno = foglio.AParte(null, Pieno);
      using SKImage dopo = foglio.AParte(pieno, t =>
      {
         Ritagliati(t);
         //Un gruppo che attraversa non ha pixel suoi: se gli effetti ne fanno parte, coprono il suo contenuto già mescolato
         if (attraversa && insieme && fondo.Avanzata.EffettiInsieme)
         {
            DisegnaTinte(t, fondo, ritaglio: false);
         }
         else if (!attraversa && effettiSopra)
         {
            DisegnaSopra(t, fondo, ritaglio: false);
         }
      });
      using SKImage? unitoSopra = attraversa && insieme ? foglio.AParte(solo, Ritagliati) : null;
      if (!attraversa || !effettiSopra)
      {
         Conclude(foglio, fondo, prima, dopo, partenza, formaInsieme, destinazione, unitoSopra, dissolvi: dissolvi, totale: attraversa && insieme, coperto: coperto, ombrato: ombrato, conRitagliati: ritagliati.Count > 0);
         return;
      }

      //Il riempimento e le soglie di un gruppo che attraversa velano il suo contenuto, non gli effetti che ha sopra
      using SKImage velato = foglio.AParte(null, t =>
      {
         Vela(t, dopo, unitoSopra, insieme, fondo);
         DisegnaSopra(t, fondo, ritaglio: false);
      });
      Conclude(foglio, fondo, prima, velato, partenza, formaInsieme, destinazione, coperto: insieme ? 0 : coperto, ombrato: ombrato);

      void Pieno(Foglio dove)
      {
         if (attraversa)
         {
            using SKImage contenuto = foglio.AParte(prima, t => DisegnaGruppo(t, livelli, da, posto, destinazione, fori));
            //I suoi livelli si mescolano con quello che c'era prima dell'ombra del gruppo. I bordi da togliere sono quelli del contenuto: la maschera del gruppo arriva dopo
            using SKImage bordi = foglio.AParte(null, t => DisegnaGruppo(t, livelli, da, posto, destinazione, null));
            Livello gruppo = insieme ? fondo : fondo with { Avanzata = fondo.Avanzata.SenzaSoglieSotto };
            bool dentro = !insieme && fondo.Avanzata.EffettiInsieme && fondo.Effetti.SiVedono;
            if (!dentro)
            {
               Contenuto(dove, insieme);
               return;
            }

            //I ritagliati si mescolano da soli, e gli effetti fanno parte del gruppo: riempimento e soglie velano anche loro
            using SKImage tinto = foglio.AParte(null, t =>
            {
               Contenuto(t, true);
               DisegnaTinte(t, fondo, ritaglio: false);
            });
            //Le soglie del gruppo guardano i colori con gli effetti
            using SKImage soloTinto = foglio.AParte(solo, t => DisegnaTinte(t, fondo, ritaglio: true));
            Vela(dove, tinto, soloTinto, totale: true, gruppo);
            return;

            void Contenuto(Foglio t, bool totale) => Applica(t, _gruppoPieno.Value, gruppo, prima, contenuto, partenza, bordi, solo, dissolvi: !daiPixel, totale: totale,
               incontro: ritagliati.Count > 0 || fondo.Riempimento < 1 || fondo.Avanzata.ConSoglie || fondo.Avanzata.Foratura != Foratura.Nessuna || fondo.Effetti.SiVedono);
         }

         MetodoFusione metodo = dissolvi ? MetodoFusione.Normale : fondo.Metodo;
         SKRuntimeEffect effetto = ProgrammaPieno(metodo, fondo, ritaglio: false, aPuntini: dissolvi);
         Applica(dove, effetto, fondo, dietro, solo, partenza, formaInsieme, dissolvi: dissolvi, coperto: coperto);
      }

      //Riempimento e soglie del fondo su tutto il quadro, senza la sua forma e la sua opacità
      void Vela(Foglio dove, SKImage immagine, SKImage? pixel, bool totale, Livello gruppo)
      {
         using SKImage tutto = foglio.AParte(null, t => t.Tela.Clear(SKColors.Black));
         Applica(dove, _conForma.Value, gruppo with { Opacita = 1, Avanzata = gruppo.Avanzata with { Canali = CanaliFusione.Tutti } }, dietro, immagine, partenzaInsieme, tutto, pixel, totale: totale);
      }

      //I pixel del fondo da solo, senza metodo, opacità ed effetti
      void Solo(Foglio dove)
      {
         if (fondo.Gruppo)
         {
            Gruppo(dove, t => DisegnaGruppo(t, livelli, da, posto, destinazione, null), MetodoFusione.Normale, 1, 1, maschera, destinazione);
         }
         else
         {
            Livello(dove.Tela, fondo, destinazione, MetodoFusione.Normale, 1, 1, ritaglio: false);
         }
      }

      void EffettiDentro(Foglio dove)
      {
         if (fondo.Avanzata.EffettiInsieme && !attraversa)
         {
            DisegnaTinte(dove, fondo, ritaglio: true);
         }
      }

      //Dove vale il fondo: i suoi pixel o, se la trasparenza non dà la forma, tutta la maschera, o tutto il quadro
      SKImage Forma() => daiPixel ? foglio.AParte(solo, _ => { }) : TuttaLaForma(maschera);

      SKImage TuttaLaForma(MascheraLivello? grigi) => foglio.AParte(null, t =>
      {
         using SKShader? sagoma = grigi is null ? null : Grigi(grigi, destinazione, SKMatrix.Identity);
         using SKPaint tutto = new() { Color = SKColors.Black, Shader = sagoma };
         t.Tela.DrawPaint(tutto);
      });

      void Ritagliati(Foglio dove)
      {
         //Un ritagliato che buca arriva al suo fondo o, se si mescola da solo, a quello che c'è sotto al gruppo di ritaglio
         using SKImage? base_ = insieme && ritagliati.Exists(l => l.Avanzata.Foratura != Foratura.Nessuna) ? dove.Copia() : null;
         foreach (Livello livello in ritagliati)
         {
            using SKImage sotto = dove.Adesso(), pixel = dove.AParte(null, t =>
            {
               Livello(t.Tela, livello, destinazione, MetodoFusione.Normale, 1, 1, ritaglio: false);
               if (livello.Avanzata.EffettiInsieme)
               {
                  DisegnaTinte(t, livello, ritaglio: true);
               }
            });
            SKImage? buco = livello.Avanzata.Foratura == Foratura.Nessuna ? null : insieme ? base_ : livello.Avanzata.Foratura == Foratura.Profonda ? fori.Profondo : partenzaInsieme;
            using SKImage? tutta = livello.Avanzata.TrasparenzaForma || (livello.Metodo != MetodoFusione.Dissolvi && !_conRiempimento.Contains(livello.Metodo) && (livello.Avanzata.EffettiInsieme || !livello.Effetti.SiVedono) && foglio.Sagome(livello) is null) ? null : TuttaLaForma(MascheraLivelli.Attiva(livello));
            Unisci(dove, livello, sotto, pixel, buco, tutta ?? pixel, destinazione, ritaglio: insieme);
         }
      }
   }

   private static void Unisci(Foglio foglio, Livello livello, SKImage sotto, SKImage sopra, SKImage? scoperto, SKImage forma, SKRect? destinazione, bool ritaglio, bool conRitagliati = false)
   {
      bool dissolvi = livello.Metodo == MetodoFusione.Dissolvi;
      MetodoFusione metodo = livello.Metodo is MetodoFusione.Dissolvi or MetodoFusione.Attraversa ? MetodoFusione.Normale : livello.Metodo;
      if (livello.Effetti.SiVedono && (!livello.Avanzata.EffettiInsieme || foglio.Sagome(livello) is not null))
      {
         //Gli effetti coprono il livello già mescolato con quello che c'è sotto, come se non avesse bordi: la forma e l'opacità valgono alla fine per tutto
         SKRuntimeEffect mescola = ProgrammaPieno(metodo, livello, ritaglio, aPuntini: dissolvi);
         using Ombrato? ombrato = ConOmbre(foglio, livello, sotto, ritaglio);
         using SKImage? buco = livello.Avanzata.Foratura != Foratura.Nessuna && ombrato is not null ? foglio.AParte(scoperto, t => OmbreNelBuco(t, livello, ritaglio)) : null;
         using SKImage? doppia = ombrato is null || buco is not null ? null : ConOmbraDoppia(foglio, livello, ombrato, ritaglio);
         SKImage? partenza = livello.Avanzata.Foratura == Foratura.Nessuna ? doppia ?? Dietro(sotto, ombrato) : buco ?? scoperto;
         int coperto = ritaglio ? 2 : 1;
         using SKImage pieno = foglio.AParte(null, t =>
         {
            Applica(t, mescola, livello, sotto, sopra, partenza, forma, dissolvi: dissolvi, coperto: coperto);
            DisegnaSopra(t, livello, ritaglio);
         });
         Conclude(foglio, livello, sotto, pieno, partenza, forma, destinazione, ritaglio: ritaglio, dissolvi: dissolvi, coperto: coperto, ombrato: ombrato);
         return;
      }

      SKRuntimeEffect effetto = _avanzati.GetOrAdd(Programma(metodo, livello, ritaglio), c => c.ConSoglie
         ? CompilaAvanzato(MescolaTratti(c.Metodo, c.Ritaglio) + ElementoConSoglie)
         : CompilaAvanzato(Mescola(c.Metodo, c.ConRiempimento, c.Ritaglio) + Elemento));
      Applica(foglio, effetto, livello, sotto, sopra, scoperto, forma, dissolvi: dissolvi, conRitagliati: conRitagliati);
   }

   //Il programma che mescola il livello come se non avesse bordi
   private static SKRuntimeEffect ProgrammaPieno(MetodoFusione metodo, Livello livello, bool ritaglio, bool aPuntini) => aPuntini
      ? _pieniAPuntini.GetOrAdd(ritaglio, r => CompilaAvanzato($"const bool ritagliato = {(r ? "true" : "false")};\n" + PienoAPuntini))
      : _pieni.GetOrAdd(Programma(metodo, livello, ritaglio), c => c.ConSoglie
         ? CompilaAvanzato(MescolaTratti(c.Metodo, c.Ritaglio) + LivelloPienoConSoglie)
         : CompilaAvanzato(Mescola(c.Metodo, c.ConRiempimento, c.Ritaglio) + LivelloPieno));

   //Quale programma mescola il livello. Con i metodi in cui il riempimento ammorbidisce il colore lo fanno anche le soglie del livello e, se non dà la forma, la sua trasparenza, che cambiano da un punto all'altro
   private static (MetodoFusione Metodo, bool ConRiempimento, bool Ritaglio, bool ConSoglie) Programma(MetodoFusione metodo, Livello livello, bool ritaglio)
   {
      bool speciale = _conRiempimento.Contains(metodo), conSoglie = speciale && (livello.Avanzata.ConSoglieLivello || !livello.Avanzata.TrasparenzaForma);
      return (metodo, conSoglie || (speciale && livello.Riempimento < 1), ritaglio, conSoglie);
   }

   //L'ultimo passo: l'insieme, mescolato come se non avesse bordi, prende la sua forma, con la traccia se ne ha una. Fuori da lei si vede "ombrato", quello che c'era con gli effetti esterni
   private static void Conclude(Foglio foglio, Livello livello, SKImage sotto, SKImage sopra, SKImage? scoperto, SKImage forma, SKRect? destinazione, SKImage? pixel = null, bool ritaglio = false, bool dissolvi = false, bool totale = false, int coperto = 0, Ombrato? ombrato = null, bool conRitagliati = false)
   {
      if (foglio.Sagome(livello)?.Bordo is FormaTraccia bordo)
      {
         ApplicaTraccia(foglio, livello, bordo, sotto, sopra, scoperto, destinazione, ritaglio, pixel, dissolvi, totale, coperto, ombrato);
      }
      else
      {
         Applica(foglio, _conForma.Value, livello, sotto, sopra, scoperto, forma, pixel, dissolvi, totale, coperto: coperto, conRitagliati: conRitagliati);
      }
   }

   private static void Applica(Foglio foglio, SKRuntimeEffect effetto, Livello livello, SKImage sotto, SKImage sopra, SKImage? scoperto, SKImage forma, SKImage? pixel = null, bool dissolvi = false, bool totale = false, bool incontro = false, int coperto = 0, bool conRitagliati = false)
   {
      using SKRuntimeEffectUniforms valori = Valori(effetto, livello, foglio.Tela.TotalMatrix, dissolvi, totale, incontro, coperto, conRitagliati);
      using SKShader sagoma = forma.ToShader();
      using SKRuntimeEffectChildren figli = new(effetto) { ["forma"] = sagoma };
      Esegui(foglio, effetto, valori, figli, sotto, sopra, scoperto, pixel);
   }

   private static void Esegui(Foglio foglio, SKRuntimeEffect effetto, SKRuntimeEffectUniforms valori, SKRuntimeEffectChildren figli, SKImage sotto, SKImage sopra, SKImage? scoperto, SKImage? pixel)
   {
      using SKShader disotto = sotto.ToShader(), disopra = sopra.ToShader(), fondo = Colori(scoperto), colori = Colori(pixel);
      figli["sopra"] = disopra;
      figli["sotto"] = disotto;
      figli["fondo"] = fondo;
      figli["pixel"] = colori;
      using SKShader programma = effetto.ToShader(valori, figli);
      using SKPaint pennello = new() { Shader = programma, BlendMode = SKBlendMode.Src };
      foglio.SenzaMatrice(t => t.DrawRect(SKRect.Create(sotto.Width, sotto.Height), pennello));

      static SKShader Colori(SKImage? immagine) => immagine?.ToShader() ?? SKShader.CreateColor(SKColors.Transparent);
   }

   private static SKRuntimeEffectUniforms Valori(SKRuntimeEffect effetto, Livello livello, SKMatrix matrice, bool dissolvi, bool totale, bool incontro, int coperto, bool conRitagliati = false)
   {
      FusioneAvanzata avanzata = livello.Avanzata;
      return new(effetto)
      {
         ["opacita"] = (float)livello.Opacita,
         ["pieno"] = (float)livello.Riempimento,
         ["canali"] = new[] { Canale(CanaliFusione.Rosso), Canale(CanaliFusione.Verde), Canale(CanaliFusione.Blu) },
         ["buca"] = avanzata.Foratura == Foratura.Nessuna ? 0f : 1f,
         ["puntini"] = dissolvi ? 1f : 0f,
         ["gruppo"] = ConSorteggioSuo(livello, conRitagliati) ? 1f : 0f,
         ["totale"] = totale ? 1f : 0f,
         ["incontro"] = incontro ? 1f : 0f,
         ["coperto"] = (float)coperto,
         ["origine"] = new[] { -matrice.TransX, -matrice.TransY },
         ["livello"] = Soglie(sotto: false),
         ["dietro"] = Soglie(sotto: true)
      };
      float Canale(CanaliFusione canale) => avanzata.Canali.HasFlag(canale) ? 1 : 0;

      float[] Soglie(bool sotto) => [.. Enum.GetValues<CanaleFondiSe>().Select(c => avanzata.Soglie(c, sotto)).SelectMany(s => new float[] { s.NeroDa, s.NeroA, s.BiancoDa, s.BiancoA })];
   }

   //La stessa formula di Compila, come funzione: "pieno" arriva da fuori
   private static string Mescola(MetodoFusione metodo, bool conRiempimento, bool ritaglio) => $$"""
      const bool ritagliato = {{(ritaglio ? "true" : "false")}};
      float4 mescola(float4 sopra, float4 sotto) {
         {{(conRiempimento ? "float resta = pieno;" : "sopra *= pieno; float resta = 1.0;")}}
         if (sopra.a <= 0.0) { return sotto; }
         if (sotto.a <= 0.0) { return {{(ritaglio ? "sotto" : "sopra * resta")}}; }
         float3 s = clamp(sopra.rgb / sopra.a, 0.0, 1.0);
         float3 b = clamp(sotto.rgb / sotto.a, 0.0, 1.0);
         float3 r = clamp({{(conRiempimento ? FormulaRiempimento(metodo) : Formula(metodo))}}, 0.0, 1.0);
         float3 insieme = r * sopra.a * sotto.a + sotto.rgb * (1.0 - sopra.a);
         return {{(ritaglio
            ? "float4(insieme, sotto.a)"
            : "float4(insieme + sopra.rgb * resta * (1.0 - sotto.a), sotto.a + sopra.a * resta * (1.0 - sotto.a))")}};
      }

      """;

   private static SKRuntimeEffect CompilaAvanzato(string corpo) =>
      SKRuntimeEffect.CreateShader(Comuni + InizioAvanzato + FunzioniRiempimento + corpo, out string errori) ?? throw new InvalidOperationException(errori);
}
