using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ARPhoto.Enums;
using ARPhoto.Modello;

namespace ARPhoto.Servizi;

/// <summary>
/// I file con una tabella di colori: <c>.cube</c>, <c>.3dl</c>, <c>.csp</c>, <c>.look</c>, <c>.1dls</c> e <c>.3dls</c>, e i profili colore che trasformano altri colori (<c>.icc</c>, <c>.icm</c>, letti da <see cref="ProfiloColore"/>).
/// Il tipo si riconosce da quello che c'è dentro, non dal nome. Si scrivono solo i <c>.cube</c>, che tutti leggono
/// </summary>
public static class FileTabelle
{
   public const string Estensione = "cube";

   private const long GrandezzaMassima = 600L << 20;

   private const int PuntiMassimi = 1 << 16;

   //Una tabella con curve d'ingresso si riscrive con almeno questi nodi: così le curve entrano nella griglia
   private const int LatoFitto = 65;

   /// <summary>Le tabelle, senza i profili</summary>
   public static IReadOnlyList<string> Tabelle { get; } = ["cube", "3dl", "csp", "look", "1dls", "3dls"];

   public static IReadOnlyList<string> Profili { get; } = ["icc", "icm"];

   /// <summary>La tabella di un file. Se non è uno di questi file, o è rovinato, o è un profilo per altri colori: <see cref="InvalidDataException"/></summary>
   public static TabellaColori Leggi(string percorso)
   {
      if (new FileInfo(percorso).Length > GrandezzaMassima)
      {
         throw new InvalidDataException(percorso);
      }

      return DaByte(File.ReadAllBytes(percorso), Path.GetFileNameWithoutExtension(percorso), Path.GetExtension(percorso));
   }

   /// <param name="estensione">Con il punto davanti: distingue i file che si scrivono nello stesso modo</param>
   internal static TabellaColori DaByte(byte[] file, string nome, string estensione = "")
   {
      (ContenutoTabella contenuto, FormatoTabella formato) = Contenuto(file, estensione);
      return new(nome, formato, Convert.ToHexStringLower(SHA256.HashData(file)), () => contenuto, () => file);
   }

   internal static (ContenutoTabella Contenuto, FormatoTabella Formato) Contenuto(byte[] file, string estensione = "")
   {
      if (ProfiloColore.Riconosce(file))
      {
         return ProfiloColore.Leggi(file);
      }

      Righe righe = new(Testo(file));
      string prima = righe.Guarda() ?? throw new InvalidDataException("Il file è vuoto");
      if (prima.StartsWith("CSPLUT", StringComparison.OrdinalIgnoreCase))
      {
         return (Controllata(Csp(righe)), FormatoTabella.Csp);
      }

      if (prima.StartsWith('<'))
      {
         return (Controllata(Look(righe.Tutto)), FormatoTabella.Look);
      }

      //Anche un 3dl può cominciare con dei numeri: lo dice la prima riga, più lunga di un colore o con un'intestazione sua
      bool intestato = righe.Tutto.Contains("LUT_1D_SIZE", StringComparison.OrdinalIgnoreCase) || righe.Tutto.Contains("LUT_3D_SIZE", StringComparison.OrdinalIgnoreCase);
      ContenutoTabella letto = Controllata(intestato ? Cube(righe) : Interi(righe));
      return (letto, estensione.ToUpperInvariant() switch { ".1DLS" => FormatoTabella.Curve, ".3DLS" => FormatoTabella.Testo, _ => intestato ? FormatoTabella.Cube : FormatoTabella.Tridielle });
   }

   private static string Testo(byte[] file) => file is [0xFF, 0xFE, ..] ? Encoding.Unicode.GetString(file, 2, file.Length - 2)
      : file is [0xEF, 0xBB, 0xBF, ..] ? Encoding.UTF8.GetString(file, 3, file.Length - 3)
      : file.AsSpan(0, Math.Min(file.Length, 4096)).Contains((byte)0) ? throw new InvalidDataException("Non è un file di testo") : Encoding.UTF8.GetString(file);

   private static ContenutoTabella Controllata(ContenutoTabella letto) => letto.Nodi.All(float.IsFinite) && Finite(letto.Ingresso) && Finite(letto.Uscita)
      ? letto : throw new InvalidDataException("Un numero non è valido");

   private static bool Finite(float[][]? curve) => curve is null || curve.All(c => c.All(float.IsFinite));

   #region Cube

   private static ContenutoTabella Cube(Righe righe)
   {
      int curva = 0, lato = 0;
      double[] minimo = [0, 0, 0], massimo = [1, 1, 1];
      double[]? limitiCurva = null, limitiLato = null;
      while (righe.Guarda() is string riga && !Numero(riga))
      {
         _ = righe.Prossima();
         string[] parole = Parole(riga);
         switch (parole[0].ToUpperInvariant())
         {
            case "LUT_1D_SIZE":
               curva = Misura(parole, PuntiMassimi);
               break;
            case "LUT_3D_SIZE":
               lato = Misura(parole, ContenutoTabella.LatoMassimo);
               break;
            case "DOMAIN_MIN":
               minimo = Tre(parole);
               break;
            case "DOMAIN_MAX":
               massimo = Tre(parole);
               break;
            case "LUT_1D_INPUT_RANGE":
               limitiCurva = Due(parole);
               break;
            case "LUT_3D_INPUT_RANGE":
               limitiLato = Due(parole);
               break;
         }
      }

      if (curva == 0 && lato == 0)
      {
         throw new InvalidDataException("Manca la grandezza della tabella");
      }

      float[][]? ingresso = curva > 0 ? Curve(righe, curva, limitiCurva is null ? minimo : [.. Enumerable.Repeat(limitiCurva[0], 3)], limitiCurva is null ? massimo : [.. Enumerable.Repeat(limitiCurva[1], 3)]) : null;
      if (lato == 0)
      {
         return new(0, [], ingresso, Punti: curva);
      }

      (double Da, double A)[] dove = [.. Enumerable.Range(0, 3).Select(c => limitiLato is null ? curva > 0 ? (0.0, 1.0) : (minimo[c], massimo[c]) : (limitiLato[0], limitiLato[1]))];
      if (dove.Any(d => !(d.A > d.Da)))
      {
         throw new InvalidDataException("I limiti dell'ingresso sono rovesciati");
      }

      if (dove.Any(d => d != (0, 1)))
      {
         //I nodi non vanno da 0 a 1: ci pensa una curva d'ingresso
         ingresso = [.. dove.Select((d, c) => ingresso is null ? ContenutoTabella.Curva(v => (v - d.Da) / (d.A - d.Da)) : [.. ingresso[c].Select(v => (float)((v - d.Da) / (d.A - d.Da)))])];
      }

      return new(lato, Nodi(righe, lato, rossoPrimo: true, 1), ingresso);
   }

   //I valori di tre curve, una riga per punto
   private static float[][] Curve(Righe righe, int quanti, double[] minimo, double[] massimo)
   {
      double[][] letti = [new double[quanti], new double[quanti], new double[quanti]];
      Span<double> colore = stackalloc double[3];
      for (int i = 0; i < quanti; i++)
      {
         Colore(righe.Prossima(), colore);
         for (int c = 0; c < 3; c++)
         {
            letti[c][i] = colore[c];
         }
      }

      return [.. letti.Select((valori, c) => massimo[c] > minimo[c] ? Uniforme(valori, minimo[c], massimo[c]) : throw new InvalidDataException("I limiti dell'ingresso sono rovesciati"))];
   }

   internal static float[] Uniforme(double[] valori, double da = 0, double a = 1) => ContenutoTabella.Curva(v =>
   {
      double t = Math.Clamp((v - da) / (a - da), 0, 1) * (valori.Length - 1);
      int i = Math.Clamp((int)t, 0, valori.Length - 2);
      return valori[i] + ((t - i) * (valori[i + 1] - valori[i]));
   });

   private static float[] Nodi(Righe righe, int lato, bool rossoPrimo, double pieno)
   {
      float[] nodi = new float[lato * lato * lato * 3];
      Span<double> colore = stackalloc double[3];
      for (int i = 0; i < lato * lato * lato; i++)
      {
         Colore(righe.Prossima(), colore);
         //Il primo che cambia nel file è il rosso o il blu; nella tabella è sempre il blu
         int primo = i % lato, secondo = i / lato % lato, terzo = i / (lato * lato), posto = (((((rossoPrimo ? primo : terzo) * lato) + secondo) * lato) + (rossoPrimo ? terzo : primo)) * 3;
         for (int c = 0; c < 3; c++)
         {
            nodi[posto + c] = (float)(colore[c] / pieno);
         }
      }

      return nodi;
   }

   /// <summary>Un file cube con quei numeri</summary>
   internal static byte[] InCube(string nome, ContenutoTabella tabella)
   {
      StringBuilder testo = new();
      _ = testo.Append("TITLE \"").Append(nome.Replace('"', '\'').ReplaceLineEndings(" ")).Append("\"\n");
      if (tabella.Lato == 0)
      {
         int punti = tabella.Punti is > 1 and <= PuntiMassimi ? tabella.Punti : ContenutoTabella.Passi + 1;
         _ = testo.Append(CultureInfo.InvariantCulture, $"LUT_1D_SIZE {punti}\n");
         for (int i = 0; i < punti; i++)
         {
            double v = i / (punti - 1.0);
            Riga(tabella.Colore(v, v, v));
         }
      }
      else
      {
         int lato = tabella.Ingresso is null && tabella.Uscita is null ? tabella.Lato : Math.Max(tabella.Lato, LatoFitto);
         _ = testo.Append(CultureInfo.InvariantCulture, $"LUT_3D_SIZE {lato}\n");
         double ultimo = lato - 1;
         for (int b = 0; b < lato; b++)
         {
            for (int g = 0; g < lato; g++)
            {
               for (int r = 0; r < lato; r++)
               {
                  Riga(lato == tabella.Lato && tabella.Ingresso is null ? Nodo((((r * lato) + g) * lato) + b) : tabella.Colore(r / ultimo, g / ultimo, b / ultimo));
               }
            }
         }
      }

      return Encoding.UTF8.GetBytes(testo.ToString());

      (double, double, double) Nodo(int i) => tabella.Uscita is null ? (tabella.Nodi[i * 3], tabella.Nodi[(i * 3) + 1], tabella.Nodi[(i * 3) + 2])
         : tabella.Colore(i / (tabella.Lato * tabella.Lato) / (tabella.Lato - 1.0), i / tabella.Lato % tabella.Lato / (tabella.Lato - 1.0), i % tabella.Lato / (tabella.Lato - 1.0));

      void Riga((double R, double G, double B) c) => testo.Append(CultureInfo.InvariantCulture, $"{c.R:0.######} {c.G:0.######} {c.B:0.######}\n");
   }

   /// <summary>Scrive la tabella di una regolazione, con l'ordine scelto. Se il file da cui viene è già così, resta uguale byte per byte</summary>
   public static void Scrivi(string percorso, RicercaColore valori)
   {
      TabellaColori tabella = valori.Tabella ?? new("", FormatoTabella.Cube, "", () => ContenutoTabella.Di(ContenutoTabella.LatoMinimo, (r, g, b) => (r, g, b)), () => []);
      byte[] file = tabella is { Formato: FormatoTabella.Cube, Id.Length: > 0 } && !valori.DatiBgr && !valori.TabellaRgb ? tabella.File : InCube(Path.GetFileNameWithoutExtension(percorso), Ordinata(valori, tabella.Contenuto));
      File.WriteAllBytes(percorso, file);
   }

   /// <summary>I numeri nell'ordine normale, senza scambi da fare</summary>
   internal static ContenutoTabella Ordinata(RicercaColore valori, ContenutoTabella c)
   {
      if (c.Lato == 0 || (!valori.DatiBgr && !valori.TabellaRgb))
      {
         return c;
      }

      int n = c.Lato;
      float[] nodi = new float[c.Nodi.Length];
      for (int i = 0; i < n * n * n; i++)
      {
         int r = i / (n * n), g = i / n % n, b = i % n, da = (valori.TabellaRgb ? (((b * n) + g) * n) + r : i) * 3;
         (nodi[i * 3], nodi[(i * 3) + 1], nodi[(i * 3) + 2]) = valori.DatiBgr ? (c.Nodi[da + 2], c.Nodi[da + 1], c.Nodi[da]) : (c.Nodi[da], c.Nodi[da + 1], c.Nodi[da + 2]);
      }

      return c with { Nodi = nodi };
   }

   #endregion

   #region Numeri interi

   //Un 3dl: forse un'intestazione, una riga con i posti dei nodi e poi i colori, con il blu che cambia per primo. Quanto vale il pieno lo dice l'intestazione o il numero più alto
   private static ContenutoTabella Interi(Righe righe)
   {
      double pieno = 0;
      while (righe.Guarda() is string riga && !Numero(riga))
      {
         string[] parole = Parole(righe.Prossima());
         if (parole.Length == 3 && parole[0].Equals("Mesh", StringComparison.OrdinalIgnoreCase) && int.TryParse(parole[2], out int bit) && bit is >= 8 and <= 16)
         {
            pieno = (1 << bit) - 1;
         }
      }

      List<double> numeri = [];
      double[]? posti = null;
      while (righe.Guarda() is string riga && Numero(riga))
      {
         string[] parole = Parole(righe.Prossima());
         if (posti is null && numeri.Count == 0 && parole.Length is > 1 and not 3)
         {
            posti = [.. parole.Select(Valore)];
         }
         else if (parole.Length == 3)
         {
            numeri.AddRange(parole.Select(Valore));
         }
         else
         {
            throw new InvalidDataException("Una riga non ha tre numeri");
         }

         if (numeri.Count > ContenutoTabella.LatoMassimo * ContenutoTabella.LatoMassimo * ContenutoTabella.LatoMassimo * 3L)
         {
            throw new InvalidDataException("Troppi colori");
         }
      }

      int quanti = numeri.Count / 3, lato = posti?.Length ?? (int)Math.Round(Math.Cbrt(quanti));
      //Con tre nodi per lato la riga dei posti è lunga quanto un colore
      if (posti is null && lato * lato * lato + 1 == quanti)
      {
         posti = [.. numeri.Take(3)];
         numeri.RemoveRange(0, 3);
         quanti--;
      }

      if (numeri.Count == 0)
      {
         throw new InvalidDataException("Non ci sono colori");
      }

      double alto = numeri.Max();
      if (pieno == 0)
      {
         pieno = alto <= 1 ? 1 : new[] { 255.0, 1023, 4095, 16383, 65535 }.FirstOrDefault(p => alto <= p, 0);
      }

      if (pieno == 0 || numeri.Min() < 0)
      {
         throw new InvalidDataException("I numeri sono fuori dai limiti");
      }

      if (lato is < ContenutoTabella.LatoMinimo or > ContenutoTabella.LatoMassimo || lato * lato * lato != quanti)
      {
         //Non è un cubo: una curva per canale
         return quanti is >= 2 and <= PuntiMassimi && posti is null
            ? new(0, [], [.. Enumerable.Range(0, 3).Select(c => Uniforme([.. Enumerable.Range(0, quanti).Select(i => numeri[(i * 3) + c] / pieno)]))], Punti: quanti)
            : throw new InvalidDataException("I colori non sono quanti dovrebbero");
      }

      float[] nodi = [.. numeri.Select(v => (float)(v / pieno))];
      return new(lato, nodi, posti is null ? null : Posti(posti));
   }

   //I posti dei nodi: di solito a passi uguali; altrimenti dicono a che nodo arriva un ingresso
   private static float[][]? Posti(double[] posti)
   {
      if (posti.Zip(posti.Skip(1)).Any(p => p.Second <= p.First) || posti[0] < 0)
      {
         throw new InvalidDataException("I posti dei nodi non salgono");
      }

      double pieno = new[] { 1.0, 255, 1023, 4095, 16383, 65535 }.FirstOrDefault(p => posti[^1] <= p + 1, posti[^1]);
      double passo = pieno / (posti.Length - 1);
      if (posti.Select((v, i) => Math.Abs(v - (i * passo))).Max() <= Math.Max(1.5, pieno * 0.002) && pieno > 1)
      {
         return null;
      }

      float[] curva = Uniforme([.. posti.Select(v => v / pieno)]);
      return [curva, curva, curva];
   }

   #endregion

   #region Csp

   //Per ogni canale una curva d'ingresso, con i suoi punti e i valori; poi la grandezza e i colori, con il rosso che cambia per primo
   private static ContenutoTabella Csp(Righe righe)
   {
      _ = righe.Prossima();
      string tipo = righe.Prossima().ToUpperInvariant();
      if (tipo is not ("1D" or "3D"))
      {
         throw new InvalidDataException("Tipo di tabella sconosciuto");
      }

      if (righe.Guarda()?.StartsWith("BEGIN METADATA", StringComparison.OrdinalIgnoreCase) == true)
      {
         while (!righe.Prossima().StartsWith("END METADATA", StringComparison.OrdinalIgnoreCase))
         {
         }
      }

      float[][] ingresso = new float[3][];
      bool uguale = true;
      for (int c = 0; c < 3; c++)
      {
         int quanti = Intero(righe.Prossima());
         double[] da = Numeri(righe, quanti), a = Numeri(righe, quanti);
         if (quanti is 0 or 1 || da.Zip(da.Skip(1)).Any(p => p.Second <= p.First))
         {
            if (quanti > 1)
            {
               throw new InvalidDataException("I punti di una curva non salgono");
            }

            (da, a) = ([0, 1], [0, 1]);
         }

         uguale &= da.SequenceEqual(a) && da[0] <= 0 && da[^1] >= 1;
         ingresso[c] = ContenutoTabella.Curva(v =>
         {
            int i = Array.FindIndex(da, p => p > v);
            return i == 0 ? a[0] : i < 0 ? a[^1] : a[i - 1] + ((v - da[i - 1]) / (da[i] - da[i - 1]) * (a[i] - a[i - 1]));
         });
      }

      if (tipo == "3D")
      {
         string[] lati = Parole(righe.Prossima());
         if (lati.Length != 3 || lati.Distinct().Count() != 1)
         {
            throw new InvalidDataException("I lati della tabella sono diversi");
         }

         int lato = Misura(["", lati[0]], ContenutoTabella.LatoMassimo);
         return new(lato, Nodi(righe, lato, rossoPrimo: true, 1), uguale ? null : ingresso);
      }

      int punti = Misura(["", righe.Prossima()], PuntiMassimi);
      float[][] curve = Curve(righe, punti, [0, 0, 0], [1, 1, 1]);
      return new(0, [], uguale ? curve : [.. curve.Select((curva, c) => ingresso[c].Select(v => Fra(curva, v)).ToArray())], Punti: punti);

      static float Fra(float[] curva, float v)
      {
         float t = Math.Clamp(v, 0, 1) * ContenutoTabella.Passi;
         int i = Math.Min((int)t, ContenutoTabella.Passi - 1);
         return curva[i] + ((t - i) * (curva[i + 1] - curva[i]));
      }
   }

   private static double[] Numeri(Righe righe, int quanti)
   {
      if (quanti is < 0 or > PuntiMassimi)
      {
         throw new InvalidDataException("Troppi punti in una curva");
      }

      double[] letti = quanti == 0 ? [] : [.. Parole(righe.Prossima()).Select(Valore)];
      return letti.Length == quanti ? letti : throw new InvalidDataException("I punti di una curva non sono quanti dovrebbero");
   }

   #endregion

   #region Look

   //Un XML con la grandezza e i numeri a virgola mobile, otto cifre esadecimali ognuno; la curva d'ingresso può esserci o no. Il rosso cambia per primo
   private static ContenutoTabella Look(string testo)
   {
      float[][]? ingresso = null;
      if (Pezzo(testo, "PRELUT") is string curva)
      {
         float[] valori = Esadecimali(curva);
         int punti = Grandezza(curva, PuntiMassimi);
         ingresso = valori.Length == punti * 3 ? [.. Enumerable.Range(0, 3).Select(c => Uniforme([.. Enumerable.Range(0, punti).Select(i => (double)valori[(i * 3) + c])]))]
            : valori.Length == punti && Uniforme([.. valori.Select(v => (double)v)]) is float[] unica ? [unica, unica, unica] : throw new InvalidDataException("La curva d'ingresso non è quanto dovrebbe");
      }

      string tabella = Pezzo(testo, "LUT") ?? throw new InvalidDataException("Manca la tabella");
      int lato = Grandezza(tabella, ContenutoTabella.LatoMassimo);
      float[] letti = Esadecimali(tabella);
      if (letti.Length != lato * lato * lato * 3)
      {
         throw new InvalidDataException("I colori non sono quanti dovrebbero");
      }

      float[] nodi = new float[letti.Length];
      for (int i = 0; i < letti.Length / 3; i++)
      {
         int posto = ((((i % lato * lato) + (i / lato % lato)) * lato) + (i / (lato * lato))) * 3;
         Array.Copy(letti, i * 3, nodi, posto, 3);
      }

      return new(lato, nodi, ingresso);
   }

   private static string? Pezzo(string testo, string nome)
   {
      int da = testo.IndexOf("<" + nome + ">", StringComparison.OrdinalIgnoreCase), a = da < 0 ? -1 : testo.IndexOf("</" + nome + ">", da, StringComparison.OrdinalIgnoreCase);
      return a < 0 ? null : testo[(da + nome.Length + 2)..a];
   }

   private static int Grandezza(string testo, int massima) => Misura(["", (Pezzo(testo, "size") ?? string.Empty).Trim(' ', '"', '\r', '\n', '\t')], massima);

   private static float[] Esadecimali(string testo)
   {
      string cifre = string.Concat((Pezzo(testo, "data") ?? string.Empty).Where(char.IsAsciiHexDigit));
      byte[] numeri = cifre.Length % 8 == 0 ? Convert.FromHexString(cifre) : throw new InvalidDataException("I numeri sono interrotti");
      return [.. Enumerable.Range(0, numeri.Length / 4).Select(i => BinaryPrimitives.ReadSingleLittleEndian(numeri.AsSpan(i * 4)))];
   }

   #endregion

   #region Righe e numeri

   //Le righe che contano: senza quelle vuote e i commenti
   private sealed class Righe(string testo)
   {
      private int _dove;
      private string? _pronta;

      public string Tutto => testo;

      public string? Guarda()
      {
         while (_pronta is null && _dove < testo.Length)
         {
            int fine = testo.AsSpan(_dove).IndexOfAny('\r', '\n');
            ReadOnlySpan<char> riga = (fine < 0 ? testo.AsSpan(_dove) : testo.AsSpan(_dove, fine)).Trim();
            _dove = fine < 0 ? testo.Length : _dove + fine + 1;
            if (!riga.IsEmpty && riga[0] != '#')
            {
               _pronta = riga.ToString();
            }
         }

         return _pronta;
      }

      public string Prossima()
      {
         string riga = Guarda() ?? throw new InvalidDataException("Il file finisce prima del previsto");
         _pronta = null;
         return riga;
      }
   }

   //La riga comincia con un numero: "3DMESH" no
   private static bool Numero(string riga) => double.TryParse(riga.AsSpan(0, riga.AsSpan().IndexOfAny(' ', '\t') is >= 0 and int fine ? fine : riga.Length), NumberStyles.Float, CultureInfo.InvariantCulture, out _);

   private static string[] Parole(string riga) => riga.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

   private static double Valore(string parola) => double.TryParse(parola, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && double.IsFinite(v) ? v : throw new InvalidDataException("Non è un numero: " + parola);

   private static int Intero(string parola) => int.TryParse(parola, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : throw new InvalidDataException("Non è un numero intero: " + parola);

   private static int Misura(string[] parole, int massima) => parole.Length == 2 && Intero(parole[1]) is int v && v >= ContenutoTabella.LatoMinimo && v <= massima ? v : throw new InvalidDataException("La grandezza della tabella non è valida");

   private static double[] Tre(string[] parole) => parole.Length == 4 ? [.. parole.Skip(1).Select(Valore)] : throw new InvalidDataException("Servono tre numeri");

   private static double[] Due(string[] parole) => parole.Length == 3 && Valore(parole[1]) is double da && Valore(parole[2]) is double a && a > da ? [da, a] : throw new InvalidDataException("Servono due numeri");

   private static void Colore(string riga, Span<double> colore)
   {
      ReadOnlySpan<char> resto = riga;
      for (int c = 0; c < colore.Length; c++)
      {
         resto = resto.TrimStart();
         int fine = resto.IndexOfAny(' ', '\t');
         ReadOnlySpan<char> parola = fine < 0 ? resto : resto[..fine];
         if (!double.TryParse(parola, NumberStyles.Float, CultureInfo.InvariantCulture, out colore[c]) || !double.IsFinite(colore[c]))
         {
            throw new InvalidDataException("Una riga non ha tre numeri");
         }

         resto = fine < 0 ? default : resto[fine..];
      }

      if (!resto.Trim().IsEmpty)
      {
         throw new InvalidDataException("Una riga ha più di tre numeri");
      }
   }

   #endregion
}
