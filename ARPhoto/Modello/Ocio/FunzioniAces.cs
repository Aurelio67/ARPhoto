namespace ARPhoto.Modello.Ocio;

/// <summary>I conti di ACES 1 che non si scrivono con matrici e curve, e quello della luce d'ambiente di Rec.2100. Ognuno ha il suo contrario</summary>
public sealed class FunzioneAces(FunzioneAces.Tipo tipo, double[] numeri, bool contraria = false) : OperazioneColore
{
   /// <summary>Quale conto</summary>
   public enum Tipo
   {
      /// <summary>Un alone sui colori scuri e saturi (ACES 1.0)</summary>
      Alone10,

      /// <summary>Lo stesso delle prime versioni</summary>
      Alone03,

      /// <summary>I rossi più scuri e meno accesi (ACES 1.0)</summary>
      Rossi10,

      /// <summary>Lo stesso delle prime versioni, che tiene ferma la tinta</summary>
      Rossi03,

      /// <summary>Dalla sala buia a un ambiente poco illuminato</summary>
      BuioPenombra,

      /// <summary>I colori fuori dallo spazio di lavoro rientrano (ACES 1.3)</summary>
      Rientro13,

      /// <summary>La luce dell'ambiente nella visione HLG</summary>
      Ambiente
   }

   private const double Zero = 1e-10, RumoreSaturazione = 1e-2, PernoRossi = 0.03;

   //Rientro: limiti e soglie di ciano, magenta e giallo, e la potenza
   private readonly double[] _scala = tipo != Tipo.Rientro13 ? [] : numeri.Length == 7
      ? [.. Enumerable.Range(0, 3).Select(i => (numeri[i] - numeri[i + 3]) / Math.Pow(Math.Pow((1 - numeri[i + 3]) / (numeri[i] - numeri[i + 3]), -numeri[6]) - 1, 1 / numeri[6]))]
      : throw new InvalidDataException("Il rientro dei colori non ha i numeri che dovrebbe");

   private readonly double _gamma = tipo != Tipo.Ambiente ? 0 : numeri.Length == 1 && numeri[0] > 0 ? numeri[0] : throw new InvalidDataException("L'ambiente non ha il numero che dovrebbe");

   public override OperazioneColore Inversa() => new FunzioneAces(tipo, numeri, !contraria);

   public override Colore Applica(Colore c) => tipo switch
   {
      Tipo.Alone10 => Alone(c, 0.05, 0.08),
      Tipo.Alone03 => Alone(c, 0.075, 0.1),
      Tipo.Rossi10 => Rossi(c, 0.18, 1.6976527263135504, conTinta: false),
      Tipo.Rossi03 => Rossi(c, 0.15, 1.9098593171027443, conTinta: true),
      Tipo.BuioPenombra => c.Per(Math.Pow(Math.Max(Zero, (0.27222871678091454 * c.R) + (0.67408176581114831 * c.G) + (0.053689517407937051 * c.B)), (contraria ? 1.0192640913260627 : 0.9811) - 1)),
      Tipo.Rientro13 => Rientro(c),
      _ => Ambientato(c)
   };

   private Colore Ambientato(Colore c)
   {
      double luce = Math.Abs((0.2627 * c.R) + (0.678 * c.G) + (0.0593 * c.B)), minima = contraria ? Math.Pow(1e-4, _gamma) : 1e-4;
      return c.Per(Math.Pow(Math.Max(minima, luce), (contraria ? 1 / _gamma : _gamma) - 1));
   }

   private Colore Rientro(Colore c)
   {
      double alto = c.Alto;
      return new(Uno(c.R, 0), Uno(c.G, 1), Uno(c.B, 2));

      double Uno(double v, int i)
      {
         if (alto == 0)
         {
            return 0;
         }

         double lontano = (alto - v) / Math.Abs(alto), soglia = numeri[i + 3], scala = _scala[i], potenza = numeri[6];
         if (lontano < soglia || (contraria && lontano >= soglia + scala))
         {
            return v;
         }

         double n = (lontano - soglia) / scala, p = Math.Pow(n, potenza);
         return alto - ((soglia + (scala * (contraria ? Math.Pow(-(p / (p - 1)), 1 / potenza) : n / Math.Pow(1 + p, 1 / potenza)))) * Math.Abs(alto));
      }
   }

   private static double Saturazione(Colore c) => (Math.Max(Zero, c.Alto) - Math.Max(Zero, c.Basso)) / Math.Max(RumoreSaturazione, c.Alto);

   private Colore Alone(Colore c, double forza, double meta)
   {
      double croma = Math.Sqrt(Math.Max(0, (c.B * (c.B - c.G)) + (c.G * (c.G - c.R)) + (c.R * (c.R - c.B)))), luce = (c.B + c.G + c.R + (1.75 * croma)) / 3;
      double x = (Saturazione(c) - 0.4) * 5, segno = double.IsNegative(x) ? -1 : 1, t = Math.Max(0, 1 - (0.5 * segno * x));
      forza *= (1 + (segno * (1 - (t * t)))) * 0.5;
      double quanto = luce >= meta * 2 ? 0
         : contraria ? luce <= (1 + forza) * meta * 2 / 3 ? -forza / (1 + forza) : forza * ((meta / luce) - 0.5) / ((forza * 0.5) - 1)
         : luce <= meta * 2 / 3 ? forza : forza * ((meta / luce) - 0.5);
      return c.Per(1 + quanto);
   }

   //Quanto un colore è vicino al rosso: una curva a campana sull'angolo della tinta
   private static double VicinoAlRosso(Colore c, double largo)
   {
      double posto = (Math.Atan2(Math.Sqrt(3) * (c.G - c.B), (2 * c.R) - (c.G + c.B)) * largo) + 2;
      int j = (int)posto;
      if (posto < 0 || j > 3)
      {
         return 0;
      }

      double t = posto - j;
      return j switch
      {
         0 => t * t * t * 0.25,
         1 => 0.25 + (t * (0.75 + (t * (0.75 - (0.75 * t))))),
         2 => 1 + (t * t * (-1.5 + (0.75 * t))),
         _ => 0.25 + (t * (-0.75 + (t * (0.75 - (0.25 * t)))))
      };
   }

   private Colore Rossi(Colore c, double forza, double largo, bool conTinta)
   {
      double vicino = VicinoAlRosso(c, largo);
      if (vicino <= 0)
      {
         return c;
      }

      double rosso;
      if (contraria)
      {
         double basso = Math.Min(c.G, c.B), a = (vicino * forza) - 1, b = c.R - (vicino * (PernoRossi + basso) * forza), k = vicino * PernoRossi * basso * forza;
         rosso = (-b - Math.Sqrt(Math.Max(0, (b * b) - (4 * a * k)))) / (2 * a);
      }
      else
      {
         rosso = c.R + (vicino * Saturazione(c) * (PernoRossi - c.R) * forza);
      }

      return !conTinta ? c with { R = rosso }
         : c.G >= c.B ? new(rosso, ((c.G - c.B) / Math.Max(Zero, c.R - c.B) * (rosso - c.B)) + c.B, c.B)
         : new(rosso, c.G, ((c.B - c.G) / Math.Max(Zero, c.R - c.G) * (rosso - c.G)) + c.G);
   }
}
