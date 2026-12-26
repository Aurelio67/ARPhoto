using System.Text.Json.Serialization;

namespace ARPhoto.Modello;

/// <summary>Un punto della curva di un contorno, con ingresso e uscita da 0 a 255. Un <paramref name="Angolo"/> spezza la curva, gli altri la lasciano morbida</summary>
public readonly record struct PuntoContorno(int Ingresso, int Uscita, bool Angolo = false);

/// <summary>
/// Il contorno di un effetto: una curva che dice quanto si vede in ogni punto della sua sfumatura, da dove finisce (0) a dove è piena (255).
/// Non cambia mai, e due con gli stessi punti sono uguali anche se hanno nomi diversi
/// </summary>
public sealed class Contorno : IEquatable<Contorno>
{
   public const int PuntiMassimi = 64;

   private float[]? _tabella;

   /// <param name="punti">In qualsiasi ordine: due sullo stesso ingresso non possono stare, e vince il primo</param>
   [JsonConstructor]
   public Contorno(string nome, IReadOnlyList<PuntoContorno> punti)
   {
      Nome = nome;
      Punti = [.. (punti ?? []).Select(p => p with { Ingresso = Math.Clamp(p.Ingresso, 0, 255), Uscita = Math.Clamp(p.Uscita, 0, 255) }).DistinctBy(p => p.Ingresso).OrderBy(p => p.Ingresso).Take(PuntiMassimi)];
      if (Punti.Count < 2)
      {
         Punti = [new(0, 0), new(255, 255)];
      }
      else if (Punti[0].Angolo || Punti[^1].Angolo)
      {
         //Agli estremi la curva finisce: un angolo lì non cambia niente
         Punti = [.. Punti.Select((p, i) => i == 0 || i == Punti.Count - 1 ? p with { Angolo = false } : p)];
      }
   }

   /// <summary>Quello che non cambia niente</summary>
   public static Contorno Lineare { get; } = new(ContorniInclusi.Segno + "lineare", []);

   /// <summary>Il nome che gli ha dato l'utente, o la chiave di uno di quelli inclusi (<see cref="ContorniInclusi"/>); vuoto se la curva è fatta a mano</summary>
   public string Nome { get; }

   public IReadOnlyList<PuntoContorno> Punti { get; }

   [JsonIgnore]
   public bool SenzaCambiamenti => Punti is [(0, 0, _), (255, 255, _)];

   /// <summary>Le uscite dei 256 ingressi, con i decimali</summary>
   [JsonIgnore]
   public IReadOnlyList<float> Tabella => _tabella ??= Calcola();

   public Contorno Con(string nome) => new(nome, Punti);

   public bool Equals(Contorno? altro) => altro is not null && (ReferenceEquals(this, altro) || Punti.SequenceEqual(altro.Punti));

   public override bool Equals(object? obj) => Equals(obj as Contorno);

   public override int GetHashCode() => Punti.Aggregate(Punti.Count, HashCode.Combine);

   /// <summary>L'ingresso più vicino a quello voluto che lascia un punto fra i suoi vicini</summary>
   public static int Fra(IReadOnlyList<PuntoContorno> punti, int posto, int ingresso) =>
      Math.Clamp(ingresso, posto > 0 ? punti[posto - 1].Ingresso + 1 : 0, posto < punti.Count - 1 ? punti[posto + 1].Ingresso - 1 : 255);

   /// <summary>L'uscita di un ingresso qualsiasi</summary>
   public double Uscita(double ingresso)
   {
      double x = Math.Clamp(ingresso, 0, 255);
      int prima = Math.Min(254, (int)x);
      return Tabella[prima] + ((Tabella[prima + 1] - Tabella[prima]) * (x - prima));
   }

   //Fra due angoli passa una curva morbida (una spline naturale); prima del primo punto e dopo l'ultimo il valore resta il loro
   private float[] Calcola()
   {
      float[] tabella = new float[256];
      for (int x = 0; x < 256; x++)
      {
         tabella[x] = x < Punti[0].Ingresso ? Punti[0].Uscita : Punti[^1].Uscita;
      }

      for (int inizio = 0; inizio < Punti.Count - 1;)
      {
         int fine = inizio + 1;
         while (fine < Punti.Count - 1 && !Punti[fine].Angolo)
         {
            fine++;
         }

         Tratto([.. Punti.Skip(inizio).Take(fine - inizio + 1)], tabella);
         inizio = fine;
      }

      return tabella;
   }

   private static void Tratto(PuntoContorno[] punti, float[] tabella)
   {
      int n = punti.Length;
      //Le curvature nei punti: zero ai due estremi, le altre da un sistema a tre diagonali
      double[] curva = new double[n], u = new double[n];
      for (int i = 1; i < n - 1; i++)
      {
         double prima = punti[i].Ingresso - punti[i - 1].Ingresso, dopo = punti[i + 1].Ingresso - punti[i].Ingresso, parte = prima / (prima + dopo), p = (parte * curva[i - 1]) + 2;
         double pendenza = ((punti[i + 1].Uscita - punti[i].Uscita) / dopo) - ((punti[i].Uscita - punti[i - 1].Uscita) / prima);
         curva[i] = (parte - 1) / p;
         u[i] = ((6 * pendenza / (prima + dopo)) - (parte * u[i - 1])) / p;
      }

      for (int i = n - 2; i > 0; i--)
      {
         curva[i] = (curva[i] * curva[i + 1]) + u[i];
      }

      for (int i = 0; i < n - 1; i++)
      {
         double largo = punti[i + 1].Ingresso - punti[i].Ingresso;
         for (int x = punti[i].Ingresso; x <= punti[i + 1].Ingresso; x++)
         {
            double a = (punti[i + 1].Ingresso - x) / largo, b = 1 - a;
            double y = (a * punti[i].Uscita) + (b * punti[i + 1].Uscita) + (((((a * a * a) - a) * curva[i]) + (((b * b * b) - b) * curva[i + 1])) * largo * largo / 6);
            tabella[x] = (float)Math.Clamp(y, 0, 255);
         }
      }
   }
}
