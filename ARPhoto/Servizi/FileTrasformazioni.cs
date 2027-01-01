using System.Collections.Concurrent;
using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using ARPhoto.Modello.Ocio;

namespace ARPhoto.Servizi;

/// <summary>Una correzione CDL di un file: pendenza, somma e potenza per canale, e la saturazione</summary>
/// <param name="Nome">Il nome scritto nel file; può mancare</param>
public sealed record CorrezioneCdl(string Nome, double[] Pendenza, double[] Somma, double[] Potenza, double Saturazione, string Descrizione);

/// <summary>
/// I file che una configurazione OpenColorIO usa: tabelle <c>.spi1d</c>, <c>.spi3d</c>, <c>.cube</c>, <c>.csp</c>, <c>.3dl</c>, <c>.look</c>, matrici <c>.spimtx</c> e correzioni <c>.cc</c>, <c>.ccc</c>, <c>.cdl</c>.
/// Qui i valori possono uscire da 0–1, a differenza di <see cref="FileTabelle"/>
/// </summary>
public static class FileTrasformazioni
{
   private const long GrandezzaMassima = 600L << 20;
   private const int PuntiMassimi = 1024 * 1024, LatoMassimo = 129;

   private static readonly ConcurrentDictionary<(string, DateTime, string), OperazioneColore[]> _letti = new();

   /// <summary>I file con una correzione CDL</summary>
   public static IReadOnlyList<string> Cdl { get; } = ["cc", "ccc", "cdl"];

   /// <summary>Le operazioni di un file</summary>
   /// <param name="fraPunti">Come si trovano i valori fra due punti: <c>tetrahedral</c> e <c>best</c> valgono per le griglie; con gli altri contano tutti i nodi intorno</param>
   /// <param name="quale">Quale correzione di un file che ne ha più di una: il nome o il numero</param>
   internal static IReadOnlyList<OperazioneColore> Leggi(string percorso, string fraPunti, string quale, string stile, bool vecchia)
   {
      try
      {
         return _letti.GetOrAdd((percorso, File.GetLastWriteTimeUtc(percorso), $"{fraPunti}|{quale}|{stile}|{vecchia}"), _ => Letto(percorso, fraPunti, quale, stile, vecchia));
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or XmlException)
      {
         throw new ErroreConfigurazione(TipoErrore.FileRovinato, Path.GetFileName(percorso));
      }
   }

   private static OperazioneColore[] Letto(string percorso, string fraPunti, string quale, string stile, bool vecchia)
   {
      if (new FileInfo(percorso).Length > GrandezzaMassima)
      {
         throw new InvalidDataException(percorso);
      }

      bool tetraedri = fraPunti is "tetrahedral" or "best";
      switch (Path.GetExtension(percorso).ToLowerInvariant())
      {
         case ".spi1d":
            return [Spi1d(File.ReadAllLines(percorso))];
         case ".spi3d":
            return [Spi3d(File.ReadLines(percorso), tetraedri)];
         case ".spimtx":
            double[] m = [.. File.ReadAllLines(percorso).SelectMany(Parole).Select(Numero)];
            return m.Length == 12 ? [new OperazioneMatrice([m[0], m[1], m[2], m[4], m[5], m[6], m[8], m[9], m[10]], [m[3] / 65535, m[7] / 65535, m[11] / 65535])] : throw new InvalidDataException(percorso);
         case ".cube":
            return Cube(File.ReadLines(percorso), tetraedri);
         case ".csp":
            return Csp([.. File.ReadLines(percorso).Select(r => r.Trim()).Where(r => r.Length > 0)], tetraedri);
         case ".3dl" or ".look":
            Modello.ContenutoTabella tabella = FileTabelle.Leggi(percorso).Contenuto;
            OperazioneColore? prima = tabella.Ingresso is null ? null : new OperazionePunti([.. tabella.Ingresso.Select(c => new CurvaPunti(c))]);
            return [.. new[] { prima, tabella.Lato > 0 ? new OperazioneGriglia(tabella.Lato, tabella.Nodi, tetraedri) : null }.OfType<OperazioneColore>()];
         case ".cc" or ".ccc" or ".cdl":
            IReadOnlyList<CorrezioneCdl> tutte = LeggiCdl(percorso);
            CorrezioneCdl scelta = quale.Length == 0 ? tutte[0] : tutte.FirstOrDefault(c => c.Nome == quale) ?? (int.TryParse(quale, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i) && i >= 0 && i < tutte.Count ? tutte[i] : throw new InvalidDataException(quale));
            return CatenaColore.Cdl(scelta.Pendenza, scelta.Somma, scelta.Potenza, scelta.Saturazione, stile, vecchia);
         default:
            throw new ErroreConfigurazione(TipoErrore.TrasformazioneSconosciuta, Path.GetFileName(percorso));
      }
   }

   #region Tabelle

   private static OperazionePunti Spi1d(string[] righe)
   {
      double da = 0, a = 1;
      int quanti = 0, canali = 0, i = 0;
      for (; i < righe.Length && !righe[i].TrimStart().StartsWith('{'); i++)
      {
         string[] p = Parole(righe[i]);
         switch (p.Length > 1 ? p[0].ToLowerInvariant() : string.Empty)
         {
            case "from" when p.Length > 2:
               (da, a) = (Numero(p[1]), Numero(p[2]));
               break;
            case "length":
               quanti = Intero(p[1], PuntiMassimi);
               break;
            case "components":
               canali = Intero(p[1], 3, 1);
               break;
         }
      }

      if (quanti < 2 || canali == 0)
      {
         throw new InvalidDataException("Manca la grandezza della tabella");
      }

      float[][] valori = [new float[quanti], new float[quanti], new float[quanti]];
      int fatti = 0;
      for (i++; i < righe.Length && !righe[i].TrimStart().StartsWith('}'); i++)
      {
         string[] p = Parole(righe[i]);
         if (p.Length == 0)
         {
            continue;
         }

         if (p.Length != canali || fatti >= quanti)
         {
            throw new InvalidDataException("I punti di una curva non sono quanti dovrebbero");
         }

         for (int c = 0; c < 3; c++)
         {
            valori[c][fatti] = canali == 1 ? (float)Numero(p[0]) : c < canali ? (float)Numero(p[c]) : 0;
         }

         fatti++;
      }

      return fatti == quanti ? new([.. valori.Select(v => new CurvaPunti(v, da, a))]) : throw new InvalidDataException("I punti di una curva non sono quanti dovrebbero");
   }

   private static OperazioneGriglia Spi3d(IEnumerable<string> righe, bool tetraedri)
   {
      using IEnumerator<string> r = righe.GetEnumerator();
      if (!r.MoveNext() || !r.Current.StartsWith("SPILUT", StringComparison.OrdinalIgnoreCase) || !r.MoveNext() || !r.MoveNext())
      {
         throw new InvalidDataException("Non è una tabella");
      }

      string[] lati = Parole(r.Current);
      if (lati.Length != 3 || lati.Distinct().Count() != 1)
      {
         throw new InvalidDataException("I lati della tabella sono diversi");
      }

      int lato = Intero(lati[0], LatoMassimo), fatti = 0;
      float[] nodi = new float[lato * lato * lato * 3];
      while (r.MoveNext())
      {
         string[] p = Parole(r.Current);
         if (p.Length < 6)
         {
            continue;
         }

         int posto = ((((Intero(p[0], lato - 1, 0) * lato) + Intero(p[1], lato - 1, 0)) * lato) + Intero(p[2], lato - 1, 0)) * 3;
         (nodi[posto], nodi[posto + 1], nodi[posto + 2]) = ((float)Numero(p[3]), (float)Numero(p[4]), (float)Numero(p[5]));
         fatti++;
      }

      return fatti == lato * lato * lato ? new(lato, nodi, tetraedri) : throw new InvalidDataException("I colori non sono quanti dovrebbero");
   }

   private static OperazioneColore[] Cube(IEnumerable<string> righe, bool tetraedri)
   {
      int curva = 0, lato = 0;
      double[] minimo = [0, 0, 0], massimo = [1, 1, 1];
      double[]? limitiCurva = null, limitiLato = null;
      List<float> numeri = [];
      foreach (string riga in righe)
      {
         string[] p = Parole(riga);
         if (p.Length == 0 || p[0].StartsWith('#'))
         {
            continue;
         }

         switch (p[0].ToUpperInvariant())
         {
            case "TITLE":
               break;
            case "LUT_1D_SIZE":
               curva = Intero(p[^1], PuntiMassimi);
               break;
            case "LUT_3D_SIZE":
               lato = Intero(p[^1], LatoMassimo);
               break;
            case "DOMAIN_MIN" when p.Length == 4:
               minimo = [.. p.Skip(1).Select(Numero)];
               break;
            case "DOMAIN_MAX" when p.Length == 4:
               massimo = [.. p.Skip(1).Select(Numero)];
               break;
            case "LUT_1D_INPUT_RANGE" when p.Length == 3:
               limitiCurva = [Numero(p[1]), Numero(p[2])];
               break;
            case "LUT_3D_INPUT_RANGE" when p.Length == 3:
               limitiLato = [Numero(p[1]), Numero(p[2])];
               break;
            default:
               if (p.Length != 3)
               {
                  throw new InvalidDataException("Una riga non ha tre numeri");
               }

               numeri.AddRange(p.Select(v => (float)Numero(v)));
               break;
         }
      }

      if ((curva == 0 && lato == 0) || numeri.Count != 3L * (curva + ((long)lato * lato * lato)))
      {
         throw new InvalidDataException("I colori non sono quanti dovrebbero");
      }

      List<OperazioneColore> tutte = [];
      if (curva > 0)
      {
         tutte.Add(new OperazionePunti([.. Enumerable.Range(0, 3).Select(c => new CurvaPunti([.. Enumerable.Range(0, curva).Select(i => numeri[(i * 3) + c])], limitiCurva?[0] ?? minimo[c], limitiCurva?[1] ?? massimo[c]))]));
      }

      if (lato > 0)
      {
         if (limitiLato is not null)
         {
            (minimo, massimo) = ([.. Enumerable.Repeat(limitiLato[0], 3)], [.. Enumerable.Repeat(limitiLato[1], 3)]);
         }
         else if (curva > 0)
         {
            (minimo, massimo) = ([0, 0, 0], [1, 1, 1]);
         }

         if (minimo.Any(v => v != 0) || massimo.Any(v => v != 1))
         {
            tutte.Add(new OperazioneMatrice([1 / (massimo[0] - minimo[0]), 0, 0, 0, 1 / (massimo[1] - minimo[1]), 0, 0, 0, 1 / (massimo[2] - minimo[2])], [.. minimo.Select((v, c) => -v / (massimo[c] - v))]));
         }

         tutte.Add(new OperazioneGriglia(lato, RossoPrimo(numeri, curva * 3, lato), tetraedri));
      }

      return [.. tutte];
   }

   //Nei file il rosso cambia per primo, nella griglia il blu
   private static float[] RossoPrimo(List<float> numeri, int da, int lato)
   {
      float[] nodi = new float[lato * lato * lato * 3];
      for (int i = 0; i < lato * lato * lato; i++)
      {
         int posto = ((((i % lato * lato) + (i / lato % lato)) * lato) + (i / (lato * lato))) * 3;
         for (int c = 0; c < 3; c++)
         {
            nodi[posto + c] = numeri[da + (i * 3) + c];
         }
      }

      return nodi;
   }

   private static OperazioneColore[] Csp(string[] righe, bool tetraedri)
   {
      int i = 0;
      if (righe.Length < 2 || !righe[i++].StartsWith("CSPLUT", StringComparison.OrdinalIgnoreCase))
      {
         throw new InvalidDataException("Non è una tabella");
      }

      bool griglia = righe[i++].Equals("3D", StringComparison.OrdinalIgnoreCase);
      if (Prossima().StartsWith("BEGIN METADATA", StringComparison.OrdinalIgnoreCase))
      {
         while (!Prossima().StartsWith("END METADATA", StringComparison.OrdinalIgnoreCase))
         {
         }
      }
      else
      {
         i--;
      }

      CurvaPunti[] prima = new CurvaPunti[3];
      bool conPrima = false;
      for (int c = 0; c < 3; c++)
      {
         int quanti = Intero(Prossima(), PuntiMassimi, 0);
         double[] x = quanti == 0 ? [0, 1] : [.. Parole(Prossima()).Select(Numero)], y = quanti == 0 ? [0, 1] : [.. Parole(Prossima()).Select(Numero)];
         if (x.Length < 2 || x.Length != y.Length || (quanti > 0 && x.Length != quanti) || Enumerable.Range(1, x.Length - 1).Any(k => !(x[k] > x[k - 1])))
         {
            throw new InvalidDataException("I punti di una curva non sono quanti dovrebbero");
         }

         conPrima |= !x.SequenceEqual(y);
         prima[c] = Morbida(x, y);
      }

      List<OperazioneColore> tutte = conPrima ? [new OperazionePunti(prima)] : [];
      int lato = Intero(Parole(Prossima())[0], griglia ? LatoMassimo : PuntiMassimi), punti = griglia ? lato * lato * lato : lato;
      List<float> numeri = new(punti * 3);
      for (int k = 0; k < punti; k++)
      {
         string[] p = Parole(Prossima());
         numeri.AddRange(p.Length == 3 ? p.Select(v => (float)Numero(v)) : throw new InvalidDataException("Una riga non ha tre numeri"));
      }

      tutte.Add(griglia ? new OperazioneGriglia(lato, RossoPrimo(numeri, 0, lato), tetraedri) : new OperazionePunti([.. Enumerable.Range(0, 3).Select(c => new CurvaPunti([.. Enumerable.Range(0, lato).Select(k => numeri[(k * 3) + c])]))]));
      return [.. tutte];

      string Prossima() => i < righe.Length ? righe[i++] : throw new InvalidDataException("Il file finisce prima del previsto");
   }

   //La curva che passa per i punti senza spigoli: in ognuno la pendenza è quella fra i due vicini
   private static CurvaPunti Morbida(double[] x, double[] y)
   {
      float[] valori = new float[65536];
      for (int i = 0, k = 0; i < valori.Length; i++)
      {
         double v = x[0] + ((x[^1] - x[0]) * i / (valori.Length - 1));
         while (k < x.Length - 2 && v >= x[k + 1])
         {
            k++;
         }

         double largo = x[k + 1] - x[k], t = Math.Min((v - x[k]) / largo, 1), sale = y[k + 1] - y[k];
         double? prima = k > 0 ? (y[k + 1] - y[k - 1]) * largo / (x[k + 1] - x[k - 1]) : null, dopo = k < x.Length - 2 ? (y[k + 2] - y[k]) * largo / (x[k + 2] - x[k]) : null;
         double da = prima ?? (dopo is double d ? (2 * sale) - d : sale), a = dopo ?? (prima is double p ? (2 * sale) - p : sale);
         valori[i] = (float)(y[k] + (t * (da + (t * ((3 * sale) - (2 * da) - a + (t * (da + a - (2 * sale))))))));
      }

      return new(valori, x[0], x[^1]);
   }

   private static string[] Parole(string riga) => riga.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

   private static double Numero(string testo) => double.TryParse(testo, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && double.IsFinite(v) ? v : throw new InvalidDataException("Non è un numero: " + testo);

   private static int Intero(string testo, int massimo, int minimo = 2) => int.TryParse(testo, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) && v >= minimo && v <= massimo ? v : throw new InvalidDataException("Non è un numero giusto: " + testo);

   #endregion

   #region Correzioni CDL

   /// <summary>Le correzioni di un file <c>.cc</c>, <c>.ccc</c> o <c>.cdl</c>. Se non ne ha nessuna, o è rovinato: <see cref="InvalidDataException"/></summary>
   public static IReadOnlyList<CorrezioneCdl> LeggiCdl(string percorso)
   {
      if (new FileInfo(percorso).Length > 1 << 25)
      {
         throw new InvalidDataException(percorso);
      }

      try
      {
         using XmlReader lettore = XmlReader.Create(percorso, new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
         XElement radice = XElement.Load(lettore);
         CorrezioneCdl[] tutte = [.. radice.DescendantsAndSelf().Where(e => Nome(e) == "colorcorrection").Select(Una)];
         return tutte.Length > 0 ? tutte : throw new InvalidDataException("Non ci sono correzioni");
      }
      catch (XmlException ex)
      {
         throw new InvalidDataException(ex.Message);
      }

      static string Nome(XElement e) => e.Name.LocalName.ToLowerInvariant();

      static CorrezioneCdl Una(XElement e)
      {
         XElement? toni = e.Elements().FirstOrDefault(x => Nome(x) is "sopnode" or "asc_sop"), colore = e.Elements().FirstOrDefault(x => Nome(x) is "satnode" or "asc_sat");
         double[] saturazione = Numeri(colore, "saturation", 1, 1);
         string descrizione = e.Descendants().FirstOrDefault(x => Nome(x) == "description")?.Value.Trim() ?? string.Empty;
         return new(e.Attribute("id")?.Value ?? string.Empty, Numeri(toni, "slope", 3, 1), Numeri(toni, "offset", 3, 0), Numeri(toni, "power", 3, 1), saturazione[0], descrizione);
      }

      static double[] Numeri(XElement? dove, string nome, int quanti, double base0)
      {
         string? testo = dove?.Elements().FirstOrDefault(x => Nome(x) == nome)?.Value;
         double[] letti = testo is null ? [.. Enumerable.Repeat(base0, quanti)] : [.. Parole(testo).Select(Numero)];
         return letti.Length == quanti ? letti : throw new InvalidDataException("Una correzione non ha i numeri che dovrebbe");
      }
   }

   /// <summary>Scrive una correzione in un file <c>.cc</c></summary>
   public static void ScriviCdl(string percorso, CorrezioneCdl c)
   {
      XNamespace n = "urn:ASC:CDL:v1.01";
      XElement radice = new(n + "ColorCorrection", new XAttribute("id", c.Nome),
         new XElement(n + "SOPNode", c.Descrizione.Length > 0 ? new XElement(n + "Description", c.Descrizione) : null, new XElement(n + "Slope", Scritti(c.Pendenza)), new XElement(n + "Offset", Scritti(c.Somma)), new XElement(n + "Power", Scritti(c.Potenza))),
         new XElement(n + "SatNode", new XElement(n + "Saturation", Scritti([c.Saturazione]))));
      new XDocument(new XDeclaration("1.0", "UTF-8", null), radice).Save(percorso);

      static string Scritti(double[] v) => string.Join(' ', v.Select(x => x.ToString("0.######", CultureInfo.InvariantCulture)));
   }

   #endregion
}
