using System.Buffers.Binary;
using System.Text;
using ARPhoto.Enums;
using ARPhoto.Modello;

namespace ARPhoto.Servizi;

/// <summary>
/// I profili colore che cambiano i colori invece di descrivere un dispositivo: da RGB a RGB (device link) e astratti, che lavorano in Lab o in XYZ. Diventano una tabella come le altre.
/// Si scrive anche il profilo di una tabella: nei PSD chi legge usa quello
/// </summary>
internal static class ProfiloColore
{
   private const int Intestazione = 128, Voce = 12, Canali = ContenutoTabella.Canali;

   //I nodi di un profilo che non è fatto solo di curve, nodi e curve
   private const int LatoFitto = 65;

   //Oltre, un profilo diventa enorme e non si guadagna niente
   private const int LatoScritto = 129;

   private const int EtichetteMassime = 1000, ElementiMassimi = 64;

   private static ReadOnlySpan<byte> Firma => "acsp"u8;

   public static bool Riconosce(byte[] file) => file.Length > Intestazione + 4 && file.AsSpan(36, 4).SequenceEqual(Firma);

   #region Lettura

   //Un passaggio: tre numeri ne danno altri tre
   private delegate (double, double, double) Conto(double a, double b, double c);

   private abstract record Passaggio
   {
      public abstract Conto Conto { get; }
   }

   private sealed record Curve(Func<double, double>[] Tre) : Passaggio
   {
      public override Conto Conto => (a, b, c) => (Tre[0](a), Tre[1](b), Tre[2](c));
   }

   private sealed record Matrice(double[] Numeri, double[] Somma) : Passaggio
   {
      public override Conto Conto => (a, b, c) => (Riga(0, a, b, c), Riga(1, a, b, c), Riga(2, a, b, c));

      private double Riga(int r, double a, double b, double c) => (Numeri[r * 3] * a) + (Numeri[(r * 3) + 1] * b) + (Numeri[(r * 3) + 2] * c) + Somma[r];

      public bool Uguale => Numeri.Select((v, i) => Math.Abs(v - (i % 4 == 0 ? 1 : 0))).Max() < 1e-6 && Somma.All(v => Math.Abs(v) < 1e-6);
   }

   private sealed record Griglia(ContenutoTabella Tabella) : Passaggio
   {
      public override Conto Conto => (a, b, c) => Tabella.Colore(a, b, c);
   }

   public static (ContenutoTabella Contenuto, FormatoTabella Formato) Leggi(byte[] file)
   {
      Lettore r = new(file);
      string classe = r.Testo(12), ingresso = r.Testo(16), uscita = r.Testo(20);
      bool astratto = classe == "abst";
      if (!(classe == "link" && ingresso == "RGB " && uscita == "RGB ") && !(astratto && ingresso is "Lab " or "XYZ " && uscita is "Lab " or "XYZ "))
      {
         throw new InvalidDataException("Il profilo non trasforma colori RGB in altri colori RGB");
      }

      int quante = r.U32(Intestazione);
      if (quante is < 1 or > EtichetteMassime)
      {
         throw new InvalidDataException("Troppe etichette");
      }

      Dictionary<string, (int Dove, int Lungo)> etichette = [];
      for (int i = 0; i < quante; i++)
      {
         int voce = Intestazione + 4 + (i * Voce);
         etichette[r.Testo(voce)] = (r.U32(voce + 4), r.U32(voce + 8));
      }

      List<Passaggio> passaggi = etichette.TryGetValue("D2B0", out (int Dove, int Lungo) dove) || etichette.TryGetValue("A2B0", out dove) ? Trasforma(r.Pezzo(dove.Dove, dove.Lungo), out Codifica codifica)
         : throw new InvalidDataException("Nel profilo manca la trasformazione");
      _ = passaggi.RemoveAll(p => p is Matrice { Uguale: true });
      if (astratto)
      {
         return (Astratto([.. passaggi.Select(p => p.Conto)], codifica, ingresso == "Lab ", uscita == "Lab "), FormatoTabella.Astratto);
      }

      //Curve, nodi e curve: la tabella li tiene così come sono
      float[][]? prima = passaggi is [Curve c, ..] ? Campioni(c) : null;
      int dopo = prima is null ? 0 : 1;
      if (passaggi.Count == dopo)
      {
         return (new(0, [], prima, Punti: ContenutoTabella.Passi + 1), FormatoTabella.DeviceLink);
      }

      if (passaggi[dopo] is Griglia { Tabella: ContenutoTabella nodi } && (passaggi.Count == dopo + 1 || (passaggi.Count == dopo + 2 && passaggi[^1] is Curve)))
      {
         return (nodi with { Ingresso = prima, Uscita = passaggi.Count == dopo + 2 ? Campioni((Curve)passaggi[^1]) : null }, FormatoTabella.DeviceLink);
      }

      return (ContenutoTabella.Di(LatoFitto, (a, b, c) => Tutti([.. passaggi.Select(p => p.Conto)], a, b, c)), FormatoTabella.DeviceLink);
   }

   private static float[][] Campioni(Curve curve) => [.. curve.Tre.Select(c => ContenutoTabella.Curva(c))];

   private static (double, double, double) Tutti(Conto[] conti, double a, double b, double c)
   {
      foreach (Conto conto in conti)
      {
         (a, b, c) = conto(a, b, c);
      }

      return (a, b, c);
   }

   //Come i numeri di un profilo dicono un colore Lab o XYZ
   private enum Codifica
   {
      //Le vecchie tabelle a 16 bit: il pieno è 65280
      Sedici,

      //A 8 bit, e tutte quelle della versione 4: il pieno è 1
      Piena,

      //I valori veri
      Vera
   }

   private static List<Passaggio> Trasforma(Lettore r, out Codifica codifica)
   {
      string tipo = r.Testo(0);
      codifica = tipo switch { "mft2" => Codifica.Sedici, "mpet" => Codifica.Vera, _ => Codifica.Piena };
      return tipo switch
      {
         "mft1" => Tabelle(r, 1),
         "mft2" => Tabelle(r, 2),
         "mAB " => ConCurve(r),
         "mpet" => Elementi(r),
         _ => throw new InvalidDataException("Trasformazione sconosciuta: " + tipo)
      };
   }

   private static void Tre(int ingressi, int uscite)
   {
      if (ingressi != Canali || uscite != Canali)
      {
         throw new InvalidDataException("Il profilo non ha tre canali");
      }
   }

   private static int Lato(int lato) => lato is >= ContenutoTabella.LatoMinimo and <= ContenutoTabella.LatoMassimo ? lato : throw new InvalidDataException("La griglia non è valida");

   //La matrice vale solo se l'ingresso è XYZ: per gli altri colori deve essere uguale
   private static List<Passaggio> Tabelle(Lettore r, int byteOgni)
   {
      Tre(r.U8(8), r.U8(9));
      int lato = Lato(r.U8(10)), prima = byteOgni == 1 ? 256 : r.U16(48), dopo = byteOgni == 1 ? 256 : r.U16(50), dove = byteOgni == 1 ? 48 : 52;
      if (prima is < 2 or > 4096 || dopo is < 2 or > 4096)
      {
         throw new InvalidDataException("Le curve del profilo non sono valide");
      }

      Matrice matrice = new([.. Enumerable.Range(0, 9).Select(i => r.Fisso(12 + (i * 4)))], [0, 0, 0]);
      Curve ingresso = LeCurve(prima);
      Griglia griglia = Nodi([lato, lato, lato]);
      return [matrice, ingresso, griglia, LeCurve(dopo)];

      double Numero() => byteOgni == 1 ? r.U8(dove++) / 255.0 : r.U16((dove += 2) - 2) / 65535.0;

      Curve LeCurve(int quanti) => new([.. Enumerable.Range(0, Canali).Select(_ => Campionata([.. Enumerable.Range(0, quanti).Select(_ => Numero())]))]);

      Griglia Nodi(int[] lati) => new(new ContenutoTabella(lati[0], [.. Enumerable.Range(0, lati[0] * lati[1] * lati[2] * Canali).Select(_ => (float)Numero())], null));
   }

   private static Func<double, double> Campionata(double[] valori) => v =>
   {
      double t = (v > 0 ? Math.Min(v, 1) : 0) * (valori.Length - 1);
      int i = Math.Min((int)t, valori.Length - 2);
      return valori[i] + ((t - i) * (valori[i + 1] - valori[i]));
   };

   //Curve, nodi, curve, matrice e curve: ogni parte c'è se ha un posto
   private static List<Passaggio> ConCurve(Lettore r)
   {
      Tre(r.U8(8), r.U8(9));
      List<Passaggio> passaggi = [];
      int b = r.U32(12), matrice = r.U32(16), m = r.U32(20), nodi = r.U32(24), a = r.U32(28);
      Aggiungi(a);
      if (nodi != 0)
      {
         int[] lati = [r.U8(nodi), r.U8(nodi + 1), r.U8(nodi + 2)];
         int precisione = r.U8(nodi + 16), dove = nodi + 20;
         passaggi.Add(NodiDi(lati, i => precisione switch { 1 => r.U8(dove + i) / 255.0, 2 => r.U16(dove + (i * 2)) / 65535.0, _ => throw new InvalidDataException("Precisione sconosciuta") }));
      }

      Aggiungi(m);
      if (matrice != 0)
      {
         passaggi.Add(new Matrice([.. Enumerable.Range(0, 9).Select(i => r.Fisso(matrice + (i * 4)))], [.. Enumerable.Range(9, 3).Select(i => r.Fisso(matrice + (i * 4)))]));
      }

      Aggiungi(b);
      return passaggi;

      void Aggiungi(int dove)
      {
         if (dove == 0)
         {
            return;
         }

         Func<double, double>[] tre = new Func<double, double>[Canali];
         bool uguali = true;
         for (int c = 0; c < Canali; c++)
         {
            (tre[c], int lunga, bool uguale) = UnaCurva(r, dove);
            uguali &= uguale;
            dove += (lunga + 3) & ~3;
         }

         if (!uguali)
         {
            passaggi.Add(new Curve(tre));
         }
      }
   }

   //Se i lati sono diversi la griglia si rifà con lati uguali
   private static Griglia NodiDi(int[] lati, Func<int, double> numero)
   {
      foreach (int lato in lati)
      {
         _ = Lato(lato);
      }

      float[] letti = [.. Enumerable.Range(0, lati[0] * lati[1] * lati[2] * Canali).Select(i => (float)numero(i))];
      if (lati[0] == lati[1] && lati[1] == lati[2])
      {
         return new(new ContenutoTabella(lati[0], letti, null));
      }

      return new(ContenutoTabella.Di(LatoFitto, (r, g, b) =>
      {
         double[] t = [r * (lati[0] - 1), g * (lati[1] - 1), b * (lati[2] - 1)], somma = new double[Canali];
         int[] i = [.. t.Select((v, c) => Math.Min((int)v, lati[c] - 2))];
         for (int k = 0; k < 8; k++)
         {
            int[] passo = [k & 1, (k >> 1) & 1, k >> 2];
            double peso = passo.Select((p, c) => p == 1 ? t[c] - i[c] : 1 - (t[c] - i[c])).Aggregate(1.0, (x, y) => x * y);
            int posto = ((((i[0] + passo[0]) * lati[1]) + i[1] + passo[1]) * lati[2]) + i[2] + passo[2];
            for (int c = 0; c < Canali; c++)
            {
               somma[c] += peso * letti[(posto * Canali) + c];
            }
         }

         return (somma[0], somma[1], somma[2]);
      }));
   }

   private static (Func<double, double> Curva, int Lunga, bool Uguale) UnaCurva(Lettore r, int dove)
   {
      const int Testa = 12;
      switch (r.Testo(dove))
      {
         case "curv":
            int quanti = r.U32(dove + 8);
            if (quanti is < 0 or > 1 << 16)
            {
               throw new InvalidDataException("Una curva ha troppi punti");
            }

            if (quanti == 0)
            {
               return (v => v, Testa, true);
            }

            if (quanti == 1)
            {
               double gamma = r.U16(dove + Testa) / 256.0;
               return (v => Potenza(v, gamma), Testa + 2, gamma == 1);
            }

            double[] punti = [.. Enumerable.Range(0, quanti).Select(i => r.U16(dove + Testa + (i * 2)) / 65535.0)];
            return (Campionata(punti), Testa + (quanti * 2), quanti == 2 && punti is [0, 1]);
         case "para":
            int tipo = r.U16(dove + 8), parametri = tipo switch { 0 => 1, 1 => 3, 2 => 4, 3 => 5, 4 => 7, _ => throw new InvalidDataException("Curva sconosciuta") };
            double[] p = [.. Enumerable.Range(0, 7).Select(i => i < parametri ? r.Fisso(dove + Testa + (i * 4)) : 0)];
            (double g, double a, double b, double c, double d, double e, double f) = (p[0], p[1], p[2], p[3], p[4], p[5], p[6]);
            Func<double, double> curva = tipo switch
            {
               0 => x => Potenza(x, g),
               1 => x => (a * x) + b >= 0 ? Potenza((a * x) + b, g) : 0,
               2 => x => (a * x) + b >= 0 ? Potenza((a * x) + b, g) + c : c,
               3 => x => x >= d ? Potenza((a * x) + b, g) : c * x,
               _ => x => x >= d ? Potenza((a * x) + b, g) + e : (c * x) + f
            };
            return (curva, Testa + (parametri * 4), tipo == 0 && g == 1);
         default:
            throw new InvalidDataException("Curva sconosciuta: " + r.Testo(dove));
      }
   }

   private static double Potenza(double v, double g) => v <= 0 ? 0 : Math.Pow(v, g);

   //Una fila di elementi a virgola mobile
   private static List<Passaggio> Elementi(Lettore r)
   {
      Tre(r.U16(8), r.U16(10));
      int quanti = r.U32(12);
      if (quanti is < 1 or > ElementiMassimi)
      {
         throw new InvalidDataException("Troppi elementi");
      }

      List<Passaggio> passaggi = [];
      for (int i = 0; i < quanti; i++)
      {
         int dove = r.U32(16 + (i * 8));
         string tipo = r.Testo(dove);
         if (tipo is "bACS" or "eACS")
         {
            continue;
         }

         Tre(r.U16(dove + 8), r.U16(dove + 10));
         switch (tipo)
         {
            case "cvst":
               passaggi.Add(new Curve([.. Enumerable.Range(0, Canali).Select(c => ATratti(r, dove + r.U32(dove + 12 + (c * 8))))]));
               break;
            case "matf":
               passaggi.Add(new Matrice([.. Enumerable.Range(0, 9).Select(k => r.Virgola(dove + 12 + (k * 4)))], [.. Enumerable.Range(9, 3).Select(k => r.Virgola(dove + 12 + (k * 4)))]));
               break;
            case "clut":
               passaggi.Add(NodiDi([r.U8(dove + 12), r.U8(dove + 13), r.U8(dove + 14)], k => r.Virgola(dove + 28 + (k * 4))));
               break;
            default:
               throw new InvalidDataException("Elemento sconosciuto: " + tipo);
         }
      }

      return passaggi;
   }

   private static Func<double, double> ATratti(Lettore r, int dove)
   {
      int quanti = r.U16(dove + 8);
      if (r.Testo(dove) != "curf" || quanti is < 1 or > 256)
      {
         throw new InvalidDataException("Curva a tratti non valida");
      }

      double[] confini = [.. Enumerable.Range(0, quanti - 1).Select(i => r.Virgola(dove + 12 + (i * 4)))];
      Func<double, double>[] tratti = new Func<double, double>[quanti];
      int qui = dove + 12 + ((quanti - 1) * 4);
      for (int i = 0; i < quanti; i++)
      {
         switch (r.Testo(qui))
         {
            case "parf":
               int tipo = r.U16(qui + 8), parametri = tipo switch { 0 => 4, 1 or 2 => 5, _ => throw new InvalidDataException("Tratto sconosciuto") };
               double[] p = [.. Enumerable.Range(0, 5).Select(k => k < parametri ? r.Virgola(qui + 12 + (k * 4)) : 0)];
               tratti[i] = tipo switch
               {
                  0 => x => Potenza((p[1] * x) + p[2], p[0]) + p[3],
                  1 => x => (p[1] * Math.Log10(Math.Max(1e-30, (p[2] * Potenza(x, p[0])) + p[3]))) + p[4],
                  _ => x => (p[0] * Math.Pow(p[1], (p[2] * x) + p[3])) + p[4]
               };
               qui += 12 + (parametri * 4);
               break;
            case "samf":
               int punti = r.U32(qui + 8);
               if (i == 0 || i == quanti - 1 || punti is < 1 or > 1 << 20)
               {
                  throw new InvalidDataException("Tratto campionato non valido");
               }

               //Il primo punto è dove finisce il tratto prima
               double da = confini[i - 1], a = confini[i];
               double[] valori = [tratti[i - 1](da), .. Enumerable.Range(0, punti).Select(k => r.Virgola(qui + 12 + (k * 4)))];
               Func<double, double> campionata = Campionata(valori);
               tratti[i] = x => campionata((x - da) / (a - da));
               qui += 12 + (punti * 4);
               break;
            default:
               throw new InvalidDataException("Tratto sconosciuto: " + r.Testo(qui));
         }
      }

      return x =>
      {
         int i = 0;
         while (i < confini.Length && x > confini[i])
         {
            i++;
         }

         return tratti[i](x);
      };
   }

   #endregion

   #region Profili astratti

   private static readonly double[] _aXyz = [0.4360747, 0.3850649, 0.1430804, 0.2225045, 0.7168786, 0.0606169, 0.0139322, 0.0971045, 0.7141733];
   private static readonly double[] _aRgb = [3.1338561, -1.6168667, -0.4906146, -0.9787684, 1.9161415, 0.0334540, 0.0719453, -0.2289914, 1.4052427];
   private static readonly double[] _bianco = [0.9642, 1, 0.8249];

   //Dal colore del documento a Lab o XYZ, poi il profilo, e poi indietro
   private static ContenutoTabella Astratto(Conto[] conti, Codifica codifica, bool daLab, bool aLab) => ContenutoTabella.Di(LatoFitto, (r, g, b) =>
   {
      double[] luce = [ALuce(r), ALuce(g), ALuce(b)];
      (double x, double y, double z) = (Riga(_aXyz, 0, luce), Riga(_aXyz, 1, luce), Riga(_aXyz, 2, luce));
      (double p, double q, double s) = daLab ? InLab(x, y, z) : (x, y, z);
      (p, q, s) = Scrivi(p, q, s, daLab);
      (p, q, s) = Tutti(conti, p, q, s);
      (p, q, s) = Rileggi(p, q, s, aLab);
      (x, y, z) = aLab ? DaLab(p, q, s) : (p, q, s);
      double[] colore = [x, y, z];
      return (DaLuce(Riga(_aRgb, 0, colore)), DaLuce(Riga(_aRgb, 1, colore)), DaLuce(Riga(_aRgb, 2, colore)));

      (double, double, double) Scrivi(double a, double b, double c, bool lab) => codifica == Codifica.Vera ? (a, b, c)
         : !lab ? (a / PienoXyz, b / PienoXyz, c / PienoXyz)
         : codifica == Codifica.Sedici ? (a * 652.8 / 65535, (b + 128) * 256 / 65535, (c + 128) * 256 / 65535) : (a / 100, (b + 128) / 255, (c + 128) / 255);

      (double, double, double) Rileggi(double a, double b, double c, bool lab) => codifica == Codifica.Vera ? (a, b, c)
         : !lab ? (a * PienoXyz, b * PienoXyz, c * PienoXyz)
         : codifica == Codifica.Sedici ? (a * 65535 / 652.8, (b * 65535 / 256) - 128, (c * 65535 / 256) - 128) : (a * 100, (b * 255) - 128, (c * 255) - 128);
   });

   private const double PienoXyz = 1 + (32767.0 / 32768);

   private static double Riga(double[] m, int r, double[] v) => (m[r * 3] * v[0]) + (m[(r * 3) + 1] * v[1]) + (m[(r * 3) + 2] * v[2]);

   private static double ALuce(double v) => v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);

   private static double DaLuce(double v) => v <= 0 ? 0 : Math.Min(1, v <= 0.0031308 ? v * 12.92 : (1.055 * Math.Pow(v, 1 / 2.4)) - 0.055);

   private static (double L, double A, double B) InLab(double x, double y, double z)
   {
      double fx = F(x / _bianco[0]), fy = F(y / _bianco[1]), fz = F(z / _bianco[2]);
      return ((116 * fy) - 16, 500 * (fx - fy), 200 * (fy - fz));

      static double F(double t) => t > 216.0 / 24389 ? Math.Cbrt(t) : ((24389.0 / 27 * t) + 16) / 116;
   }

   private static (double X, double Y, double Z) DaLab(double l, double a, double b)
   {
      double y = (l + 16) / 116;
      return (G(y + (a / 500)) * _bianco[0], G(y) * _bianco[1], G(y - (b / 200)) * _bianco[2]);

      static double G(double t) => t > 6.0 / 29 ? t * t * t : ((116 * t) - 16) * 27 / 24389;
   }

   #endregion

   #region Scrittura

   /// <summary>Il profilo da RGB a RGB che dà gli stessi colori della tabella, con i numeri a virgola mobile</summary>
   public static byte[] Scrivi(string nome, ContenutoTabella tabella)
   {
      List<byte[]> elementi = [];
      if (tabella.Lato > LatoScritto)
      {
         tabella = ContenutoTabella.Di(LatoScritto, (r, g, b) => tabella.Colore(r, g, b));
      }

      if (tabella.Ingresso is float[][] prima || tabella.Lato == 0)
      {
         elementi.Add(CurveScritte(tabella.Ingresso ?? [.. Enumerable.Repeat(ContenutoTabella.Curva(v => v), Canali)]));
      }

      if (tabella.Lato > 0)
      {
         using MemoryStream nodi = new();
         ScrittoreVoci n = new(nodi);
         nodi.Write("clut\0\0\0\0"u8);
         n.U16(Canali);
         n.U16(Canali);
         nodi.Write([(byte)tabella.Lato, (byte)tabella.Lato, (byte)tabella.Lato, .. new byte[13]]);
         nodi.Write(Virgole(tabella.Nodi));
         elementi.Add(nodi.ToArray());
      }

      if (tabella.Uscita is float[][] dopo)
      {
         elementi.Add(CurveScritte(dopo));
      }

      (string Nome, byte[] Dati)[] etichette = [("desc", Testo(nome)), ("cprt", Testo("ARPhoto")), ("pseq", [.. "pseq"u8, .. new byte[8]]), ("D2B0", Trasforma(elementi))];
      int dove = Intestazione + 4 + (etichette.Length * Voce), tutto = dove + etichette.Sum(e => e.Dati.Length);
      using MemoryStream file = new(tutto);
      ScrittoreVoci s = new(file);
      s.U32(tutto);
      file.Write("ARPh"u8);
      s.U32(0x04000000);
      file.Write("linkRGB RGB "u8);
      foreach (int quando in new[] { 2026, 1, 1, 0, 0, 0 })
      {
         s.U16(quando);
      }

      file.Write(Firma);
      file.Write(new byte[28]);
      foreach (double bianco in _bianco)
      {
         s.U32((int)Math.Round(bianco * 65536));
      }

      file.Write(new byte[Intestazione - (int)file.Length]);
      s.U32(etichette.Length);
      foreach ((string etichetta, byte[] dati) in etichette)
      {
         file.Write(Encoding.ASCII.GetBytes(etichetta));
         s.U32(dove);
         s.U32(dati.Length);
         dove += dati.Length;
      }

      foreach ((_, byte[] dati) in etichette)
      {
         file.Write(dati);
      }

      return file.ToArray();
   }

   private static byte[] Trasforma(List<byte[]> elementi)
   {
      using MemoryStream uscita = new();
      ScrittoreVoci s = new(uscita);
      uscita.Write("mpet\0\0\0\0"u8);
      s.U16(Canali);
      s.U16(Canali);
      s.U32(elementi.Count);
      int dove = 16 + (elementi.Count * 8);
      foreach (byte[] elemento in elementi)
      {
         s.U32(dove);
         s.U32(elemento.Length);
         dove += elemento.Length;
      }

      foreach (byte[] elemento in elementi)
      {
         uscita.Write(elemento);
      }

      return uscita.ToArray();
   }

   //Ogni curva ha tre tratti: fermo prima dello zero, i suoi punti, fermo dopo l'uno. I punti arrivano un passo più in là: se finissero proprio a uno, chi legge potrebbe sbagliare il pieno
   private static byte[] CurveScritte(float[][] curve)
   {
      using MemoryStream uscita = new();
      ScrittoreVoci s = new(uscita);
      uscita.Write("cvst\0\0\0\0"u8);
      s.U16(Canali);
      s.U16(Canali);
      byte[][] scritte = [.. curve.Select(Una)];
      int dove = 12 + (Canali * 8);
      foreach (byte[] una in scritte)
      {
         s.U32(dove);
         s.U32(una.Length);
         dove += una.Length;
      }

      foreach (byte[] una in scritte)
      {
         uscita.Write(una);
      }

      return uscita.ToArray();

      static byte[] Una(float[] curva)
      {
         using MemoryStream uscita = new();
         ScrittoreVoci s = new(uscita);
         uscita.Write("curf\0\0\0\0"u8);
         s.U16(3);
         s.U16(0);
         uscita.Write(Virgole([0, curva.Length / (curva.Length - 1f)]));
         Fermo(curva[0]);
         uscita.Write("samf\0\0\0\0"u8);
         s.U32(curva.Length);
         uscita.Write(Virgole([.. curva.AsSpan(1), curva[^1]]));
         Fermo(curva[^1]);
         return uscita.ToArray();

         void Fermo(float valore)
         {
            uscita.Write("parf\0\0\0\0\0\0\0\0"u8);
            uscita.Write(Virgole([1, 0, 0, valore]));
         }
      }
   }

   private static byte[] Virgole(ReadOnlySpan<float> numeri)
   {
      byte[] scritti = new byte[numeri.Length * sizeof(float)];
      for (int i = 0; i < numeri.Length; i++)
      {
         BinaryPrimitives.WriteSingleBigEndian(scritti.AsSpan(i * sizeof(float)), numeri[i]);
      }

      return scritti;
   }

   private static byte[] Testo(string testo)
   {
      byte[] lettere = Encoding.BigEndianUnicode.GetBytes(testo);
      using MemoryStream uscita = new();
      ScrittoreVoci s = new(uscita);
      uscita.Write("mluc\0\0\0\0"u8);
      s.U32(1);
      s.U32(Voce);
      uscita.Write("enUS"u8);
      s.U32(lettere.Length);
      s.U32(28);
      uscita.Write(lettere);
      uscita.Write(new byte[(4 - (lettere.Length % 4)) % 4]);
      return uscita.ToArray();
   }

   #endregion

   //Un pezzo di file: chi legge fuori trova un errore, non altri dati
   private readonly struct Lettore(ReadOnlyMemory<byte> tutto)
   {
      private ReadOnlySpan<byte> Prendi(int dove, int quanti) => dove >= 0 && quanti >= 0 && dove <= tutto.Length - quanti ? tutto.Span.Slice(dove, quanti) : throw new InvalidDataException("Il profilo finisce prima del previsto");

      public Lettore Pezzo(int dove, int lungo) => dove >= 0 && lungo >= 0 && dove <= tutto.Length - lungo ? new(tutto.Slice(dove, lungo)) : throw new InvalidDataException("Il profilo finisce prima del previsto");

      public int U8(int dove) => Prendi(dove, 1)[0];

      public int U16(int dove) => BinaryPrimitives.ReadUInt16BigEndian(Prendi(dove, 2));

      public int U32(int dove) => BinaryPrimitives.ReadInt32BigEndian(Prendi(dove, 4));

      public double Fisso(int dove) => U32(dove) / 65536.0;

      public double Virgola(int dove) => BinaryPrimitives.ReadSingleBigEndian(Prendi(dove, 4));

      public string Testo(int dove) => Encoding.ASCII.GetString(Prendi(dove, 4));
   }
}
