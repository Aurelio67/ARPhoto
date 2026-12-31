using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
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
   private static readonly ConcurrentDictionary<MetodoFusione, SKRuntimeEffect> _pieniSulFoglio = new();
   private static readonly ConcurrentDictionary<bool, SKRuntimeEffect> _pieniAPuntini = new();
   private static readonly Lazy<SKRuntimeEffect> _gruppoPieno = new(() => CompilaAvanzato(GruppoPieno));
   private static readonly Lazy<SKRuntimeEffect> _conForma = new(() => CompilaAvanzato(ConForma));
   private static readonly Lazy<SKRuntimeEffect> _sulFoglio = new(() => CompilaAvanzato(NelFoglio));
   private static readonly ConcurrentDictionary<MetodoFusione, SKRuntimeEffect> _coloriSulFoglio = new();

   /// <summary>Quello che si vede attraverso una foratura; null = trasparente. "Base" è quello che c'è sotto al gruppo che attraversa, se il suo insieme si prepara a parte: ci si mescolano i gruppi in Normale che contiene.
   /// "Dentro" è quello che l'insieme aveva già, da solo, quando comincia un gruppo che attraversa dentro di lui; null = niente</summary>
   private sealed record Fori(SKImage? Superficiale, SKImage? Profondo, SKImage? Base = null, SKImage? Dentro = null, bool ConLivelli = false)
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
      uniform float regola;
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
      float dietroVisibile(float4 d, bool dentro) { return mix(1.0, soglie(colore(d), dietro), dentro && regola <= 0.0 ? 1.0 : d.a); }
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

   //Lo stesso per un gruppo che attraversa: "sopra" è il suo contenuto già mescolato con quello che c'è sotto, e "forma" lo stesso contenuto da solo. I bordi si tolgono.
   //"puntini" qui dice che la trasparenza non dà la forma: dove il gruppo non copre si vede il fondo
   private const string GruppoPieno = """
      half4 main(float2 p) {
         float4 k = float4(fondo.eval(p)), r = float4(sopra.eval(p)), d = float4(sotto.eval(p));
         float f = float(forma.eval(p).a);
         if (f <= 0.0) { return half4(k); }
         float4 x = clamp((r - d * (1.0 - f)) / f, 0.0, 1.0);
         x.rgb = min(x.rgb, x.aaa);
         //Le soglie del gruppo guardano i colori già mescolati
         float visto = totale > 0.0 ? 1.0 : pieno * mostrato(x) * dietroVisibile(d, false);
         return half4(mix(k, x, (puntini > 0.0 ? f : 1.0) * visto));
      }
      """;

   //L'insieme prende il posto di quello che c'era dov'è la forma del fondo, secondo la sua opacità.
   //Con un gruppo che attraversa riempimento e soglie valgono per tutto ("totale"): "fondo" è quello che si scopre, "pixel" il suo contenuto
   private const string ConForma = """
      half4 main(float2 p) {
         float4 d = float4(sotto.eval(p));
         float4 r = float4(sopra.eval(p));
         if (totale > 0.0) { r = mix(float4(fondo.eval(p)), r, pieno * (coperto > 0.0 ? mostrato(float4(pixel.eval(p))) : visibile(float4(pixel.eval(p)), d, false))); }
         float f = float(forma.eval(p).a), visto = coperto > 0.0 ? dietroVisibile(d, coperto > 1.0) : 1.0;
         float quanto = puntini > 0.0 ? (f > minimo(casi(p)) ? visto : 0.0) : f * opacita * visto;
         return half4(finale(d, mix(d, r, quanto)));
      }
      """;

   //Un livello nel foglio del gruppo ("SulFoglio"): "forma" è il foglio com'era, "pixel" il livello da solo, "intera" quanto copre per la via di mezzo, "fondo" quello che c'è sotto al gruppo
   private const string NelFoglio = """
      uniform shader intera;
      half4 main(float2 p) {
         float4 d = float4(sotto.eval(p)), k = float4(fondo.eval(p));
         float prima = float(forma.eval(p).a);
         float4 foglio = float4(clamp(d.rgb - k.rgb * (1.0 - prima), 0.0, prima), prima);
         float4 r = float4(sopra.eval(p)), suo = float4(pixel.eval(p));
         //La via di mezzo pesa quanto resta scoperto, del foglio e del livello, dove sotto al gruppo c'è qualcosa
         float via = incontro * k.a * (1.0 - prima) * (1.0 - float(intera.eval(p).a));
         if (via > 0.0 && suo.a > 0.0) {
            float3 x = clamp((r.rgb - d.rgb * (1.0 - suo.a)) / suo.a, 0.0, 1.0);
            r.rgb = min(d.rgb * (1.0 - suo.a) + (x * suo.a + via * suo.rgb) / (1.0 + via), r.a);
         }
         float visto = dietroVisibile(foglio, false);
         r = mix(d, r, visto);
         float dopo = prima + visto * (1.0 - prima) * suo.a;
         return half4(mix(foglio.rgb + k.rgb * (1.0 - dopo), r.rgb, canali), r.a);
      }
      """;

   //Il colore "c" sul foglio del gruppo, che copre "prima" e sotto ha "k". "parte" è quanto il colore si ammorbidisce, "f" quanto poi copre. Si mescola con il colore del foglio
   //riportato a tutta la copertura che i due hanno insieme, "unione", e poi con la via di mezzo, che pesa quanto resta scoperto
   private const string MescolaSulFoglio = """
      float4 mescolaSulFoglio(float3 c, float parte, float f, float4 foglio, float4 k, float prima) {
         float3 base = colore(k);
         float4 r = mescola(float4(c, 1.0) * (ammorbidito ? f : parte * f), foglio, parte);
         if (k.a > 0.0) {
            float unione = prima + parte * (1.0 - prima);
            float3 dietro = foglio.rgb + base * (1.0 - prima), x = clamp(base + (dietro - base) / unione, 0.0, 1.0);
            float quota = min(parte / unione, 1.0);
            float3 y = mescola(float4(c, 1.0) * (ammorbidito ? 1.0 : quota), float4(x, 1.0), quota).rgb;
            y = clamp(base + (unione * (y - base) + parte * (1.0 - unione) * (c - base)) / (1.0 - parte + quota), 0.0, 1.0);
            r = mix(r, float4(mix(dietro, y, f), 1.0), k.a);
         }
         return r;
      }

      """;

   //Lo stesso per la traccia, e per un livello con effetti, che si disegnano come se non avessero bordi: "colpo" è il colore già velato, "dietro" quello che copre, con quello che c'è sotto al gruppo
   private const string Colpito = MescolaNelSolo + """
      uniform shader baseGruppo;
      uniform shader giaCoperto;
      uniform shader copertoConOmbra;
      uniform shader daSolo;
      float4 colpito(float2 p, float4 colpo, float4 dietro, float prima, float parte) {
         if (colpo.a <= 0.0 || parte <= 0.0) { return dietro; }
         float4 k = float4(baseGruppo.eval(p));
         float4 solo = float4(daSolo.eval(p));
         if (solo.a > 0.0) { return mescolaNelSolo(colore(colpo), parte, colpo.a, dietro, k, solo.r > 0.0); }
         return mescolaSulFoglio(colore(colpo), parte, colpo.a, float4(clamp(dietro.rgb - k.rgb * (1.0 - prima), 0.0, prima), prima), k, prima);
      }

      """;

   //Un livello senza effetti sopra, direttamente dai suoi colori: "sopra" è il livello pieno e "pixel", con "totale", la forma che arriva alla fine se non è quella dei suoi pixel
   private const string ColoriNelFoglio = """
      half4 main(float2 p) {
         float4 d = float4(sotto.eval(p)), k = float4(fondo.eval(p)), s = float4(sopra.eval(p));
         float prima = float(forma.eval(p).a), f = totale > 0.0 ? float(pixel.eval(p).a) : s.a;
         float4 foglio = float4(clamp(d.rgb - k.rgb * (1.0 - prima), 0.0, prima), prima);
         float parte = 0.0;
         if (f > 0.0) { parte = pieno * mostrato(s) * (ammorbidito ? min(s.a / f, 1.0) : s.a); }
         f *= opacita;
         if (!ammorbidito && totale <= 0.0) { parte *= opacita; f = 1.0; }
         if (parte <= 0.0 || f <= 0.0) { return half4(d); }
         float4 r = mescolaSulFoglio(colore(s), parte, f, foglio, k, prima);
         float visto = dietroVisibile(foglio, false), dopo = prima + visto * (1.0 - prima) * parte * f;
         r = mix(d, r, visto);
         return half4(mix(foglio.rgb + k.rgb * (1.0 - dopo), r.rgb, canali), r.a);
      }
      """;

   /// <summary>Il livello si compone come sempre: nessun canale escluso, nessuna foratura, nessuna soglia, e gli effetti sono solo una tinta dei suoi pixel. Se la trasparenza non dà la forma, in Dissolvi i puntini sono altri e con i metodi in cui il riempimento ammorbidisce il colore lo fa anche lei</summary>
   private static bool Semplice(Livello livello) =>
      SoloTinta(livello) && !(Regola(livello) && livello.Effetti.SiVedono && !livello.Avanzata.EffettiInsieme) && livello.Avanzata is { Canali: CanaliFusione.Tutti, Foratura: Foratura.Nessuna } avanzata && !avanzata.ConSoglie
      && (avanzata.TrasparenzaForma || (!_conRiempimento.Contains(livello.Metodo) && (livello.Metodo != MetodoFusione.Dissolvi || ConSorteggioSuo(livello, conRitagliati: false))));

   //Il riempimento di un gruppo che attraversa vela il suo contenuto, non l'insieme come fa l'opacità: si vede solo con i metodi diversi da Normale
   private static bool VelaGruppo(Livello livello) => livello is { Gruppo: true, Metodo: MetodoFusione.Attraversa, Riempimento: < 1 };

   //Il gruppo al posto indicato, il suo contenuto e i suoi ritagliati si mescolano tutti in Normale e senza opzioni avanzate
   private static bool TuttoNormale(IReadOnlyList<Livello> livelli, int da, int posto, List<Livello> ritagliati)
   {
      return livelli.Skip(da).Take(posto + 1 - da).Where(l => l.Visibile).All(Normale) && ritagliati.TrueForAll(l => Normale(l));

      static bool Normale(Livello l) => !Regola(l) && Semplice(l) && l.Avanzata.RitagliatiInsieme && (l.Metodo == MetodoFusione.Normale || l is { Gruppo: true, Metodo: MetodoFusione.Attraversa });
   }

   //Le copie senza canali esclusi e senza soglie di sotto disegnate da "SulFoglio", ognuna con il livello che ha le forme degli effetti
   private static readonly ConditionalWeakTable<Livello, Livello> _originali = [];

   //I gruppi che attraversano con soglie "Questo livello", dentro un altro che si prepara a parte: i loro colori già mescolati con quello che c'è sotto.
   //Servono quando si ridisegnano da soli per i bordi del gruppo di fuori, dove le soglie devono nascondere gli stessi punti
   private sealed class Mescolati() : Dictionary<Livello, SKImage>(ReferenceEqualityComparer.Instance), IDisposable
   {
      public void Dispose()
      {
         foreach (SKImage immagine in Values)
         {
            immagine.Dispose();
         }

         Clear();
      }
   }

   //Un livello guarda il foglio del gruppo, e non solo quello che si vede: ha canali esclusi, soglie di sotto o una via di mezzo
   private static bool GuardaIlFoglio(Livello livello) => livello.Visibile && !Regola(livello) && (livello.Avanzata.Canali != CanaliFusione.Tutti || livello.Avanzata.ConSoglieSotto || ConIncontro(livello) || ConColoriSulFoglio(livello) || ConColoriDelGruppo(livello));

   //Un livello che si mescola con "ColoriNelFoglio": niente effetti sopra e niente foratura. I metodi in cui il riempimento ammorbidisce il colore ne hanno bisogno solo se qualcosa lo ammorbidisce davvero: anche le soglie del livello e la trasparenza che non dà la forma
   private static bool ConColoriSulFoglio(Livello livello) => SoloTinta(livello) && livello.Avanzata.Foratura == Foratura.Nessuna && livello.Metodo is not (MetodoFusione.Normale or MetodoFusione.Dissolvi or MetodoFusione.Attraversa)
      && (livello.Riempimento < 1 || !_conRiempimento.Contains(livello.Metodo) || livello.Avanzata.ConSoglieLivello || !livello.Avanzata.TrasparenzaForma);

   //Dove il livello e il foglio coprono in parte, il colore sta a metà fra quello mescolato e quello del livello. I metodi in cui il riempimento ammorbidisce il colore lo fanno solo con il riempimento sotto 100
   private static bool ConIncontro(Livello livello) => livello.Effetti.SiVedono && (!livello.Avanzata.EffettiInsieme || ConSagome(livello)) && livello.Riempimento >= 1
      ? Tracce(livello).Exists(t => t.Opacita < 1 && ConIncontro(t.Metodo, t.Opacita)) : ConIncontro(livello.Metodo, livello.Riempimento);

   //Un livello con le tracce, o con altri effetti e un metodo suo, che non coprono del tutto: ognuno si mescola con "Colpito", e la via di mezzo non serve
   private static bool ConColoriDelGruppo(Livello livello) => livello.Effetti.SiVedono && !SoloTinta(livello) && livello.Avanzata.Foratura == Foratura.Nessuna && livello.Metodo != MetodoFusione.Dissolvi
      && (Tracce(livello).Exists(t => ConMetodo(t.Metodo) && (t.Opacita < 1 || t.Riempimento is not RiempimentoTraccia.Colore)) || (ConMetodo(livello.Metodo) && (livello.Riempimento < 1 || livello.Avanzata.ConSoglieLivello || !livello.Avanzata.TrasparenzaForma)));

   private static bool ConMetodo(MetodoFusione metodo) => metodo is not (MetodoFusione.Normale or MetodoFusione.Dissolvi or MetodoFusione.Attraversa);

   private static bool ConIncontro(MetodoFusione metodo, double riempimento) => metodo is not (MetodoFusione.Normale or MetodoFusione.Dissolvi or MetodoFusione.Attraversa) && (riempimento < 1 || !_conRiempimento.Contains(metodo));

   //L'insieme di un gruppo che attraversa si prepara su un foglio vuoto, e quello che c'è sotto serve solo a mescolare i colori: le soglie di sotto guardano il foglio,
   //e i canali esclusi restano quelli del foglio, che però copre di più. "disegna" riceve il livello senza le une e gli altri, e dice se si disegna nel gruppo o da solo
   private static void SulFoglio(Foglio foglio, Livello livello, SKImage sotto, SKImage gia, SKRect? destinazione, bool diretto, Action<Foglio, Livello, bool> disegna)
   {
      if (diretto && ConColoriSulFoglio(livello))
      {
         ColoriSulFoglio(foglio, livello, sotto, gia, destinazione, disegna);
         return;
      }

      Livello libero = livello with { Avanzata = livello.Avanzata.SenzaSoglieSotto() with { Canali = CanaliFusione.Tutti } };
      _originali.Add(libero, livello);
      using ColoriDelGruppo? colori = ConColoriDelGruppo(livello) ? new(livello, sotto, gia) : null;
      bool incontro = colori is null && ConIncontro(livello);
      //Le soglie di sotto velano anche la forza di una traccia con la sovrastampa, e guardano il foglio con quello che lei copre: prima si disegna lì, per sapere quanto è coperto
      using VelaturaTraccia? velatura = livello.Avanzata.ConSoglieSotto && Tracce(livello).Exists(t => t.Sovrastampa) ? new(livello, sotto, ancheDaSolo: incontro) : null;
      if (velatura is not null)
      {
         using SKImage prova = foglio.AParte(gia, t => disegna(t, libero, false), velatura);
         velatura.Passo = PassoVelatura.Mescolato;
      }

      using SKImage prima = foglio.Adesso(), dopo = foglio.AParte(prima, t => disegna(t, libero, true), velatura, colori);
      if (velatura is not null)
      {
         velatura.Passo = PassoVelatura.DaSolo;
      }

      using SKImage suo = foglio.AParte(null, t => disegna(t, libero, false), incontro ? velatura : null);
      //Per un gruppo, o un livello con opzioni avanzate, nella via di mezzo opacità e maschera non contano
      using SKImage? intero = incontro && (livello.Gruppo || !Semplice(livello)) && (livello.Opacita < 1 || MascheraLivelli.Attiva(livello) is not null) ? foglio.AParte(null, Intero) : null;
      using SKRuntimeEffectUniforms valori = Valori(_sulFoglio.Value, livello, foglio.Tela.TotalMatrix, dissolvi: false, totale: false, incontro, coperto: 0);
      using SKShader forma = gia.ToShader(), intera = (intero ?? suo).ToShader();
      using SKRuntimeEffectChildren figli = new(_sulFoglio.Value) { ["forma"] = forma, ["intera"] = intera };
      Esegui(foglio, _sulFoglio.Value, valori, figli, prima, dopo, sotto, suo);

      void Intero(Foglio dove)
      {
         Livello tutto = libero with { Opacita = 1, Maschera = null };
         _originali.Add(tutto, livello);
         disegna(dove, tutto, false);
      }
   }

   private static void ColoriSulFoglio(Foglio foglio, Livello livello, SKImage sotto, SKImage gia, SKRect? destinazione, Action<Foglio, Livello, bool> disegna)
   {
      bool ammorbidito = _conRiempimento.Contains(livello.Metodo), senzaForma = ammorbidito && !livello.Avanzata.TrasparenzaForma;
      //Per un gruppo, o un livello con canali esclusi o soglie di sotto, opacità e maschera non contano nella mescolanza: arrivano alla fine
      bool allaFine = !ammorbidito && (livello.Gruppo || livello.Avanzata.Canali != CanaliFusione.Tutti || livello.Avanzata.ConSoglieSotto) && (livello.Opacita < 1 || MascheraLivelli.Attiva(livello) is not null);
      SKRuntimeEffect effetto = _coloriSulFoglio.GetOrAdd(livello.Metodo, m => CompilaAvanzato(MescolaNelGruppo(m) + ColoriNelFoglio));
      //Il livello con i suoi pixel e la sua maschera, se non arriva alla fine, senza metodo, opacità, riempimento e soglie: a quelli pensa il programma
      Livello pieno = livello with { Metodo = MetodoFusione.Normale, Opacita = 1, Riempimento = 1, Maschera = allaFine ? null : livello.Maschera, Avanzata = FusioneAvanzata.Predefinita with { EffettiInsieme = livello.Avanzata.EffettiInsieme } };
      _originali.Add(pieno, livello);
      using SKImage prima = foglio.Adesso(), suo = foglio.AParte(null, t => disegna(t, pieno, false));
      using SKImage? forma = senzaForma || allaFine ? TuttaLaForma(foglio, MascheraLivelli.Attiva(livello), destinazione) : null;
      using SKRuntimeEffectUniforms valori = Valori(effetto, livello, foglio.Tela.TotalMatrix, dissolvi: false, totale: senzaForma || allaFine, incontro: false, coperto: 0);
      using SKShader copre = gia.ToShader();
      using SKRuntimeEffectChildren figli = new(effetto) { ["forma"] = copre };
      Esegui(foglio, effetto, valori, figli, prima, suo, sotto, forma);
   }

   //"mescola" con quanto ammorbidire o coprire punto per punto, per ogni metodo, e "mescolaSulFoglio"
   private static string MescolaNelGruppo(MetodoFusione metodo) => _conRiempimento.Contains(metodo)
      ? "const bool ammorbidito = true;\n" + MescolaTratti(metodo, ritaglio: false) + MescolaSulFoglio
      : "const bool ammorbidito = false;\n" + Mescola(metodo, false, false).Replace("float4 mescola(float4 sopra, float4 sotto)", "float4 mescola(float4 sopra, float4 sotto, float parte)").Replace("sopra *= pieno;", string.Empty) + MescolaSulFoglio;

   //Che cosa c'è sul foglio quando un effetto si mescola con i colori di un gruppo che attraversa: il gruppo con quello che ha sotto o, per una regolazione, il gruppo da solo, che può non avere ancora livelli
   private enum NelGruppo
   {
      SulFoglio,
      DaSolo,
      Vuoto
   }

   /// <summary>Per mescolare la traccia e i colori di un livello con effetti sul foglio di un gruppo che attraversa: quello che c'è sotto al gruppo e quanto il foglio copre già</summary>
   private sealed class ColoriDelGruppo(Livello livello, SKImage sotto, SKImage gia, NelGruppo come = NelGruppo.SulFoglio) : IDisposable
   {
      private readonly SKShader _sotto = sotto.ToShader(), _gia = gia.ToShader(), _daSolo = SKShader.CreateColor(come switch { NelGruppo.Vuoto => SKColors.Red, NelGruppo.DaSolo => SKColors.Black, _ => SKColors.Transparent });

      public Livello Livello { get; } = livello;

      /// <summary>Sul foglio c'è il gruppo da solo, senza quello che c'è sotto: è così per una regolazione</summary>
      public bool DaSolo => come != NelGruppo.SulFoglio;

      /// <summary>È una regolazione che nel gruppo non ha nessun livello sotto</summary>
      public bool Vuoto => come == NelGruppo.Vuoto;

      public SKImage Sotto => sotto;

      /// <summary>Quello che il foglio copre prima del livello</summary>
      public SKImage Gia => gia;

      /// <summary>Quello che copre con le ombre e i bagliori che il livello ha sotto, che contano per una traccia con la sovrastampa; null se non ne ha</summary>
      public SKImage? ConOmbra(Foglio foglio, Livello livello, Ombrato? ombrato)
      {
         return ombrato is null ? null : foglio.AParte(gia, t => DisegnaOmbre(t, foglio.Sagome(livello)?.Esterne ?? [], ritaglio: false));
      }

      public void Prepara(SKRuntimeEffectChildren figli, SKShader? copre = null, SKShader? conOmbra = null)
      {
         figli["copertoConOmbra"] = conOmbra ?? _gia;
         figli["baseGruppo"] = _sotto;
         figli["giaCoperto"] = copre ?? _gia;
         figli["daSolo"] = _daSolo;
      }

      public void Dispose()
      {
         _sotto.Dispose();
         _gia.Dispose();
         _daSolo.Dispose();
      }
   }

   //Tutta la maschera o, se non c'è, tutto il quadro
   private static SKImage TuttaLaForma(Foglio foglio, MascheraLivello? maschera, SKRect? destinazione) => foglio.AParte(null, t =>
   {
      using SKShader? sagoma = maschera is null ? null : Grigi(maschera, destinazione, SKMatrix.Identity);
      using SKPaint tutto = new() { Color = SKColors.Black, Shader = sagoma };
      t.Tela.DrawPaint(tutto);
   });

   //Dentro un gruppo che attraversa e si prepara a parte ("Fori.Base"), anche il contenuto di un gruppo con un altro metodo si mescola con quello che c'è sotto. Resta un'unione a sé se ha riempimento, soglie, foratura, effetti o ritagliati suoi
   private static bool ComeSeAttraversasse(IReadOnlyList<Livello> livelli, int posto) =>
      livelli[posto] is { Gruppo: true, Metodo: not MetodoFusione.Attraversa, Riempimento: >= 1 } gruppo && !gruppo.Avanzata.ConSoglie && gruppo.Avanzata.Foratura == Foratura.Nessuna && !gruppo.Effetti.SiVedono && !HaRitagliati(livelli, posto);

   //Contano anche i ritagliati nascosti: basta che ci siano
   private static bool HaRitagliati(IReadOnlyList<Livello> livelli, int posto) =>
      posto + 1 < livelli.Count && livelli[posto + 1].Ritaglio && livelli[posto + 1].Profondita == livelli[posto].Profondita;

   //Un gruppo che non attraversa dentro uno che attraversa: il contenuto si mescola con quello che c'è sotto al gruppo di fuori, senza contare i livelli che ha accanto, poi si tolgono i bordi e l'insieme entra con il metodo del gruppo
   private static void SullaBase(Foglio foglio, IReadOnlyList<Livello> livelli, Livello gruppo, int da, int posto, SKRect? destinazione, Fori fori, SKImage sotto)
   {
      MascheraLivello? maschera = MascheraLivelli.Attiva(gruppo);
      using SKImage prima = foglio.Adesso(), contenuto = foglio.AParte(sotto, t => DisegnaGruppo(t, livelli, da, posto, destinazione, fori with { Dentro = null, ConLivelli = false })),
         solo = foglio.AParte(null, t => DisegnaGruppo(t, livelli, da, posto, destinazione, null)),
         pieno = foglio.AParte(null, t => Applica(t, _gruppoPieno.Value, gruppo, sotto, contenuto, sotto, solo, totale: true)),
         forma = foglio.AParte(null, t => Gruppo(t, dove => dove.SenzaMatrice(c => c.DrawImage(solo, 0, 0)), MetodoFusione.Normale, 1, 1, maschera, destinazione));
      if (gruppo.Metodo != MetodoFusione.Normale)
      {
         using SKImage pixel = foglio.AParte(pieno, t => t.SenzaMatrice(c =>
         {
            using SKPaint bordi = new() { BlendMode = SKBlendMode.DstIn };
            c.DrawImage(forma, 0, 0, bordi);
         }));
         Unisci(foglio, gruppo, prima, pixel, null, forma, destinazione, ritaglio: false);
         return;
      }

      Applica(foglio, _conForma.Value, gruppo, prima, pieno, null, forma);
   }

   //Tutta la pila. Fuori dai gruppi le due forature sono uguali: arrivano allo Sfondo, se si vede
   private static void DisegnaTutto(Foglio foglio, IReadOnlyList<Livello> livelli, SKRect? destinazione)
   {
      if (!livelli.Any(l => l.Visibile && l.Avanzata.Foratura != Foratura.Nessuna) || livelli[0] is not { Sfondo: true, Visibile: true } sfondo)
      {
         Disegna(foglio, livelli, 0, livelli.Count, 0, destinazione, Fori.Nessuno);
         return;
      }

      using SKImage fondo = foglio.AParte(null, t => Livello(t, sfondo, destinazione, MetodoFusione.Normale, 1, 1, ritaglio: false));
      Disegna(foglio, livelli, 0, livelli.Count, 0, destinazione, new Fori(fondo, fondo));
   }

   //Il contenuto del gruppo al posto indicato. Se attraversa ("fori" sono quelli di fuori) una foratura superficiale arriva a quello che c'è adesso, una profonda più giù;
   //un gruppo che si unisce da solo si buca fino alla trasparenza, e di lì si vede quello che ha sotto
   private static void DisegnaGruppo(Foglio foglio, IReadOnlyList<Livello> livelli, int da, int posto, SKRect? destinazione, Fori? fori)
   {
      bool fora = fori is not null && livelli.Skip(da).Take(posto - da).Any(l => l.Visibile && l.Avanzata.Foratura == Foratura.Superficiale);
      using SKImage? adesso = fora ? foglio.Copia() : null;
      Disegna(foglio, livelli, da, posto, livelli[posto].Profondita + 1, destinazione, fori is null ? Fori.Nessuno : fori with { Superficiale = adesso });
   }

   //Il livello o il gruppo al posto indicato, con i suoi ritagliati
   private static void Avanzato(Foglio foglio, IReadOnlyList<Livello> livelli, Livello fondo, int da, int posto, List<Livello> ritagliati, SKRect? destinazione, Fori fori)
   {
      MascheraLivello? maschera = MascheraLivelli.Attiva(fondo);
      //Una regolazione cambia i colori che ci sono: dove sotto non c'è niente non aggiunge niente, come un ritagliato
      bool regola = Regola(fondo);
      bool attraversa = fondo is { Gruppo: true, Metodo: MetodoFusione.Attraversa }, dissolvi = fondo.Metodo == MetodoFusione.Dissolvi, insieme = fondo.Avanzata.RitagliatiInsieme || ritagliati.Count == 0;
      SKImage? scoperto = fondo.Avanzata.Foratura == Foratura.Nessuna ? null : fori.Di(fondo.Avanzata.Foratura);
      Sagome? sagome = foglio.Sagome(fondo);
      bool effettiSopra = fondo.Effetti.SiVedono && (!fondo.Avanzata.EffettiInsieme || sagome is { OmbreInterne.Count: > 0 } or { Rilievo.Count: > 0 });
      //La trasparenza che non dà la forma conta solo per la foratura, per gli effetti, per i ritagliati che si mescolano da soli, per i puntini e con i metodi in cui il riempimento ammorbidisce il colore
      bool daiPixel = fondo.Avanzata.TrasparenzaForma || (!_conRiempimento.Contains(fondo.Metodo) && (!dissolvi || ConSorteggioSuo(fondo, ritagliati.Count > 0)) && insieme && fondo.Avanzata.Foratura == Foratura.Nessuna && !effettiSopra && sagome is null);
      //Le soglie di sotto velano anche i ritagliati che si mescolano da soli, quindi arrivano alla fine
      int coperto = effettiSopra || (!insieme && fondo.Avanzata.ConSoglie) ? 1 : 0;
      //Anche in un gruppo che attraversa le soglie di sotto velano gli effetti, la traccia e il buco di una foratura: se ne ha, arrivano alla fine per tutto e non contano prima
      bool soglieAllaFine = attraversa && insieme && fondo.Avanzata.ConSoglieSotto && (effettiSopra || sagome is not null || fondo.Avanzata.Foratura != Foratura.Nessuna);
      coperto = soglieAllaFine ? 1 : attraversa && insieme ? 0 : coperto;
      SKImage? partenzaInsieme = null;
      SKImage? ricordato = attraversa ? foglio.Mescolati.GetValueOrDefault(livelli[posto]) : null;
      bool daRicordare = attraversa && ricordato is null && fori.Base is not null && fondo.Avanzata.ConSoglieLivello;
      using SKImage prima = foglio.Adesso();
      //Il contenuto di un gruppo che attraversa si mescola per primo: i gruppi che ha dentro ricordano i loro colori per quando si disegnano da soli
      bool aParte = attraversa && (HaRitagliati(livelli, posto) || fondo.Riempimento < 1 || livelli[posto].Avanzata.ConSoglie || fondo.Avanzata.Foratura != Foratura.Nessuna || fondo.Effetti.SiVedono);
      using SKImage? contenuto = attraversa ? foglio.AParte(prima, t => DisegnaGruppo(t, livelli, da, posto, destinazione, aParte ? fori with { Base = prima, Dentro = null, ConLivelli = fondo.Effetti.SiVedono } : fori)) : null;
      if (attraversa && !aParte && ConRegolazioni(livelli, da, posto))
      {
         //Il contenuto cambia anche quello che c'è sotto, dove da solo non coprirebbe niente: vale tutto, e del gruppo restano canali, opacità e maschera
         using SKImage quadro = TuttaLaForma(foglio, maschera, destinazione);
         Applica(foglio, _conForma.Value, fondo, prima, contenuto!, null, quadro);
         return;
      }

      //Una regolazione cambia quello che c'è sotto con le ombre che non fora, o quello che lei scopre bucando
      using Ombrato? regolato = regola ? ConOmbre(foglio, fondo, prima, ritaglio: false) : null;
      SKImage daRegolare = scoperto ?? Dietro(prima, regolato);
      using SKImage solo = foglio.AParte(null, t =>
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
         Unisci(foglio, fondo, prima, unito, scoperto, forma, destinazione, ritaglio: regola, conRitagliati: ritagliati.Count > 0);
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
      //Le soglie di un gruppo che attraversa guardano i suoi colori già mescolati con quello che c'è sotto, anche quando si disegna da solo per i bordi di un gruppo di fuori
      if (insieme)
      {
         Ricorda(dopo);
      }

      SKImage? unitoSopra = attraversa && insieme ? ricordato ?? dopo : null;
      if (!attraversa || !effettiSopra)
      {
         Conclude(foglio, fondo, prima, dopo, partenza, formaInsieme, destinazione, unitoSopra, dissolvi: dissolvi, totale: attraversa && insieme, coperto: coperto, ombrato: ombrato, conRitagliati: ritagliati.Count > 0);
         return;
      }

      //Il riempimento e le soglie del livello di un gruppo che attraversa velano il suo contenuto, non gli effetti che ha sopra
      using SKImage velato = foglio.AParte(null, t =>
      {
         Vela(t, dopo, unitoSopra, insieme, soglieAllaFine ? fondo with { Avanzata = fondo.Avanzata.SenzaSoglieSotto() } : fondo);
         DisegnaSopra(t, fondo, ritaglio: false);
      });
      Conclude(foglio, fondo, prima, velato, partenza, formaInsieme, destinazione, coperto: coperto, ombrato: ombrato);

      void Pieno(Foglio dove)
      {
         if (contenuto is not null)
         {
            //I suoi livelli si mescolano con quello che c'era prima dell'ombra del gruppo. I bordi da togliere sono quelli del contenuto: la maschera del gruppo arriva dopo
            using SKImage bordi = foglio.AParte(null, t => DisegnaGruppo(t, livelli, da, posto, destinazione, null));
            Livello gruppo = insieme ? fondo : fondo with { Avanzata = fondo.Avanzata.SenzaSoglieSotto() };
            bool dentro = !insieme && fondo.Avanzata.EffettiInsieme && fondo.Effetti.SiVedono;
            if (!dentro)
            {
               if (insieme || (ricordato is null && !daRicordare))
               {
                  Contenuto(dove, insieme);
                  return;
               }

               using SKImage mescolato = foglio.AParte(null, t => Contenuto(t, true));
               Ricorda(mescolato);
               Vela(dove, mescolato, ricordato ?? mescolato, totale: true, gruppo);
               return;
            }

            //I ritagliati si mescolano da soli, e gli effetti fanno parte del gruppo: riempimento e soglie velano anche loro
            using SKImage tinto = foglio.AParte(null, t =>
            {
               Contenuto(t, true);
               DisegnaTinte(t, fondo, ritaglio: false);
            });
            //Le soglie del gruppo guardano i colori con gli effetti
            Ricorda(tinto);
            Vela(dove, tinto, ricordato ?? tinto, totale: true, gruppo);
            return;

            void Contenuto(Foglio t, bool totale) => Applica(t, _gruppoPieno.Value, gruppo, prima, contenuto, partenza, bordi, solo, dissolvi: !daiPixel, totale: totale);
         }

         MetodoFusione metodo = dissolvi ? MetodoFusione.Normale : fondo.Metodo;
         ColoriDelGruppo? colori = ConMetodo(metodo) && !regola ? foglio.Colori(fondo) : null;
         SKRuntimeEffect effetto = ProgrammaPieno(metodo, fondo, ritaglio: regola, aPuntini: dissolvi, colori is not null);
         Applica(dove, effetto, fondo, dietro, solo, partenza, formaInsieme, dissolvi: dissolvi, coperto: coperto, colori: colori);
      }

      //I colori da ricordare sono i primi: dopo il gruppo si ridisegna da solo
      void Ricorda(SKImage colori)
      {
         if (daRicordare)
         {
            foglio.Mescolati[livelli[posto]] = foglio.AParte(colori, _ => { });
         }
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
            Livello(dove, fondo, destinazione, MetodoFusione.Normale, 1, 1, ritaglio: false, sotto: daRegolare);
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
      SKImage Forma() => daiPixel ? foglio.AParte(solo, _ => { }) : TuttaLaForma(foglio, maschera, destinazione);

      void Ritagliati(Foglio dove)
      {
         dove = dove.SenzaRegolazione;
         //Un ritagliato che buca arriva al suo fondo o, se si mescola da solo, a quello che c'è sotto al gruppo di ritaglio
         using SKImage? base_ = insieme && ritagliati.Exists(l => l.Avanzata.Foratura != Foratura.Nessuna) ? dove.Copia() : null;
         foreach (Livello livello in ritagliati)
         {
            using SKImage sotto = dove.Adesso();
            using Ombrato? regolato = Regola(livello) ? ConOmbre(dove, livello, sotto, ritaglio: insieme) : null;
            using SKImage pixel = dove.AParte(null, t =>
            {
               Livello(t, livello, destinazione, MetodoFusione.Normale, 1, 1, ritaglio: false, sotto: Dietro(sotto, regolato));
               if (livello.Avanzata.EffettiInsieme)
               {
                  DisegnaTinte(t, livello, ritaglio: true);
               }
            });
            SKImage? buco = livello.Avanzata.Foratura == Foratura.Nessuna ? null : insieme ? base_ : livello.Avanzata.Foratura == Foratura.Profonda ? fori.Profondo : partenzaInsieme;
            using SKImage? tutta = livello.Avanzata.TrasparenzaForma || (livello.Metodo != MetodoFusione.Dissolvi && livello.Avanzata.Foratura == Foratura.Nessuna && !_conRiempimento.Contains(livello.Metodo) && (livello.Avanzata.EffettiInsieme || !livello.Effetti.SiVedono) && foglio.Sagome(livello) is null) ? null : TuttaLaForma(foglio, MascheraLivelli.Attiva(livello), destinazione);
            Unisci(dove, livello, sotto, pixel, buco, tutta ?? pixel, destinazione, ritaglio: insieme || Regola(livello));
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
         ColoriDelGruppo? colori = ConMetodo(metodo) && !Regola(livello) ? foglio.Colori(livello) : null;
         SKRuntimeEffect mescola = ProgrammaPieno(metodo, livello, ritaglio, aPuntini: dissolvi, colori is not null);
         //Gli effetti di una regolazione, invece, si vedono anche dove sotto non c'è niente
         ritaglio &= !Regola(livello) || livello.Ritaglio;
         using Ombrato? ombrato = ConOmbre(foglio, livello, sotto, ritaglio);
         using SKImage? buco = livello.Avanzata.Foratura != Foratura.Nessuna && ombrato is not null ? foglio.AParte(scoperto, t => OmbreNelBuco(t, livello, ritaglio)) : null;
         using SKImage? doppia = ombrato is null || buco is not null ? null : ConOmbraDoppia(foglio, livello, ombrato, ritaglio);
         SKImage? partenza = livello.Avanzata.Foratura == Foratura.Nessuna ? doppia ?? Dietro(sotto, ombrato) : buco ?? scoperto;
         int coperto = ritaglio ? 2 : 1;
         using SKImage pieno = foglio.AParte(null, t =>
         {
            Applica(t, mescola, livello, sotto, sopra, partenza, forma, dissolvi: dissolvi, coperto: coperto, colori: colori);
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
   private static SKRuntimeEffect ProgrammaPieno(MetodoFusione metodo, Livello livello, bool ritaglio, bool aPuntini, bool sulFoglio) => sulFoglio
      ? _pieniSulFoglio.GetOrAdd(metodo, m => CompilaAvanzato(MescolaNelGruppo(m) + Colpito + LivelloPienoConSoglie.Replace("mescola(", "colpito(p, ").Replace(", k, ", ", k, float(giaCoperto.eval(p).a), ")))
      : aPuntini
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

   private static void Applica(Foglio foglio, SKRuntimeEffect effetto, Livello livello, SKImage sotto, SKImage sopra, SKImage? scoperto, SKImage forma, SKImage? pixel = null, bool dissolvi = false, bool totale = false, int coperto = 0, bool conRitagliati = false, ColoriDelGruppo? colori = null)
   {
      using SKRuntimeEffectUniforms valori = Valori(effetto, livello, foglio.Tela.TotalMatrix, dissolvi, totale, incontro: false, coperto, conRitagliati);
      using SKShader sagoma = forma.ToShader();
      using SKRuntimeEffectChildren figli = new(effetto) { ["forma"] = sagoma };
      colori?.Prepara(figli);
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
         ["regola"] = Regola(livello) && !livello.Ritaglio ? 1f : 0f,
         ["origine"] = new[] { -matrice.TransX, -matrice.TransY },
         ["livello"] = Soglie(avanzata, sotto: false),
         ["dietro"] = Soglie(avanzata, sotto: true)
      };
      float Canale(CanaliFusione canale) => avanzata.Canali.HasFlag(canale) ? 1 : 0;
   }

   private static float[] Soglie(FusioneAvanzata avanzata, bool sotto) => [.. Enum.GetValues<CanaleFondiSe>().Select(c => avanzata.Soglie(c, sotto)).SelectMany(s => new float[] { s.NeroDa, s.NeroA, s.BiancoDa, s.BiancoA })];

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
