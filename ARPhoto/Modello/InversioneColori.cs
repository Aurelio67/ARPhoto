using System.Collections.Concurrent;
using ARPhoto.Enums;
using ARPhoto.Servizi;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Inverti: ogni colore diventa il suo contrario, tutto intero o solo in parte (<paramref name="Parte"/>). Non ha una forza: per invertire di meno si abbassa l'opacità del livello.
/// Rovesciare tutto è come rovesciare la luminosità e poi i colori
/// </summary>
public sealed record InversioneColori(ParteInvertita Parte = ParteInvertita.Tutto) : RegolazioneLivello
{
   private const int Massimo = byte.MaxValue;

   //La luminosità di un colore sta a metà fra il canale più chiaro e il più scuro. "giro" vale 1 se si rovescia la luminosità, 0 se si rovesciano i colori
   private const string Conto = """
      uniform float giro;
      half4 main(half4 c) {
         float3 x = clamp(float3(c.rgb) / max(float(c.a), 0.001), 0.0, 1.0);
         float estremi = max(x.r, max(x.g, x.b)) + min(x.r, min(x.g, x.b));
         x = giro > 0.5 ? x + 1.0 - estremi : estremi - x;
         return half4(half3(clamp(x, 0.0, 1.0)), 1.0);
      }
      """;

   private static readonly Lazy<SKRuntimeEffect> _programma = new(() =>
      SKRuntimeEffect.CreateColorFilter(Conto, out string errori) ?? throw new InvalidOperationException(errori));

   private static readonly byte[] _rovescio = [.. Enumerable.Range(0, Massimo + 1).Select(v => (byte)(Massimo - v))];
   private static readonly byte[] _piena = [.. Enumerable.Repeat(byte.MaxValue, Massimo + 1)];

   private static readonly ConcurrentDictionary<(ParteInvertita, string), TabellaColori> _tabelle = new();

   /// <summary>Si rovescia tutto</summary>
   public static InversioneColori Tutto { get; } = new();

   /// <summary>Cambia i colori sempre, anche appena creata</summary>
   public override bool Neutra => false;

   public override RegolazioneLivello Ripristinata => Tutto;

   /// <summary>Che cosa diventa un colore</summary>
   public SKColor Cambiato(SKColor colore)
   {
      int estremi = Math.Max(colore.Red, Math.Max(colore.Green, colore.Blue)) + Math.Min(colore.Red, Math.Min(colore.Green, colore.Blue));
      return new(Uno(colore.Red), Uno(colore.Green), Uno(colore.Blue));

      byte Uno(int v) => (byte)(Parte switch
      {
         ParteInvertita.Luminosita => v + Massimo - estremi,
         ParteInvertita.Colori => estremi - v,
         _ => Massimo - v
      });
   }

   public override SKColorFilter Filtro()
   {
      if (Parte == ParteInvertita.Tutto)
      {
         return SKColorFilter.CreateTable(_piena, _rovescio, _rovescio, _rovescio);
      }

      using SKRuntimeEffectUniforms numeri = new(_programma.Value) { ["giro"] = Parte == ParteInvertita.Luminosita ? 1f : 0f };
      return _programma.Value.ToColorFilter(numeri);
   }

   /// <summary>
   /// Gli stessi colori in una tabella, per i file che non hanno un'inversione a metà. Fra due nodi il conto è una retta in ogni tetraedro (il canale più chiaro e il più scuro non cambiano), quindi
   /// la tabella non perde niente anche se ha pochi nodi
   /// </summary>
   /// <param name="nome">Il nome della tabella nel file</param>
   public TabellaColori InTabella(string nome) => _tabelle.GetOrAdd((Parte, nome), _ =>
   {
      const int Lato = 9;
      ContenutoTabella contenuto = ContenutoTabella.Di(Lato, (r, g, b) =>
      {
         double estremi = Math.Max(r, Math.Max(g, b)) + Math.Min(r, Math.Min(g, b));
         return Parte switch
         {
            ParteInvertita.Luminosita => (r + 1 - estremi, g + 1 - estremi, b + 1 - estremi),
            ParteInvertita.Colori => (estremi - r, estremi - g, estremi - b),
            _ => (1 - r, 1 - g, 1 - b)
         };
      });
      return new(nome, FormatoTabella.Cube, "inversione:" + Parte + ":" + nome, () => contenuto, () => FileTabelle.InCube(nome, contenuto));
   });
}
