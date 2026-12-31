using System.Text.Json.Serialization;

namespace ARPhoto.Modello;

/// <summary>Di che cosa è fatto un canale: quanta parte prende del rosso, del verde e del blu di prima, e quanto si schiarisce o si scurisce tutto. In centesimi, da −<see cref="Massimo"/> a <see cref="Massimo"/></summary>
/// <param name="Costante">Si somma a ogni punto: 100 porta il nero al bianco</param>
public readonly record struct MiscelaCanale(int Rosso, int Verde, int Blu, int Costante = 0)
{
   public const int Massimo = 200;

   /// <summary>Il totale con cui bianchi e grigi restano chiari com'erano</summary>
   public const int Pieno = 100;

   /// <summary>Quanto prende in tutto dai tre canali, senza la costante. Sopra <see cref="Pieno"/> le parti chiare possono diventare bianche e perdere i particolari</summary>
   [JsonIgnore]
   public int Totale => Rosso + Verde + Blu;

   /// <summary>Le tre parti, nell'ordine dei canali</summary>
   [JsonIgnore]
   public IReadOnlyList<int> Parti => [Rosso, Verde, Blu];

   public MiscelaCanale NeiLimiti() => new(Limita(Rosso), Limita(Verde), Limita(Blu), Limita(Costante));

   private static int Limita(int valore) => Math.Clamp(valore, -Massimo, Massimo);

   /// <summary>Le stesse proporzioni con il totale a <see cref="Pieno"/>; la costante resta. null se non si può: il totale è zero o meno, o una parte uscirebbe dai limiti</summary>
   public MiscelaCanale? Normalizzata()
   {
      if (Totale <= 0)
      {
         return null;
      }

      //Si arrotonda per difetto e i centesimi che mancano vanno a chi ne ha persi di più
      double totale = Totale;
      double[] giuste = [.. Parti.Select(p => p * Pieno / totale)];
      int[] intere = [.. giuste.Select(g => (int)Math.Floor(g))];
      foreach (int i in Enumerable.Range(0, giuste.Length).OrderByDescending(i => giuste[i] - intere[i]).Take(Pieno - intere.Sum()).ToArray())
      {
         intere[i]++;
      }

      MiscelaCanale nuova = new(intere[0], intere[1], intere[2], Costante);
      return intere.All(p => Math.Abs(p) <= Massimo) ? nuova : null;
   }
}
