using System.Collections.Concurrent;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Un livello con più tracce. Ognuna si misura dalla forma del livello, e il suo bordo divide ogni punto in due parti, quella dove c'è il livello e quella fuori: le tracce si stendono dalla più bassa
/// su tutte e due, come se ognuna coprisse l'intero punto, e solo alla fine le due parti si uniscono. Senza la sovrastampa ogni traccia si mescola con quello che c'è sotto il livello
/// e prende il posto delle altre; basta che una ce l'abbia, e ognuna si mescola con quelle sotto di lei
/// </summary>
public static partial class Fusione
{
   //"sopra" è quello che c'è già, da una parte del bordo, "fondo" quello con cui si mescola la traccia. "parte" dice da che parte si è; con "tutta" lei copre ogni punto, per illuminarla a parte.
   //Solo alla più larga, con la sovrastampa ("sovrastampa"), la maschera che nasconde gli effetti e le soglie tolgono qualcosa già qui, come fa l'opacità del livello, che è in "sovrastampa". Le soglie guardano quello che lei copre davvero, con le tracce sotto di lei e l'ombra
   private const string UnaTraccia = """
      uniform float tutta;
      half4 main(float2 p) {
         float4 d = float4(sotto.eval(p)), r = float4(sopra.eval(p)), dietro = float4(fondo.eval(p));
         float f = float(forma.eval(p).a), u = float(unione.eval(p).a), e = min(float(resto.eval(p).a), u);
         float t = parte == 1.0 ? (f > 0.0 ? 1.0 - min(e / f, 1.0) : 0.0) : (f < 1.0 ? clamp((u - f) / (1.0 - f), 0.0, 1.0) : 0.0);
         if (tutta > 0.0) { t = 1.0; }
         if (t <= 0.0) { return half4(r); }
         float forza = sovrastampa > 0.0 ? sovrastampa * float(velina.eval(p).a) * (coperto > 0.0 ? dietroVisibile(r, coperto > 1.0) : 1.0) : 1.0;
         float4 colpo = float4(tinta, 1.0) * forza;
         if (tracciaPuntini > 0.0) { colpo = pieno > casi(p).y ? float4(tinta, 1.0) * forza / max(pieno, 0.00001) : float4(0.0); }
         return half4(mix(r, mescola(colpo, dietro), t));
      }
      """;

   private static readonly ConcurrentDictionary<(MetodoFusione Metodo, bool ConRiempimento, bool Ritaglio, bool ConSfumatura, bool Accesa, bool Velata, bool SulFoglio), SKRuntimeEffect> _unaTraccia = new();

   /// <summary>Una traccia pronta: la forma e, se non è di tinta unita, i suoi colori</summary>
   private sealed record Tratto(Traccia Traccia, FormaTraccia Forma, IStesa? Colori);

   //Le tracce che si vedono, dalla più bassa
   private static List<Traccia> Tracce(Livello livello) => livello.Effetti.Vuoto ? [] : [.. livello.Effetti.DaDisegnare.OfType<Traccia>()];

   //Per il rilievo più tracce sono una sola, che sta da tutte le parti dove ce n'è almeno una
   private static Traccia? TracceInsieme(Livello livello)
   {
      List<Traccia> tracce = Tracce(livello);
      return tracce.Count < 2 ? tracce.FirstOrDefault() : tracce[^1] with
      {
         Opacita = tracce.Max(t => t.Opacita), Sovrastampa = tracce.Exists(t => t.Sovrastampa),
         Posizione = tracce.TrueForAll(t => t.Posizione == PosizioneTraccia.Esterna) ? PosizioneTraccia.Esterna : tracce.TrueForAll(t => t.Posizione == PosizioneTraccia.Interna) ? PosizioneTraccia.Interna : PosizioneTraccia.Centrata
      };
   }

   //Una traccia tutta fuori insieme a una che sta anche dentro: il rilievo che le segue è quello della traccia che esce di più dal livello o, fra quelle uguali, della più alta.
   //Se è quella esterna si vede anche dentro il livello, se è una centrata le tracce sono come una centrata sola
   private static bool TracceMiste(Livello livello)
   {
      List<Traccia> tracce = Tracce(livello);
      return tracce.Exists(t => t.Posizione != PosizioneTraccia.Esterna) && tracce.Aggregate((Traccia?)null, (prima, t) => prima is null || Fuori(t) >= Fuori(prima) ? t : prima) is { Posizione: PosizioneTraccia.Esterna };

      static double Fuori(Traccia traccia) => traccia.Posizione switch { PosizioneTraccia.Esterna => traccia.Dimensione, PosizioneTraccia.Centrata => traccia.Dimensione / 2.0, _ => 0 };
   }

   //La traccia che da una parte del bordo arriva più lontano o, fra quelle uguali, la più bassa: con la sovrastampa gli orli delle altre si vedono solo dentro di lei, e l'opacità del livello conta solo su di lei. -1 se lì non ce ne sono
   private static int PiuLarga(IReadOnlyList<Tratto> tratti, ParteTraccia parte)
   {
      PosizioneTraccia assente = parte == ParteTraccia.Dentro ? PosizioneTraccia.Esterna : PosizioneTraccia.Interna;
      List<(double Quanto, int Posto)> loro = [.. tratti.Select((t, i) => (t.Traccia, i)).Where(t => t.Traccia.Posizione != assente)
         .Select(t => (t.Traccia.Posizione == PosizioneTraccia.Centrata ? t.Traccia.Dimensione / 2.0 : t.Traccia.Dimensione, t.i))];
      return loro.Count == 0 ? -1 : loro.MaxBy(t => t.Quanto).Posto;
   }

   private static List<Tratto> Tratti(Contenuto contenuto, Copertura forma, Livello livello, SKSizeI grandezza, double scala, byte intorno)
   {
      List<Traccia> tracce = Tracce(livello);
      lock (contenuto)
      {
         foreach (int copia in contenuto.Tracce.Keys.Concat(contenuto.Esplosioni.Keys).Where(k => k > 0 && k >= tracce.Count).ToList())
         {
            _ = contenuto.Tracce.Remove(copia);
            _ = contenuto.Esplosioni.Remove(copia);
         }
      }

      return [.. tracce.Select((t, copia) => new Tratto(t, Bordo(contenuto, forma, t, scala, intorno, copia), Stesa(contenuto, forma, livello, t, grandezza, scala, intorno, copia)))];
   }

   /// <summary>
   /// Come <see cref="UnisciTraccia"/> con più tracce: si preparano quello che si vede dove c'è il livello e quello che si vede fuori, ognuno con le sue tracce e il suo rilievo,
   /// e alla fine si dividono il punto secondo la forma del livello
   /// </summary>
   private static void ApplicaTracce(Foglio foglio, Livello livello, FormaTraccia bordo, Sagome sagome, SKImage sotto, SKImage sopra, SKImage? scoperto, SKRect? destinazione, bool ritaglio, SKImage? pixel, bool dissolvi, bool totale, int coperto, Ombrato? ombrato)
   {
      IReadOnlyList<Tratto> tratti = sagome.Tratti!;
      bool sovrastampa = tratti.Any(t => t.Traccia.Sovrastampa), sullaTraccia = EffettoDi<SmussoRilievo>(livello) is { Stile: StileSmusso.Traccia } && (sagome.Rilievo is { Count: > 0 } || sagome.RilievoFuori is { Count: > 0 });
      bool luceDentro = !sullaTraccia && sagome.Rilievo is { Count: > 0 } && RilievoSopra(livello, fuori: false), luceFuori = !sullaTraccia && sagome.RilievoFuori is { Count: > 0 };
      using SKImage dentro = Stese(ParteTraccia.Dentro, () => foglio.AParte(null, t => UnisciTraccia(t, livello, bordo, sotto, sopra, scoperto, destinazione, ritaglio, pixel, dissolvi: false, totale, coperto, ombrato, ParteTraccia.Dentro))),
         fuori = Stese(ParteTraccia.Fuori, () => foglio.AParte(ombrato?.Tutto ?? sotto, _ => { }));
      using Ombrato conFuori = new(fuori, null);
      if (!luceDentro && !luceFuori)
      {
         Concludi(foglio, dentro, conFuori, null);
         return;
      }

      //Il rilievo che sta da tutte e due le parti si vede sul livello già unito alle sue tracce
      using SKImage? insieme = luceDentro && luceFuori ? foglio.AParte(null, t => Concludi(t, dentro, conFuori, ParteTraccia.Tutta)) : null;
      using SKImage acceso = foglio.AParte(insieme ?? dentro, t => DisegnaOmbre(t, luceDentro ? sagome.Rilievo! : [], ritaglio));
      using Ombrato accesoFuori = new(foglio.AParte(insieme ?? fuori, t => DisegnaOmbre(t, luceFuori ? sagome.RilievoFuori! : [], ritaglio)), null);
      Concludi(foglio, acceso, accesoFuori, null);

      void Concludi(Foglio dove, SKImage dentro, Ombrato fuori, ParteTraccia? parte) =>
         UnisciTraccia(dove, livello, bordo, sotto, dentro, null, destinazione, ritaglio, null, dissolvi && parte is null, totale: false, coperto, fuori, parte, aPuntini: dissolvi);

      SKImage Stese(ParteTraccia parte, Func<SKImage> inizio)
      {
         //Un rilievo che sta solo sulle tracce le illumina una per una; ognuna però si mescola con quelle sotto di lei ancora spente
         SKImage adesso = inizio();
         SKImage? accese = sullaTraccia ? inizio() : null;
         int larga = sovrastampa ? PiuLarga(tratti, parte) : -1;
         //Sul foglio di un gruppo che attraversa conta quanto coprono già il livello e le tracce più basse
         ColoriDelGruppo? colori = foglio.Colori(livello);
         SKImage? copre = colori is null || !sovrastampa ? null : parte == ParteTraccia.Dentro
            ? foglio.AParte(colori.Gia, t => t.Tela.DrawColor(SKColors.Black.WithAlpha((byte)Math.Round(livello.Riempimento * 255))))
            : colori.ConOmbra(foglio, livello, ombrato) ?? foglio.AParte(colori.Gia, _ => { });
         SKImage? senza = larga < 0 ? null : inizio(), senzaAccese = larga < 0 || !sullaTraccia ? null : inizio();
         for (int i = 0; i < tratti.Count; i++)
         {
            Tratto tratto = tratti[i];
            SKImage dietro = sovrastampa ? adesso : Dietro(sotto, ombrato), prima = adesso;
            bool segue = i == larga;
            if (accese is not null)
            {
               using SKImage una = foglio.AParte(null, t =>
               {
                  Stendi(t, tratto, parte, prima, dietro, segue, tutta: true, null, colori, copre);
                  DisegnaOmbre(t, sagome.RilievoFuori is { Count: > 0 } ? sagome.RilievoFuori : sagome.Rilievo ?? [], ritaglio);
               });
               using SKImage spente = accese;
               accese = foglio.AParte(null, t => Stendi(t, tratto, parte, spente, dietro, segue, tutta: i == larga, una));
            }

            adesso = foglio.AParte(null, t => Stendi(t, tratto, parte, prima, dietro, segue, tutta: i == larga, null, colori, copre));
            prima.Dispose();
            if (copre is not null)
            {
               using SKImage meno = copre;
               copre = foglio.AParte(null, t => Stendi(t, tratto, parte, meno, meno, segue, tutta: i == larga, null, soloCopertura: true));
            }
         }

         copre?.Dispose();
         if (senza is not null)
         {
            using SKImage stese = accese ?? adesso, vuote = senzaAccese ?? senza;
            SKImage unite = foglio.AParte(null, t => Stendi(t, tratti[larga], parte, vuote, vuote, segue: false, tutta: false, stese));
            if (accese is null)
            {
               return unite;
            }

            senza.Dispose();
            accese = unite;
         }

         if (accese is null)
         {
            return adesso;
         }

         adesso.Dispose();
         return accese;
      }

      void Stendi(Foglio dove, Tratto tratto, ParteTraccia parte, SKImage prima, SKImage dietro, bool segue, bool tutta, SKImage? accesa, ColoriDelGruppo? sulFoglio = null, SKImage? copre = null, bool soloCopertura = false)
      {
         Traccia traccia = tratto.Traccia;
         bool puntini = traccia.Metodo == MetodoFusione.Dissolvi;
         MetodoFusione metodo = puntini || accesa is not null || soloCopertura ? MetodoFusione.Normale : traccia.Metodo;
         double forza = traccia.Opacita;
         IStesa? colori = accesa is null ? tratto.Colori : null;
         VelaturaTraccia? velatura = soloCopertura ? null : dove.Velatura(livello);
         SKShader[]? strati = velatura?.Strati(sotto, prima, dietro, null);
         if (velatura is { Passo: PassoVelatura.SulFoglio })
         {
            velatura = null;
         }

         sulFoglio = ConMetodo(metodo) ? sulFoglio : null;
         SKRuntimeEffect effetto = _unaTraccia.GetOrAdd((metodo, (forza < 1 || colori is { ConTrasparenza: true }) && _conRiempimento.Contains(metodo), ritaglio, colori is not null, accesa is not null, velatura is not null, sulFoglio is not null), c =>
            CompilaAvanzato(InizioTraccia + (c.Velata ? InizioVelatura : string.Empty) + (c.SulFoglio ? MescolaNelGruppo(c.Metodo) + Colpito : c.ConSfumatura && c.ConRiempimento ? MescolaTratti(c.Metodo, c.Ritaglio) : Mescola(c.Metodo, c.ConRiempimento, c.Ritaglio))
               + (c.Accesa ? "uniform shader accesa;\n" + Vela(UnaTraccia, c.Velata).Replace("mescola(colpo, dietro)", "float4(accesa.eval(p))") : Colpisci(Programma(Vela(UnaTraccia, c.Velata), c.ConSfumatura, c.ConRiempimento || c.SulFoglio), c.SulFoglio))));
         SKMatrix matrice = dove.Tela.TotalMatrix;
         using SKImage intero = tratto.Forma.Forma.Immagine(), allargato = tratto.Forma.Unione.Immagine(), ristretto = tratto.Forma.Resto.Immagine();
         using SKShader forma = Posto(intero), unione = Posto(allargato), resto = Posto(ristretto),
            velina = MascheraSopra(livello) ? Grigi(livello.Maschera!, destinazione, matrice) : SKShader.CreateColor(SKColors.Black);
         using SKRuntimeEffectUniforms valori = Valori(effetto, livello, matrice, dissolvi: false, totale: false, incontro: false, coperto);
         valori["pieno"] = (float)forza;
         valori["velo"] = 1f;
         valori["tinta"] = new[] { traccia.Colore.Red / 255f, traccia.Colore.Green / 255f, traccia.Colore.Blue / 255f };
         //Con il livello in Dissolvi l'opacità decide solo quali punti si vedono, alla fine
         valori["sovrastampa"] = segue ? (dissolvi ? 1f : (float)livello.Opacita) : 0f;
         valori["tracciaPuntini"] = puntini ? 1f : 0f;
         valori["intero"] = 1f;
         valori["parte"] = (float)parte;
         valori["tutta"] = tutta ? 1f : 0f;
         using SKRuntimeEffectChildren figli = new(effetto) { ["forma"] = forma, ["unione"] = unione, ["resto"] = resto, ["velina"] = velina };
         using SKImage? dipinto = colori is null ? null : Dipinta(dove.Tela.DeviceClipBounds, matrice, colori.Riga);
         using SKShader? tinte = dipinto?.ToShader(), gia = accesa?.ToShader(), quantoCopre = sulFoglio is null ? null : copre?.ToShader();
         if (tinte is not null)
         {
            figli["tinte"] = tinte;
         }

         if (gia is not null)
         {
            figli["accesa"] = gia;
         }

         velatura?.Prepara(strati!, valori, figli);
         sulFoglio?.Prepara(figli, quantoCopre);
         Esegui(dove, effetto, valori, figli, sotto, prima, dietro, null);
         velatura?.Libera(strati!);
         GC.KeepAlive(tratto);

         static string Colpisci(string programma, bool sulFoglio) => !sulFoglio ? programma : programma
            .Replace("mescola(colpo, dietro)", "mescola(colpo, dietro, pieno)").Replace("mescola(colpo, dietro, ", "colpito(p, colpo, dietro, float(giaCoperto.eval(p).a), ");

         static string Vela(string programma, bool velata) => velata ? programma.Replace("(coperto > 0.0 ? dietroVisibile(r, coperto > 1.0) : 1.0)", VelataSopra) : programma;

         SKShader Posto(SKImage immagine) => immagine.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, SKSamplingOptions.Default, matrice);
      }
   }

   //Più tracce in Normale insieme ai pixel del livello, come in Unito: quello che si vede dentro la forma e quello che si vede fuori si sommano, ognuno con la sua parte del punto
   private static void ConPiuTracce(SKBitmap pixel, SKBitmap risultato, Copertura forma, IReadOnlyList<Tratto> tratti, float pieno, SKColor velo, float quantoVelo, double opacita)
   {
      bool sovrastampa = tratti.Any(t => t.Traccia.Sovrastampa);
      int largaDentro = sovrastampa ? PiuLarga(tratti, ParteTraccia.Dentro) : -1, largaFuori = sovrastampa ? PiuLarga(tratti, ParteTraccia.Fuori) : -1;
      _ = Parallel.For(0, pixel.Height, () => new uint[pixel.Width * tratti.Count], (y, _, colori) =>
      {
         int largo = pixel.Width;
         ReadOnlySpan<byte> da = pixel.GetPixelSpan().Slice(y * pixel.RowBytes, largo * 4), forme = forma.Riga(y);
         Span<byte> a = risultato.GetPixelSpan().Slice(y * risultato.RowBytes, largo * 4);
         for (int x = 0, i = 0; x < largo; x++, i += 4)
         {
            float f = forme[x] / 255f, tinta = quantoVelo * f;
            System.Numerics.Vector4 dentro = (new System.Numerics.Vector4(da[i], da[i + 1], da[i + 2], da[i + 3]) * pieno) + (new System.Numerics.Vector4(velo.Blue, velo.Green, velo.Red, 255) * tinta), fuori = default, senzaDentro = dentro;
            float copreDentro = largaDentro < 0 ? 1 : 0, copreFuori = largaFuori < 0 ? 1 : 0;
            for (int n = 0; n < tratti.Count; n++)
            {
               Tratto tratto = tratti[n];
               if (x == 0 && tratto.Colori is IStesa stesa)
               {
                  stesa.Riga(0, y, colori.AsSpan(n * largo, largo));
               }

               int posto = (y * largo) + x;
               float u = tratto.Forma.Unione.Valori[posto] / 255f, e = Math.Min(tratto.Forma.Resto.Valori[posto] / 255f, u);
               float parteDentro = f > 0 ? 1 - Math.Min(e / f, 1) : 0, parteFuori = f < 1 ? Math.Clamp((u - f) / (1 - f), 0, 1) : 0;
               if (n == largaDentro)
               {
                  (copreDentro, parteDentro) = (parteDentro, 1);
               }

               if (n == largaFuori)
               {
                  (copreFuori, parteFuori) = (parteFuori, 1);
               }

               if (parteDentro <= 0 && parteFuori <= 0)
               {
                  continue;
               }

               Traccia traccia = tratto.Traccia;
               System.Numerics.Vector4 colore = new(traccia.Colore.Blue, traccia.Colore.Green, traccia.Colore.Red, 255);
               if (tratto.Colori is not null)
               {
                  uint c = colori[(n * largo) + x];
                  colore = new(c & 255, (c >> 8) & 255, (c >> 16) & 255, c >> 24);
               }

               colore *= (float)traccia.Opacita;
               dentro = Steso(dentro, n == largaDentro, parteDentro, f);
               fuori = Steso(fuori, n == largaFuori, parteFuori, 1 - f);

               System.Numerics.Vector4 Steso(System.Numerics.Vector4 sotto, bool segue, float parte, float quanto)
               {
                  System.Numerics.Vector4 suo = segue ? colore * (float)opacita : colore;
                  float resta = sovrastampa ? 1 - (suo.W / 255) : 0;
                  return (sotto * (1 - parte + (parte * resta))) + (suo * (quanto * parte));
               }
            }

            System.Numerics.Vector4 tutto = (senzaDentro * (1 - copreDentro)) + (dentro * copreDentro) + (fuori * copreFuori);
            a[i] = Byte(tutto.X);
            a[i + 1] = Byte(tutto.Y);
            a[i + 2] = Byte(tutto.Z);
            a[i + 3] = Byte(tutto.W);
         }

         return colori;
      }, _ => { });

      static byte Byte(float valore) => (byte)Math.Min(255, valore + 0.5f);
   }
}
