using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text;
using SkiaSharp;

namespace ARPhoto.Modello.Ocio;

/// <summary>Un <see cref="ContoPronto"/> per Skia: il programma si scrive dai suoi passi, e quelli con gli stessi passi usano lo stesso</summary>
internal static class ProgrammaOcio
{
   private const string InFiltro = """
      half4 main(half4 c) {
         float3 x = conto(clamp(float3(c.rgb) / max(float(c.a), 0.001), 0.0, 1.0));
         return half4(half3(floor(x * 255.0 + 0.5) / 255.0), 1.0);
      }
      """;

   //Lo stesso rumore di Ricerca colore: dipende solo dal posto, e un grigio resta un grigio
   private const string ConRumore = """
      uniform shader colori;
      half4 main(float2 p) {
         float4 c = float4(colori.eval(p));
         float3 x = conto(clamp(c.rgb / max(c.a, 0.001), 0.0, 1.0));
         float2 q = floor(p);
         float rumore = fract(52.9829189 * fract(dot(q, float2(0.06711056, 0.00583715))));
         return half4(half3(floor(x * 255.0 + 0.002 + 0.996 * rumore) / 255.0), 1.0);
      }
      """;

   private static readonly ConcurrentDictionary<string, SKRuntimeEffect> _programmi = new();

   public static SKColorFilter Filtro(ContoPronto conto)
   {
      SKRuntimeEffect programma = Programma(conto, conRumore: false);
      using SKRuntimeEffectUniforms numeri = Numeri(programma, conto);
      using SKRuntimeEffectChildren figli = Figli(programma, conto);
      return programma.ToColorFilter(numeri, figli);
   }

   public static SKShader Applica(ContoPronto conto, SKShader colori)
   {
      SKRuntimeEffect programma = Programma(conto, conRumore: true);
      using SKRuntimeEffectUniforms numeri = Numeri(programma, conto);
      using SKRuntimeEffectChildren figli = Figli(programma, conto);
      figli["colori"] = colori;
      return programma.ToShader(numeri, figli);
   }

   private static SKRuntimeEffectUniforms Numeri(SKRuntimeEffect programma, ContoPronto conto)
   {
      SKRuntimeEffectUniforms numeri = new(programma);
      foreach ((PassoConto passo, int i) in conto.Passi.Select((p, i) => (p, i)))
      {
         switch (passo)
         {
            case PassoMatrice { Matrice: OperazioneMatrice m }:
               //Prima le colonne
               numeri["m" + i] = Enumerable.Range(0, 9).Select(k => (float)m.Numeri[(k % 3 * 3) + (k / 3)]).ToArray();
               numeri["s" + i] = m.Somma.Select(v => (float)v).ToArray();
               break;
            case PassoCurva { Prima: false } c:
               numeri["l" + i] = new[] { (float)c.Meno, (float)c.Piu };
               break;
         }
      }

      return numeri;
   }

   private static SKRuntimeEffectChildren Figli(SKRuntimeEffect programma, ContoPronto conto)
   {
      SKRuntimeEffectChildren figli = new(programma);
      foreach ((PassoConto passo, int i) in conto.Passi.Select((p, i) => (p, i)).Where(p => p.p is not PassoMatrice))
      {
         figli["f" + i] = Immagine(passo).ToRawShader();
      }

      return figli;
   }

   private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<PassoConto, SKImage> _immagini = [];

   private static SKImage Immagine(PassoConto passo) => _immagini.GetValue(passo, p => p switch
   {
      PassoCurva c => Immagine(PassoCurva.Punti, 1, i => (c.Valori[0][i], c.Valori[1][i], c.Valori[2][i])),
      PassoGriglia g => Immagine(g.Lato * g.Lato, g.Lato, i => (g.Nodi[i * 3], g.Nodi[(i * 3) + 1], g.Nodi[(i * 3) + 2])),
      _ => throw new InvalidOperationException()
   });

   private static SKImage Immagine(int larga, int alta, Func<int, (float R, float G, float B)> colore)
   {
      float[] punti = new float[larga * alta * 4];
      _ = Parallel.For(0, alta, y =>
      {
         for (int i = y * larga; i < (y + 1) * larga; i++)
         {
            (punti[i * 4], punti[(i * 4) + 1], punti[(i * 4) + 2]) = colore(i);
            punti[(i * 4) + 3] = 1;
         }
      });
      SKImageInfo misure = new(larga, alta, SKColorType.RgbaF32, SKAlphaType.Opaque);
      GCHandle fermo = GCHandle.Alloc(punti, GCHandleType.Pinned);
      try
      {
         return SKImage.FromPixelCopy(misure, fermo.AddrOfPinnedObject(), misure.RowBytes);
      }
      finally
      {
         fermo.Free();
      }
   }

   private static SKRuntimeEffect Programma(ContoPronto conto, bool conRumore)
   {
      StringBuilder prima = new(), passi = new();
      foreach ((PassoConto passo, int i) in conto.Passi.Select((p, i) => (p, i)))
      {
         switch (passo)
         {
            case PassoMatrice:
               _ = prima.AppendLine($"uniform float3x3 m{i};\nuniform float3 s{i};");
               _ = passi.AppendLine($"x = m{i} * x + s{i};");
               break;
            case PassoCurva c:
               _ = prima.AppendLine($$"""
                  uniform shader f{{i}};
                  float3 curva{{i}}(float3 t) {
                     float3 i = min(floor(t), {{PassoCurva.Punti - 2}}.0), f = t - i, da, a;
                     da = float3(f{{i}}.eval(float2(i.r + 0.5, 0.5)).r, f{{i}}.eval(float2(i.g + 0.5, 0.5)).g, f{{i}}.eval(float2(i.b + 0.5, 0.5)).b);
                     a = float3(f{{i}}.eval(float2(i.r + 1.5, 0.5)).r, f{{i}}.eval(float2(i.g + 1.5, 0.5)).g, f{{i}}.eval(float2(i.b + 1.5, 0.5)).b);
                     return da + f * (a - da);
                  }
                  """);
               if (c.Prima)
               {
                  _ = passi.AppendLine($"x = curva{i}(clamp(x, 0.0, 1.0) * {PassoCurva.Punti - 1}.0);");
               }
               else
               {
                  _ = prima.AppendLine($"uniform float2 l{i};");
                  _ = passi.AppendLine($"x = curva{i}({PassoCurva.Meta}.0 + {PassoCurva.Meta}.0 * sqrt(sqrt(min(max(x / l{i}.y, -x / l{i}.x), 1.0))) * sign(x));");
               }

               break;
            case PassoGriglia g:
               _ = prima.AppendLine($$"""
                  uniform shader f{{i}};
                  float3 nodo{{i}}(float3 i) { return float3(f{{i}}.eval(float2(i.g * {{g.Lato}}.0 + i.b + 0.5, i.r + 0.5)).rgb); }
                  float3 griglia{{i}}(float3 x) {
                     float3 t = clamp(x, 0.0, 1.0) * {{g.Lato - 1}}.0, i = min(floor(t), {{g.Lato - 2}}.0), f = t - i;
                     float3 g = step(f.yzx, f), l = 1.0 - g, primo = min(g, l.zxy), secondo = max(g, l.zxy);
                     float alto = max(f.r, max(f.g, f.b)), basso = min(f.r, min(f.g, f.b)), mezzo = f.r + f.g + f.b - alto - basso;
                     return (1.0 - alto) * nodo{{i}}(i) + (alto - mezzo) * nodo{{i}}(i + primo) + (mezzo - basso) * nodo{{i}}(i + secondo) + basso * nodo{{i}}(i + 1.0);
                  }
                  """);
               _ = passi.AppendLine($"x = griglia{i}(x);").AppendLine(g.Radice switch { 2 => "x = x * abs(x);", 4 => "x = x * x * x * x * sign(x);", _ => string.Empty });
               break;
         }
      }

      string testo = $"{prima}float3 conto(float3 x) {{\n{passi}return clamp(x, 0.0, 1.0);\n}}\n" + (conRumore ? ConRumore : InFiltro);
      return _programmi.GetOrAdd(testo, t => (conRumore ? SKRuntimeEffect.CreateShader(t, out string errori) : SKRuntimeEffect.CreateColorFilter(t, out errori)) ?? throw new InvalidOperationException(errori));
   }
}
