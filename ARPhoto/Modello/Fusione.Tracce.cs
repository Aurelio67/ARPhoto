using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// La Traccia esce dai pixel del livello, e la sua forma dipende da tutto il quadro: si prepara prima di comporre le strisce. Quando livello e traccia si mescolano
/// in Normale diventano una sola immagine, che si compone come un livello qualsiasi; negli altri casi un programma li unisce a quello che c'è sotto, punto per punto
/// </summary>
public static partial class Fusione
{
   private static readonly ConcurrentDictionary<(bool ConTraccia, MetodoFusione Metodo, bool ConRiempimento, bool Ritaglio, bool ConOmbra, bool ConSfumatura, bool Accesa, bool Divisa, bool ConSoglie, bool APuntini, bool Velata, bool SulFoglio), SKRuntimeEffect> _tracce = new();
   private static readonly ConditionalWeakTable<SKBitmap, List<Contenuto>> _contenuti = [];

   private const int MemoriePerBitmap = 3;

   private const string InizioTraccia = """
      uniform shader unione;
      uniform shader resto;
      uniform shader velina;
      uniform float3 tinta;
      uniform float velo;
      uniform float sovrastampa;
      uniform float tracciaPuntini;
      uniform float intero;
      uniform float parte;

      """;

   //Il livello ristretto, la traccia e quello che c'era si dividono il punto. "sopra" è il livello con gli altri effetti, come se non avesse bordi; "fondo" quello da cui parte.
   //Sotto la traccia si vede quello che c'era o, con la sovrastampa, anche il livello che lei copre: lì una foratura non arriva. "pieno" qui è l'opacità della traccia, "velo" il riempimento del livello.
   //La sovrastampa segue anche l'opacità del livello, che è in "sovrastampa": vela la traccia già mescolata, e con i metodi in cui l'opacità della traccia agisce come riempimento non è la stessa cosa
   //Con "totale" e "coperto" insieme le soglie di sotto non velano il contenuto del gruppo qui: arrivano alla fine, anche per la traccia
   //"parte" 1 è solo quello che si vede dove c'è il livello, come se lui fosse pieno, 2 solo quello fuori, 3 la traccia come se coprisse tutto quello che c'era, 4 come se coprisse tutto il livello
   private const string ConTraccia = """
      half4 main(float2 p) {
         float4 d = float4(sotto.eval(p)), r = float4(sopra.eval(p)), k = float4(fondo.eval(p));
         float f = float(forma.eval(p).a), u = float(unione.eval(p).a), e = min(float(resto.eval(p).a), u);
         if (parte == 1.0) { e = f > 0.0 ? min(e / f, 1.0) : 1.0; f = 1.0; u = 1.0; }
         if (parte == 2.0) { u = f < 1.0 ? clamp((u - f) / (1.0 - f), 0.0, 1.0) : 0.0; e = 0.0; f = 0.0; }
         float t = u - e;
         if (u <= 0.0 && parte < 3.0) { return half4(d); }
         if (totale > 0.0) { r = mix(k, r, velo * (coperto > 0.0 ? mostrato(float4(pixel.eval(p))) : visibile(float4(pixel.eval(p)), d, false))); }
         float4 dietro = d;
         float w = sovrastampa > 0.0 && t > 0.0 ? clamp((f - e) / t, 0.0, 1.0) : 0.0;
         if (parte >= 3.0) { w = sovrastampa > 0.0 && parte > 3.5 ? 1.0 : 0.0; e = 0.0; u = 1.0; t = 1.0; }
         dietro = mix(d, r, w);
         //Con la sovrastampa per la traccia "sotto" comprende il livello: anche per la maschera che la nasconde e per le soglie
         float maschera = float(velina.eval(p).a), sfondo = coperto > 0.0 ? dietroVisibile(d, coperto > 1.0) : 1.0, tutto = maschera * sfondo;
         float forza = sovrastampa > 0.0 ? sovrastampa * maschera * (coperto > 0.0 ? mix(sfondo, dietroVisibile(r, coperto > 1.0), w) : 1.0) : 1.0;
         float4 colpo = float4(tinta, 1.0) * forza;
         if (tracciaPuntini > 0.0) { colpo = pieno > casi(p).y ? float4(tinta, 1.0) * forza / max(pieno, 0.00001) : float4(0.0); }
         float4 x = (r * e + mescola(colpo, dietro) * t) / u;
         float visto = intero > 0.0 ? 1.0 : tutto;
         //In Dissolvi la forma e la maschera scelgono i puntini, le soglie li velano
         float quanto = puntini > 0.0 ? (u * (intero > 0.0 ? 1.0 : maschera) > minimo(casi(p)) ? (intero > 0.0 ? 1.0 : sfondo) : 0.0) : u * opacita * visto;
         return half4(finale(d, mix(d, x, quanto)));
      }
      """;

   //Lo stesso con un'ombra esterna: fuori dalla forma si vede "ombrato", e l'opacità vale anche per lei. "base" è quello con cui si mescola il livello
   private const string ConTracciaEOmbra = """
      uniform shader ombrato;
      uniform shader base;
      half4 main(float2 p) {
         float4 d = float4(sotto.eval(p)), r = float4(sopra.eval(p)), k = float4(fondo.eval(p)), o = float4(ombrato.eval(p));
         float f = float(forma.eval(p).a), u = float(unione.eval(p).a), e = min(float(resto.eval(p).a), u);
         if (parte == 1.0) { e = f > 0.0 ? min(e / f, 1.0) : 1.0; f = 1.0; u = 1.0; }
         if (parte == 2.0) { u = f < 1.0 ? clamp((u - f) / (1.0 - f), 0.0, 1.0) : 0.0; e = 0.0; f = 0.0; }
         float t = u - e;
         if (totale > 0.0) { r = mix(k, r, velo * (coperto > 0.0 ? mostrato(float4(pixel.eval(p))) : visibile(float4(pixel.eval(p)), d, false))); }
         float w = sovrastampa > 0.0 && t > 0.0 ? clamp((f - e) / t, 0.0, 1.0) : 0.0;
         if (parte >= 3.0) { w = sovrastampa > 0.0 && parte > 3.5 ? 1.0 : 0.0; e = 0.0; u = 1.0; t = 1.0; }
         //Con la sovrastampa la traccia si mescola con quello che copre davvero, ombra compresa
         float4 dietro = sovrastampa > 0.0 ? mix(o, r, w) : float4(base.eval(p));
         float maschera = float(velina.eval(p).a), sfondo = coperto > 0.0 ? dietroVisibile(d, coperto > 1.0) : 1.0, tutto = maschera * sfondo;
         float forza = sovrastampa > 0.0 ? sovrastampa * maschera * (coperto > 0.0 ? mix(dietroVisibile(o, coperto > 1.0), dietroVisibile(r, coperto > 1.0), w) : 1.0) : 1.0;
         float4 colpo = float4(tinta, 1.0) * forza;
         if (tracciaPuntini > 0.0) { colpo = pieno > casi(p).y ? float4(tinta, 1.0) * forza / max(pieno, 0.00001) : float4(0.0); }
         float quanto = intero > 0.0 ? 1.0 : tutto, copre = u;
         if (puntini > 0.0) {
            //La forma sceglie fra il livello e quello che ha intorno: velarlo anche conterebbe due volte i suoi bordi
            float serve = minimo(casi(p)), scelta = intero > 0.0 ? 1.0 : maschera;
            copre = u * scelta > serve ? 1.0 : 0.0;
            quanto = scelta > serve ? (intero > 0.0 ? 1.0 : sfondo) : 0.0;
         } else {
            quanto *= opacita;
         }
         float4 x = u > 0.0 ? mix(o, (r * e + mescola(colpo, dietro) * t) / u, copre) : o;
         return half4(finale(d, mix(d, x, quanto)));
      }
      """;

   //Lo stesso passo quando la traccia non c'è, con o senza un'ombra esterna: il risultato è lo stesso (anche "r * u / u" serve: arrotonda come là), e per ogni punto c'è molto meno da calcolare
   private const string SenzaTraccia = """
      half4 main(float2 p) {
         float4 d = float4(sotto.eval(p)), r = float4(sopra.eval(p));
         float u = parte == 1.0 ? 1.0 : parte == 2.0 ? 0.0 : float(forma.eval(p).a);
         if (totale > 0.0) { r = mix(float4(fondo.eval(p)), r, velo * (coperto > 0.0 ? mostrato(float4(pixel.eval(p))) : visibile(float4(pixel.eval(p)), d, false))); }
         float maschera = 1.0, sfondo = 1.0, copre = 1.0, serve = puntini > 0.0 ? minimo(casi(p)) : 0.0;
         if (intero <= 0.0) { maschera = float(velina.eval(p).a); sfondo = coperto > 0.0 ? dietroVisibile(d, coperto > 1.0) : 1.0; }
         float visto = maschera * sfondo;
         UNISCI
         float quanto = puntini > 0.0 ? (copre * maschera > serve ? sfondo : 0.0) : copre * opacita * visto;
         return half4(finale(d, mix(d, r, quanto)));
      }
      """;

   /// <summary>I pixel e la forma di un livello, di un gruppo o di un insieme con i ritagliati, e le ultime tracce, dalla più bassa: cambiando solo il colore o l'opacità non si rifà niente</summary>
   private sealed class Contenuto(IReadOnlyList<Livello> livelli)
   {
      public IReadOnlyList<Livello> Livelli { get; } = livelli;

      public SKBitmap? Pixel { get; set; }

      public Copertura? Forma { get; set; }

      /// <summary>La forma quando non la danno i pixel: tutto il quadro, o tutta la maschera</summary>
      public Copertura? Piena { get; set; }

      public Dictionary<int, (Copertura Forma, double Dimensione, byte Intorno, PosizioneTraccia Posizione, FormaTraccia Traccia)> Tracce { get; } = [];

      /// <summary>Quanto si è avanti lungo la traccia, per una sfumatura che ne segue la larghezza</summary>
      public Dictionary<int, (Copertura Forma, double Dimensione, byte Intorno, PosizioneTraccia Posizione, Copertura Valori)> Esplosioni { get; } = [];

      /// <summary>Le ultime ombre e gli ultimi bagliori, una per copia</summary>
      public Dictionary<(TipoEffetto Tipo, int Copia), Sfumatura> Sfumature { get; } = [];

      public MemoriaRilievo Rilievo { get; } = new();
   }

   /// <summary>La pila pronta da comporre, le forme delle tracce e delle ombre che si uniscono dopo e le bitmap da liberare alla fine</summary>
   private sealed class Pronti(IReadOnlyList<Livello> livelli) : IDisposable
   {
      public IReadOnlyList<Livello> Livelli { get; set; } = livelli;

      public Dictionary<Livello, Sagome> Sagome { get; } = new(ReferenceEqualityComparer.Instance);

      public List<SKBitmap> Provvisorie { get; } = [];

      public void Dispose() => Provvisorie.ForEach(b => b.Dispose());
   }

   /// <summary>
   /// La stessa pila pronta da comporre: chi si mescola in Normale è già un livello solo con la sua traccia e i suoi effetti interni, per gli altri c'è la forma.
   /// Con <paramref name="inPiccolo"/> si lavora già nella <paramref name="grandezza"/> della miniatura
   /// </summary>
   private static Pronti Prepara(IReadOnlyList<Livello> livelli, SKSizeI grandezza, bool inPiccolo)
   {
      livelli = ConFormaIntera(ConLuci(livelli));
      Pronti pronti = new(livelli);
      if (!livelli.Any(l => l is { Visibile: true, Opacita: > 0 } && ConSagome(l)))
      {
         return pronti;
      }

      //Dall'alto: un gruppo che diventa un livello solo, o che non si vede, comprende il suo contenuto. Un fondo comprende i suoi ritagliati, e vince su di loro
      Dictionary<int, (int Posto, int Fine)> uniti = [];
      HashSet<int> prima = [];
      bool[] compreso = new bool[livelli.Count];
      for (int i = livelli.Count - 1; i >= 0; i--)
      {
         Livello livello = livelli[i];
         int inizio = GruppiLivelli.Inizio(livelli, i), fine = i + 1;
         if (compreso[i])
         {
            continue;
         }

         if (livello is not { Visibile: true, Opacita: > 0 })
         {
            Array.Fill(compreso, true, inizio, fine - inizio);
            continue;
         }

         if (!ConSagome(livello))
         {
            continue;
         }

         //Un ritagliato non fa da fondo a quelli sopra di lui
         while (!livello.Ritaglio && fine < livelli.Count && livelli[fine].Ritaglio && livelli[fine].Profondita == livello.Profondita)
         {
            fine++;
         }

         if (OmbraPrima(livelli, inizio, i, fine))
         {
            _ = prima.Add(i);
         }
         else if (InUno(livelli, inizio, i, fine))
         {
            Array.Fill(compreso, true, inizio, fine - inizio);
            uniti[inizio] = (i, fine);
         }
      }

      List<Livello> pila = [];
      for (int i = 0; i < livelli.Count; i++)
      {
         if (uniti.TryGetValue(i, out (int Posto, int Fine) insieme))
         {
            Livello unito = Unito(livelli, i, insieme.Posto, insieme.Fine, grandezza, inPiccolo, out List<SagomaOmbra> esterne);
            pronti.Provvisorie.Add(unito.Pixel);
            if (esterne.Count > 0)
            {
               pronti.Sagome[unito] = new(null, esterne);
            }

            pila.Add(unito);
            i = insieme.Fine - 1;
            continue;
         }

         pila.Add(livelli[i]);
         if (!compreso[i] && livelli[i] is { Visibile: true, Opacita: > 0 } && ConSagome(livelli[i]))
         {
            pronti.Sagome[livelli[i]] = Forme(livelli, GruppiLivelli.Inizio(livelli, i), i, prima.Contains(i), grandezza, inPiccolo);
         }
      }

      pronti.Livelli = pila;
      return pronti;
   }

   //Un riempimento copre tutta la sua maschera anche dove il contenuto è trasparente: gli effetti seguono quel bordo, e la trasparenza vela solo il contenuto.
   //E continua oltre il quadro: anche con un contenuto pieno, un effetto non disegna una cornice lungo i bordi
   private static IReadOnlyList<Livello> ConFormaIntera(IReadOnlyList<Livello> livelli) =>
      livelli.Any(PerdeForma) ? [.. livelli.Select(l => PerdeForma(l) ? l with { Avanzata = l.Avanzata with { TrasparenzaForma = false } } : l)] : livelli;

   private static bool PerdeForma(Livello livello) => livello is { Contenuto: not null, Avanzata.TrasparenzaForma: true }
      && (livello.Contenuto.ConTrasparenza || (livello.Effetti.SiVedono && livello.Effetti.DaDisegnare.Any(e => e is not (SovrapposizioneColore or SovrapposizioneSfumatura or SovrapposizionePattern))));

   /// <summary>Lo stesso livello con i suoi pixel al posto del contenuto. Se la trasparenza conta per gli effetti o per come si mescola, resta com'era: così l'immagine non cambia</summary>
   internal static Livello Rasterizzato(Livello livello) => livello with
   {
      Contenuto = null,
      Avanzata = PerdeForma(livello) && (livello.Effetti.Elenco.Count > 0 || livello.Metodo == MetodoFusione.Dissolvi || livello.Avanzata.Foratura != Foratura.Nessuna || !livello.Avanzata.RitagliatiInsieme || _conRiempimento.Contains(livello.Metodo))
         ? livello.Avanzata with { TrasparenzaForma = false } : livello.Avanzata
   };

   //Tutto si mescola in Normale: quello che si vede è una media pesata, e si può fare prima di sapere che cosa c'è sotto
   private static bool InUno(IReadOnlyList<Livello> livelli, int inizio, int posto, int fine)
   {
      Livello livello = livelli[posto];
      List<Livello> ritagliati = [.. livelli.Skip(posto + 1).Take(fine - posto - 1).Where(l => Presente(l, conRitagliati: false))];
      //L'ombra di un ritagliato si vede solo dentro il suo fondo: non si può disegnare prima di lui
      return !Regola(livello) && InNormale(livello) && !(livello.Ritaglio && Esterni(livello).Count > 0) && (livello.Avanzata.RitagliatiInsieme || ritagliati.Count == 0) && ritagliati.TrueForAll(l => l.Avanzata.Foratura == Foratura.Nessuna)
         && (livello.Metodo != MetodoFusione.Attraversa || livelli.Skip(inizio).Take(posto - inizio).Concat(ritagliati).Where(l => l.Visibile).All(SiUnisce));
   }

   private static bool SiUnisce(Livello l) => !Regola(l) && l.Avanzata.RitagliatiInsieme && (l.Metodo == MetodoFusione.Normale || l is { Gruppo: true, Metodo: MetodoFusione.Attraversa })
         && (Semplice(l) || (ConSagome(l) && Esterni(l).Count == 0 && l.Avanzata.Canali == CanaliFusione.Tutti && InNormale(l)));

   private static bool InNormale(Livello livello)
   {
      FusioneAvanzata avanzata = livello.Avanzata;
      List<SovrapposizioneColore> tinte = [.. livello.Effetti.DaDisegnare.OfType<SovrapposizioneColore>()];
      List<Traccia> tracce = Tracce(livello);
      List<OmbraInterna> interne = [.. livello.Effetti.DaDisegnare.OfType<OmbraInterna>()];
      //Chi sta sotto la traccia si vede solo con il livello
      bool copre = tracce.TrueForAll(t => t.Piena) || tracce.Exists(t => t.Sovrastampa);
      List<EffettoLivello> luci = [.. livello.Effetti.DaDisegnare.Where(e => e is BaglioreInterno or Finitura)];
      List<EffettoLivello> distese = [.. livello.Effetti.DaDisegnare.Where(e => e is SovrapposizioneSfumatura or SovrapposizionePattern)];
      List<EffettoSfumato> esterni = Esterni(livello);
      List<ParteSmusso> rilievo = Parti(livello, fuori: false, conForma: false);
      return (tracce.Count > 0 || interne.Count > 0 || rilievo.Count > 0 || luci.Count > 0 || distese.Count > 0) && tracce.TrueForAll(t => t.Metodo == MetodoFusione.Normale && !(t.Sovrastampa && MascheraSopra(livello))) && livello.Metodo is MetodoFusione.Normale or MetodoFusione.Attraversa
         && avanzata is { Foratura: Foratura.Nessuna, TrasparenzaForma: true } && !avanzata.ConSoglie
         && (avanzata.EffettiInsieme || livello.Riempimento >= 1 ? tinte.TrueForAll(t => t.Metodo != MetodoFusione.Dissolvi) : tinte is [] or [{ Metodo: MetodoFusione.Normale }])
         && (interne.Count == 0 || (livello.Riempimento >= 1 && interne.TrueForAll(o => o.Metodo != MetodoFusione.Dissolvi)))
         && (luci.Count == 0 || ((avanzata.EffettiInsieme || livello.Riempimento >= 1) && luci.TrueForAll(l => l.Metodo != MetodoFusione.Dissolvi)))
         && (distese.Count == 0 || ((avanzata.EffettiInsieme || livello.Riempimento >= 1) && distese.TrueForAll(d => d.Metodo != MetodoFusione.Dissolvi)))
         //Il rilievo copre anche la traccia: si può unire a loro solo se sotto non si vede altro
         && (rilievo.Count == 0 || (livello.Riempimento >= 1 && rilievo.TrueForAll(p => p.Metodo != MetodoFusione.Dissolvi) && copre))
         && (tracce.Count < 2 || Parti(livello, fuori: true, conForma: false).Count + rilievo.Count == 0)
         && (!RilievoSopra(livello, fuori: true) || EffettoDi<SmussoRilievo>(livello) is { Fuori: false })
         //Gli effetti esterni si disegnano prima: chi li fora deve coprirli del tutto; chi non fora la sua ombra, se si vede attraverso e ha una traccia, la mostra doppia
         && (esterni.Count == 0 || (OmbraLibera(livello) && esterni.TrueForAll(e => e.Forato ? livello.Riempimento >= 1 && copre : livello.Riempimento >= 1 || tracce.Count == 0)));
   }

   //La maschera nasconde anche gli effetti: la forma è quella del livello intero, e la maschera vale alla fine per tutto
   private static bool MascheraSopra(Livello livello) => livello.Avanzata.MascheraNascondeEffetti && MascheraLivelli.Attiva(livello) is not null;

   //Il livello da "inizio" a "fine", con il contenuto se è un gruppo e con i ritagliati che seguono, senza metodo, opacità ed effetti suoi
   private static Contenuto ContenutoDi(IReadOnlyList<Livello> livelli, int inizio, int posto, int fine, bool conPixel, SKSizeI grandezza, bool inPiccolo)
   {
      Livello livello = livelli[posto];
      //Quello che non cambia i pixel non conta: così muovendo i cursori si riconosce il contenuto di prima
      Livello solo = livello with
      {
         Id = 0, Nome = string.Empty, Metodo = MetodoFusione.Normale, Opacita = 1, Riempimento = 1, Visibile = true, Ritaglio = false, Profondita = 0, Aperto = false, EffettiAperti = false,
         Colore = default, Blocchi = default, Collegamento = 0, CollegamentoDisattivato = false, Avanzata = FusioneAvanzata.Predefinita, Effetti = EffettiLivello.Nessuno, Contenuto = null,
         Maschera = MascheraSopra(livello) ? null : livello.Maschera
      };
      List<Livello> pila = [.. livelli.Skip(inizio).Take(posto - inizio).Select(l => l with { Profondita = l.Profondita - livello.Profondita }), solo,
         .. livelli.Skip(posto + 1).Take(fine - posto - 1).Select(l => l with { Profondita = 0 })];
      //Le soglie dei gruppi che ha dentro possono guardare anche quello che c'è sotto: allora la forma dipende da tutta la pila
      List<Livello>? mista = livello.Metodo == MetodoFusione.Attraversa && ConSoglieMescolate(livelli, inizio, posto) ? Mista(livelli, posto) : null;
      List<Livello> chiave = mista is null ? pila : [.. mista, .. pila];
      Contenuto contenuto = inPiccolo ? new Contenuto(chiave) : Ricordato(chiave);
      lock (contenuto)
      {
         if (contenuto.Pixel is null && (conPixel || contenuto.Forma is null))
         {
            contenuto.Pixel = Pixel();
         }

         contenuto.Forma ??= Copertura.Di(contenuto.Pixel!);
      }

      return contenuto;

      SKBitmap Pixel()
      {
         if (pila is [{ Gruppo: false }] && MascheraLivelli.Attiva(solo) is null && !inPiccolo)
         {
            return solo.Pixel;
         }

         SKBitmap pixel = StatoDocumento.NuovaBitmap(grandezza.Width, grandezza.Height);
         if (mista is not null)
         {
            ComponiDaSolo(mista, inizio, pila, pixel, inPiccolo);
         }
         else if (inPiccolo)
         {
            Riduci(pila, pixel);
         }
         else
         {
            Componi(pila, pixel);
         }

         return pixel;
      }
   }

   //Fra i livelli indicati c'è un gruppo che attraversa con soglie "Questo livello": guardano i suoi colori già mescolati con quello che c'è sotto
   private static bool ConSoglieMescolate(IReadOnlyList<Livello> livelli, int da, int a) =>
      livelli.Skip(da).Take(a - da).Any(l => l is { Visibile: true, Gruppo: true, Metodo: MetodoFusione.Attraversa } && l.Avanzata.ConSoglieLivello);

   //La stessa pila per mescolare il contenuto del gruppo al posto indicato: lui e i gruppi in cui sta perdono gli effetti, ma si preparano ancora a parte, e di quello che viene dopo non si vede altro
   private static List<Livello> Mista(IReadOnlyList<Livello> livelli, int posto)
   {
      List<Livello> mista = [.. livelli];
      int profondita = livelli[posto].Profondita;
      mista[posto] = SenzaEffetti(livelli[posto]);
      for (int i = posto + 1; i < mista.Count; i++)
      {
         bool contiene = mista[i] is { Gruppo: true } gruppo && gruppo.Profondita < profondita;
         mista[i] = contiene ? SenzaEffetti(mista[i]) : mista[i] with { Visibile = false };
         profondita = Math.Min(profondita, mista[i].Profondita);
      }

      return mista;

      static Livello SenzaEffetti(Livello gruppo) => gruppo with
      {
         Effetti = EffettiLivello.Nessuno, Opacita = 1, Riempimento = gruppo.Metodo == MetodoFusione.Attraversa && gruppo.Effetti.SiVedono ? Math.Min(gruppo.Riempimento, 0.5) : gruppo.Riempimento
      };
   }

   //"pila" è un pezzo di "mista", da "inizio": si compone da sola, ma con le soglie calcolate sui colori mescolati
   private static void ComponiDaSolo(List<Livello> mista, int inizio, List<Livello> pila, SKBitmap risultato, bool inPiccolo)
   {
      using Pronti insieme = Prepara(mista, risultato.Info.Size, inPiccolo), sola = Prepara(pila, risultato.Info.Size, inPiccolo);
      for (int i = 0; i < pila.Count; i++)
      {
         if (sola.Sagome.ContainsKey(pila[i]) && insieme.Sagome.TryGetValue(mista[inizio + i], out Sagome? sagome))
         {
            sola.Sagome[pila[i]] = sagome;
         }
      }

      int altezza = risultato.Height, righe = inPiccolo ? altezza : RigheStriscia, passo = risultato.RowBytes;
      IntPtr pixel = risultato.GetPixels();
      SKRect? destinazione = inPiccolo ? SKRect.Create(risultato.Width, altezza) : null;
      _ = Parallel.For(0, (altezza + righe - 1) / righe, n =>
      {
         int alto = n * righe;
         SKImageInfo info = new(risultato.Width, Math.Min(righe, altezza - alto), risultato.ColorType, risultato.AlphaType);
         using Mescolati mescolati = [];
         using SKSurface prova = SKSurface.Create(info), striscia = SKSurface.Create(info, pixel + ((nint)alto * passo), passo);
         Disegna(prova, insieme);
         for (int i = 0; i < pila.Count; i++)
         {
            if (mescolati.Remove(mista[inizio + i], out SKImage? colori))
            {
               mescolati[pila[i]] = colori;
            }
         }

         Disegna(striscia, sola);

         void Disegna(SKSurface superficie, Pronti pronti)
         {
            superficie.Canvas.Clear(SKColors.Transparent);
            superficie.Canvas.Translate(0, -alto);
            DisegnaTutto(new Foglio(superficie, conSuperfici: true, pronti.Sagome, mescolati), pronti.Livelli, destinazione);
         }
      });
   }

   //Le memorie seguono la vita della prima bitmap della pila: la stessa bitmap può stare in più livelli, e il primo livello di un gruppo può avere una traccia sua
   private static Contenuto Ricordato(List<Livello> pila)
   {
      List<Contenuto> memorie = _contenuti.GetOrCreateValue((pila.Find(l => !l.Gruppo) ?? pila[0]).Pixel);
      lock (memorie)
      {
         int posto = memorie.FindIndex(c => c.Livelli.SequenceEqual(pila));
         Contenuto contenuto = posto < 0 ? new Contenuto(pila) : memorie[posto];
         if (posto >= 0)
         {
            memorie.RemoveAt(posto);
         }

         memorie.Insert(0, contenuto);
         if (memorie.Count > MemoriePerBitmap)
         {
            memorie.RemoveAt(MemoriePerBitmap);
         }

         return contenuto;
      }
   }

   private static double Scala(IReadOnlyList<Livello> livelli, SKSizeI grandezza, bool inPiccolo) =>
      inPiccolo && livelli.FirstOrDefault(l => !l.Gruppo)?.Pixel is SKBitmap intero ? (double)Math.Max(grandezza.Width, grandezza.Height) / Math.Max(intero.Width, intero.Height) : 1;

   private static FormaTraccia Bordo(Contenuto contenuto, Copertura forma, Traccia traccia, double scala, byte intorno = 0, int copia = 0)
   {
      double dimensione = traccia.Dimensione * scala;
      lock (contenuto)
      {
         if (!contenuto.Tracce.TryGetValue(copia, out var ultima) || ultima.Forma != forma || ultima.Dimensione != dimensione || ultima.Intorno != intorno || ultima.Posizione != traccia.Posizione)
         {
            contenuto.Tracce[copia] = ultima = (forma, dimensione, intorno, traccia.Posizione, FormaTraccia.Crea(forma, dimensione, traccia.Posizione, intorno));
         }

         return ultima.Traccia;
      }
   }

   private static Sagome Forme(IReadOnlyList<Livello> livelli, int inizio, int posto, bool ombraPrima, SKSizeI grandezza, bool inPiccolo)
   {
      Contenuto contenuto = ContenutoDi(livelli, inizio, posto, posto + 1, conPixel: false, grandezza, inPiccolo);
      Copertura forma = contenuto.Forma!;
      byte intorno = 0;
      if (!livelli[posto].Avanzata.TrasparenzaForma)
      {
         //La forma è tutto il quadro, o tutta la maschera, e continua anche fuori
         MascheraLivello? maschera = MascheraSopra(livelli[posto]) ? null : MascheraLivelli.Attiva(livelli[posto]);
         intorno = maschera is null ? (byte)255 : maschera.Densi?[maschera.Fuori] ?? maschera.Fuori;
         lock (contenuto)
         {
            forma = contenuto.Piena ??= Piena(forma.Larghezza, forma.Altezza, maschera, inPiccolo);
         }
      }

      double scala = Scala(livelli, grandezza, inPiccolo);
      Livello livello = livelli[posto];
      List<SagomaOmbra> esterne = SagomeDi(contenuto, forma, Esterni(livello), scala, intorno);
      //Senza traccia il livello tiene la sua forma; con più di una, ognuna ha la sua
      List<Tratto> tratti = ombraPrima ? [] : Tratti(contenuto, forma, livello, grandezza, scala, intorno);
      Tratto? tratto = tratti.Count == 1 ? tratti[0] : null;
      return ombraPrima ? new(null, esterne) : new(tratto?.Forma ?? new FormaTraccia(forma, forma, forma),
         esterne, SagomeDi(contenuto, forma, livello.Effetti.DaDisegnare.OfType<OmbraInterna>(), scala, intorno), Sagoma(contenuto, forma, EffettoDi<BaglioreInterno>(livello), scala, intorno), Sagoma(contenuto, forma, EffettoDi<Finitura>(livello), scala, intorno),
         Distese(livello, grandezza, scala), tratto?.Colori,
         Rilievo(fuori: false), RilievoSopra(livello, fuori: true) ? Rilievo(fuori: true) : null, tratti.Count > 1 ? tratti : null);

      List<SagomaOmbra> Rilievo(bool fuori) => [.. Parti(livello, fuori, conForma: false).Select(p => SagomaRilievo(contenuto, forma, p, scala, intorno))];
   }

   private static Copertura Piena(int larghezza, int altezza, MascheraLivello? maschera, bool inPiccolo)
   {
      Copertura piena = new(larghezza, altezza);
      piena.Valori.AsSpan().Fill(255);
      if (maschera is not null)
      {
         using SKSurface superficie = SKSurface.Create(new SKImageInfo(larghezza, altezza, SKColorType.Alpha8, SKAlphaType.Premul), piena.Indirizzo, larghezza);
         using SKShader grigi = Grigi(maschera, inPiccolo ? SKRect.Create(larghezza, altezza) : null, SKMatrix.Identity);
         using SKPaint pennello = new() { Shader = grigi, BlendMode = SKBlendMode.Src };
         superficie.Canvas.DrawPaint(pennello);
      }

      return piena;
   }

   //Il livello con la sua traccia come un livello solo: ogni punto è la somma dei colori, ognuno con il suo peso
   private static Livello Unito(IReadOnlyList<Livello> livelli, int inizio, int posto, int fine, SKSizeI grandezza, bool inPiccolo, out List<SagomaOmbra> esterne)
   {
      Livello livello = livelli[posto];
      Contenuto contenuto = ContenutoDi(livelli, inizio, posto, fine, conPixel: true, grandezza, inPiccolo);
      double scala = Scala(livelli, grandezza, inPiccolo);
      List<Tratto> insieme = Tratti(contenuto, contenuto.Forma!, livello, grandezza, scala, 0);
      Tratto? tratto = insieme.Count == 1 ? insieme[0] : null;
      Traccia? traccia = tratto?.Traccia;
      FormaTraccia forma = tratto?.Forma ?? new(contenuto.Forma!, contenuto.Forma!, contenuto.Forma!);
      List<SagomaOmbra> ombre = SagomeDi(contenuto, contenuto.Forma!, livello.Effetti.DaDisegnare.OfType<OmbraInterna>(), scala, 0);
      SagomaOmbra? bagliore = Sagoma(contenuto, contenuto.Forma!, EffettoDi<BaglioreInterno>(livello), scala, 0),
         finitura = Sagoma(contenuto, contenuto.Forma!, EffettoDi<Finitura>(livello), scala, 0);
      //Una traccia esterna sta accanto ai pixel del livello, e il rilievo si unisce a loro prima; quella centrata cambia la trasparenza, e il rilievo si limita alla forma del livello
      bool rilievoPrima = traccia is null or { Posizione: PosizioneTraccia.Esterna };
      List<SagomaOmbra> rilievo = [.. Parti(livello, fuori: false, conForma: traccia is { Posizione: PosizioneTraccia.Centrata }).Select(p => SagomaRilievo(contenuto, contenuto.Forma!, p, scala, 0))];
      List<SagomaOmbra> interne = [.. new[] { finitura, bagliore }.OfType<SagomaOmbra>(), .. ombre, .. rilievoPrima ? rilievo : []];
      esterne = SagomeDi(contenuto, contenuto.Forma!, Esterni(livello), scala, 0);
      SKBitmap pixel = contenuto.Pixel!, risultato = StatoDocumento.NuovaBitmap(pixel.Width, pixel.Height);
      SovrapposizioneColore? velo = null;
      SKBitmap? tinti = null;
      List<Distesa> distese = Distese(livello, grandezza, scala);
      IStesa? tratti = tratto?.Colori;
      if (livello.Riempimento < 1 && !livello.Avanzata.EffettiInsieme)
      {
         velo = livello.Effetti.DaDisegnare.OfType<SovrapposizioneColore>().FirstOrDefault();
      }
      else
      {
         //Le tinte sopra una sfumatura o un pattern si disegnano dopo di loro
         using SKColorFilter? filtro = distese.Count == 0 ? Tinta(livello) : null;
         if (filtro is not null || distese.Count > 0 || interne.Count > 0)
         {
            tinti = StatoDocumento.NuovaBitmap(pixel.Width, pixel.Height);
            Tingi(pixel, tinti, filtro, livello, distese, interne);
            pixel = tinti;
         }
      }

      //Il livello è velato dal riempimento, e sopra ha la sua tinta; la traccia con la sovrastampa segue anche l'opacità del livello
      float quantoVelo = (float)(velo?.Opacita ?? 0), pieno = (float)livello.Riempimento * (1 - quantoVelo);
      float forza = (float)((traccia?.Opacita ?? 0) * (traccia is { Sovrastampa: true } ? livello.Opacita : 1)), resta = traccia is { Sovrastampa: true } ? 1 - forza : 0;
      SKColor sopra = velo?.Colore ?? SKColors.Black, colore = traccia?.Colore ?? SKColors.Black;
      if (insieme.Count > 1)
      {
         ConPiuTracce(pixel, risultato, contenuto.Forma!, insieme, pieno, sopra, quantoVelo, livello.Opacita);
      }
      //Un rilievo che sta solo sulla traccia: si illumina la traccia come se coprisse tutto il livello, e poi se ne prende quanta ce n'è in ogni punto
      else if (rilievo.Exists(r => r.Effetto is ParteSmusso { SuTraccia: true }))
      {
         using SKBitmap accesa = StatoDocumento.NuovaBitmap(pixel.Width, pixel.Height);
         Copertura niente = new(pixel.Width, pixel.Height);
         niente.Valori.AsSpan().Clear();
         Dipingi(accesa, niente);
         DisegnaRilievo(accesa, rilievo);
         Dipingi(risultato, forma.Unione);
         Accosta(risultato, accesa, forma);
         rilievo = [];
      }
      else
      {
         Dipingi(risultato, forma.Resto);
      }

      void Dipingi(SKBitmap dove, Copertura resto) => Parallel.For(0, pixel.Height, () => tratti is null ? [] : new uint[pixel.Width], (y, _, riga) =>
      {
         ReadOnlySpan<byte> da = pixel.GetPixelSpan().Slice(y * pixel.RowBytes, pixel.Width * 4), f = forma.Forma.Riga(y), u = forma.Unione.Riga(y), e = resto.Riga(y);
         Span<byte> a = dove.GetPixelSpan().Slice(y * dove.RowBytes, pixel.Width * 4);
         bool uguale = pieno >= 1 && quantoVelo <= 0, preparata = false;
         for (int x = 0, i = 0; x < f.Length; x++, i += 4)
         {
            int bordo = u[x] - Math.Min(e[x], u[x]);
            if (bordo == 0 && uguale)
            {
               da.Slice(i, 4).CopyTo(a[i..]);
               continue;
            }

            if (tratti is not null)
            {
               if (!preparata)
               {
                  tratti.Riga(0, y, riga);
                  preparata = true;
               }

               uint c = riga[x];
               float quanto = (c >> 24) / 255f, sotto = traccia!.Sovrastampa ? 1 - (forza * quanto) : 0;
               float suo = f[x] == 0 ? 0 : (Math.Min(e[x], f[x]) + ((f[x] - Math.Min(e[x], f[x])) * sotto)) / f[x];
               float pesa = pieno * suo, veloQui = quantoVelo * suo * f[x] / 255f, colpo = forza * bordo / 255f;
               a[i] = Byte((da[i] * pesa) + (sopra.Blue * veloQui) + ((c & 255) * colpo));
               a[i + 1] = Byte((da[i + 1] * pesa) + (sopra.Green * veloQui) + (((c >> 8) & 255) * colpo));
               a[i + 2] = Byte((da[i + 2] * pesa) + (sopra.Red * veloQui) + (((c >> 16) & 255) * colpo));
               a[i + 3] = Byte((da[i + 3] * pesa) + (255 * (veloQui + (quanto * colpo))));
               continue;
            }

            float parte = f[x] == 0 ? 0 : (Math.Min(e[x], f[x]) + ((f[x] - Math.Min(e[x], f[x])) * resta)) / f[x];
            float peso = pieno * parte, tinta = quantoVelo * parte * f[x] / 255f, tratto = forza * bordo / 255f;
            a[i] = Byte((da[i] * peso) + (sopra.Blue * tinta) + (colore.Blue * tratto));
            a[i + 1] = Byte((da[i + 1] * peso) + (sopra.Green * tinta) + (colore.Green * tratto));
            a[i + 2] = Byte((da[i + 2] * peso) + (sopra.Red * tinta) + (colore.Red * tratto));
            a[i + 3] = Byte((da[i + 3] * peso) + (255 * (tinta + tratto)));
         }

         return riga;
      }, _ => { });
      tinti?.Dispose();
      if (!rilievoPrima && rilievo.Count > 0)
      {
         DisegnaRilievo(risultato, rilievo);
      }

      return livello with
      {
         Pixel = risultato, Gruppo = false, Maschera = MascheraSopra(livello) ? livello.Maschera : null, Riempimento = 1, Metodo = MetodoFusione.Normale,
         Effetti = esterne.Count == 0 ? EffettiLivello.Nessuno : new EffettiLivello { Elenco = [.. esterne.Select(e => e.Effetto).Reverse()] },
         Avanzata = livello.Avanzata with { EffettiInsieme = false }
      };

      static byte Byte(float valore) => (byte)Math.Min(255, valore + 0.5f);
   }

   //La traccia con il suo rilievo al posto del livello, per la parte che le tocca in ogni punto
   private static void Accosta(SKBitmap livello, SKBitmap accesa, FormaTraccia forma) => Parallel.For(0, livello.Height, y =>
   {
      ReadOnlySpan<byte> da = accesa.GetPixelSpan().Slice(y * accesa.RowBytes, livello.Width * 4), u = forma.Unione.Riga(y), e = forma.Resto.Riga(y);
      Span<byte> a = livello.GetPixelSpan().Slice(y * livello.RowBytes, livello.Width * 4);
      for (int x = 0, i = 0; x < u.Length; x++, i += 4)
      {
         int bordo = u[x] - Math.Min(e[x], u[x]);
         if (bordo == 0)
         {
            continue;
         }

         float parte = bordo / (float)u[x];
         for (int c = i; c < i + 4; c++)
         {
            a[c] = (byte)(a[c] + ((da[c] - a[c]) * parte) + 0.5f);
         }
      }
   });

   private static void Tingi(SKBitmap pixel, SKBitmap risultato, SKColorFilter? filtro, Livello livello, List<Distesa> distese, List<SagomaOmbra> interne)
   {
      int passo = risultato.RowBytes;
      _ = Parallel.For(0, (pixel.Height + RigheStriscia - 1) / RigheStriscia, n =>
      {
         int alto = n * RigheStriscia;
         using SKSurface striscia = SKSurface.Create(new SKImageInfo(pixel.Width, Math.Min(RigheStriscia, pixel.Height - alto), risultato.ColorType, risultato.AlphaType), risultato.GetPixels() + ((nint)alto * passo), passo);
         using SKPixmap mappa = pixel.PeekPixels();
         using SKImage immagine = SKImage.FromPixels(mappa);
         using SKPaint pennello = new() { ColorFilter = filtro, BlendMode = SKBlendMode.Src };
         striscia.Canvas.DrawImage(immagine, 0, -alto, pennello);
         striscia.Canvas.Translate(0, -alto);
         Foglio foglio = new(striscia, false, [], []);
         if (distese.Count > 0)
         {
            foreach (EffettoLivello effetto in livello.Effetti.DaDisegnare)
            {
               DisegnaCopertura(foglio, effetto, distese, ritaglio: true);
            }
         }

         DisegnaOmbre(foglio, interne, ritaglio: true);
      });
   }

   /// <summary>
   /// L'ultimo passo di un livello con la traccia: <paramref name="sopra"/> è lui con gli altri effetti, mescolato con <paramref name="scoperto"/> (quello che c'è sotto,
   /// o quello che si scopre con la foratura) come se non avesse bordi
   /// </summary>
   //Ogni strato ha i suoi colori, già mescolati con quello che c'è sotto al gruppo, e quanto è coperto sul foglio
   private const string InizioVelatura = """
      uniform shader foglioSotto;
      uniform shader foglioSopra;
      uniform shader foglioFondo;
      uniform shader foglioOmbra;
      uniform shader coloriSotto;
      uniform shader coloriSopra;
      uniform shader coloriFondo;
      uniform shader coloriOmbra;
      uniform shader foglioBase;
      uniform float4 sulFoglio[4];
      float velata(float3 x, float a, float2 p) {
         float3 c = clamp(x - float4(foglioBase.eval(p)).rgb * (1.0 - a), 0.0, a);
         return a <= 0.0 ? 1.0 : mix(1.0, soglie(clamp(c / a, 0.0, 1.0), sulFoglio), a);
      }
      float velataSotto(float2 p) { return velata(float4(coloriSotto.eval(p)).rgb, float(foglioSotto.eval(p).a), p); }
      float velataOmbra(float2 p) { return velata(float4(coloriOmbra.eval(p)).rgb, float(foglioOmbra.eval(p).a), p); }
      float velataSopra(float2 p) {
         float3 x = float4(coloriSopra.eval(p)).rgb;
         float a = float(foglioSopra.eval(p).a);
         if (totale > 0.0) {
            float quanto = velo * mostrato(float4(pixel.eval(p)));
            x = mix(float4(coloriFondo.eval(p)).rgb, x, quanto);
            a = mix(float(foglioFondo.eval(p).a), a, quanto);
         }
         return velata(x, a, p);
      }

      """;

   private const string VelataSotto = "velataSotto(p)", VelataOmbra = "velataOmbra(p)", VelataSopra = "velataSopra(p)";

   /// <summary>
   /// Le soglie di sotto sulla traccia di un livello dentro un gruppo che attraversa e si prepara a parte. Il livello si disegna più volte, con gli stessi passaggi: sul foglio del gruppo da solo, per ricordare
   /// quanto è coperto ogni strato, con quello che c'è sotto al gruppo, che si toglie dai colori prima di guardarli, e se serve da solo, con le stesse soglie
   /// </summary>
   private sealed class VelaturaTraccia(Livello livello, SKImage sotto, bool ancheDaSolo) : IDisposable
   {
      private static readonly string[] _coperti = ["foglioSotto", "foglioSopra", "foglioFondo", "foglioOmbra"], _colori = ["coloriSotto", "coloriSopra", "coloriFondo", "coloriOmbra"];

      private readonly Queue<SKShader[]> _strati = new();
      private readonly SKShader _base = sotto.ToShader();

      public Livello Livello { get; } = livello;

      public PassoVelatura Passo { get; set; }

      /// <summary>Gli strati di questo passaggio: sul foglio si ricordano, poi si usano nello stesso ordine</summary>
      public SKShader[] Strati(SKImage disotto, SKImage disopra, SKImage? fondo, SKImage? ombra)
      {
         SKShader[] adesso = Passo == PassoVelatura.DaSolo ? [] : [disotto.ToShader(), disopra.ToShader(), Oppure(fondo), Oppure(ombra)];
         if (Passo == PassoVelatura.SulFoglio)
         {
            _strati.Enqueue(adesso);
            return adesso;
         }

         SKShader[] tutti = [.. _strati.Dequeue(), .. adesso];
         if (Passo == PassoVelatura.Mescolato && ancheDaSolo)
         {
            _strati.Enqueue(tutti);
         }

         return tutti;
      }

      public void Prepara(SKShader[] strati, SKRuntimeEffectUniforms valori, SKRuntimeEffectChildren figli)
      {
         for (int i = 0; i < _coperti.Length; i++)
         {
            figli[_coperti[i]] = strati[i];
            figli[_colori[i]] = strati[i + _coperti.Length];
         }

         figli["foglioBase"] = _base;
         valori["sulFoglio"] = Soglie(Livello.Avanzata, sotto: true);
      }

      /// <summary>Dopo averli usati: quelli che servono ancora restano</summary>
      public void Libera(SKShader[] strati)
      {
         if (Passo == PassoVelatura.DaSolo || !ancheDaSolo)
         {
            Array.ForEach(strati, s => s.Dispose());
         }
      }

      public void Dispose()
      {
         while (_strati.TryDequeue(out SKShader[]? strati))
         {
            Array.ForEach(strati, s => s.Dispose());
         }

         _base.Dispose();
      }

      private static SKShader Oppure(SKImage? immagine) => immagine?.ToShader() ?? SKShader.CreateColor(SKColors.Transparent);
   }

   private enum PassoVelatura
   {
      SulFoglio,
      Mescolato,
      DaSolo
   }

   private static void ApplicaTraccia(Foglio foglio, Livello livello, FormaTraccia bordo, SKImage sotto, SKImage sopra, SKImage? scoperto, SKRect? destinazione, bool ritaglio, SKImage? pixel, bool dissolvi, bool totale, int coperto, Ombrato? ombrato)
   {
      if (foglio.Sagome(livello) is { Tratti: not null } conCopie)
      {
         ApplicaTracce(foglio, livello, bordo, conCopie, sotto, sopra, scoperto, destinazione, ritaglio, pixel, dissolvi, totale, coperto, ombrato);
         return;
      }

      if (foglio.Sagome(livello) is Sagome sagome && ((sagome.Rilievo is { Count: > 0 } && RilievoSopra(livello, fuori: false)) || sagome.RilievoFuori is { Count: > 0 }))
      {
         ApplicaConRilievo(foglio, livello, bordo, sagome, sotto, sopra, scoperto, destinazione, ritaglio, pixel, dissolvi, totale, coperto, ombrato);
         return;
      }

      UnisciTraccia(foglio, livello, bordo, sotto, sopra, scoperto, destinazione, ritaglio, pixel, dissolvi, totale, coperto, ombrato);
   }

   /// <summary>Quale parte del risultato si prepara a parte, per metterci sopra il rilievo: opacità, canali e maschera del livello valgono dopo</summary>
   private enum ParteTraccia
   {
      Tutta,
      Dentro,
      Fuori,

      /// <summary>La traccia da sola, come se coprisse ogni punto di quello che c'è sotto</summary>
      SulFondo,

      /// <summary>La traccia da sola, come se coprisse ogni punto del livello: con la sovrastampa si mescola con lui</summary>
      SulLivello
   }

   private static void UnisciTraccia(Foglio foglio, Livello livello, FormaTraccia bordo, SKImage sotto, SKImage sopra, SKImage? scoperto, SKRect? destinazione, bool ritaglio, SKImage? pixel, bool dissolvi, bool totale, int coperto, Ombrato? ombrato, ParteTraccia? parte = null, (SKImage SulFondo, SKImage SulLivello)? accesa = null, bool aPuntini = false)
   {
      //Con le sole ombre la traccia non c'è: livello allargato e ristretto sono uguali. Con più tracce qui arrivano già unite
      Traccia traccia = EffettoDi<Traccia>(livello) ?? Traccia.Iniziale;
      bool puntini = traccia.Metodo == MetodoFusione.Dissolvi;
      MetodoFusione metodo = puntini ? MetodoFusione.Normale : traccia.Metodo;
      double forza = traccia.Opacita;
      IStesa? tratti = foglio.Sagome(livello)?.Tratto;
      bool conTraccia = !ReferenceEquals(bordo.Unione, bordo.Resto);
      //Una traccia "accesa" è già mescolata, con il suo rilievo: qui prende solo il suo posto
      if (!conTraccia || accesa is not null)
      {
         metodo = MetodoFusione.Normale;
         tratti = null;
      }

      VelaturaTraccia? velatura = foglio.Velatura(livello);
      SKShader[]? strati = velatura?.Strati(sotto, sopra, scoperto, ombrato?.Tutto);
      if (velatura is { Passo: PassoVelatura.SulFoglio })
      {
         velatura = null;
      }

      //Una traccia centrata sta in parte sul livello e in parte fuori: con la sovrastampa si mescola a parte con l'uno e con l'altro, come fanno più tracce.
      //In Normale è la stessa cosa solo senza le soglie di sotto: con loro la traccia ha una forza diversa da una parte e dall'altra
      bool divisa = conTraccia && accesa is null && (parte is null or ParteTraccia.Tutta) && traccia is { Sovrastampa: true, Posizione: PosizioneTraccia.Centrata } && (metodo != MetodoFusione.Normale || livello.Avanzata.ConSoglieSotto || velatura is not null);
      //Sul foglio di un gruppo che attraversa la traccia si mescola con il colore del foglio, e conta quanto copre
      ColoriDelGruppo? colori = conTraccia && accesa is null && ConMetodo(metodo) ? foglio.Colori(livello) : null;
      SKRuntimeEffect effetto = _tracce.GetOrAdd((conTraccia, metodo, (forza < 1 || tratti is { ConTrasparenza: true }) && _conRiempimento.Contains(metodo), ritaglio, ombrato is not null, tratti is not null, conTraccia && accesa is not null, divisa, divisa && (livello.Avanzata.ConSoglie || velatura is not null), divisa && puntini, velatura is not null, colori is not null),
         c => !c.ConTraccia ? CompilaAvanzato(InizioTraccia + (c.Velata ? InizioVelatura : string.Empty) + Mescola(c.Metodo, false, false) + (c.ConOmbra ? "uniform shader ombrato;\nuniform shader base;\n" : string.Empty) + SenzaTraccia.Replace("UNISCI", c.ConOmbra ? "float4 o = float4(ombrato.eval(p)); r = u > 0.0 ? mix(o, r * u / u, puntini > 0.0 ? (u * maschera > serve ? 1.0 : 0.0) : u) : o;" : "if (u <= 0.0) { return half4(d); } r = r * u / u; copre = u;"))
            : CompilaAvanzato(InizioTraccia + (c.Velata ? InizioVelatura : string.Empty) + (c.SulFoglio ? MescolaNelGruppo(c.Metodo) + Colpito : c.ConSfumatura && c.ConRiempimento ? MescolaTratti(c.Metodo, c.Ritaglio) : Mescola(c.Metodo, c.ConRiempimento, c.Ritaglio)) + Copri(Dividi(Colpisci(Accendi(Programma(Vela(c.ConOmbra ? ConTracciaEOmbra : ConTraccia, c.Velata && !c.Divisa), c.ConSfumatura, c.ConRiempimento || c.SulFoglio), c.Accesa), c.SulFoglio), c.Divisa, c.ConSoglie, c.APuntini, c.ConOmbra ? "o" : "d", c.Velata), c.SulFoglio)));
      SKMatrix matrice = foglio.Tela.TotalMatrix;
      using SKImage livelloIntero = bordo.Forma.Immagine(), allargato = bordo.Unione.Immagine(), ristretto = bordo.Resto.Immagine();
      using SKShader forma = Posto(livelloIntero), unione = Posto(allargato), resto = Posto(ristretto),
         velina = MascheraSopra(livello) ? Grigi(livello.Maschera!, destinazione, matrice) : SKShader.CreateColor(SKColors.Black);
      using SKRuntimeEffectUniforms valori = Valori(effetto, livello, matrice, dissolvi || (aPuntini && parte == ParteTraccia.Tutta), totale, incontro: false, coperto);
      valori["pieno"] = (float)forza;
      valori["velo"] = (float)livello.Riempimento;
      valori["tinta"] = new[] { traccia.Colore.Red / 255f, traccia.Colore.Green / 255f, traccia.Colore.Blue / 255f };
      //Con il livello in Dissolvi l'opacità decide solo quali punti si vedono, alla fine: "aPuntini" lo dice per una parte preparata prima
      valori["sovrastampa"] = !traccia.Sovrastampa ? 0f : dissolvi || aPuntini ? 1f : (float)livello.Opacita;
      valori["tracciaPuntini"] = puntini ? 1f : 0f;
      valori["intero"] = parte is null ? 0f : 1f;
      valori["parte"] = (float)(parte ?? ParteTraccia.Tutta);
      if (parte is not null)
      {
         valori["opacita"] = 1f;
         valori["canali"] = new[] { 1f, 1f, 1f };
      }

      using SKRuntimeEffectChildren figli = new(effetto) { ["forma"] = forma, ["unione"] = unione, ["resto"] = resto, ["velina"] = velina };
      using SKImage? dipinto = tratti is null ? null : Dipinta(foglio.Tela.DeviceClipBounds, matrice, tratti.Riga);
      using SKShader? tinte = dipinto?.ToShader();
      if (tinte is not null)
      {
         figli["tinte"] = tinte;
      }

      using SKShader? sulFondo = conTraccia ? accesa?.SulFondo.ToShader() : null, sulLivello = conTraccia ? accesa?.SulLivello.ToShader() : null;
      if (sulFondo is not null)
      {
         figli["sulFondo"] = sulFondo;
         figli["sulLivello"] = sulLivello;
      }

      using SKShader? conOmbra = ombrato?.Tutto.ToShader(), base_ = ombrato is null ? null : Dietro(sotto, ombrato).ToShader();
      if (ombrato is not null)
      {
         figli["ombrato"] = conOmbra;
         figli["base"] = base_;
      }

      velatura?.Prepara(strati!, valori, figli);
      using SKImage? copreOmbra = colori?.ConOmbra(foglio, livello, ombrato);
      using SKShader? ombraCoperta = copreOmbra?.ToShader();
      colori?.Prepara(figli, conOmbra: ombraCoperta);
      Esegui(foglio, effetto, valori, figli, sotto, sopra, scoperto, pixel);
      velatura?.Libera(strati!);
      GC.KeepAlive(bordo);

      static string Vela(string programma, bool velata) => !velata ? programma : programma
         .Replace("(coperto > 0.0 ? mix(sfondo, dietroVisibile(r, coperto > 1.0), w) : 1.0)", $"mix({VelataSotto}, {VelataSopra}, w)")
         .Replace("(coperto > 0.0 ? mix(dietroVisibile(o, coperto > 1.0), dietroVisibile(r, coperto > 1.0), w) : 1.0)", $"mix({VelataOmbra}, {VelataSopra}, w)");

      //La traccia si mescola con "colpito", che vuole anche quanto copre già quello che lei ha dietro. "Dividi" cambia anche quel nome, insieme a "dietro"
      static string Colpisci(string programma, bool sulFoglio) => !sulFoglio ? programma : programma
         .Replace("mescola(colpo, dietro)", "mescola(colpo, dietro, prima_dietro, pieno)").Replace("mescola(colpo, dietro, pieno * tratto.a)", "mescola(colpo, dietro, prima_dietro, pieno * tratto.a)");

      //Il livello copre il foglio per quanto è pieno
      static string Copri(string programma, bool sulFoglio) => !sulFoglio ? programma : programma
         .Replace("half4 main(float2 p) {", "half4 main(float2 p) {\n         float prima_d = float(giaCoperto.eval(p).a), prima_o = float(copertoConOmbra.eval(p).a), prima_r = prima_d + velo * (1.0 - prima_d);")
         .Replace("prima_dietro", "mix(sovrastampa > 0.0 ? prima_o : prima_d, prima_r, w)").Replace("mescola(colpo", "colpito(p, colpo");

      static string Accendi(string programma, bool accesa) => accesa ? "uniform shader sulFondo;\nuniform shader sulLivello;\n" + programma.Replace("mescola(colpo, dietro)", "mix(float4(sulFondo.eval(p)), float4(sulLivello.eval(p)), w)") : programma;

      static string Dividi(string programma, bool divisa, bool conSoglie, bool aPuntini, string fuori, bool velata)
      {
         if (!divisa)
         {
            return programma;
         }

         //Qui non ci sono parti da preparare né uno sfondo solo, e i puntini della traccia solo se è in Dissolvi: senza quelle righe il secondo colore non costa tempo in più
         programma = string.Join('\n', programma.Split('\n').Where(r => !r.TrimStart().StartsWith("if (parte ", StringComparison.Ordinal) && (aPuntini || !r.TrimStart().StartsWith("if (tracciaPuntini ", StringComparison.Ordinal)) && !r.Contains("dietro = ", StringComparison.Ordinal)));
         if (!conSoglie)
         {
            //Senza Fondi se le soglie valgono sempre 1
            programma = programma.Replace("dietroVisibile(d, coperto > 1.0)", "1.0").Replace("dietroVisibile(r, coperto > 1.0)", "1.0").Replace("dietroVisibile(o, coperto > 1.0)", "1.0").Replace("(coperto > 0.0 ? mostrato(float4(pixel.eval(p))) : visibile(float4(pixel.eval(p)), d, false))", "1.0");
         }

         int inizio = programma.IndexOf("mescola(colpo, dietro", StringComparison.Ordinal), fine = programma.IndexOf(')', inizio) + 1;
         string intera = programma[inizio..fine];
         if (!conSoglie)
         {
            return programma.Replace(intera, $"mix({intera.Replace("dietro", fuori)}, {intera.Replace("dietro", "r")}, w)");
         }

         //Le soglie di sotto guardano da una parte lo sfondo, ombra compresa, e dall'altra il livello: anche la forza della traccia si divide
         string insieme = $"(coperto > 0.0 ? mix({(fuori == "o" ? "dietroVisibile(o, coperto > 1.0)" : "sfondo")}, dietroVisibile(r, coperto > 1.0), w) : 1.0)";
         return programma.Replace(insieme, "1.0").Replace(intera, $"mix({Parte(fuori, velata ? fuori == "o" ? VelataOmbra : VelataSotto : fuori == "o" ? "(coperto > 0.0 ? dietroVisibile(o, coperto > 1.0) : 1.0)" : "sfondo")}, {Parte("r", velata ? VelataSopra : "(coperto > 0.0 ? dietroVisibile(r, coperto > 1.0) : 1.0)")}, w)");

         string Parte(string dietro, string visto) => intera.Replace("dietro", dietro).Replace("colpo", $"colpo * {visto}");
      }

      SKShader Posto(SKImage immagine) => immagine.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, SKSamplingOptions.Default, matrice);
   }
}
