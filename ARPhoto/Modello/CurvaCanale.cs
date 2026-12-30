using System.Text.Json.Serialization;

namespace ARPhoto.Modello;

/// <summary>Un punto di una curva dei toni: il tono di prima e quello che diventa, da 0 a 255</summary>
public readonly record struct PuntoCurva(int Ingresso, int Uscita);

/// <summary>
/// La curva di un canale: per ogni tono dice quello che diventa. Passa morbida per i suoi punti (una spline naturale, piatta prima del primo e dopo l'ultimo) oppure è disegnata a mano: una
/// mappa di 256 valori. Non cambia mai: ogni modifica ne dà un'altra
/// </summary>
public sealed class CurvaCanale : IEquatable<CurvaCanale>
{
   public const int PuntiMassimi = 16, PuntiMinimi = 2;

   private const int Toni = ToniCanale.Toni, Massimo = ToniCanale.Massimo;

   //I toni fra due punti che nascono da soli, quando finirebbero uno sull'altro
   private const int DistanzaAutomatica = 4;

   private double[]? _valori;
   private byte[]? _tabella;

   /// <param name="punti">In qualsiasi ordine: di due sullo stesso ingresso resta il primo. Se non bastano per una curva, resta quella che non cambia niente</param>
   /// <param name="mappa">Se ci sono tutti i 256 valori, la curva è disegnata a mano e i punti non contano</param>
   [JsonConstructor]
   public CurvaCanale(IReadOnlyList<PuntoCurva>? punti, IReadOnlyList<int>? mappa = null)
   {
      if (mappa is { Count: Toni })
      {
         Mappa = [.. mappa.Select(v => Math.Clamp(v, 0, Massimo))];
         Punti = [];
         return;
      }

      Punti = [.. (punti ?? []).Select(p => new PuntoCurva(Math.Clamp(p.Ingresso, 0, Massimo), Math.Clamp(p.Uscita, 0, Massimo))).DistinctBy(p => p.Ingresso).OrderBy(p => p.Ingresso).Take(PuntiMassimi)];
      if (Punti.Count < PuntiMinimi)
      {
         Punti = [new(0, 0), new(Massimo, Massimo)];
      }
   }

   public CurvaCanale(params PuntoCurva[] punti) : this(punti, null)
   {
   }

   /// <summary>La diagonale: ogni tono resta com'è</summary>
   public static CurvaCanale Neutra { get; } = new(new PuntoCurva(0, 0), new PuntoCurva(Massimo, Massimo));

   /// <summary>I punti in ordine di ingresso; nessuno se la curva è disegnata a mano</summary>
   public IReadOnlyList<PuntoCurva> Punti { get; }

   /// <summary>I 256 valori di una curva disegnata a mano; null se è fatta di punti</summary>
   public IReadOnlyList<int>? Mappa { get; }

   [JsonIgnore]
   public bool AMano => Mappa is not null;

   /// <summary>Le uscite dei 256 ingressi con i decimali, per disegnarla</summary>
   [JsonIgnore]
   public IReadOnlyList<double> Valori => _valori ??= Mappa is null ? Calcola() : [.. Mappa.Select(v => (double)v)];

   /// <summary>Per ogni tono, da 0 a 255, quello che diventa</summary>
   public byte[] Tabella() => _tabella ??= [.. Valori.Select(v => (byte)Math.Clamp(Math.Floor(v + 0.5), 0, Massimo))];

   public bool Equals(CurvaCanale? altra) => altra is not null
      && (ReferenceEquals(this, altra) || (AMano == altra.AMano && Punti.SequenceEqual(altra.Punti) && (Mappa is null || Mappa.SequenceEqual(altra.Mappa!))));

   public override bool Equals(object? obj) => Equals(obj as CurvaCanale);

   public override int GetHashCode() => Mappa is null ? Punti.Aggregate(Punti.Count, HashCode.Combine) : Mappa.Aggregate(Toni, HashCode.Combine);

   #region Punti

   /// <summary>La stessa curva con un punto in più, e il suo posto; se su quell'ingresso ce n'è già uno, cambia lui. null se i punti sono già tutti</summary>
   public (CurvaCanale Curva, int Posto)? ConPunto(PuntoCurva punto)
   {
      int posto = Punti.Count(p => p.Ingresso < punto.Ingresso);
      bool uguale = posto < Punti.Count && Punti[posto].Ingresso == punto.Ingresso;
      return AMano || (!uguale && Punti.Count >= PuntiMassimi) ? null : (new([.. Punti.Take(posto), punto, .. Punti.Skip(uguale ? posto + 1 : posto)], null), posto);
   }

   /// <summary>Senza i punti in quei posti; due restano sempre</summary>
   public CurvaCanale Senza(IReadOnlyCollection<int> posti) => Punti.Count - posti.Count < PuntiMinimi ? this : new([.. Punti.Where((_, i) => !posti.Contains(i))], null);

   /// <summary>I punti in quei posti si muovono insieme: di lato finché uno non arriva accanto a un punto fermo o al bordo, in su e in giù ognuno fino al bordo</summary>
   public CurvaCanale Sposta(IReadOnlyCollection<int> posti, int ingresso, int uscita)
   {
      if (posti.Count == 0)
      {
         return this;
      }

      int indietro = posti.Min(i => Punti[i].Ingresso - (i == 0 ? 0 : posti.Contains(i - 1) ? int.MinValue / 2 : Punti[i - 1].Ingresso + 1));
      int avanti = posti.Min(i => (i == Punti.Count - 1 ? Massimo : posti.Contains(i + 1) ? int.MaxValue / 2 : Punti[i + 1].Ingresso - 1) - Punti[i].Ingresso);
      int dx = Math.Clamp(ingresso, -indietro, avanti);
      return new([.. Punti.Select((p, i) => posti.Contains(i) ? new PuntoCurva(p.Ingresso + dx, Math.Clamp(p.Uscita + uscita, 0, Massimo)) : p)], null);
   }

   /// <summary>Gli ingressi che può avere il punto in quel posto, senza passare i vicini</summary>
   public (int Minimo, int Massimo) Limiti(int posto) =>
      (posto > 0 ? Punti[posto - 1].Ingresso + 1 : 0, posto < Punti.Count - 1 ? Punti[posto + 1].Ingresso - 1 : Massimo);

   /// <summary>Riflessa sulla diagonale: ingressi e uscite si scambiano. Due punti che finirebbero sullo stesso ingresso si allontanano un po', e allora <paramref name="spostati"/> è vero</summary>
   public CurvaCanale Riflessa(out bool spostati)
   {
      PuntoCurva[] nuovi = [.. Punti.Select(p => new PuntoCurva(p.Uscita, p.Ingresso)).OrderBy(p => p.Ingresso)];
      spostati = false;
      for (int i = 1; i < nuovi.Length; i++)
      {
         if (nuovi[i].Ingresso <= nuovi[i - 1].Ingresso)
         {
            nuovi[i] = nuovi[i] with { Ingresso = nuovi[i - 1].Ingresso + DistanzaAutomatica };
            spostati = true;
         }
      }

      //In fondo alla scala non c'è posto: si torna indietro
      for (int i = nuovi.Length - 1, limite = Massimo; i >= 0 && nuovi[i].Ingresso > limite; i--)
      {
         nuovi[i] = nuovi[i] with { Ingresso = limite };
         limite = i > 0 && nuovi[i - 1].Ingresso >= limite ? limite - DistanzaAutomatica : limite;
      }

      return new(nuovi, null);
   }

   #endregion

   #region A mano

   /// <summary>La stessa curva come se fosse disegnata a mano</summary>
   public CurvaCanale InMappa() => AMano ? this : new(null, [.. Tabella().Select(v => (int)v)]);

   /// <summary>Disegnata da un punto a un altro, con una retta</summary>
   public CurvaCanale Disegnata(PuntoCurva da, PuntoCurva a)
   {
      int[] mappa = [.. InMappa().Mappa!];
      if (da.Ingresso > a.Ingresso)
      {
         (da, a) = (a, da);
      }

      for (int x = Math.Max(da.Ingresso, 0); x <= Math.Min(a.Ingresso, Massimo); x++)
      {
         double parte = a.Ingresso == da.Ingresso ? 1 : (double)(x - da.Ingresso) / (a.Ingresso - da.Ingresso);
         mappa[x] = (int)Math.Round(da.Uscita + (parte * (a.Uscita - da.Uscita)));
      }

      return new(null, mappa);
   }

   /// <summary>Una curva disegnata a mano con i salti addolciti: tre volte la media di undici toni. Gli estremi restano fermi</summary>
   public CurvaCanale Ammorbidita()
   {
      const int Passaggi = 3, Raggio = 5;
      if (Mappa is null)
      {
         return this;
      }

      int[] v = [.. Mappa];
      for (int p = 0; p < Passaggi; p++)
      {
         int[] prima = v;
         v = [.. Enumerable.Range(0, Toni).Select(x => (int)Math.Floor(Enumerable.Range(x - Raggio, (2 * Raggio) + 1).Average(i => Oltre(prima, i)) + 0.5))];
      }

      return new(null, v);

      //Oltre gli estremi la curva continua girata intorno a loro: così non si muovono
      static double Oltre(int[] valori, int i) => i < 0 ? (2 * valori[0]) - valori[-i] : i > Massimo ? (2 * valori[Massimo]) - valori[(2 * Massimo) - i] : valori[i];
   }

   /// <summary>La curva a punti più vicina a una disegnata a mano: parte dagli estremi e ne aggiunge uno dove è più lontana, finché basta</summary>
   public CurvaCanale InPunti()
   {
      const double Vicina = 1.5;
      if (Mappa is null)
      {
         return this;
      }

      CurvaCanale curva = new(new PuntoCurva(0, Mappa[0]), new PuntoCurva(Massimo, Mappa[Massimo])), migliore = curva;
      double errore = double.MaxValue;
      while (true)
      {
         IReadOnlyList<double> valori = curva.Valori;
         double[] lontani = [.. valori.Select((v, x) => Math.Abs(v - Mappa[x]))];
         if (lontani.Max() < errore)
         {
            (errore, migliore) = (lontani.Max(), curva);
         }

         int dove = Enumerable.Range(0, Toni).Where(x => curva.Punti.All(p => Math.Abs(p.Ingresso - x) >= DistanzaAutomatica)).DefaultIfEmpty(-1).MaxBy(x => x < 0 ? 0 : lontani[x]);
         if (errore <= Vicina || dove < 0 || curva.ConPunto(new(dove, Mappa[dove])) is not (CurvaCanale piu, _))
         {
            return migliore;
         }

         curva = piu;
      }
   }

   #endregion

   #region Dai livelli tonali

   /// <summary>La curva con lo stesso effetto dei toni di un canale: gli estremi e, se i mezzi toni si spostano, i punti che li portano dove li porta la gamma</summary>
   /// <param name="mezzi">In quanti punti fra gli estremi si segue la gamma</param>
   public static CurvaCanale DaToni(ToniCanale toni, int mezzi = 1)
   {
      List<PuntoCurva> punti = [new(toni.Nero, toni.UscitaNero)];
      if (toni.Gamma != 1)
      {
         for (int i = 1; i <= mezzi; i++)
         {
            double parte = (double)i / (mezzi + 1);
            int ingresso = (int)Math.Round(toni.Nero + ((toni.Bianco - toni.Nero) * Math.Pow(parte, toni.Gamma)));
            ingresso = Math.Min(Math.Max(ingresso, punti[^1].Ingresso + DistanzaAutomatica), toni.Bianco - (DistanzaAutomatica * (mezzi + 1 - i)));
            if (ingresso > punti[^1].Ingresso)
            {
               punti.Add(new(ingresso, (int)Math.Floor(toni.UscitaNero + (parte * (toni.UscitaBianco - toni.UscitaNero)))));
            }
         }
      }

      punti.Add(new(toni.Bianco, toni.UscitaBianco));
      return new(punti, null);
   }

   /// <summary>Gli estremi della curva come nero e bianco di un canale, senza quello che c'è in mezzo</summary>
   public ToniCanale Estremi() => Mappa is null
      ? new ToniCanale(Punti[0].Ingresso, 1, Punti[^1].Ingresso, Punti[0].Uscita, Punti[^1].Uscita).NeiLimiti()
      : new ToniCanale(UscitaNero: Mappa[0], UscitaBianco: Mappa[Massimo]);

   #endregion

   //Una spline cubica naturale: agli estremi la curvatura è zero, e fuori da lì il valore resta il loro
   private double[] Calcola()
   {
      int n = Punti.Count;
      double[] curva = new double[n], u = new double[n];
      for (int i = 1; i < n - 1; i++)
      {
         double prima = Punti[i].Ingresso - Punti[i - 1].Ingresso, dopo = Punti[i + 1].Ingresso - Punti[i].Ingresso, parte = prima / (prima + dopo), p = (parte * curva[i - 1]) + 2;
         double pendenza = ((Punti[i + 1].Uscita - Punti[i].Uscita) / dopo) - ((Punti[i].Uscita - Punti[i - 1].Uscita) / prima);
         curva[i] = (parte - 1) / p;
         u[i] = ((6 * pendenza / (prima + dopo)) - (parte * u[i - 1])) / p;
      }

      for (int i = n - 2; i > 0; i--)
      {
         curva[i] = (curva[i] * curva[i + 1]) + u[i];
      }

      double[] valori = new double[Toni];
      for (int x = 0, i = 0; x < Toni; x++)
      {
         if (x <= Punti[0].Ingresso || x >= Punti[^1].Ingresso)
         {
            valori[x] = x <= Punti[0].Ingresso ? Punti[0].Uscita : Punti[^1].Uscita;
            continue;
         }

         while (x > Punti[i + 1].Ingresso)
         {
            i++;
         }

         double largo = Punti[i + 1].Ingresso - Punti[i].Ingresso, a = (Punti[i + 1].Ingresso - x) / largo, b = 1 - a;
         valori[x] = Math.Clamp((a * Punti[i].Uscita) + (b * Punti[i + 1].Uscita) + (((((a * a * a) - a) * curva[i]) + (((b * b * b) - b) * curva[i + 1])) * largo * largo / 6), 0, Massimo);
      }

      return valori;
   }
}
