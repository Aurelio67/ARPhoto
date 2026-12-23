using System.Globalization;

namespace ARPhoto.Modello;

/// <summary>
/// Un valore dei livelli selezionati in percentuale intera, l'opacità o il riempimento: prendono tutti lo stesso, anche quelli nascosti.
/// Chi può cambiare lo dice <see cref="AspettoLivelli"/>
/// </summary>
public sealed class PercentualeLivelli
{
   private readonly Func<Livello, double> _valore;
   private readonly Func<Livello, double, Livello> _con;

   private PercentualeLivelli(Func<Livello, double> valore, Func<Livello, double, Livello> con)
   {
      _valore = valore;
      _con = con;
   }

   public static PercentualeLivelli Opacita { get; } = new(l => l.Opacita, (l, v) => l with { Opacita = v });

   public static PercentualeLivelli Riempimento { get; } = new(l => l.Riempimento, (l, v) => l with { Riempimento = v });

   /// <summary>Da dove partono cursore e frecce: il valore del più alto dei livelli che possono cambiare o, se sono tutti bloccati, del più alto di loro (null = nessuno, o solo lo Sfondo)</summary>
   public int? Valore(StatoDocumento stato) =>
      AspettoLivelli.Mostrati(stato) is { Count: > 0 } indici ? Percento(_valore(stato.Livelli[indici[^1]])) : null;

   /// <summary>Il valore comune agli stessi livelli di <see cref="Valore"/>; null se non ce ne sono o se è diverso</summary>
   public int? Comune(StatoDocumento stato)
   {
      int[] valori = [.. AspettoLivelli.Mostrati(stato).Select(i => Percento(_valore(stato.Livelli[i]))).Distinct()];
      return valori.Length == 1 ? valori[0] : null;
   }

   /// <summary>I livelli selezionati prendono il valore indicato (fuori da 0–100 si usa il limite); se l'hanno già lo stato resta lo stesso</summary>
   public StatoDocumento Imposta(StatoDocumento stato, int percento)
   {
      double valore = Math.Clamp(percento, 0, 100) / 100.0;
      IReadOnlyList<int> indici = AspettoLivelli.Modificabili(stato);
      return indici.All(i => _valore(stato.Livelli[i]) == valore)
         ? stato
         : stato.ConLivelli([.. stato.Livelli.Select((l, i) => indici.Contains(i) ? _con(l, valore) : l)]);
   }

   /// <summary>
   /// Legge un valore scritto a mano: "50", "50%", "33,6" o "33.6" (arrotondato all'intero). Può uscire da 0–100; null se non è un numero
   /// </summary>
   public static int? Leggi(string? testo)
   {
      string pulito = (testo ?? string.Empty).Trim().TrimEnd('%').TrimEnd().Replace(',', '.');
      return double.TryParse(pulito, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double valore)
         ? (int)Math.Round(Math.Clamp(valore, -1000, 1000), MidpointRounding.AwayFromZero)
         : null;
   }

   /// <summary>
   /// Il valore dei tasti numerici: una cifra vale le decine (5 = 50%, 0 = 100%), due cifre veloci il numero intero (2 e 5 = 25%, 0 e 5 = 5%, 0 e 0 = 0%)
   /// </summary>
   public static int DaCifre(int? prima, int cifra) => prima is int decine ? decine * 10 + cifra : cifra == 0 ? 100 : cifra * 10;

   private static int Percento(double valore) => (int)Math.Round(valore * 100, MidpointRounding.AwayFromZero);
}
