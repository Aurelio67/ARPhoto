using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>Che cosa c'è in un livello: forma, colore e posto sul quadro</summary>
/// <param name="Forma">Che cosa sembra</param>
/// <param name="Tinta">Il colore che si vede di più</param>
/// <param name="Colonna">Dov'è il centro: 0 a sinistra, 1 in mezzo, 2 a destra</param>
/// <param name="Riga">Dov'è il centro: 0 in alto, 1 in mezzo, 2 in basso</param>
/// <param name="TuttoIlQuadro">Occupa il quadro da un bordo all'altro: il posto non lo distingue da altri</param>
public sealed record DescrizioneLivello(FormaContenuto Forma, TintaContenuto Tinta, int Colonna, int Riga, bool TuttoIlQuadro);

/// <summary>
/// Descrive il contenuto di un livello guardandone i pixel, senza modelli e senza inviare niente: serve a dargli un nome (<see cref="PulisciLivelli"/>).
/// Riconosce forme semplici e colori, non i soggetti
/// </summary>
/// <remarks>
/// Guarda al massimo <see cref="Lato"/> × <see cref="Lato"/> punti della parte che contiene qualcosa: il tempo non dipende dalla grandezza del documento.
/// Le soglie sono in frazioni di quei punti, quindi valgono per ogni misura
/// </remarks>
public static class DescriviLivello
{
   private const int Lato = 160;

   //I pixel di un livello non cambiano mai: si guardano una volta sola
   private static readonly ConditionalWeakTable<SKBitmap, DescrizioneLivello> _pronte = [];

   public static DescrizioneLivello Descrivi(SKBitmap pixel) => _pronte.GetValue(pixel, Guarda);

   private static DescrizioneLivello Guarda(SKBitmap pixel)
   {
      SKRectI parte = MiniaturaLivello.Contenuto(pixel);
      if (parte.IsEmpty)
      {
         return new DescrizioneLivello(FormaContenuto.Nessuna, TintaContenuto.Multicolore, 1, 1, false);
      }

      Campione campione = new(pixel, parte);
      //Intorno a una forma possono esserci pixel quasi invisibili, che ne falsano i bordi: si guarda solo dov'è piena
      if (!campione.QuasiTuttoMorbido() && campione.PartePiena() is SKRectI piena && piena != parte)
      {
         parte = piena;
         campione = new Campione(pixel, parte);
      }

      bool tuttoIlQuadro = parte.Width == pixel.Width && parte.Height == pixel.Height;
      FormaContenuto forma = FormaDi(campione, parte, tuttoIlQuadro);
      return new DescrizioneLivello(forma, campione.Tinta(), Terzo(parte.MidX, pixel.Width), Terzo(parte.MidY, pixel.Height), tuttoIlQuadro);
   }

   private static int Terzo(int centro, int lato) => Math.Clamp(centro * 3 / Math.Max(1, lato), 0, 2);

   private static FormaContenuto FormaDi(Campione c, SKRectI parte, bool tuttoIlQuadro)
   {
      FormaContenuto sagoma = Sagoma(c.Pieni, c.Colonne, c.Righe, parte);
      bool rettangolare = sagoma is FormaContenuto.Rettangolo or FormaContenuto.Quadrato || (tuttoIlQuadro && sagoma == FormaContenuto.Tratto);
      Aspetto aspetto = c.Aspetto();
      if (aspetto == Aspetto.Fotografico)
      {
         return c.SenzaColori() ? FormaContenuto.ImmagineBiancoNero : rettangolare ? FormaContenuto.Immagine : FormaContenuto.ImmagineScontornata;
      }

      if (c.QuasiTuttoMorbido())
      {
         return tuttoIlQuadro ? FormaContenuto.Gradiente : FormaContenuto.Alone;
      }

      if (aspetto == Aspetto.PochiColori)
      {
         return FormaContenuto.Disegno;
      }

      if (rettangolare)
      {
         return aspetto == Aspetto.Sfumato ? FormaContenuto.Gradiente : tuttoIlQuadro ? FormaContenuto.Riempimento : sagoma;
      }

      if (sagoma != FormaContenuto.Disegno)
      {
         return sagoma;
      }

      //Vuota in mezzo: se con il buco riempito è una forma semplice, è il suo contorno
      bool[] riempita = SenzaBuchi(c.Pieni, c.Colonne, c.Righe);
      int prima = c.Pieni.Count(p => p), dopo = riempita.Count(p => p);
      return dopo - prima > dopo * 0.15 && Sagoma(riempita, c.Colonne, c.Righe, parte) is not (FormaContenuto.Disegno or FormaContenuto.Tratto)
         ? FormaContenuto.Contorno
         : FormaContenuto.Disegno;
   }

   //La forma semplice che somiglia di più ai punti pieni, o Disegno se nessuna somiglia abbastanza
   private static FormaContenuto Sagoma(bool[] pieni, int colonne, int righe, SKRectI parte)
   {
      double rapporto = (double)parte.Width / parte.Height;
      bool uguali = rapporto is > 0.95 and < 1.05 || Math.Abs(parte.Width - parte.Height) <= 1;
      double vuoti = Diversi((_, _) => true);
      if (rapporto is > 12 or < 1.0 / 12 && vuoti < 0.1)
      {
         return FormaContenuto.Tratto;
      }

      if (vuoti < 0.06)
      {
         return uguali ? FormaContenuto.Quadrato : FormaContenuto.Rettangolo;
      }

      //Sui contorni obliqui i punti sbagliati sono di più quando i punti sono pochi
      double tolleranza = 0.03 + (1.2 / Math.Min(colonne, righe));
      double ellisse = Diversi((x, y) => ((x - 0.5) * (x - 0.5)) + ((y - 0.5) * (y - 0.5)) <= 0.25);
      //Isosceli con la punta su ogni lato, e i quattro con l'angolo retto
      double triangolo = new[]
      {
         Diversi((x, y) => Math.Abs(x - 0.5) <= y / 2), Diversi((x, y) => Math.Abs(x - 0.5) <= (1 - y) / 2),
         Diversi((x, y) => Math.Abs(y - 0.5) <= x / 2), Diversi((x, y) => Math.Abs(y - 0.5) <= (1 - x) / 2),
         Diversi((x, y) => x <= y), Diversi((x, y) => x >= y), Diversi((x, y) => x <= 1 - y), Diversi((x, y) => x >= 1 - y)
      }.Min();
      return Math.Min(ellisse, triangolo) > tolleranza ? FormaContenuto.Disegno
         : triangolo < ellisse ? FormaContenuto.Triangolo
         : uguali ? FormaContenuto.Cerchio : FormaContenuto.Ovale;

      double Diversi(Func<double, double, bool> dentro)
      {
         int diversi = 0;
         for (int r = 0; r < righe; r++)
         {
            for (int c = 0; c < colonne; c++)
            {
               diversi += dentro((c + 0.5) / colonne, (r + 0.5) / righe) == pieni[(r * colonne) + c] ? 0 : 1;
            }
         }

         return (double)diversi / pieni.Length;
      }
   }

   //Dal bordo si raggiungono i vuoti di fuori: quelli che restano sono buchi
   private static bool[] SenzaBuchi(bool[] pieni, int colonne, int righe)
   {
      bool[] fuori = new bool[pieni.Length];
      Stack<(int C, int R)> daVedere = new();
      for (int c = 0; c < colonne; c++)
      {
         daVedere.Push((c, 0));
         daVedere.Push((c, righe - 1));
      }

      for (int r = 0; r < righe; r++)
      {
         daVedere.Push((0, r));
         daVedere.Push((colonne - 1, r));
      }

      while (daVedere.TryPop(out (int C, int R) p))
      {
         if (p.C < 0 || p.R < 0 || p.C >= colonne || p.R >= righe || pieni[(p.R * colonne) + p.C] || fuori[(p.R * colonne) + p.C])
         {
            continue;
         }

         fuori[(p.R * colonne) + p.C] = true;
         daVedere.Push((p.C - 1, p.R));
         daVedere.Push((p.C + 1, p.R));
         daVedere.Push((p.C, p.R - 1));
         daVedere.Push((p.C, p.R + 1));
      }

      return [.. fuori.Select(f => !f)];
   }

   private enum Aspetto
   {
      Unito,
      Sfumato,
      PochiColori,
      Fotografico
   }

   /// <summary>I punti guardati, a distanze uguali nella parte che contiene qualcosa</summary>
   private sealed class Campione
   {
      private readonly SKColor[] _colori;
      private readonly SKRectI _parte;
      private readonly bool _morbido;

      public Campione(SKBitmap pixel, SKRectI parte)
      {
         _parte = parte;
         Colonne = Math.Min(parte.Width, Lato);
         Righe = Math.Min(parte.Height, Lato);
         _colori = new SKColor[Colonne * Righe];
         Pieni = new bool[_colori.Length];
         ReadOnlySpan<uint> tutti = MemoryMarshal.Cast<byte, uint>(pixel.GetPixelSpan());
         int passo = pixel.RowBytes / 4;
         int massimo = 0;
         for (int r = 0; r < Righe; r++)
         {
            int y = parte.Top + (int)(((2L * r) + 1) * parte.Height / (2L * Righe));
            for (int c = 0; c < Colonne; c++)
            {
               int x = parte.Left + (int)(((2L * c) + 1) * parte.Width / (2L * Colonne));
               SKColor colore = Vero(tutti[(y * passo) + x]);
               _colori[(r * Colonne) + c] = colore;
               massimo = Math.Max(massimo, colore.Alpha);
            }
         }

         //Un livello tutto semitrasparente ha la stessa forma di uno pieno: conta il più opaco dei suoi punti
         int conQualcosa = 0, morbidi = 0;
         for (int i = 0; i < _colori.Length; i++)
         {
            Pieni[i] = massimo > 0 && _colori[i].Alpha * 2 >= massimo;
            conQualcosa += _colori[i].Alpha > 0 ? 1 : 0;
            morbidi += _colori[i].Alpha > 0 && _colori[i].Alpha < massimo * 0.85 ? 1 : 0;
         }

         _morbido = morbidi > conQualcosa * 0.6;
      }

      public int Colonne { get; }

      public int Righe { get; }

      public bool[] Pieni { get; }

      public bool QuasiTuttoMorbido() => _morbido;

      /// <summary>Il rettangolo dei punti pieni, in pixel del livello</summary>
      public SKRectI PartePiena()
      {
         int sinistra = Colonne, destra = -1, alto = Righe, basso = -1;
         for (int i = 0; i < Pieni.Length; i++)
         {
            if (Pieni[i])
            {
               sinistra = Math.Min(sinistra, i % Colonne);
               destra = Math.Max(destra, i % Colonne);
               alto = Math.Min(alto, i / Colonne);
               basso = Math.Max(basso, i / Colonne);
            }
         }

         return destra < 0 ? _parte : new SKRectI(
            _parte.Left + (int)((long)sinistra * _parte.Width / Colonne), _parte.Top + (int)((long)alto * _parte.Height / Righe),
            _parte.Left + (int)((long)(destra + 1) * _parte.Width / Colonne), _parte.Top + (int)((long)(basso + 1) * _parte.Height / Righe));
      }

      public bool SenzaColori()
      {
         int pieni = 0, conColore = 0;
         for (int i = 0; i < _colori.Length; i++)
         {
            if (Pieni[i])
            {
               pieni++;
               conColore += Massimo(_colori[i]) - Minimo(_colori[i]) > 24 ? 1 : 0;
            }
         }

         return conColore <= pieni * 0.03;
      }

      public Aspetto Aspetto()
      {
         HashSet<int> diversi = [];
         int[] grigi = new int[16];
         //Una sfumatura corta cambia di più da un punto al vicino
         int salto = Math.Max(12, 512 / Math.Max(1, Math.Min(Colonne, Righe)));
         double r = 0, g = 0, b = 0;
         int pieni = 0, vicini = 0, salti = 0;
         for (int i = 0; i < _colori.Length; i++)
         {
            if (!Pieni[i])
            {
               continue;
            }

            SKColor colore = _colori[i];
            pieni++;
            r += colore.Red;
            g += colore.Green;
            b += colore.Blue;
            _ = diversi.Add(((colore.Red >> 4) << 8) | ((colore.Green >> 4) << 4) | (colore.Blue >> 4));
            grigi[colore.Green >> 4]++;
            if (i % Colonne > 0 && Pieni[i - 1])
            {
               vicini++;
               salti += Distanza(colore, _colori[i - 1]) > salto ? 1 : 0;
            }

            if (i >= Colonne && Pieni[i - Colonne])
            {
               vicini++;
               salti += Distanza(colore, _colori[i - Colonne]) > salto ? 1 : 0;
            }
         }

         if (pieni == 0)
         {
            return DescriviLivello.Aspetto.Unito;
         }

         SKColor medio = new((byte)(r / pieni), (byte)(g / pieni), (byte)(b / pieni));
         double lontani = _colori.Where((c, i) => Pieni[i] && Distanza(c, medio) > 16).Count() / (double)pieni;
         //Qualche punto diverso sul bordo non cambia una tinta unita
         return lontani < 0.05 ? DescriviLivello.Aspetto.Unito
            : salti <= vicini * 0.001 ? DescriviLivello.Aspetto.Sfumato
            //I grigi possibili sono pochi: contano quelli con abbastanza punti, non le sfumature dei bordi
            : diversi.Count >= 64 || (SenzaColori() && grigi.Count(g => g > pieni * 0.01) >= 10) ? DescriviLivello.Aspetto.Fotografico
            : DescriviLivello.Aspetto.PochiColori;
      }

      public TintaContenuto Tinta()
      {
         int[] quanti = new int[(int)TintaContenuto.Multicolore];
         int pieni = 0;
         double r = 0, g = 0, b = 0, seno = 0, coseno = 0, peso = 0;
         for (int i = 0; i < _colori.Length; i++)
         {
            if (!Pieni[i])
            {
               continue;
            }

            SKColor colore = _colori[i];
            pieni++;
            quanti[(int)TintaDi(colore)]++;
            r += colore.Red;
            g += colore.Green;
            b += colore.Blue;
            double forza = Massimo(colore) - Minimo(colore);
            colore.ToHsv(out float tono, out _, out _);
            seno += Math.Sin(tono * Math.PI / 180) * forza;
            coseno += Math.Cos(tono * Math.PI / 180) * forza;
            peso += forza;
         }

         int prima = Array.IndexOf(quanti, quanti.Max());
         if (pieni == 0 || quanti[prima] >= pieni * 0.6)
         {
            return pieni == 0 ? TintaContenuto.Multicolore : (TintaContenuto)prima;
         }

         if (quanti[(int)TintaContenuto.Nero] + quanti[(int)TintaContenuto.Grigio] + quanti[(int)TintaContenuto.Bianco] > pieni * 0.9)
         {
            return TintaContenuto.Grigio;
         }

         //Toni vicini fra loro (dal chiaro allo scuro dello stesso colore): vale quello medio
         return Math.Sqrt((seno * seno) + (coseno * coseno)) > peso * 0.9
            ? TintaDi(new SKColor((byte)(r / pieni), (byte)(g / pieni), (byte)(b / pieni)))
            : TintaContenuto.Multicolore;
      }

      private static TintaContenuto TintaDi(SKColor colore)
      {
         colore.ToHsv(out float tono, out float saturazione, out float valore);
         if (valore < 16)
         {
            return TintaContenuto.Nero;
         }

         if (saturazione < 12 || (valore < 35 && saturazione < 25))
         {
            return valore > 92 ? TintaContenuto.Bianco : TintaContenuto.Grigio;
         }

         return tono switch
         {
            < 15 or >= 345 => valore > 70 && saturazione < 50 ? TintaContenuto.Rosa : TintaContenuto.Rosso,
            < 42 => valore < 68 ? TintaContenuto.Marrone : TintaContenuto.Arancione,
            < 68 => TintaContenuto.Giallo,
            < 165 => TintaContenuto.Verde,
            < 190 => TintaContenuto.Turchese,
            < 218 => TintaContenuto.Azzurro,
            < 260 => valore > 75 && saturazione < 50 ? TintaContenuto.Azzurro : TintaContenuto.Blu,
            < 295 => TintaContenuto.Viola,
            _ => TintaContenuto.Rosa
         };
      }

      private static int Distanza(SKColor a, SKColor b) =>
         Math.Max(Math.Abs(a.Red - b.Red), Math.Max(Math.Abs(a.Green - b.Green), Math.Abs(a.Blue - b.Blue)));

      private static int Massimo(SKColor c) => Math.Max(c.Red, Math.Max(c.Green, c.Blue));

      private static int Minimo(SKColor c) => Math.Min(c.Red, Math.Min(c.Green, c.Blue));

      //Il colore senza l'alfa premoltiplicato (BGRA)
      private static SKColor Vero(uint punto)
      {
         uint alfa = punto >> 24;
         return alfa == 0 ? SKColor.Empty : new SKColor(Canale(punto >> 16), Canale(punto >> 8), Canale(punto), (byte)alfa);

         byte Canale(uint valore) => (byte)Math.Min(255, (((valore & 255) * 255) + (alfa / 2)) / alfa);
      }
   }
}
