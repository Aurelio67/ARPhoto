using System.Globalization;
using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>L'opacità dei livelli selezionati, in percentuale intera: prendono tutti lo stesso valore, anche quelli nascosti. Lo Sfondo è sempre opaco, e un livello bloccato del tutto tiene la sua</summary>
public static class OpacitaLivelli
{
   /// <summary>Posti dei livelli selezionati che possono cambiare: tutti tranne lo Sfondo e quelli bloccati del tutto</summary>
   public static IReadOnlyList<int> Modificabili(StatoDocumento stato) =>
      [.. stato.Selezionati.Where(i => !stato.Livelli[i].Sfondo && !BlocchiLivelli.Vale(stato.Livelli[i], BlocchiLivello.Tutto))];

   public static bool Possibile(StatoDocumento stato) => Modificabili(stato).Count > 0;

   //Se sono tutti bloccati si mostra la loro, che non può cambiare
   private static IReadOnlyList<int> Mostrati(StatoDocumento stato) =>
      Modificabili(stato) is { Count: > 0 } indici ? indici : BlocchiLivelli.Modificabili(stato);

   /// <summary>Da dove partono cursore e frecce: l'opacità del più alto dei livelli che possono cambiare o, se sono tutti bloccati, del più alto di loro (null = nessuno, o solo lo Sfondo)</summary>
   public static int? Valore(StatoDocumento stato) =>
      Mostrati(stato) is { Count: > 0 } indici ? Percento(stato.Livelli[indici[^1]].Opacita) : null;

   /// <summary>L'opacità comune agli stessi livelli di <see cref="Valore"/>; null se non ce ne sono o se è diversa</summary>
   public static int? Comune(StatoDocumento stato)
   {
      int[] valori = [.. Mostrati(stato).Select(i => Percento(stato.Livelli[i].Opacita)).Distinct()];
      return valori.Length == 1 ? valori[0] : null;
   }

   /// <summary>I livelli selezionati prendono l'opacità indicata (fuori da 0–100 si usa il limite); se l'hanno già lo stato resta lo stesso</summary>
   public static StatoDocumento Imposta(StatoDocumento stato, int percento)
   {
      double opacita = Math.Clamp(percento, 0, 100) / 100.0;
      IReadOnlyList<int> indici = Modificabili(stato);
      return indici.All(i => stato.Livelli[i].Opacita == opacita)
         ? stato
         : stato.ConLivelli([.. stato.Livelli.Select((l, i) => indici.Contains(i) ? l with { Opacita = opacita } : l)]);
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

   private static int Percento(double opacita) => (int)Math.Round(opacita * 100, MidpointRounding.AwayFromZero);
}
