using System.Collections.Concurrent;
using System.Text.Json.Serialization;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>Verso quali colori si spostano i toni di una fascia: ogni valore va da un colore al suo opposto, dal ciano al rosso, dal magenta al verde e dal giallo al blu</summary>
public readonly record struct SpostamentoColori(int Rosso, int Verde, int Blu)
{
   public const int Massimo = 100;

   [JsonIgnore]
   public bool Neutro => this == default;

   /// <summary>Gli stessi valori dentro i limiti</summary>
   public SpostamentoColori NeiLimiti() => new(Entro(Rosso), Entro(Verde), Entro(Blu));

   /// <summary>Rosso, verde e blu: 0, 1 e 2</summary>
   public int this[int canale] => canale switch { 0 => Rosso, 1 => Verde, _ => Blu };

   private static int Entro(int valore) => Math.Clamp(valore, -Massimo, Massimo);
}

/// <summary>
/// Bilanciamento colore: sposta verso un colore o il suo opposto le ombre, i mezzi toni e le luci. Ogni canale cambia per conto suo, come con i livelli tonali
/// (<see cref="ToniCanale"/>): le ombre ne spostano il nero, le luci il bianco, i mezzi toni la gamma.
/// <paramref name="MantieniLuminosita"/> tiene ferma la luce: conta quanto un canale va più in là degli altri, e tre valori uguali non cambiano niente
/// </summary>
public sealed record BilanciamentoColore(SpostamentoColori Ombre, SpostamentoColori Mezzitoni, SpostamentoColori Luci, bool MantieniLuminosita = true) : RegolazioneLivello
{
   private const int Canali = 3;

   //Ogni tabella serve a molti valori: oltre questo numero si ricomincia
   private const int TabelleRicordate = 4096;

   private static readonly byte[] _piena = [.. Enumerable.Repeat(byte.MaxValue, ToniCanale.Toni)];
   private static readonly byte[] _uguale = [.. Enumerable.Range(0, ToniCanale.Toni).Select(v => (byte)v)];
   private static readonly ConcurrentDictionary<(int Nero, int Mezzi, int Bianco), byte[]> _tabelle = new();

   public static BilanciamentoColore Neutri { get; } = new(default, default, default);

   public override bool Neutra => Enumerable.Range(0, Canali).All(c => Toni(c) == (0, 0, ToniCanale.Massimo));

   public override RegolazioneLivello Ripristinata => Neutri;

   public SpostamentoColori Di(FasciaToni fascia) => fascia switch
   {
      FasciaToni.Ombre => Ombre,
      FasciaToni.Luci => Luci,
      _ => Mezzitoni
   };

   /// <summary>Gli stessi valori con quelli di una fascia cambiati</summary>
   public BilanciamentoColore Con(FasciaToni fascia, SpostamentoColori valori) => fascia switch
   {
      FasciaToni.Ombre => this with { Ombre = valori.NeiLimiti() },
      FasciaToni.Luci => this with { Luci = valori.NeiLimiti() },
      _ => this with { Mezzitoni = valori.NeiLimiti() }
   };

   public BilanciamentoColore NeiLimiti() => this with { Ombre = Ombre.NeiLimiti(), Mezzitoni = Mezzitoni.NeiLimiti(), Luci = Luci.NeiLimiti() };

   public override SKColorFilter Filtro() => SKColorFilter.CreateTable(_piena, Tabella(0), Tabella(1), Tabella(2));

   /// <summary>Che cosa diventa un colore</summary>
   public SKColor Cambiato(SKColor colore) => new(Tabella(0)[colore.Red], Tabella(1)[colore.Green], Tabella(2)[colore.Blue], colore.Alpha);

   #region Tabelle

   private byte[] Tabella(int canale) => Tabella(Toni(canale));

   /// <summary>Il nero, i mezzi toni e il bianco di un canale: i mezzi toni sono la gamma, in centesimi di raddoppio</summary>
   private (int Nero, int Mezzi, int Bianco) Toni(int canale)
   {
      int ombre = Ombre[canale], mezzi = Mezzitoni[canale], luci = Luci[canale];
      return MantieniLuminosita
         //Il canale che va più in là non si muove, gli altri scendono (ombre) o salgono (luci) di quanto restano indietro; i mezzi toni si contano dal centro fra il più alto e il più basso
         ? (Alto(Ombre) - ombre, mezzi - ((Alto(Mezzitoni) + Basso(Mezzitoni)) / 2), ToniCanale.Massimo - (luci - Basso(Luci)))
         //Le ombre scuriscono e le luci schiariscono fino in fondo; dall'altra parte muovono solo i mezzi toni
         : (Math.Max(0, -ombre), mezzi + ((ombre + luci) / 2), ToniCanale.Massimo - Math.Max(0, luci));
   }

   private static int Alto(SpostamentoColori v) => Math.Max(v.Rosso, Math.Max(v.Verde, v.Blu));

   private static int Basso(SpostamentoColori v) => Math.Min(v.Rosso, Math.Min(v.Verde, v.Blu));

   private static byte[] Tabella((int Nero, int Mezzi, int Bianco) toni)
   {
      if (toni == (0, 0, ToniCanale.Massimo))
      {
         return _uguale;
      }

      if (_tabelle.Count > TabelleRicordate)
      {
         _tabelle.Clear();
      }

      return _tabelle.GetOrAdd(toni, t => t.Bianco - t.Nero < ToniCanale.Distanza
         //Nero e bianco si sono incontrati: non resta che un gradino
         ? [.. Enumerable.Range(0, ToniCanale.Toni).Select(v => v >= t.Bianco ? byte.MaxValue : byte.MinValue)]
         : new ToniCanale(t.Nero, Gamma(t.Mezzi), t.Bianco).Tabella());
   }

   //Con due decimali, come quella dei livelli tonali
   private static double Gamma(int mezzi) => Math.Floor((Math.Pow(2, mezzi / 100.0) * 100) + 0.5) / 100;

   #endregion

   #region Contagocce e automatica

   //Oltre questa differenza fra i canali un grigio si vede ancora colorato
   private const int QuasiGrigio = 3;

   //Da soli i valori non vanno troppo lontano: un colore così forte non è una dominante
   private const int MassimoAutomatico = 50;

   /// <summary>La fascia che cambia un contagocce</summary>
   public static FasciaToni Fascia(PuntoToni punto) => punto switch
   {
      PuntoToni.Nero => FasciaToni.Ombre,
      PuntoToni.Bianco => FasciaToni.Luci,
      _ => FasciaToni.Mezzitoni
   };

   /// <summary>Gli stessi valori, con quelli di una fascia che fanno diventare grigio un colore tenendo conto delle altre due. null se quella fascia da sola non ci arriva</summary>
   public BilanciamentoColore? SenzaDominante(FasciaToni fascia, SKColor colore)
   {
      if (Scarto(Cambiato(colore)) <= 1)
      {
         return this;
      }

      BilanciamentoColore? trovata = Cerca(fascia, colore, SpostamentoColori.Massimo);
      return trovata is not null && Scarto(trovata.Cambiato(colore)) <= QuasiGrigio ? trovata : null;
   }

   /// <summary>I valori che tolgono la dominante: rendono grigio il colore medio dei punti quasi grigi, un po' per fascia. Una fascia con pochi di quei punti resta ferma</summary>
   /// <param name="grigi">Il colore medio dei punti quasi grigi scuri, di mezzo e chiari; null = ce ne sono troppo pochi</param>
   public static BilanciamentoColore Automatica(IReadOnlyList<SKColor?> grigi, bool mantieniLuminosita)
   {
      const int Giri = 3;
      BilanciamentoColore valori = Neutri with { MantieniLuminosita = mantieniLuminosita };
      //Ogni fascia sposta un po' anche le altre: dopo qualche giro si fermano tutte
      for (int giro = 0; giro < Giri; giro++)
      {
         foreach (FasciaToni fascia in new[] { FasciaToni.Ombre, FasciaToni.Luci, FasciaToni.Mezzitoni })
         {
            if (grigi[(int)fascia] is SKColor colore)
            {
               valori = valori.Con(fascia, default) is BilanciamentoColore senza && Scarto(senza.Cambiato(colore)) <= 1 ? senza : valori.Cerca(fascia, colore, MassimoAutomatico) ?? valori;
            }
         }
      }

      return valori;
   }

   private static int Scarto(SKColor c) => Math.Max(c.Red, Math.Max(c.Green, c.Blue)) - Math.Min(c.Red, Math.Min(c.Green, c.Blue));

   //Per ogni grigio a cui si può arrivare, il valore di ogni canale che ci va più vicino; fra tutti vince il meno colorato, poi il più vicino alla luce che c'era, poi quello con i valori più piccoli
   private BilanciamentoColore? Cerca(FasciaToni fascia, SKColor colore, int limite)
   {
      const double PesoColore = 20, PesoValori = 0.05;
      int[] entra = [colore.Red, colore.Green, colore.Blue];
      SKColor adesso = Con(fascia, default).Cambiato(colore);
      double luce = (0.3 * adesso.Red) + (0.59 * adesso.Green) + (0.11 * adesso.Blue);
      //Mantenendo la luminosità le ombre possono solo scurire, le luci solo schiarire, e un canale resta fermo
      bool solo = MantieniLuminosita && fascia != FasciaToni.Mezzitoni;
      int da = !solo ? -limite : fascia == FasciaToni.Ombre ? -2 * limite : 0, a = !solo ? limite : fascia == FasciaToni.Ombre ? 0 : 2 * limite;
      BilanciamentoColore fermo = Con(fascia, default);
      int[][] esce = [.. Enumerable.Range(0, Canali).Select(c =>
      {
         (int nero, int mezzi, int bianco) = fermo.Toni(c);
         return Enumerable.Range(da, a - da + 1).Select(v => (int)Tabella(Spostati(v, c, nero, mezzi, bianco))[entra[c]]).ToArray();
      })];
      BilanciamentoColore? migliore = null;
      double minimo = double.MaxValue;
      for (int grigio = 0; grigio < ToniCanale.Toni; grigio++)
      {
         int[] scelti = [.. esce.Select(e => Vicino(e, grigio))];
         int centro = (scelti.Max() + scelti.Min()) / 2;
         if (MantieniLuminosita && !(solo ? scelti.Any(v => v == 0) : Math.Abs(centro) <= QuasiGrigio))
         {
            continue;
         }

         //Lo stesso risultato con numeri dentro i limiti, e per i mezzi toni con lo zero in mezzo
         int sposta = !solo ? MantieniLuminosita ? -centro : 0 : fascia == FasciaToni.Ombre ? Math.Max(0, -limite - scelti.Min()) : Math.Min(0, limite - scelti.Max());
         BilanciamentoColore prova = Con(fascia, new(scelti[0] + sposta, scelti[1] + sposta, scelti[2] + sposta));
         double errore = (Scarto(prova.Cambiato(colore)) * PesoColore) + Math.Abs(grigio - luce) + (scelti.Sum(Math.Abs) * PesoValori);
         if (errore < minimo)
         {
            (minimo, migliore) = (errore, prova);
         }
      }

      return migliore;

      (int, int, int) Spostati(int v, int c, int nero, int mezzi, int bianco) => fascia == FasciaToni.Mezzitoni ? (nero, mezzi + v, bianco)
         : MantieniLuminosita ? fascia == FasciaToni.Ombre ? (-v, mezzi, bianco) : (nero, mezzi, ToniCanale.Massimo - v)
         : Con(fascia, new(v, v, v)).Toni(c);

      //Fra i valori che danno lo stesso risultato, il più piccolo
      int Vicino(int[] uscite, int grigio)
      {
         int scelto = 0, distanza = int.MaxValue;
         for (int i = 0; i < uscite.Length; i++)
         {
            int d = Math.Abs(uscite[i] - grigio);
            if (d < distanza || (d == distanza && Math.Abs(i + da) < Math.Abs(scelto)))
            {
               (scelto, distanza) = (i + da, d);
            }
         }

         return scelto;
      }
   }

   #endregion

   /// <summary>I valori pronti, con la chiave del loro nome</summary>
   public static IReadOnlyList<(string Chiave, BilanciamentoColore Valori)> Predefiniti { get; } =
   [
      ("caldo", Neutri with { Mezzitoni = new(20, 0, -20) }),
      ("freddo", Neutri with { Mezzitoni = new(-20, 0, 20) }),
      ("ombreFredde", Neutri with { Ombre = new(-15, 0, 15), Luci = new(15, 0, -15) }),
      ("ombreCalde", Neutri with { Ombre = new(15, 0, -15), Luci = new(-15, 0, 15) }),
      ("menoVerde", Neutri with { Mezzitoni = new(0, -20, 0) }),
      ("menoMagenta", Neutri with { Mezzitoni = new(0, 20, 0) })
   ];
}
