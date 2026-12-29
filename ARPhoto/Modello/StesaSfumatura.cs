using System.Runtime.CompilerServices;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Una sfumatura stesa su un livello: per ogni punto del quadro il suo colore. Si misura su un riquadro (i pixel del livello, coperti almeno per meta, o tutto il
/// documento) e i suoi estremi cadono su pixel interi. Un'esplosione di forma prende invece i valori da <paramref name="forma"/>
/// </summary>
public sealed class StesaSfumatura : IStesa
{
   private const int CopertoAlmeno = 128;

   private static readonly ConditionalWeakTable<SKBitmap, StrongBox<SKRectI>> _riquadri = [];

   private readonly StesuraSfumatura _stesura;
   private readonly RampaSfumatura _rampa;
   private readonly Copertura? _forma;
   private readonly double _centroX, _centroY, _passoX, _passoY;

   /// <param name="riquadro">Su che cosa si misura</param>
   /// <param name="larga">Quanto è larga la traccia che esplode, da una parte sola se è centrata: più è stretta e più i colori vicini si mescolano</param>
   /// <param name="forma">Per <see cref="StileSfumatura.EsplosioneForma"/>, quanto si è avanti in ogni punto</param>
   public StesaSfumatura(StesuraSfumatura stesura, SKRectI riquadro, Copertura? forma = null, double larga = 0)
   {
      _stesura = stesura;
      _rampa = forma is null ? RampaSfumatura.Di(stesura.Gradiente, stesura.Metodo) : RampaSfumatura.Larga(stesura.Gradiente, stesura.Metodo, larga >= 1 ? 255 / Math.Floor(larga) : 0);
      _forma = forma;
      double larghezza = Math.Max(1, riquadro.Width), altezza = Math.Max(1, riquadro.Height), scala = stesura.Scala / 100.0;
      double x = riquadro.Left + (larghezza / 2) + (stesura.SpostamentoX / 100 * larghezza), y = riquadro.Top + (altezza / 2) + (stesura.SpostamentoY / 100 * altezza);
      double angolo = stesura.Angolo * Math.PI / 180, coseno = Math.Cos(angolo), seno = -Math.Sin(angolo);
      //La riga passa per il centro e finisce dove incontra il riquadro
      double meta = Math.Min(Math.Abs(coseno) < 1e-9 ? double.MaxValue : larghezza / 2 / Math.Abs(coseno), Math.Abs(seno) < 1e-9 ? double.MaxValue : altezza / 2 / Math.Abs(seno));
      double versoX = Intero(coseno * meta * scala), versoY = Intero(seno * meta * scala);
      double fineX = Math.Truncate(x + versoX), fineY = Math.Truncate(y + versoY);
      if (stesura.Stile == StileSfumatura.Lineare)
      {
         (_centroX, _centroY) = (Math.Truncate(x - versoX), Math.Truncate(y - versoY));
      }
      else
      {
         (_centroX, _centroY) = (Math.Truncate(x), Math.Truncate(y));
      }

      (_passoX, _passoY) = (fineX - _centroX, fineY - _centroY);
      if (stesura.Stile == StileSfumatura.Rombo && ((long)_passoX + (long)_passoY) % 2 != 0)
      {
         _passoY++;
      }

      //Con la scala al 100% gli estremi sono quelli esatti; negli altri casi si conta la distanza dal centro in pixel interi
      double Intero(double valore) => scala == 1 ? Math.Round(valore, 6) : Math.Truncate(Math.Round(valore, 6));
   }

   public bool ConTrasparenza => _rampa.ConTrasparenza;

   /// <summary>Il più piccolo riquadro con tutti i punti del livello, o della maschera, coperti almeno per meta; null se non ce ne sono</summary>
   public static SKRectI? Riquadro(SKBitmap pixel)
   {
      SKRectI riquadro = _riquadri.GetValue(pixel, p => new(Cerca(p, CopertoAlmeno))).Value;
      return riquadro.IsEmpty ? null : riquadro;
   }

   /// <summary>Lo stesso, ma con i punti coperti almeno così (da 1 a 255)</summary>
   public static SKRectI? Riquadro(SKBitmap pixel, int almeno)
   {
      SKRectI riquadro = Cerca(pixel, almeno);
      return riquadro.IsEmpty ? null : riquadro;
   }

   /// <summary>I colori di un tratto di riga, premoltiplicati</summary>
   /// <param name="x">Il primo punto, contato sul documento</param>
   public void Riga(int x, int y, Span<uint> colori)
   {
      float[]? valori = _stesura.Dithering ? _rampa.Valori : null;
      uint[] tabella = _rampa.Colori;
      bool inverti = _stesura.Inverti;
      if (_forma is not null)
      {
         ReadOnlySpan<byte> riga = y < 0 || y >= _forma.Altezza ? [] : _forma.Riga(y);
         for (int i = 0; i < colori.Length; i++)
         {
            int posto = x + i;
            int v = posto < 0 || posto >= riga.Length ? 0 : riga[posto];
            Metti(colori, i, (v + 0.5f) / 256);
         }

         return;
      }

      double lungo = (_passoX * _passoX) + (_passoY * _passoY), dy = y - _centroY;
      if (lungo <= 0)
      {
         //Un riquadro più stretto di un pixel: si vede solo la fine
         colori.Fill(tabella[inverti ? 0 : RampaSfumatura.Ultimo]);
         return;
      }

      float avanti = (float)(_passoX / lungo), traverso = (float)(-_passoY / lungo);
      double inizio = ((x - _centroX) * _passoX / lungo) + (dy * _passoY / lungo), inizioTraverso = (dy * _passoX / lungo) - ((x - _centroX) * _passoY / lungo);
      switch (_stesura.Stile)
      {
         case StileSfumatura.Lineare when valori is null && !inverti:
            for (int i = 0; i < colori.Length; i++)
            {
               colori[i] = tabella[(int)((Math.Clamp((float)inizio + (avanti * i), 0, 1) * RampaSfumatura.Ultimo) + 0.5f)];
            }

            break;
         case StileSfumatura.Lineare:
            for (int i = 0; i < colori.Length; i++)
            {
               Metti(colori, i, (float)inizio + (avanti * i));
            }

            break;
         case StileSfumatura.Riflessa:
            for (int i = 0; i < colori.Length; i++)
            {
               Metti(colori, i, Math.Abs((float)inizio + (avanti * i)));
            }

            break;
         case StileSfumatura.Rombo:
            for (int i = 0; i < colori.Length; i++)
            {
               Metti(colori, i, Math.Abs((float)inizio + (avanti * i)) + Math.Abs((float)inizioTraverso + (traverso * i)));
            }

            break;
         case StileSfumatura.Radiale:
            float raggio = (float)(1 / Math.Sqrt(lungo)), dy2 = (float)(dy * dy), dx = (float)(x - _centroX);
            for (int i = 0; i < colori.Length; i++)
            {
               Metti(colori, i, MathF.Sqrt(((dx + i) * (dx + i)) + dy2) * raggio);
            }

            break;
         default:
            //Numeri interi: un punto proprio sulla linea dove il giro comincia non finisce dall'altra parte. Al centro si conta dall'orizzontale
            for (int i = 0; i < colori.Length; i++)
            {
               double dx2 = x + i - _centroX;
               float giro = dx2 == 0 && dy == 0 ? _stesura.Angolo / 360f : MathF.Atan2((float)((dy * _passoX) - (dx2 * _passoY)), (float)((dx2 * _passoX) + (dy * _passoY))) / MathF.Tau;
               Metti(colori, i, giro < 0 ? giro + 1 : giro);
            }

            break;
      }

      void Metti(Span<uint> dove, int i, float t)
      {
         int posto = (int)((Math.Clamp(t, 0, 1) * RampaSfumatura.Ultimo) + 0.5f);
         posto = inverti ? RampaSfumatura.Ultimo - posto : posto;
         dove[i] = valori is null ? tabella[posto] : Granuloso(valori.AsSpan(posto * 4, 4), x + i, y);
      }
   }

   //Ogni canale sale o scende di un livello a caso, tanto più spesso quanto gli è vicino: la media resta quella giusta. Lo stesso punto ha sempre la stessa grana
   private static uint Granuloso(ReadOnlySpan<float> valori, int x, int y)
   {
      uint caso = ((uint)x * 0x9E3779B1) ^ ((uint)y * 0x85EBCA77);
      caso = (caso ^ (caso >> 15)) * 0x2C1B3C6D;
      caso = (caso ^ (caso >> 12)) * 0x297A2D39;
      caso ^= caso >> 15;
      return RampaSfumatura.Premoltiplica(Uno(valori[0], caso), Uno(valori[1], caso >> 8), Uno(valori[2], caso >> 16), Uno(valori[3], caso >> 24));

      static int Uno(float valore, uint caso) => Math.Min(255, (int)((valore * 255) + (((caso & 255) + 0.5f) / 256)));
   }

   //L'alfa dei pixel di un livello è l'ultimo dei loro quattro byte; una maschera ha solo il grigio
   private static SKRectI Cerca(SKBitmap pixel, int almeno)
   {
      int larghezza = pixel.Width, altezza = pixel.Height, passo = pixel.BytesPerPixel;
      (int Primo, int Ultimo)[] righe = new (int, int)[altezza];
      _ = Parallel.For(0, altezza, y =>
      {
         ReadOnlySpan<byte> riga = pixel.GetPixelSpan().Slice(y * pixel.RowBytes, larghezza * passo);
         int primo = 0;
         while (primo < larghezza && riga[(primo * passo) + passo - 1] < almeno)
         {
            primo++;
         }

         int ultimo = larghezza - 1;
         while (ultimo > primo && riga[(ultimo * passo) + passo - 1] < almeno)
         {
            ultimo--;
         }

         righe[y] = (primo, ultimo);
      });
      int alto = Array.FindIndex(righe, r => r.Primo < larghezza), basso = Array.FindLastIndex(righe, r => r.Primo < larghezza);
      return alto < 0 ? SKRectI.Empty : new(righe.Min(r => r.Primo), alto, righe.Where(r => r.Primo < larghezza).Max(r => r.Ultimo) + 1, basso + 1);
   }
}
