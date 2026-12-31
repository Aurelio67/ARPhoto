using System.Runtime.CompilerServices;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Com'è l'immagine sotto una regolazione <see cref="LuceImmagine"/> o <see cref="ChiarezzaFoschia"/>: quanto è chiara, quanto è varia, e i punti intorno a ognuno senza i particolari. Si misura su una copia piccola, sempre la stessa:
/// così l'immagine intera, le sue strisce e le miniature danno gli stessi colori
/// </summary>
internal sealed class ScenaLuce
{
   private const int Lato = 256;

   //Sotto questi stop i toni scuri sono tutti uguali
   private const double Fondo = -9;

   //I posti di una scena che contano: quanta parte dei punti è più scura
   private static readonly double[] _parti = [0.0002, 0.001, 0.01, 0.25, 0.75, 0.99];

   //I punti intorno arrivano a questa parte del lato lungo, e una differenza più grande di così in quello spazio è un bordo, non un particolare
   private const double Intorno = 0.05, Bordo = 0.5;

   /// <summary>Quanto pesano rosso, verde e blu nella luce di un punto, nei colori larghi in cui si fanno i conti</summary>
   public static readonly double[] Pesi = [0.28, 0.44, 0.28];

   private static readonly float[] _luci = [.. Enumerable.Range(0, 256).Select(v => (float)ContoLuce.InLuce(v / 255.0))];

   /// <summary>Una fotografia come tante, quando non si sa com'è quella vera</summary>
   public static ScenaLuce Media { get; } = new(new([-10.5, -9.5, -7.8, -5.9, -3, -0.7], -10, 0.42, 0.13, 0.35));

   private readonly Misure _misure;

   private ScenaLuce(Misure m)
   {
      double nero = Tono(m.Posti[1]), campo = Math.Max(Tono(m.Posti[5]) - nero, 0.05);
      _misure = m;
      (_zoneSu, _zoneGiu) = (new(() => ZoneChiarezza.Di(Copia!, su: true)), new(() => ZoneChiarezza.Di(Copia!, su: false)));
      //Una scena si guarda fra il suo tono più scuro e il più chiaro: è lì che sta la sua metà
      Perno = Math.Clamp(-5.1915 + (4.051 * Math.Clamp((m.Medio - nero) / campo, 0, 1)) - (1.4927 * Tono(m.Posti[3])), -6, -2);
      ForzaBianchi = Math.Exp(Math.Clamp(-1.8348 - (0.5823 * m.Posti[5]) + (2.4214 * m.Colore), -3, 1.6));
      CentroLuci = Math.Clamp(-1.0118 + (2.1836 * nero) + (0.6526 * m.Posti[4]), -6.5, -0.8);
      ForzaLuci = Math.Clamp(Math.Exp(-0.5886 + (0.8246 * m.Scuri) - (1.0184 * nero) - (0.158 * m.Posti[5])), 0.1, 2.5);
      CentroOmbre = Math.Clamp(0.5556 + (0.9143 * Math.Log2(campo)) + (0.7692 * m.Posti[3]), -7.5, -1.2);
      ForzaOmbre = Math.Clamp(Math.Exp(-1.8879 + (4.407 * ContoLuce.DaStop(m.Posti[1])) - (0.1211 * m.CanaleScuro)), 0.12, 1.8);

      static double Tono(double stop) => ContoLuce.InTono(ContoLuce.DaStop(stop));
   }

   /// <summary>Il tono, in stop, da cui il contrasto allontana gli altri</summary>
   public double Perno { get; }

   public double ForzaBianchi { get; }

   public double CentroLuci { get; }

   public double ForzaLuci { get; }

   public double CentroOmbre { get; }

   public double ForzaOmbre { get; }

   /// <summary>Di quanti stop i neri in giù tolgono più luce del solito, con tutto il valore: tanti, se l'immagine non ha toni scuri</summary>
   /// <param name="esposizione">Di quanti stop è già stata schiarita: contano i toni com'erano dopo</param>
   public double SpintaNeri(double esposizione)
   {
      double scuro = Math.Max(Dopo(0), Fondo), quasiScuro = Math.Max(Dopo(2), Fondo);
      return Math.Clamp(5.7432 + (1.1648 * scuro) + (0.5003 * (Dopo(5) - quasiScuro)), -5, 4.5);

      double Dopo(int posto) => Math.Min(_misure.Posti[posto] + esposizione, ContoLuce.Bianco);
   }

   /// <summary>Per ogni zona i due numeri che da un punto danno quello che ha intorno: rosso per gli stop del punto, più verde. null = ogni punto fa da solo</summary>
   public SKImage? Vicini { get; private init; }

   /// <summary>La copia piccola da cui viene. null = non si sa com'è l'immagine</summary>
   public CopiaPiccola? Copia { get; private init; }

   private readonly Lazy<ZoneChiarezza> _zoneSu, _zoneGiu;

   /// <summary>Che cosa fa la chiarezza in ogni zona, sull'immagine com'è: si calcola una volta sola per verso. Serve la <see cref="Copia"/></summary>
   public ZoneChiarezza Zone(bool su) => (su ? _zoneSu : _zoneGiu).Value;

   /// <summary>La scena di un'immagine di cui si sa solo quanti punti ha ogni grigio</summary>
   public static ScenaLuce DaIstogramma(IReadOnlyList<double> pesi)
   {
      double[] luci = [.. Enumerable.Range(0, pesi.Count).Select(i => ContoLuce.InLuce(i / (pesi.Count - 1.0)))];
      return Di([.. luci.Zip(pesi, (luce, peso) => new Punto(luce, luce, luce, peso))], null);
   }

   /// <param name="immagine">Quello che c'è sotto, premoltiplicato, intero o già ridotto</param>
   public static ScenaLuce Di(SKBitmap immagine)
   {
      double scala = Math.Min(1, (double)Lato / Math.Max(immagine.Width, immagine.Height));
      int w = Math.Max(1, (int)Math.Round(immagine.Width * scala)), h = Math.Max(1, (int)Math.Round(immagine.Height * scala));
      double[] rossi = new double[w * h], verdi = new double[w * h], blu = new double[w * h], peso = new double[w * h];
      ReadOnlySpan<byte> pixel = immagine.GetPixelSpan();
      int[] colonne = [.. Enumerable.Range(0, immagine.Width).Select(x => x * w / immagine.Width)];
      for (int y = 0; y < immagine.Height; y++)
      {
         ReadOnlySpan<byte> riga = pixel.Slice(y * immagine.RowBytes, immagine.Width * 4);
         int inizio = y * h / immagine.Height * w;
         for (int x = 0; x < immagine.Width; x++)
         {
            ReadOnlySpan<byte> p = riga.Slice(x * 4, 4);
            int alfa = p[3], posto = inizio + colonne[x];
            if (alfa > 0)
            {
               //Quello che non c'è non conta
               rossi[posto] += alfa * _luci[Intero(p[2], alfa)];
               verdi[posto] += alfa * _luci[Intero(p[1], alfa)];
               blu[posto] += alfa * _luci[Intero(p[0], alfa)];
               peso[posto] += alfa;
            }
         }
      }

      List<Punto> punti = [];
      double[] stop = new double[w * h];
      double[][] canali = [new double[w * h], new double[w * h], new double[w * h]];
      for (int i = 0; i < peso.Length; i++)
      {
         if (peso[i] > 0)
         {
            (double r, double g, double b) = (rossi[i] / peso[i], verdi[i] / peso[i], blu[i] / peso[i]);
            double[] largo = ProgrammaLuce.InLarghi(r, g, b);
            double luce = (Pesi[0] * largo[0]) + (Pesi[1] * largo[1]) + (Pesi[2] * largo[2]);
            (canali[0][i], canali[1][i], canali[2][i]) = (Math.Max(largo[0], 0), Math.Max(largo[1], 0), Math.Max(largo[2], 0));
            stop[i] = Math.Max(ContoLuce.InStop(luce), ContoLuce.Nero);
            punti.Add(new(luce, Math.Max(largo.Min(), 0), largo.Max(), peso[i]));
         }
      }

      return punti.Count == 0 ? Media : Di(punti, Dintorni(stop, peso, w, h), new(w, h, peso, canali));

      static int Intero(int valore, int alfa) => alfa == 255 ? valore : Math.Min(255, ((valore * 255) + (alfa / 2)) / alfa);
   }

   private static ScenaLuce Di(List<Punto> punti, SKImage? vicini, CopiaPiccola? copia = null)
   {
      double tutti = punti.Sum(p => p.Peso);
      List<(double Stop, double Peso)> stop = Ordinati(p => p.Luce);
      return new(new([.. _parti.Select(parte => Posto(stop, parte))], Posto(Ordinati(p => p.Scuro), 0.01), Media(p => ContoLuce.InTono(p.Luce)),
         Media(p => ContoLuce.InTono(p.Chiaro) - ContoLuce.InTono(p.Scuro)), stop.Where(p => p.Stop < -5).Sum(p => p.Peso) / tutti)) { Vicini = vicini, Copia = copia };

      double Media(Func<Punto, double> che) => punti.Sum(p => p.Peso * che(p)) / tutti;

      List<(double Stop, double Peso)> Ordinati(Func<Punto, double> che) => [.. punti.Select(p => (Math.Max(ContoLuce.InStop(che(p)), ContoLuce.Nero), p.Peso)).OrderBy(p => p.Item1)];

      double Posto(List<(double Stop, double Peso)> ordinati, double parte)
      {
         double fin = 0;
         foreach ((double qui, double peso) in ordinati)
         {
            fin += peso;
            if (fin >= parte * tutti)
            {
               return qui;
            }
         }

         return ordinati[^1].Stop;
      }
   }

   //Un filtro che segue i bordi: in ogni finestra i punti si avvicinano alla media se sono quasi uguali, e restano com'erano se c'è un bordo
   private static SKImage Dintorni(double[] stop, double[] peso, int w, int h)
   {
      int mezza = Math.Max(3, (int)Math.Round(Math.Max(w, h) * Intorno) | 1) / 2;
      double[] pesati = [.. stop.Zip(peso, (u, p) => u * p)], quadri = [.. stop.Zip(pesati, (u, p) => u * p)];
      double[] conta = Somme(peso), media = Somme(pesati), quadrati = Somme(quadri), volte = new double[w * h], piu = new double[w * h];
      for (int i = 0; i < volte.Length; i++)
      {
         if (conta[i] > 0)
         {
            double m = media[i] / conta[i], varia = Math.Max((quadrati[i] / conta[i]) - (m * m), 0), k = varia / (varia + Bordo);
            (volte[i], piu[i]) = (k * conta[i], (m - (k * m)) * conta[i]);
         }
      }

      double[] pieni = Somme(conta), a = Somme(volte), b = Somme(piu);
      float[] numeri = new float[w * h * 4];
      for (int i = 0; i < a.Length; i++)
      {
         (numeri[i * 4], numeri[(i * 4) + 1], numeri[(i * 4) + 3]) = pieni[i] > 0 ? ((float)(a[i] / pieni[i]), (float)(b[i] / pieni[i]), 1) : (1, 0, 1);
      }

      return ProgrammaLuce.Numeri(numeri, w, h);

      double[] Somme(double[] di) => CopiaPiccola.Somme(di, w, h, mezza);
   }

   #region Le scene già misurate

   private const int ScenePerBitmap = 8;

   private static readonly ConditionalWeakTable<SKBitmap, List<(IReadOnlyList<Livello> Sotto, ScenaLuce Scena)>> _misurate = [];

   /// <summary>La scena sotto un livello. Finché quello che c'è sotto non cambia non si misura di nuovo: mentre si trascina un cursore è sempre la stessa</summary>
   /// <param name="sotto">I livelli sotto, dal basso, come li dà <see cref="RegolazioneLivelli"/></param>
   public static ScenaLuce Sotto(IReadOnlyList<Livello> sotto, int larghezza, int altezza)
   {
      const int LatoComposto = 1024;
      if (sotto.FirstOrDefault(l => !l.Gruppo && l.Visibile) is not Livello primo)
      {
         return Media;
      }

      List<(IReadOnlyList<Livello> Sotto, ScenaLuce Scena)> misurate = _misurate.GetOrCreateValue(primo.Pixel);
      lock (misurate)
      {
         int posto = misurate.FindIndex(m => m.Sotto.SequenceEqual(sotto));
         if (posto >= 0)
         {
            return misurate[posto].Scena;
         }
      }

      double scala = Math.Min(1, (double)LatoComposto / Math.Max(larghezza, altezza));
      using SKBitmap immagine = StatoDocumento.NuovaBitmap(Math.Max(1, (int)Math.Round(larghezza * scala)), Math.Max(1, (int)Math.Round(altezza * scala)));
      if (scala < 1)
      {
         Fusione.Riduci(sotto, immagine);
      }
      else
      {
         Fusione.Componi(sotto, immagine);
      }

      ScenaLuce scena = Di(immagine);
      lock (misurate)
      {
         misurate.Insert(0, (sotto, scena));
         if (misurate.Count > ScenePerBitmap)
         {
            misurate.RemoveAt(ScenePerBitmap);
         }
      }

      return scena;
   }

   #endregion

   /// <summary>Un punto della copia piccola: la sua luce, e quella del suo canale più scuro e del più chiaro</summary>
   private readonly record struct Punto(double Luce, double Scuro, double Chiaro, double Peso);

   /// <param name="Posti">Gli stop sotto cui sta ognuna delle parti di <see cref="_parti"/></param>
   /// <param name="CanaleScuro">Lo stesso per il canale più scuro, all'uno per cento</param>
   /// <param name="Medio">La media dei toni</param>
   /// <param name="Colore">Quanto distano, in media, il canale più chiaro e il più scuro</param>
   /// <param name="Scuri">Quanta parte dei punti è nelle ombre</param>
   private sealed record Misure(double[] Posti, double CanaleScuro, double Medio, double Colore, double Scuri);
}
