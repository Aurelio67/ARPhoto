using System.Collections.Concurrent;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Le ombre, i bagliori e la finitura lucida. Quelli esterni stanno sotto il livello: se lui li copre del tutto, o se devono vedersi attraverso di lui, si disegnano prima, e lui si compone
/// come sempre. Altrimenti il livello si mescola con quello che c'è senza di loro, che si vedono solo fuori dalla sua forma. Quelli interni sono tinte sopra il livello
/// </summary>
public static partial class Fusione
{
   //La grana resta ferma rispetto al quadro. Dove la sfumatura (prima del contorno) finisce ce n'è poca: quello che c'è fuori non si riempie di punti
   private const string Grana = """
      uniform shader forma;
      uniform shader sfumatura;
      uniform float quanta;
      half4 main(float2 p) {
         float v = float(forma.eval(p).a);
         float resta = float(sfumatura.eval(p).a);
         if (resta <= 0.0) { return half4(0.0); }
         float3 q = fract(float3((floor(p) + 71.0).yxy) * 0.1031);
         q += dot(q, q.yzx + 33.33);
         float caso = fract((q.x + q.y) * q.z) * 2.0 - 1.0;
         return half4(0.0, 0.0, 0.0, clamp(min(v + caso * quanta, resta * 8.3 + 0.016), 0.0, 1.0));
      }
      """;

   //Con i metodi in cui l'opacità agisce come riempimento lo fa anche la copertura: dove l'ombra sfuma il suo colore va verso quello neutro, invece di diventare trasparente
   private const string OmbraConRiempimento = """
      uniform float forza;
      float3 piena(float3 s, float pieno) { return 1.0 - pieno * (1.0 - s); }
      float3 media(float3 s, float pieno) { return 0.5 + pieno * (meta(s) - 0.5); }
      half4 main(half4 sopra, half4 sotto) {
         float pieno = forza * sopra.a;
         if (pieno <= 0.0) { return sotto; }
         float3 s = clamp(float3(sopra.rgb) / sopra.a, 0.0, 1.0);
         if (sotto.a <= 0.0) { return VUOTO; }
         float3 b = clamp(float3(sotto.rgb) / sotto.a, 0.0, 1.0);
         float3 r = clamp(pieno >= 1.0 ? INTERA : FORMULA, 0.0, 1.0) * sotto.a;
         return RISULTATO;
      }
      """;

   private static readonly ConcurrentDictionary<(MetodoFusione Metodo, bool Ritaglio), SKRuntimeEffect> _fusoriOmbra = new();

   private static readonly Lazy<SKRuntimeEffect> _grana = new(() =>
      SKRuntimeEffect.CreateShader(Grana, out string errori) ?? throw new InvalidOperationException(errori));

   /// <summary>Un'ombra o un bagliore pronti: la forma e di quanto si sposta</summary>
   private sealed record SagomaOmbra(EffettoSfumato Effetto, FormaOmbra Forma, int X, int Y, RampaSfumatura? Rampa = null);

   /// <summary>Le forme degli effetti di un livello che si uniscono mentre si compone. Senza <paramref name="Bordo"/> ci sono solo quelli esterni, da disegnare prima di lui</summary>
   /// <param name="Esterne">Quelle che stanno sotto il livello, dalla più bassa</param>
   /// <param name="Distese">Le sfumature e il pattern che coprono il livello</param>
   /// <param name="Tratto">I colori della traccia, se è riempita con una sfumatura o un pattern</param>
   /// <param name="Rilievo">Quello dello smusso sui pixel del livello</param>
   /// <param name="RilievoFuori">Quello fuori dal livello, se si disegna dopo la traccia</param>
   /// <param name="Tratti">Le tracce, dalla più bassa, se sono più di una; allora <paramref name="Bordo"/> è la sola forma del livello</param>
   private sealed record Sagome(FormaTraccia? Bordo, IReadOnlyList<SagomaOmbra> Esterne, IReadOnlyList<SagomaOmbra>? OmbreInterne = null, SagomaOmbra? BaglioreInterno = null, SagomaOmbra? Finitura = null, IReadOnlyList<Distesa>? Distese = null, IStesa? Tratto = null, IReadOnlyList<SagomaOmbra>? Rilievo = null, IReadOnlyList<SagomaOmbra>? RilievoFuori = null, IReadOnlyList<Tratto>? Tratti = null)
   {
      public IEnumerable<SagomaOmbra> Attraverso => Esterne.Where(e => !e.Effetto.Forato);
   }

   /// <summary>Quello che c'è sotto con gli effetti esterni del livello. <paramref name="Dietro"/> ha solo quelli che si vedono attraverso di lui, ed è null se non ce ne sono</summary>
   private sealed record Ombrato(SKImage Tutto, SKImage? Dietro) : IDisposable
   {
      public void Dispose()
      {
         Tutto.Dispose();
         if (!ReferenceEquals(Dietro, Tutto))
         {
            Dietro?.Dispose();
         }
      }
   }

   //Di un tipo che non ammette copie
   private static T? EffettoDi<T>(Livello livello) where T : EffettoLivello => livello.Effetti.Vuoto ? null : livello.Effetti.DaDisegnare.OfType<T>().LastOrDefault();

   //Ha effetti che non sono solo una tinta: la loro forma si prepara prima di comporre
   private static bool ConSagome(Livello livello) => !livello.Effetti.Vuoto && livello.Effetti.DaDisegnare.Any(e => e is Traccia or EffettoSfumato or SmussoRilievo or SovrapposizioneSfumatura or SovrapposizionePattern);

   //Gli effetti che stanno sotto il livello, dal più basso; di più ombre, quelle che si vedono attraverso di lui stanno sotto quelle che lui fora. Il rilievo fuori dal livello può doversi disegnare dopo, sopra la traccia
   private static List<EffettoSfumato> Esterni(Livello livello) => livello.Effetti.Vuoto ? [] : [.. livello.Effetti.DaDisegnare.OfType<EffettoSfumato>().Where(e => e.Esterno).OrderByDescending(e => e.Tipo).ThenBy(e => e.Forato), .. RilievoSopra(livello, fuori: true) ? [] : Parti(livello, fuori: true, conForma: false)];

   private static Livello SenzaEsterni(Livello livello) => livello with { Effetti = livello.Effetti with { Elenco = [.. livello.Effetti.Elenco.Where(e => e is not (EffettoSfumato { Esterno: true } or SmussoRilievo { Dentro: false }))] } };

   private static void DisegnaOmbra(Foglio foglio, SagomaOmbra ombra, bool ritaglio)
   {
      EffettoSfumato effetto = ombra.Effetto;
      if (effetto is Bagliore { ConSfumatura: true } bagliore)
      {
         DisegnaBagliore(foglio, ombra, bagliore, ritaglio);
         return;
      }

      using SKImage immagine = ombra.Forma.Valori.Immagine();
      using SKShader ferma = Posto(immagine);
      using SKShader? mossa = effetto.Disturbo > 0 ? ConGrana(ferma, ombra.Forma.Quanto, effetto.Disturbo / 100f) : null;
      using SKShader colore = SKShader.CreateColor(effetto.Colore), tinta = SKShader.CreateCompose(colore, mossa ?? ferma, SKBlendMode.DstIn);
      Stendi(foglio, tinta, effetto, ritaglio);
      GC.KeepAlive(ombra);

      SKShader Posto(SKImage immagine) =>
         immagine.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, SKSamplingOptions.Default, SKMatrix.CreateTranslation(ombra.X - ombra.Forma.Margine, ombra.Y - ombra.Forma.Margine));

      SKShader ConGrana(SKShader forma, Copertura? quanto, float quanta)
      {
         using SKImage? prima = quanto?.Immagine();
         using SKShader? sfumatura = prima is null ? null : Posto(prima);
         using SKRuntimeEffectUniforms valori = new(_grana.Value) { ["quanta"] = quanta };
         using SKRuntimeEffectChildren figli = new(_grana.Value) { ["forma"] = forma, ["sfumatura"] = sfumatura ?? forma };
         return _grana.Value.ToShader(valori, figli);
      }
   }

   //In Normale la tela farebbe i conti a 8 bit, arrotondando sempre per eccesso: con sei o sette effetti uno sull'altro si arriva a cinque livelli di troppo
   private static readonly ConcurrentDictionary<bool, SKBlender> _fini = new();

   private static SKPaint PennelloEffetto(MetodoFusione metodo, double opacita, bool ritaglio)
   {
      SKPaint pennello = Pennello(metodo, 1, opacita, ritaglio);
      if (metodo == MetodoFusione.Normale)
      {
         pennello.Blender = _fini.GetOrAdd(ritaglio, r =>
         {
            using SKRuntimeEffect effetto = SKRuntimeEffect.CreateBlender($"half4 main(half4 sopra, half4 sotto) {{ return sopra{(r ? " * sotto.a" : string.Empty)} + sotto * (1.0 - sopra.a); }}", out string errori) ?? throw new InvalidOperationException(errori);
            return effetto.ToBlender();
         });
      }

      return pennello;
   }

   private static SKPaint PennelloOmbra(MetodoFusione metodo, double opacita, bool ritaglio)
   {
      if (!_conRiempimento.Contains(metodo))
      {
         return PennelloEffetto(metodo, opacita, ritaglio);
      }

      SKRuntimeEffect effetto = _fusoriOmbra.GetOrAdd((metodo, ritaglio), c => SKRuntimeEffect.CreateBlender(
         Comuni + OmbraConRiempimento.Replace("INTERA", Formula(c.Metodo)).Replace("FORMULA", FormulaRiempimento(c.Metodo).Replace("piena(s)", "piena(s, pieno)").Replace("media(s)", "media(s, pieno)"))
            .Replace("VUOTO", c.Ritaglio ? "sotto" : "half4(half3(s * pieno), pieno)")
            .Replace("RISULTATO", c.Ritaglio ? "half4(half3(r), sotto.a)" : "half4(half3(r + s * pieno * (1.0 - sotto.a)), sotto.a + pieno * (1.0 - sotto.a))"),
         out string errori) ?? throw new InvalidOperationException($"{c.Metodo}: {errori}"));
      using SKRuntimeEffectUniforms valori = new(effetto) { ["forza"] = (float)opacita };
      return new SKPaint { Blender = effetto.ToBlender(valori) };
   }

   private static void DisegnaOmbre(Foglio foglio, IEnumerable<SagomaOmbra> ombre, bool ritaglio)
   {
      foreach (SagomaOmbra ombra in ombre)
      {
         DisegnaOmbra(foglio, ombra, ritaglio);
      }
   }

   //Quello che c'è sotto con gli effetti esterni del livello, che si vedono fuori dalla sua forma; null se non ne ha
   private static Ombrato? ConOmbre(Foglio foglio, Livello livello, SKImage sotto, bool ritaglio)
   {
      if (foglio.Sagome(livello) is not { Esterne.Count: > 0 } sagome)
      {
         return null;
      }

      List<SagomaOmbra> attraverso = [.. sagome.Attraverso];
      SKImage tutto = foglio.AParte(sotto, t => DisegnaOmbre(t, sagome.Esterne, ritaglio));
      return new(tutto, attraverso.Count == 0 ? null : attraverso.Count == sagome.Esterne.Count ? tutto : foglio.AParte(sotto, t => DisegnaOmbre(t, attraverso, ritaglio)));
   }

   //Quello con cui si mescola il livello: senza gli effetti esterni che lui fora
   private static SKImage Dietro(SKImage sotto, Ombrato? ombrato) => ombrato?.Dietro ?? sotto;

   //Un livello che non fora la sua ombra e ha anche una traccia che esce dal bordo, o un bagliore che invece fora, la lascia vedere due volte: chi riapre un documento deve ritrovare gli stessi colori.
   //Lo stile Rilievo non conta: dentro e fuori è una cosa sola, che sta sopra il livello
   private static SKImage? ConOmbraDoppia(Foglio foglio, Livello livello, Ombrato ombrato, bool ritaglio) =>
      ombrato.Dietro is SKImage dietro && (Tracce(livello).Exists(t => t.Posizione != PosizioneTraccia.Interna) || foglio.Sagome(livello)!.Esterne.Any(e => e.Effetto.Forato && e.Effetto is not ParteSmusso { Smusso.Stile: StileSmusso.Rilievo })) ? foglio.AParte(dietro, t => DisegnaOmbre(t, foglio.Sagome(livello)!.Attraverso, ritaglio)) : null;

   //L'ombra che il livello non fora si vede anche dove lui buca quelli sotto
   private static void OmbreNelBuco(Foglio foglio, Livello livello, bool ritaglio) => DisegnaOmbre(foglio, foglio.Sagome(livello)?.Attraverso ?? [], ritaglio);

   //Più effetti insieme, dal più basso: ogni copia ha la sua memoria, e quelle delle copie che non ci sono più si lasciano andare
   private static List<SagomaOmbra> SagomeDi(Contenuto contenuto, Copertura forma, IEnumerable<EffettoSfumato> effetti, double scala, byte intorno)
   {
      Dictionary<TipoEffetto, int> quante = [];
      List<SagomaOmbra> sagome = [];
      foreach (EffettoSfumato effetto in effetti)
      {
         int copia = quante.GetValueOrDefault(effetto.Tipo);
         quante[effetto.Tipo] = copia + 1;
         sagome.Add(Sagoma(contenuto, forma, effetto, scala, intorno, copia)!);
      }

      lock (contenuto)
      {
         foreach ((TipoEffetto Tipo, int Copia) chiave in contenuto.Sfumature.Keys.Where(k => quante.TryGetValue(k.Tipo, out int n) && k.Copia >= n).ToList())
         {
            _ = contenuto.Sfumature.Remove(chiave);
         }
      }

      return sagome;
   }

   private static SagomaOmbra? Sagoma(Contenuto contenuto, Copertura forma, EffettoSfumato? effetto, double scala, byte intorno, int copia = 0)
   {
      if (effetto is null)
      {
         return null;
      }

      if (effetto is ParteSmusso parte)
      {
         return SagomaRilievo(contenuto, forma, parte, scala, intorno);
      }

      if (effetto is Finitura finitura)
      {
         return SagomaFinitura(contenuto, forma, finitura, scala, intorno);
      }

      double dimensione = effetto.Dimensione * scala, estensione = effetto.Estensione / 100.0;
      (int x, int y) = effetto is Ombra ombra ? LuceGlobale.Spostamento(ombra.AngoloVisto, ombra.Distanza * scala) : (0, 0);
      Bagliore? bagliore = effetto as Bagliore;
      bool conSfumatura = bagliore is { ConSfumatura: true };
      TecnicaBagliore tecnica = bagliore?.Tecnica ?? TecnicaBagliore.Morbido;
      int intervallo = bagliore?.Intervallo ?? 100;
      bool centro = effetto is BaglioreInterno { Origine: OrigineBagliore.Centro };
      //Senza niente che ne allarghi le differenze bastano 8 bit per punto, e non c'è niente da ammorbidire. La grana di un bagliore interno non si ferma dove lui finisce
      bool semplice = !(centro || (conSfumatura && effetto.Esterno) || effetto is BaglioreInterno { Disturbo: > 0 }) && tecnica == TecnicaBagliore.Morbido && intervallo == 100 && effetto.Contorno.SenzaCambiamenti;
      RampaSfumatura? rampa = conSfumatura ? RampaSfumatura.Larga(bagliore!.Gradiente, bagliore.MetodoColori, FormaOmbra.PerPixel(dimensione, estensione, intervallo), RampaSfumatura.Diretta(bagliore.Gradiente)) : null;
      Misure misure = new(forma, dimensione, estensione, intorno, tecnica);
      lock (contenuto)
      {
         if (!contenuto.Sfumature.TryGetValue((effetto.Tipo, copia), out Sfumatura? sfumatura) || sfumatura.Misure != misure)
         {
            contenuto.Sfumature[(effetto.Tipo, copia)] = sfumatura = new(misure);
         }

         if (semplice)
         {
            return new(effetto, sfumatura.Semplice ??= FormaOmbra.Crea(forma, dimensione, estensione, !effetto.Esterno, intorno), x, y, rampa);
         }

         bool conQuanto = effetto.Disturbo > 0 && !conSfumatura;
         if (sfumatura.Contornata is not { } ultima || ultima.Contorno != effetto.Contorno || ultima.Intervallo != intervallo || ultima.AntiAlias != effetto.AntiAlias || ultima.Centro != centro || ultima.ConSfumatura != conSfumatura || (conQuanto && ultima.Forma.Quanto is null))
         {
            sfumatura.Fine ??= FormaOmbra.CreaFine(forma, dimensione, estensione, !effetto.Esterno, intorno, tecnica);
            sfumatura.Contornata = ultima = (effetto.Contorno, intervallo, effetto.AntiAlias, centro, conSfumatura, FormaOmbra.Contorna(sfumatura.Fine, effetto.Contorno, intervallo, effetto.AntiAlias, centro, effetto.Esterno, conQuanto, conSfumatura));
         }

         return new(effetto, ultima.Forma, x, y, rampa);
      }
   }

   //La finitura lucida: girandola o spostandola si rifà solo la differenza fra le due copie
   private static SagomaOmbra SagomaFinitura(Contenuto contenuto, Copertura forma, Finitura finitura, double scala, byte intorno)
   {
      Misure misure = new(forma, finitura.Dimensione * scala, 0, intorno, TecnicaBagliore.Morbido);
      (int x, int y) = LuceGlobale.Spostamento(finitura.Angolo, Math.Max(Finitura.DistanzaMinima, finitura.Distanza * scala));
      lock (contenuto)
      {
         if (!contenuto.Sfumature.TryGetValue((finitura.Tipo, 0), out Sfumatura? sfumatura) || sfumatura.Misure != misure)
         {
            contenuto.Sfumature[(finitura.Tipo, 0)] = sfumatura = new(misure);
         }

         if (sfumatura.Passata is not { } passata || passata.Contorno != finitura.Contorno || passata.AntiAlias != finitura.AntiAlias)
         {
            sfumatura.Fine ??= FormaOmbra.CreaFine(forma, misure.Dimensione, 0, dentro: false, intorno, TecnicaBagliore.Morbido);
            sfumatura.Passata = passata = (finitura.Contorno, finitura.AntiAlias, FormaOmbra.Passata(sfumatura.Fine, finitura.Contorno, finitura.AntiAlias));
            sfumatura.Lucida = null;
         }

         if (sfumatura.Lucida is not { } ultima || ultima.X != x || ultima.Y != y || ultima.Inverti != finitura.Inverti)
         {
            sfumatura.Lucida = ultima = (x, y, finitura.Inverti, FormaOmbra.Lucida(passata.Valori, x, y, finitura.Inverti));
         }

         return new(finitura, ultima.Forma, 0, 0);
      }
   }

   private sealed record Misure(Copertura Forma, double Dimensione, double Estensione, byte Intorno, TecnicaBagliore Tecnica);

   /// <summary>L'ultima forma di un effetto: spostandolo non si rifà, e cambiando il contorno si riparte dalla sfumatura già fatta</summary>
   private sealed class Sfumatura(Misure misure)
   {
      public Misure Misure { get; } = misure;

      public FormaOmbra? Semplice { get; set; }

      public FormaOmbra.Fine? Fine { get; set; }

      public (Contorno Contorno, int Intervallo, bool AntiAlias, bool Centro, bool ConSfumatura, FormaOmbra Forma)? Contornata { get; set; }

      /// <summary>Per la finitura lucida: la sfumatura passata dal contorno</summary>
      public (Contorno Contorno, bool AntiAlias, FormaOmbra.Fine Valori)? Passata { get; set; }

      public (int X, int Y, bool Inverti, FormaOmbra Forma)? Lucida { get; set; }
   }

   //Disegnare l'ombra e poi il livello dà il risultato giusto: lui la copre del tutto dov'è pieno, oppure deve lasciarla vedere.
   //Un gruppo che attraversa va bene se il suo contenuto si mescola in Normale
   private static bool OmbraPrima(IReadOnlyList<Livello> livelli, int inizio, int posto, int fine)
   {
      Livello livello = livelli[posto];
      List<EffettoSfumato> esterni = Esterni(livello);
      if (esterni.Count == 0 || livello.Effetti.DaDisegnare.Any(e => e is Traccia or SovrapposizioneSfumatura or SovrapposizionePattern or EffettoSfumato { Esterno: false } or SmussoRilievo { Dentro: true }) || livello.Ritaglio || !OmbraLibera(livello))
      {
         return false;
      }

      List<Livello> ritagliati = [.. livelli.Skip(posto + 1).Take(fine - posto - 1).Where(l => Presente(l, conRitagliati: false))];
      return livello.Metodo == MetodoFusione.Attraversa
         ? livello.Riempimento >= 1 && livello.Avanzata.RitagliatiInsieme && livelli.Skip(inizio).Take(posto - inizio).Concat(ritagliati).Where(l => l.Visibile).All(SiUnisce)
         : esterni.TrueForAll(e => !e.Forato) || (livello is { Metodo: MetodoFusione.Normale, Riempimento: >= 1 } && !Regola(livello) && (livello.Avanzata.RitagliatiInsieme || ritagliati.Count == 0));
   }

   private static bool OmbraLibera(Livello livello) => !MascheraSopra(livello) && livello.Metodo != MetodoFusione.Dissolvi
      && livello.Avanzata is { Foratura: Foratura.Nessuna, TrasparenzaForma: true, Canali: CanaliFusione.Tutti } avanzata && !avanzata.ConSoglie;
}
