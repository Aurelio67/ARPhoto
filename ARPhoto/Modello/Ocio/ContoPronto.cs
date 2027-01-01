namespace ARPhoto.Modello.Ocio;

/// <summary>Un passo di un <see cref="ContoPronto"/></summary>
public abstract record PassoConto
{
   public abstract Colore Applica(Colore c);
}

/// <summary>Una matrice con una somma</summary>
public sealed record PassoMatrice(OperazioneMatrice Matrice) : PassoConto
{
   public override Colore Applica(Colore c) => Matrice.Applica(c);
}

/// <summary>
/// Una curva per canale, da <paramref name="Meno"/> a <paramref name="Piu"/> (tutti e due sopra lo zero: il primo è quanto si scende sotto). I punti stanno fitti vicino allo zero, dove le curve degli schermi sono più ripide;
/// la prima curva di un conto li ha invece a passi uguali, e uno per ogni valore a 8 bit
/// </summary>
public sealed record PassoCurva(float[][] Valori, double Meno, double Piu, bool Prima) : PassoConto
{
   /// <summary>Quanti tratti ha la metà sotto lo zero, e quella sopra</summary>
   public const int Meta = 2040;

   public const int Punti = (Meta * 2) + 1;

   public override Colore Applica(Colore c) => new(Uno(0, c.R), Uno(1, c.G), Uno(2, c.B));

   private double Uno(int canale, double v)
   {
      double t = Prima ? Math.Clamp(v, 0, 1) * Meta * 2 : v < 0 ? Meta - (Meta * Radice(Math.Min(-v / Meno, 1))) : Meta + (Meta * Radice(Math.Min(v / Piu, 1)));
      int i = Math.Min((int)t, (Meta * 2) - 1);
      return Valori[canale][i] + ((t - i) * (Valori[canale][i + 1] - (double)Valori[canale][i]));
   }

   private static double Radice(double v) => Math.Sqrt(Math.Sqrt(v));

   /// <summary>Che valore sta in un punto della curva</summary>
   public static double Posto(int i, double meno, double piu, bool prima)
   {
      double t = (i - Meta) / (double)Meta;
      return prima ? i / (Meta * 2.0) : t < 0 ? -meno * Math.Pow(-t, 4) : piu * Math.Pow(t, 4);
   }
}

/// <summary>Una griglia di colori. I valori sono scritti con una radice (<paramref name="Radice"/>: 1, 2 o 4), che ne può contenere di molto grandi senza perdere quelli piccoli</summary>
public sealed record PassoGriglia(int Lato, float[] Nodi, int Radice) : PassoConto
{
   private readonly ContenutoTabella _tabella = new(Lato, Nodi, null);

   public override Colore Applica(Colore c)
   {
      (double r, double g, double b) = _tabella.Nodo(c.R, c.G, c.B);
      return new(Da(r, Radice), Da(g, Radice), Da(b, Radice));
   }

   public static double Da(double v, int radice) => radice switch { 2 => v * Math.Abs(v), 4 => v * v * v * v * Math.Sign(v), _ => v };

   public static double In(double v, int radice) => radice switch { 2 => Math.CopySign(Math.Sqrt(Math.Abs(v)), v), 4 => Math.CopySign(Math.Sqrt(Math.Sqrt(Math.Abs(v))), v), _ => v };
}

/// <summary>
/// Una <see cref="CatenaColore"/> pronta per i colori di un'immagine: pochi passi, che un filtro sa fare. Le curve e le matrici restano esatte; una griglia c'è solo se serve, e tiene i conti fino all'ultimo che mescola i canali
/// in un altro modo
/// </summary>
public sealed class ContoPronto
{
   private const double Estremo = 65504;

   /// <summary>Quanti nodi per lato: fra due nodi ci sono due valori a 8 bit, e gli altri ci cadono sopra</summary>
   private const int Lato = 86;

   private ContoPronto(IReadOnlyList<PassoConto> passi) => Passi = passi;

   public IReadOnlyList<PassoConto> Passi { get; }

   /// <summary>I colori restano com'erano</summary>
   public static ContoPronto Niente { get; } = new([]);

   /// <summary>Che cosa diventa un colore da 0 a 1</summary>
   public Colore Applica(Colore c)
   {
      foreach (PassoConto p in Passi)
      {
         c = p.Applica(c);
      }

      return c.Tutti(v => v > 0 ? Math.Min(v, 1) : 0);
   }

   public static ContoPronto Di(CatenaColore catena, int lato = Lato)
   {
      OperazioneColore[] tutte = [.. catena.Operazioni.SelectMany(o => o.Semplici)];
      int primo = Array.FindLastIndex(tutte, o => !o.PerCanale && o is not OperazioneMatrice) + 1;
      if (primo == 0)
      {
         return new(Semplici(tutte, new(0, 0, 0), new(1, 1, 1), prima: true));
      }

      //I nodi, e un po' di colori per scegliere come scriverli
      OperazioneColore[] testa = tutte[..primo], coda = tutte[primo..];
      Colore Testa(Colore c) => testa.Aggregate(c, (x, o) => o.Applica(x)).Tutti(Finito);
      float[] nodi = ContenutoTabella.Di(lato, (r, g, b) => Testa(new(r, g, b)) is var c ? (c.R, c.G, c.B) : default).Nodi;
      Random caso = new(1);
      (Colore Da, Colore A)[] prove = [.. Enumerable.Range(0, 3000).Select(_ => new Colore(caso.Next(256) / 255.0, caso.Next(256) / 255.0, caso.Next(256) / 255.0)).Select(c => (c, coda.Aggregate(Testa(c), (x, o) => o.Applica(x))))];
      Colore minimo = Estremi(nodi, Math.Min), massimo = Estremi(nodi, Math.Max);
      IReadOnlyList<PassoConto> fine = Semplici(coda, minimo, massimo, prima: false);
      return new[] { 1, 2, 4 }.Select(radice => new ContoPronto([new PassoGriglia(lato, radice == 1 ? nodi : [.. nodi.Select(v => (float)PassoGriglia.In(v, radice))], radice), .. fine]))
         .MinBy(conto => prove.AsParallel().Sum(p => Distanza(conto.Applica(p.Da), p.A)))!;
   }

   //In livelli a 8 bit, dove uno solo conta poco e tanti insieme molto
   private static double Distanza(Colore a, Colore b)
   {
      return Uno(a.R, b.R) + Uno(a.G, b.G) + Uno(a.B, b.B);

      static double Uno(double a, double b) => Math.Pow((Math.Clamp(a, 0, 1) - Math.Clamp(Finito(b), 0, 1)) * 255, 2);
   }

   private static double Finito(double v) => double.IsNaN(v) ? 0 : Math.Clamp(v, -Estremo, Estremo);

   private static Colore Estremi(float[] nodi, Func<float, float, float> come)
   {
      float[] e = [nodi[0], nodi[1], nodi[2]];
      for (int i = 3; i < nodi.Length; i++)
      {
         e[i % 3] = come(e[i % 3], nodi[i]);
      }

      return new(e[0], e[1], e[2]);
   }

   //Le matrici di seguito diventano una, e così le operazioni che lavorano un canale alla volta
   private static List<PassoConto> Semplici(IReadOnlyList<OperazioneColore> tutte, Colore minimo, Colore massimo, bool prima)
   {
      List<PassoConto> passi = [];
      List<OperazioneColore> curva = [];
      foreach (OperazioneColore o in tutte)
      {
         if (o is OperazioneMatrice m && (!m.PerCanale || curva.Count == 0))
         {
            Chiudi();
            if (passi is [.., PassoMatrice ultima])
            {
               passi[^1] = new PassoMatrice(ultima.Matrice.Poi(m));
            }
            else
            {
               passi.Add(new PassoMatrice(m));
            }

            (minimo, massimo) = Fra(m, minimo, massimo);
         }
         else
         {
            curva.Add(o);
         }
      }

      Chiudi();
      return passi;

      void Chiudi()
      {
         if (curva.Count == 0)
         {
            return;
         }

         bool uguali = prima && passi.Count == 0;
         double meno = Math.Max(1e-6, -Math.Min(minimo.Basso, 0)), piu = Math.Max(1e-6, Math.Max(massimo.Alto, 0));
         float[][] valori = [new float[PassoCurva.Punti], new float[PassoCurva.Punti], new float[PassoCurva.Punti]];
         _ = Parallel.For(0, PassoCurva.Punti, i =>
         {
            double v = PassoCurva.Posto(i, meno, piu, uguali);
            Colore c = curva.Aggregate(new Colore(v, v, v), (x, o) => o.Applica(x));
            (valori[0][i], valori[1][i], valori[2][i]) = ((float)Finito(c.R), (float)Finito(c.G), (float)Finito(c.B));
         });
         passi.Add(new PassoCurva(valori, meno, piu, uguali));
         (minimo, massimo) = (new(valori[0].Min(), valori[1].Min(), valori[2].Min()), new(valori[0].Max(), valori[1].Max(), valori[2].Max()));
         curva.Clear();
      }
   }

   private static (Colore, Colore) Fra(OperazioneMatrice m, Colore minimo, Colore massimo)
   {
      double[] da = [minimo.R, minimo.G, minimo.B], a = [massimo.R, massimo.G, massimo.B], basso = [.. m.Somma], alto = [.. m.Somma];
      for (int i = 0; i < 9; i++)
      {
         (double p, double q) = (m.Numeri[i] * da[i % 3], m.Numeri[i] * a[i % 3]);
         basso[i / 3] += Math.Min(p, q);
         alto[i / 3] += Math.Max(p, q);
      }

      return (new(basso[0], basso[1], basso[2]), new(alto[0], alto[1], alto[2]));
   }
}
