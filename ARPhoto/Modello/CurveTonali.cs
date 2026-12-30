using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Curve: per ogni tono quello che diventa, di tutti i canali insieme (<paramref name="Rgb"/>) e di ognuno. Prima cambia ogni canale da solo, poi i tre insieme, come nei <see cref="LivelliTonali"/>
/// </summary>
public sealed record CurveTonali(CurvaCanale Rgb, CurvaCanale Rosso, CurvaCanale Verde, CurvaCanale Blu) : RegolazioneLivello
{
   private static readonly byte[] _piena = [.. Enumerable.Repeat(byte.MaxValue, ToniCanale.Toni)];

   public static CurveTonali Neutre { get; } = new(CurvaCanale.Neutra, CurvaCanale.Neutra, CurvaCanale.Neutra, CurvaCanale.Neutra);

   /// <summary>Le curve nell'ordine di <see cref="CanaleToni"/></summary>
   public IReadOnlyList<CurvaCanale> Canali => [Rgb, Rosso, Verde, Blu];

   /// <summary>Solo mentre si prova: al posto dell'immagine, i punti che il primo o l'ultimo punto di un canale tagliano</summary>
   public (CanaleToni Canale, PuntoToni Punto)? Taglio { get; init; }

   public override bool Neutra => Canali.All(c => c.Equals(CurvaCanale.Neutra));

   public override RegolazioneLivello Ripristinata => Neutre;

   public static CurveTonali DaCanali(IReadOnlyList<CurvaCanale> canali) => new(canali[0], canali[1], canali[2], canali[3]);

   /// <summary>Le curve con lo stesso effetto di quei livelli</summary>
   /// <param name="mezzi">In quanti punti fra gli estremi si segue la gamma</param>
   public static CurveTonali DaLivelli(LivelliTonali livelli, int mezzi = 1) => DaCanali([.. livelli.Canali.Select(c => CurvaCanale.DaToni(c, mezzi))]);

   public CurvaCanale Di(CanaleToni canale) => canale switch
   {
      CanaleToni.Rosso => Rosso,
      CanaleToni.Verde => Verde,
      CanaleToni.Blu => Blu,
      _ => Rgb
   };

   /// <summary>Le stesse curve con quella di un canale cambiata</summary>
   public CurveTonali Con(CanaleToni canale, CurvaCanale nuova) => canale switch
   {
      CanaleToni.Rosso => this with { Rosso = nuova },
      CanaleToni.Verde => this with { Verde = nuova },
      CanaleToni.Blu => this with { Blu = nuova },
      _ => this with { Rgb = nuova }
   };

   public override SKColorFilter Filtro()
   {
      if (Taglio is (CanaleToni canale, PuntoToni punto))
      {
         ToniCanale estremi = Di(canale).Estremi();
         return PuntiTagliati.Filtro(canale, punto, punto == PuntoToni.Nero ? estremi.Nero : estremi.Bianco, c => Di(c).Tabella());
      }

      byte[] insieme = Rgb.Tabella();
      return SKColorFilter.CreateTable(_piena, Poi(Rosso), Poi(Verde), Poi(Blu));

      byte[] Poi(CurvaCanale prima) => [.. prima.Tabella().Select(v => insieme[v])];
   }

   /// <summary>Le curve con cui quel colore, com'è senza la regolazione, diventa quello di destinazione del contagocce. Dei canali restano gli estremi; la curva di tutti insieme non cambia</summary>
   public CurveTonali DalColore(PuntoToni punto, SKColor colore, OpzioniToni opzioni)
   {
      LivelliTonali estremi = new(ToniCanale.Neutro, Rosso.Estremi(), Verde.Estremi(), Blu.Estremi());
      return DaLivelli(ToniAutomatici.DalColore(estremi, punto, colore, opzioni)) with { Rgb = Rgb };
   }

   /// <summary>Le curve per un'immagine con quei toni: gli stessi estremi dei livelli automatici, e i mezzi toni con qualche punto</summary>
   public static CurveTonali Automatiche(ToniSotto toni, OpzioniToni opzioni)
   {
      const int MezziToni = 3;
      return DaLivelli(ToniAutomatici.Di(toni, opzioni), opzioni.Algoritmo == AlgoritmoToni.LuminositaContrasto ? MezziToni : 1);
   }

   #region Valori pronti

   /// <summary>I valori pronti, con la chiave del loro nome</summary>
   public static IReadOnlyList<(string Chiave, CurveTonali Valori)> Predefiniti { get; } =
   [
      ("negativoColore", Neutre with { Rosso = Curva((33, 255), (119, 127), (185, 0)), Verde = Curva((28, 255), (77, 127), (132, 0)), Blu = Curva((25, 255), (60, 127), (108, 0)) }),
      ("processoIncrociato", Neutre with
      {
         Rosso = Curva((0, 0), (64, 40), (128, 125), (175, 190), (255, 255)), Verde = Curva((0, 0), (64, 48), (97, 128), (190, 208), (255, 208)), Blu = Curva((0, 0), (59, 24), (181, 223), (255, 255))
      }),
      ("piuScuro", SoloRgb((0, 0), (130, 101), (255, 255))),
      ("aumentaContrasto", SoloRgb((0, 0), (38, 17), (212, 231), (231, 250), (255, 255))),
      ("piuChiaro", SoloRgb((0, 0), (103, 125), (255, 255))),
      ("contrastoLineare", SoloRgb((0, 0), (78, 73), (177, 182), (255, 255))),
      ("contrastoMedio", SoloRgb((0, 0), (73, 56), (163, 164), (255, 255))),
      ("negativo", SoloRgb((0, 255), (255, 0))),
      ("contrastoForte", SoloRgb((0, 0), (77, 50), (151, 153), (175, 188), (255, 255)))
   ];

   private static CurvaCanale Curva(params (int, int)[] punti) => new([.. punti.Select(p => new PuntoCurva(p.Item1, p.Item2))], null);

   private static CurveTonali SoloRgb(params (int, int)[] punti) => Neutre with { Rgb = Curva(punti) };

   #endregion
}
