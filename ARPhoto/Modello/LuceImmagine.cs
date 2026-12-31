using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Luce: sei valori per la luce di una fotografia. L'<paramref name="Esposizione"/> la cambia tutta, il <paramref name="Contrasto"/> allontana i toni da quello medio, <paramref name="Luci"/> e
/// <paramref name="Ombre"/> recuperano le zone chiare e quelle scure guardando anche i punti vicini, e <paramref name="Bianchi"/> e <paramref name="Neri"/> spostano i due estremi.
/// Alcuni guardano com'è l'immagine sotto (<see cref="ScenaLuce"/>): lo stesso valore fa più o meno, secondo la scena. I conti sono in <see cref="ContoLuce"/>
/// </summary>
/// <param name="Esposizione">In stop, con due decimali: ognuno raddoppia o dimezza la luce</param>
public sealed record LuceImmagine(double Esposizione = 0, int Contrasto = 0, int Luci = 0, int Ombre = 0, int Bianchi = 0, int Neri = 0) : RegolazioneLivello
{
   /// <summary>Fin dove arriva l'esposizione, verso il basso e verso l'alto</summary>
   public const double EsposizioneMassima = 5;

   public const int DecimaliEsposizione = 2;

   /// <summary>Fin dove arrivano gli altri valori, verso il basso e verso l'alto</summary>
   public const int Massimo = 100;

   //Uno stop vale questa luminosità, passando a Luminosità/contrasto e tornando indietro
   private const double LuminositaPerStop = 50;

   private static readonly byte[] _uguali = [.. Enumerable.Range(0, 256).Select(v => (byte)v)];
   private static readonly byte[] _piena = [.. Enumerable.Repeat(byte.MaxValue, 256)];

   public static LuceImmagine Neutre { get; } = new();

   /// <summary>I conti pronti per l'immagine che c'è sotto. Li mette <see cref="Fusione"/> quando compone: nel documento non ci sono mai</summary>
   internal ProgrammaLuce? Pronta { get; init; }

   public override bool Neutra => (Esposizione, Contrasto, Luci, Ombre, Bianchi, Neri) == (0, 0, 0, 0, 0, 0);

   public override RegolazioneLivello Ripristinata => Neutre;

   /// <summary>Quello che fa dipende da com'è l'immagine sotto. Esposizione, bianchi in giù e neri in su sono uguali per tutte</summary>
   internal bool GuardaLaScena => Contrasto != 0 || Bianchi > 0 || Neri < 0 || GuardaIVicini;

   /// <summary>Quello che fa a un punto dipende anche dai punti intorno</summary>
   internal bool GuardaIVicini => Luci != 0 || Ombre != 0;

   public LuceImmagine NeiLimiti() => new(Math.Clamp(Math.Round(Esposizione, DecimaliEsposizione, MidpointRounding.AwayFromZero), -EsposizioneMassima, EsposizioneMassima) + 0.0,
      Intero(Contrasto), Intero(Luci), Intero(Ombre), Intero(Bianchi), Intero(Neri));

   private static int Intero(int valore) => Math.Clamp(valore, -Massimo, Massimo);

   //Senza sapere com'è l'immagine valgono i conti per una scena media
   public override SKColorFilter Filtro() => Neutra ? SKColorFilter.CreateTable(_piena, _uguali, _uguali, _uguali) : (Pronta ?? new ProgrammaLuce(NeiLimiti(), ScenaLuce.Media)).Filtro();

   public override SKShader Applica(SKShader colori, SKRect quadro) => Neutra || Pronta is null ? base.Applica(colori, quadro) : Pronta.Applica(colori, quadro);

   #region Le versioni di prima

   /// <summary>La stessa luce con Luminosità/contrasto: restano l'esposizione, che diventa luminosità, e il contrasto</summary>
   public LuminositaContrasto InLuminosita(bool modoPrecedente) =>
      new LuminositaContrasto((int)Math.Round(Esposizione * LuminositaPerStop, MidpointRounding.AwayFromZero), Contrasto, modoPrecedente).NeiLimiti();

   /// <summary>Luminosità/contrasto con la luce di adesso</summary>
   public static LuceImmagine Da(LuminositaContrasto valori) => new LuceImmagine(valori.Luminosita / LuminositaPerStop, valori.Contrasto).NeiLimiti();

   #endregion

   #region Automatica

   /// <summary>
   /// I valori che portano un'immagine con quell'istogramma verso una luce equilibrata: prima l'esposizione, poi le luci e le ombre se sono tante, il contrasto se è poco, e alla fine i due estremi,
   /// perché ci siano un nero e un bianco senza perdere niente. Un'immagine di un tono solo resta com'è
   /// </summary>
   /// <param name="istogramma">Quanto pesa ogni tono di grigio, da 0 a 255</param>
   public static LuceImmagine Automatica(IReadOnlyList<double> istogramma)
   {
      const double ScartoMinimo = 0.01, MediaGiusta = 0.48, ScartoGiusto = 0.23, Chiaro = 0.85, Scuro = 0.18, Cautela = 0.7, Estremo = 0.004, QuasiBianco = 0.98, QuasiNero = 0.02;
      double somma = istogramma.Sum();
      if (somma <= 0)
      {
         return Neutre;
      }

      double[] pesi = [.. istogramma.Select(p => p / somma)];
      ScenaLuce scena = ScenaLuce.DaIstogramma(pesi);
      LuceImmagine luce = Neutre;
      double[] toni = Dopo(luce);
      double media = Media(toni), scarto = Scarto(toni);
      if (scarto < ScartoMinimo)
      {
         return Neutre;
      }

      //Una foto scura o chiara di suo resta un po' scura o un po' chiara
      double verso = MediaGiusta + ((media - MediaGiusta) * 0.45);
      double stop = Enumerable.Range(-40, 81).Select(i => i / 20.0).MinBy(e => Math.Abs(Media(Dopo(luce with { Esposizione = e })) - verso));
      luce = luce with { Esposizione = Math.Round(stop * Cautela, DecimaliEsposizione) + 0.0 };
      toni = Dopo(luce);
      luce = luce with { Luci = -Math.Min(60, (int)(Parte(t => t > Chiaro) * 150)), Ombre = Math.Min(50, (int)(Parte(t => t < Scuro) * 100)) };
      scarto = Scarto(Dopo(luce));
      luce = luce with { Contrasto = (int)Math.Clamp((ScartoGiusto - scarto) / ScartoGiusto * 60, -20, 40) };
      luce = luce with { Bianchi = Enumerable.Range(-30, 71).MinBy(w => (Math.Abs(Posto(Dopo(luce with { Bianchi = w }), 1 - Estremo) - QuasiBianco), Math.Abs(w))) };
      return luce with { Neri = Enumerable.Range(-30, 51).MinBy(b => (Math.Abs(Posto(Dopo(luce with { Neri = b }), Estremo) - QuasiNero), Math.Abs(b))) };

      double[] Dopo(LuceImmagine prova)
      {
         ContoLuce conto = new(prova, scena);
         return [.. Enumerable.Range(0, pesi.Length).Select(i => conto.Grigio(i / (pesi.Length - 1.0)))];
      }

      double Media(double[] t) => pesi.Zip(t, (p, v) => p * v).Sum();

      double Scarto(double[] t) => Media(t) is double m ? Math.Sqrt(pesi.Zip(t, (p, v) => p * (v - m) * (v - m)).Sum()) : 0;

      double Parte(Func<double, bool> quali) => pesi.Zip(toni, (p, v) => quali(v) ? p : 0).Sum();

      //I toni salgono sempre, quindi restano in ordine
      double Posto(double[] t, double parte)
      {
         double fin = 0;
         for (int i = 0; i < t.Length; i++)
         {
            fin += pesi[i];
            if (fin >= parte)
            {
               return t[i];
            }
         }

         return t[^1];
      }
   }

   #endregion
}
