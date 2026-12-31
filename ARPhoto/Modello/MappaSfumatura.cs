using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Mappa sfumatura: la luminosità di ogni punto dice quale colore della sfumatura prende, dal primo per il nero all'ultimo per il bianco. Le opacità della sfumatura non contano:
/// la trasparenza resta quella di prima
/// </summary>
/// <param name="Metodo">Come si passa da un colore all'altro</param>
/// <param name="Inverti">L'ultimo colore va alle ombre e il primo alle luci</param>
/// <param name="Dithering">L'arrotondamento a 8 bit cambia da un punto all'altro: i passaggi lenti non diventano a strisce</param>
public sealed record MappaSfumatura(Gradiente Gradiente, MetodoSfumatura Metodo = MetodoSfumatura.Uniforme, bool Inverti = false, bool Dithering = false) : RegolazioneLivello
{
   //Il posto lungo la sfumatura, da 0 a 4096, da una luminosità fra numeri interi: 30% rosso, 59% verde e 11% blu, con le frazioni di tono. I conti stanno in un float senza perdere niente
   private const string Conto = """
      uniform shader sfumatura;
      uniform float inverti;

      float3 cerca(float4 c) {
         float3 x = floor(clamp(c.rgb / max(c.a, 0.001), 0.0, 1.0) * 255.0 + 0.5);
         float posto = floor((dot(x, float3(4934.0, 9705.0, 1809.0)) + 512.0) / 1024.0);
         return float3(sfumatura.eval(float2((inverti > 0.5 ? 4096.0 - posto : posto) + 0.5, 0.5)).rgb);
      }

      """;

   private const string InFiltro = """
      half4 main(half4 c) {
         return half4(half3(floor(cerca(float4(c)) * 255.0 + 0.5) / 255.0), 1.0);
      }
      """;

   //Il rumore dipende solo dal posto: l'immagine è la stessa ogni volta che si ricompone. È lo stesso per i tre canali, così un grigio resta un grigio
   private const string ConRumore = """
      uniform shader colori;
      half4 main(float2 p) {
         float3 x = cerca(float4(colori.eval(p)));
         float2 q = floor(p);
         float rumore = fract(52.9829189 * fract(dot(q, float2(0.06711056, 0.00583715))));
         return half4(half3(floor(x * 255.0 + 0.002 + 0.996 * rumore) / 255.0), 1.0);
      }
      """;

   //Meno di così fra il tono più scuro e il più chiaro non c'è niente da stendere
   private const int ToniMinimi = 16;

   private static readonly Lazy<SKRuntimeEffect> _filtro = new(() => SKRuntimeEffect.CreateColorFilter(Conto + InFiltro, out string errori) ?? throw new InvalidOperationException(errori));
   private static readonly Lazy<SKRuntimeEffect> _conRumore = new(() => SKRuntimeEffect.CreateShader(Conto + ConRumore, out string errori) ?? throw new InvalidOperationException(errori));

   private static readonly ConditionalWeakTable<RampaSfumatura, SKImage> _immagini = [];

   /// <summary>Dal nero al bianco: toglie i colori</summary>
   public static MappaSfumatura Iniziale { get; } = new(GradientiInclusi.NeroBianco);

   /// <summary>Cambia i colori sempre: anche dal nero al bianco li toglie</summary>
   public override bool Neutra => false;

   public override RegolazioneLivello Ripristinata => Iniziale;

   /// <summary>Il posto lungo la sfumatura di un colore, da 0 a <see cref="Gradiente.Lunghezza"/></summary>
   public int Posto(SKColor colore)
   {
      int posto = ((4934 * colore.Red) + (9705 * colore.Green) + (1809 * colore.Blue) + 512) >> 10;
      return Inverti ? Gradiente.Lunghezza - posto : posto;
   }

   public override SKColorFilter Filtro()
   {
      SKRuntimeEffect programma = _filtro.Value;
      using SKRuntimeEffectUniforms numeri = Numeri(programma);
      using SKShader sfumatura = Immagine().ToRawShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp);
      using SKRuntimeEffectChildren figli = new(programma) { ["sfumatura"] = sfumatura };
      return programma.ToColorFilter(numeri, figli);
   }

   public override SKShader Applica(SKShader colori)
   {
      if (!Dithering)
      {
         return base.Applica(colori);
      }

      SKRuntimeEffect programma = _conRumore.Value;
      using SKRuntimeEffectUniforms numeri = Numeri(programma);
      using SKShader sfumatura = Immagine().ToRawShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp);
      using SKRuntimeEffectChildren figli = new(programma) { ["sfumatura"] = sfumatura, ["colori"] = colori };
      return programma.ToShader(numeri, figli);
   }

   private SKRuntimeEffectUniforms Numeri(SKRuntimeEffect programma) => new(programma) { ["inverti"] = Inverti ? 1f : 0f };

   private SKImage Immagine() => _immagini.GetValue(RampaSfumatura.Di(Gradiente, Metodo), rampa =>
   {
      float[] punti = [.. rampa.Valori];
      for (int i = 3; i < punti.Length; i += 4)
      {
         punti[i] = 1;
      }

      int quanti = punti.Length / 4;
      return SKImage.FromPixelCopy(new SKImageInfo(quanti, 1, SKColorType.RgbaF32, SKAlphaType.Opaque), MemoryMarshal.AsBytes(punti.AsSpan()), 4 * quanti * sizeof(float));
   });

   /// <summary>
   /// La stessa sfumatura stesa fra il tono più scuro e il più chiaro che ci sono: il primo colore va al primo e l'ultimo all'ultimo, e quelli in mezzo tengono le distanze.
   /// Una sfumatura a disturbo, o di un colore solo, resta com'è; e anche se i toni sono quasi tutti uguali
   /// </summary>
   /// <param name="grigi">Quanti punti ci sono per ogni luminosità</param>
   public MappaSfumatura Automatica(IReadOnlyList<double> grigi)
   {
      //Pochi punti isolati non contano
      const double Persi = 0.001;
      double tutti = grigi.Sum();
      int scuro = 0, chiaro = grigi.Count - 1;
      if (tutti <= 0 || Gradiente.Rumore is not null)
      {
         return this;
      }

      for (double sotto = grigi[scuro]; sotto <= tutti * Persi; sotto += grigi[++scuro])
      {
      }

      for (double sopra = grigi[chiaro]; sopra <= tutti * Persi; sopra += grigi[--chiaro])
      {
      }

      int primo = Gradiente.Colori[0].Posto, ultimo = Gradiente.Colori[^1].Posto;
      if (chiaro - scuro < ToniMinimi || ultimo == primo)
      {
         return this;
      }

      double da = Lungo(scuro), a = Lungo(chiaro);
      (da, a) = Inverti ? (Gradiente.Lunghezza - a, Gradiente.Lunghezza - da) : (da, a);
      return this with
      {
         Gradiente = new(Gradiente.Nome, [.. Gradiente.Colori.Select(p => p with { Posto = (int)Math.Round(da + ((p.Posto - primo) * (a - da) / (ultimo - primo))) })], Gradiente.Opacita, Gradiente.Morbidezza)
      };

      double Lungo(int tono) => (double)tono * Gradiente.Lunghezza / (grigi.Count - 1);
   }
}
