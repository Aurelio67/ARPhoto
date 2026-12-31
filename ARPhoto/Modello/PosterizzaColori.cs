using System.Collections.Concurrent;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Posterizza: ogni canale tiene solo pochi toni, alla stessa distanza fra loro, e l'immagine diventa a campiture piatte come un manifesto.
/// <paramref name="Gradini"/> dice quanti toni restano, dal nero al bianco compresi; <paramref name="Morbidezza"/> quanto è largo il passaggio da un tono al successivo: 0 netto, 100 tutto il gradino
/// </summary>
public sealed record PosterizzaColori(int Gradini, int Morbidezza = 0) : RegolazioneLivello
{
   public const int GradiniMinimi = 2, GradiniMassimi = 255, GradiniIniziali = 4, MorbidezzaMassima = 100;

   private const int Toni = 256, Massimo = Toni - 1;

   private static readonly byte[] _piena = [.. Enumerable.Repeat(byte.MaxValue, Toni)];
   private static readonly ConcurrentDictionary<PosterizzaColori, byte[]> _tabelle = new();

   //Trascinando un cursore ne nascono tante: oltre questo numero si ricomincia
   private const int TabelleRicordate = 256;

   public static PosterizzaColori Iniziali { get; } = new(GradiniIniziali);

   /// <summary>Cambia i colori sempre, anche con tutti i toni che può avere</summary>
   public override bool Neutra => false;

   public override RegolazioneLivello Ripristinata => Iniziali;

   /// <summary>Quanti colori diversi possono restare; con i passaggi morbidi non si sa, perché in mezzo ce ne sono altri</summary>
   public int? ColoriMassimi => Morbidezza == 0 ? Gradini * Gradini * Gradini : null;

   /// <summary>Gli stessi valori dentro i limiti</summary>
   public PosterizzaColori NeiLimiti() => new(Math.Clamp(Gradini, GradiniMinimi, GradiniMassimi), Math.Clamp(Morbidezza, 0, MorbidezzaMassima));

   /// <summary>Per ogni tono, da 0 a 255, quello che diventa. Vale per i tre canali</summary>
   public IReadOnlyList<byte> Tabella => Valori();

   public override SKColorFilter Filtro()
   {
      byte[] valori = Valori();
      return SKColorFilter.CreateTable(_piena, valori, valori, valori);
   }

   /// <summary>Gli stessi colori con una curva disegnata a mano, per i file che non hanno i passaggi morbidi</summary>
   public CurveTonali InCurve() => CurveTonali.Neutre with { Rgb = new CurvaCanale(null, [.. Valori().Select(v => (int)v)]) };

   private byte[] Valori()
   {
      if (_tabelle.Count > TabelleRicordate)
      {
         _tabelle.Clear();
      }

      return _tabelle.GetOrAdd(NeiLimiti(), r => [.. Enumerable.Range(0, Toni).Select(v => (byte)(r.Morbidezza == 0 ? r.Netto(v) : r.Morbido(v)))]);
   }

   //Il conto è fra numeri interi: così il bianco resta bianco con qualunque numero di gradini
   private int Netto(int tono) => tono * Gradini / Toni * Massimo / (Gradini - 1);

   //Il passaggio sta a cavallo del bordo fra due gradini, ed è una retta
   private int Morbido(int tono)
   {
      const double Appena = 1e-9;
      double posto = (tono + 0.5) * Gradini / Toni, bordo = Math.Round(posto);
      double sale = Math.Clamp(((posto - bordo) * MorbidezzaMassima / Morbidezza) + 0.5, 0, 1);
      return (int)((Math.Clamp(bordo - 1 + sale, 0, Gradini - 1) * Massimo / (Gradini - 1)) + Appena);
   }
}
