using System.Collections.Concurrent;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Esposizione: i colori si trasformano in quantità di luce, come sul sensore di una fotocamera, si cambiano e tornano colori.
/// <paramref name="Esposizione"/> moltiplica la luce, uno stop il doppio o la metà, e pesa sulle luci; <paramref name="Spostamento"/> ne somma un po' a tutti i punti, e si vede
/// soprattutto nelle ombre; <paramref name="Gamma"/> muove i mezzi toni (sopra 1 schiarisce)
/// </summary>
public sealed record EsposizioneLuce(double Esposizione, double Spostamento, double Gamma) : RegolazioneLivello
{
   public const double EsposizioneMassima = 20, SpostamentoMassimo = 0.5;

   public const int DecimaliEsposizione = 2, DecimaliSpostamento = 4;

   /// <summary>La luce di un grigio medio, quella su cui si regolano gli esposimetri</summary>
   public const double GrigioMedio = 0.18;

   private const int Toni = 256, Massimo = Toni - 1;

   /// <summary>La potenza che lega un colore alla sua luce, scritta come nei profili colore: circa 2,2</summary>
   public const double Curva = 563.0 / 256;

   //Per tornare ai colori si legge fra due di questi passi: vicino al nero la salita è una retta, non una potenza quasi verticale
   private const int Passi = 4096;

   private static readonly double[] _luce = [.. Enumerable.Range(0, Toni).Select(v => Math.Pow(v / (double)Massimo, Curva))];
   private static readonly double[] _colore = [.. Enumerable.Range(0, Passi + 1).Select(i => Math.Pow(i / (double)Passi, 1 / Curva))];
   private static readonly byte[] _piena = [.. Enumerable.Repeat(byte.MaxValue, Toni)];
   private static readonly ConcurrentDictionary<EsposizioneLuce, byte[]> _tabelle = new();

   //Trascinando un cursore ne nascono tante: oltre questo numero si ricomincia
   private const int TabelleRicordate = 256;

   public static EsposizioneLuce Neutre { get; } = new(0, 0, 1);

   public override bool Neutra => this == Neutre;

   public override RegolazioneLivello Ripristinata => Neutre;

   /// <summary>Gli stessi valori dentro i limiti e con i loro decimali; quelli che non sono numeri tornano come all'inizio</summary>
   public EsposizioneLuce NeiLimiti() => new(Entro(Esposizione, EsposizioneMassima, DecimaliEsposizione), Entro(Spostamento, SpostamentoMassimo, DecimaliSpostamento), ToniCanale.ConGamma(Gamma));

   //Più zero toglie il segno allo zero negativo
   private static double Entro(double valore, double massimo, int decimali) =>
      double.IsNaN(valore) ? 0 : Math.Round(Math.Clamp(valore, -massimo, massimo), decimali, MidpointRounding.AwayFromZero) + 0.0;

   /// <summary>Per ogni tono, da 0 a 255, quello che diventa. Vale per i tre canali</summary>
   public IReadOnlyList<byte> Tabella => Valori();

   public override SKColorFilter Filtro()
   {
      byte[] valori = Valori();
      return SKColorFilter.CreateTable(_piena, valori, valori, valori);
   }

   private byte[] Valori()
   {
      if (_tabelle.Count > TabelleRicordate)
      {
         _tabelle.Clear();
      }

      return _tabelle.GetOrAdd(NeiLimiti(), r => r.Neutra ? [.. Enumerable.Range(0, Toni).Select(v => (byte)v)] : r.Calcolata());
   }

   private byte[] Calcolata()
   {
      double volte = Math.Pow(2, Esposizione), potenza = 1 / Gamma;
      byte[] tabella = new byte[Toni];
      for (int v = 0; v < Toni; v++)
      {
         double posto = Math.Pow(Math.Clamp((_luce[v] * volte) + Spostamento, 0, 1), potenza) * Passi;
         int passo = Math.Min((int)posto, Passi - 1);
         tabella[v] = (byte)Math.Floor(((_colore[passo] + ((_colore[passo + 1] - _colore[passo]) * (posto - passo))) * Massimo) + 0.5);
      }

      return tabella;
   }

   #region Contagocce e automatica

   /// <summary>
   /// Gli stessi valori, con quello che porta un colore dove dice il contagocce: il nero cambia lo spostamento finché il suo canale più scuro è nero, il bianco l'esposizione finché il suo canale
   /// più chiaro è bianco, il grigio l'esposizione finché è luminoso come un grigio medio. Tengono conto degli altri due valori. null se non si può: un colore senza luce non si schiarisce moltiplicando
   /// </summary>
   public EsposizioneLuce? DalColore(PuntoToni punto, SKColor colore)
   {
      double rosso = _luce[colore.Red], verde = _luce[colore.Green], blu = _luce[colore.Blue];
      switch (punto)
      {
         case PuntoToni.Nero:
            //Per difetto: arrotondando all'altro valore il punto resterebbe quasi nero
            return (this with { Spostamento = Tondo(-Math.Min(rosso, Math.Min(verde, blu)) * Math.Pow(2, Esposizione), DecimaliSpostamento, Math.Floor) }).NeiLimiti();
         case PuntoToni.Bianco:
            return Con(1, Math.Max(rosso, Math.Max(verde, blu)), Math.Ceiling);
         default:
            //Quanto pesa ogni canale nella luce che si vede
            return Con(Math.Pow(GrigioMedio, Gamma), (0.2225 * rosso) + (0.7169 * verde) + (0.0606 * blu), Math.Round);
      }

      //L'esposizione che porta quella luce a un valore, prima della gamma
      EsposizioneLuce? Con(double verso, double luce, Func<double, double> come) => luce <= 0 || verso <= Spostamento ? null
         : (this with { Esposizione = Tondo(Math.Log2((verso - Spostamento) / luce), DecimaliEsposizione, come) }).NeiLimiti();

      static double Tondo(double valore, int decimali, Func<double, double> come) => come(valore * Math.Pow(10, decimali)) / Math.Pow(10, decimali);
   }

   /// <summary>
   /// L'esposizione che porta la luce media dell'immagine a un grigio medio, senza bruciare più di un punto su cento; spostamento e gamma tornano quelli di partenza. Un'immagine tutta nera resta com'è
   /// </summary>
   public static EsposizioneLuce Automatica(ToniSotto toni)
   {
      const double Bruciati = 0.01, Buio = 1.0 / Passi;
      double somma = toni.Grigi.Sum();
      if (somma <= 0 || toni.Grigi[0] >= somma)
      {
         return Neutre;
      }

      //La media dei logaritmi: una lampada in una stanza buia non conta più della stanza
      double media = Math.Exp(Enumerable.Range(0, Toni).Sum(v => toni.Grigi[v] * Math.Log(_luce[v] + Buio)) / somma) - Buio, giusta = Math.Log2(GrigioMedio / Math.Max(media, Buio));
      int chiaro = toni.Canali.Max(canale => TonoChiaro(canale, somma * Bruciati));
      double senzaBruciare = chiaro > 0 ? Math.Max(0, -Math.Log2(_luce[chiaro])) : 0;
      return (Neutre with { Esposizione = Math.Min(giusta, senzaBruciare) }).NeiLimiti();

      //Il tono sopra il quale resta solo quel peso
      static int TonoChiaro(double[] canale, double peso)
      {
         double sopra = 0;
         for (int v = Massimo; v > 0; v--)
         {
            sopra += canale[v];
            if (sopra > peso)
            {
               return v;
            }
         }

         return 0;
      }
   }

   #endregion

   /// <summary>I valori pronti, con la chiave del loro nome</summary>
   public static IReadOnlyList<(string Chiave, EsposizioneLuce Valori)> Predefiniti { get; } =
   [
      ("menoUno", new(-1, 0, 1)),
      ("menoDue", new(-2, 0, 1)),
      ("piuUno", new(1, 0, 1)),
      ("piuDue", new(2, 0, 1))
   ];
}
