using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Le sfumature e i pattern degli effetti: quelli che coprono il livello, quelli che riempiono una traccia e i colori di un bagliore. Si calcolano riga per riga, solo per la parte
/// che si sta disegnando, e diventano un'immagine che i pennelli degli altri effetti usano al posto della tinta unita
/// </summary>
public static partial class Fusione
{
   private const string TrattoUnito = "float4(tinta, 1.0)";
   private const string PuntiniUniti = "pieno > casi(p).y ? float4(tinta, 1.0) * forza / max(pieno, 0.00001) : float4(0.0)";

   /// <summary>Una Sovrapposizione sfumatura o pattern pronta da disegnare</summary>
   private sealed record Distesa(EffettoLivello Effetto, IStesa Stesa);

   /// <summary>
   /// Su che cosa si misura una sfumatura: i pixel del livello, senza la sua maschera, o tutto il documento. Un gruppo non ha pixel suoi; un riempimento copre tutto,
   /// anche dove è trasparente, e il suo bordo è quello della maschera
   /// </summary>
   /// <param name="intorno">Di quanto si allarga, per una traccia</param>
   private static SKRectI Misurato(Livello livello, StesuraSfumatura stesura, SKSizeI grandezza, double scala, int intorno = 0)
   {
      SKRectI riquadro = SKRectI.Create(grandezza.Width, grandezza.Height);
      SKRectI? bordo = !stesura.AllineaLivello || livello.Gruppo ? null
         : livello.Contenuto is not null ? MascheraLivelli.Visibile(livello.Maschera) : livello.Avanzata.TrasparenzaForma ? StesaSfumatura.Riquadro(livello.Pixel) : null;
      if (bordo is SKRectI pixel)
      {
         riquadro = scala == 1 ? pixel : new((int)Math.Floor(pixel.Left * scala), (int)Math.Floor(pixel.Top * scala), (int)Math.Ceiling(pixel.Right * scala), (int)Math.Ceiling(pixel.Bottom * scala));
      }

      riquadro.Inflate(intorno, intorno);
      return riquadro;
   }

   private static List<Distesa> Distese(Livello livello, SKSizeI grandezza, double scala)
   {
      List<Distesa> distese = [];
      if (EffettoDi<SovrapposizionePattern>(livello) is { } pattern)
      {
         distese.Add(new(pattern, new StesaPattern(pattern.Stesura, scala)));
      }

      foreach (SovrapposizioneSfumatura sfumatura in livello.Effetti.DaDisegnare.OfType<SovrapposizioneSfumatura>())
      {
         distese.Add(new(sfumatura, new StesaSfumatura(sfumatura.Stesura, Misurato(livello, sfumatura.Stesura, grandezza, scala))));
      }

      return distese;
   }

   //La sfumatura di una traccia si misura sul livello allargato quanto lei; quella interna, di un pixel
   private static IStesa? Stesa(Contenuto contenuto, Copertura forma, Livello livello, Traccia? traccia, SKSizeI grandezza, double scala, byte intorno, int copia = 0)
   {
      if (traccia is { Riempimento: RiempimentoTraccia.Pattern })
      {
         return new StesaPattern(traccia.Disegno, scala);
      }

      if (traccia is not { Riempimento: RiempimentoTraccia.Sfumatura })
      {
         return null;
      }

      double dimensione = traccia.Dimensione * scala;
      Copertura? esplosione = null;
      if (traccia.Stesura.Stile == StileSfumatura.EsplosioneForma)
      {
         lock (contenuto)
         {
            if (!contenuto.Esplosioni.TryGetValue(copia, out var ultima) || ultima.Forma != forma || ultima.Dimensione != dimensione || ultima.Intorno != intorno || ultima.Posizione != traccia.Posizione)
            {
               contenuto.Esplosioni[copia] = ultima = (forma, dimensione, intorno, traccia.Posizione, FormaTraccia.Esplosione(forma, dimensione, traccia.Posizione, intorno));
            }

            esplosione = ultima.Valori;
         }
      }

      return new StesaSfumatura(traccia.Stesura, Misurato(livello, traccia.Stesura, grandezza, scala, Largo(traccia, dimensione)), esplosione, traccia.Posizione == PosizioneTraccia.Centrata ? dimensione / 2 : dimensione);
   }

   private static int Largo(Traccia traccia, double dimensione) =>
      traccia.Posizione switch { PosizioneTraccia.Interna => 1, PosizioneTraccia.Esterna => (int)Math.Ceiling(dimensione), _ => (int)Math.Ceiling(dimensione / 2) };

   /// <summary>Su che cosa si misura la sfumatura di un effetto, per spostarla con il mouse</summary>
   /// <param name="traccia">La traccia che riempie; null = quella che copre il livello</param>
   internal static SKRectI Misurato(Livello livello, StesuraSfumatura stesura, SKSizeI grandezza, Traccia? traccia) =>
      Misurato(livello, stesura, grandezza, 1, traccia is null ? 0 : Largo(traccia, traccia.Dimensione));

   private static void DisegnaDistesa(Foglio foglio, Distesa distesa, bool ritaglio)
   {
      using SKImage immagine = Dipinta(foglio.Tela.DeviceClipBounds, foglio.Tela.TotalMatrix, distesa.Stesa.Riga);
      Stendi(foglio, immagine, distesa.Effetto, ritaglio);
   }

   //I colori di un bagliore: dal bordo, dove la sfumatura comincia, fin dove lui finisce. Di un bagliore esterno la parte più lontana svanisce sempre
   private static void DisegnaBagliore(Foglio foglio, SagomaOmbra sagoma, Bagliore bagliore, bool ritaglio)
   {
      const int Passo = RampaSfumatura.Ultimo / 256;
      RampaSfumatura rampa = sagoma.Rampa!;
      Copertura forma = sagoma.Forma.Valori;
      Copertura? finestra = RampaSfumatura.Diretta(bagliore.Gradiente) && bagliore.Contorno.Tabella[0] <= 0 ? null : sagoma.Forma.Finestra;
      int spostaX = sagoma.Forma.Margine - sagoma.X, spostaY = sagoma.Forma.Margine - sagoma.Y;
      float variazione = bagliore.Variazione / 100f * RampaSfumatura.Ultimo, disturbo = bagliore.Disturbo / 100f * 255;
      using SKImage immagine = Dipinta(foglio.Tela.DeviceClipBounds, foglio.Tela.TotalMatrix, (x, y, colori) =>
      {
         int alta = Math.Clamp(y + spostaY, 0, forma.Altezza - 1);
         ReadOnlySpan<byte> valori = forma.Riga(alta), limiti = finestra is null ? [] : finestra.Riga(alta);
         for (int i = 0; i < colori.Length; i++)
         {
            int posto = Math.Clamp(x + i + spostaX, 0, valori.Length - 1), limite = limiti.IsEmpty ? 255 : limiti[posto];
            if (limite == 0)
            {
               colori[i] = 0;
               continue;
            }

            int indice = ((255 - valori[posto]) * Passo) + (Passo / 2);
            if (variazione > 0)
            {
               indice = Math.Clamp((int)(indice + (Caso(x + i, y, 17) * variazione)), 0, RampaSfumatura.Ultimo);
            }

            uint colore = rampa.Colori[indice];
            int alfa = (int)(colore >> 24), visto = disturbo > 0 ? (int)(Math.Clamp(alfa + (Caso(x + i, y, 71) * disturbo), 0, 255) + 0.5f) : alfa;
            visto = Math.Min(visto, limite);
            if (visto != alfa)
            {
               ReadOnlySpan<float> v = rampa.Valori.AsSpan(indice * 4, 3);
               colore = RampaSfumatura.Premoltiplica((int)((v[0] * 255) + 0.5f), (int)((v[1] * 255) + 0.5f), (int)((v[2] * 255) + 0.5f), visto);
            }

            colori[i] = colore;
         }
      });
      Stendi(foglio, immagine, bagliore, ritaglio);
      GC.KeepAlive(sagoma);
   }

   //La stessa grana delle ombre, da -1 a 1: un punto del documento ha sempre la sua
   private static float Caso(int x, int y, int inizio)
   {
      float a = Frazione((y + inizio) * 0.1031f), b = Frazione((x + inizio) * 0.1031f), c = a;
      float somma = (a * (b + 33.33f)) + (b * (c + 33.33f)) + (c * (a + 33.33f));
      (a, b, c) = (a + somma, b + somma, c + somma);
      return (Frazione((a + b) * c) * 2) - 1;

      static float Frazione(float valore) => valore - MathF.Floor(valore);
   }

   private delegate void RigaDiColori(int x, int y, Span<uint> colori);

   //Un'immagine grande come la superficie; "matrice" dice quale parte del documento le tocca
   private static SKImage Dipinta(SKRectI zona, SKMatrix matrice, RigaDiColori riga)
   {
      using SKBitmap colori = new(new SKImageInfo(zona.Right, zona.Bottom, SKColorType.Bgra8888, SKAlphaType.Premul));
      int x = -(int)Math.Round(matrice.TransX), y = -(int)Math.Round(matrice.TransY);
      if (matrice.TransY == 0 && zona.Bottom > RigheStriscia)
      {
         _ = Parallel.For(0, zona.Bottom, Una);
      }
      else
      {
         for (int r = 0; r < zona.Bottom; r++)
         {
            Una(r);
         }
      }

      colori.SetImmutable();
      return SKImage.FromBitmap(colori);

      void Una(int r) => riga(x, y + r, System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(colori.GetPixelSpan().Slice(r * colori.RowBytes, zona.Right * 4)));
   }

   private static void Stendi(Foglio foglio, SKImage immagine, EffettoLivello effetto, bool ritaglio)
   {
      using SKShader colori = immagine.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, SKSamplingOptions.Default, foglio.Tela.TotalMatrix.Invert());
      Stendi(foglio, colori, effetto, ritaglio);
   }

   //L'ultimo passo di un effetto che non è una tinta unita: la trasparenza dei suoi colori vale come quella di un'ombra
   private static void Stendi(Foglio foglio, SKShader colori, EffettoLivello effetto, bool ritaglio)
   {
      SKRect zona = foglio.Tela.LocalClipBounds;
      if (effetto.Metodo == MetodoFusione.Dissolvi)
      {
         Puntini(foglio.Tela, colori, zona, effetto.Opacita, ritaglio, Sorteggio.Effetto);
         return;
      }

      //Le luci e le ombre di un rilievo guardano solo il gruppo, non quello che ha sotto
      if (!ritaglio && effetto is not ParteSmusso && ConMetodo(effetto.Metodo) && foglio.SottoAlGruppo is SKImage sotto)
      {
         StendiNelGruppo(foglio, colori, effetto.Metodo, effetto.Opacita, sotto);
         return;
      }

      using SKPaint pennello = PennelloOmbra(effetto.Metodo, effetto.Opacita, ritaglio);
      pennello.Shader = colori;
      foglio.Tela.DrawRect(zona, pennello);
   }

   //Il programma di una traccia con i colori di una sfumatura o di un pattern al posto della tinta
   private static string Programma(string programma, bool conSfumatura, bool conRiempimento) => !conSfumatura ? programma : "uniform shader tinte;\n" + programma
      .Replace(PuntiniUniti, "tratto.a * pieno > casi(p).y ? float4(tratto.rgb / tratto.a, 1.0) * forza / max(pieno, 0.00001) : float4(0.0)")
      .Replace("float4 colpo = " + TrattoUnito, "float4 tratto = float4(tinte.eval(p));\n         float4 colpo = " + (conRiempimento ? "float4(tratto.rgb / max(tratto.a, 0.00001), 1.0)" : "tratto"))
      .Replace("mescola(colpo, dietro)", conRiempimento ? "mescola(colpo, dietro, pieno * tratto.a)" : "mescola(colpo, dietro)");

   //Con i metodi in cui l'opacità agisce come riempimento lo fa anche quella dei suoi colori, che cambia da un punto all'altro
   private static string MescolaTratti(MetodoFusione metodo, bool ritaglio) => """
      float3 piena(float3 s, float parte) { return 1.0 - parte * (1.0 - s); }
      float3 media(float3 s, float parte) { return 0.5 + parte * (meta(s) - 0.5); }

      """ + Mescola(metodo, true, ritaglio)
         .Replace("float4 mescola(float4 sopra, float4 sotto)", "float4 mescola(float4 sopra, float4 sotto, float parte)")
         .Replace("float resta = pieno;", "float resta = parte; if (parte <= 0.0) { return sotto; }")
         .Replace(FormulaRiempimento(metodo), $"parte >= 1.0 ? {Formula(metodo)} : {FormulaRiempimento(metodo).Replace("piena(s)", "piena(s, parte)").Replace("media(s)", "media(s, parte)").Replace("pieno", "parte")}");
}
