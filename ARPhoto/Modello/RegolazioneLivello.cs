using System.Collections.Concurrent;
using System.Text;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Che cosa fa un livello di regolazione: cambia i colori di quello che ha sotto, senza toccarne i pixel (<see cref="Fusione"/>).
/// Come un riempimento copre tutto il quadro, e la maschera dice dove vale; i suoi pixel sono pieni ma non si vedono mai: danno solo la forma agli effetti
/// </summary>
public abstract record RegolazioneLivello : RiempimentoLivello
{
   /// <summary>Lascia i colori come sono</summary>
   public abstract bool Neutra { get; }

   /// <summary>Lo stesso tipo di regolazione con i valori di partenza</summary>
   public abstract RegolazioneLivello Ripristinata { get; }

   /// <summary>Il cambio dei colori, che Skia applica a quelli non premoltiplicati; il risultato è senza trasparenza</summary>
   public abstract SKColorFilter Filtro();

   /// <summary>Quei colori, cambiati. Chi ha bisogno di sapere anche in che punto è fa a meno del filtro</summary>
   public virtual SKShader Applica(SKShader colori)
   {
      using SKColorFilter cambia = Filtro();
      return colori.WithColorFilter(cambia);
   }

   /// <summary>Come <see cref="Applica(SKShader)"/>, per chi deve sapere anche quanto è grande l'immagine</summary>
   /// <param name="quadro">Dove sta l'immagine intera, nelle stesse misure dei colori: quella vera, o quella di una miniatura</param>
   public virtual SKShader Applica(SKShader colori, SKRect quadro) => Applica(colori);

   /// <summary>I pixel che un'altra regolazione del documento ha già: sono tutti uguali, e una bitmap basta per tutte. null = non ce n'è</summary>
   public static SKBitmap? Pronti(StatoDocumento stato) => stato.Livelli.FirstOrDefault(l => l.Contenuto is RegolazioneLivello)?.Pixel;

   /// <summary>Una bitmap piena. Chi aggiunge una regolazione cerca prima quella che c'è (<see cref="Pronti"/>)</summary>
   public sealed override SKBitmap Dipingi(int larghezza, int altezza, SKRectI su)
   {
      SKBitmap pixel = StatoDocumento.NuovaBitmap(larghezza, altezza);
      pixel.Erase(SKColors.Black);
      return pixel;
   }

   //Il testo di un record scrive tutte le proprietà: con Ripristinata, che ne ha una sua, non finirebbe mai
   protected override bool PrintMembers(StringBuilder builder) => base.PrintMembers(builder);
}

/// <summary>
/// Luminosità/contrasto. La luminosità schiarisce o scurisce soprattutto i mezzi toni, senza perdere le luci e le ombre, e il contrasto li allontana o li avvicina.
/// Il modo precedente somma lo stesso valore a tutti i toni e poi li allarga intorno al centro: gli estremi si perdono
/// </summary>
public sealed record LuminositaContrasto(int Luminosita, int Contrasto, bool ModoPrecedente = false) : RegolazioneLivello
{
   private const int Toni = 256;
   private const int Centro = 127;
   private const int MassimoPrecedente = 100;

   //La salita di un solo passaggio: oltre si ripete su quello che è già salito
   private const int SalitaMassima = 100;

   private static readonly ConcurrentDictionary<LuminositaContrasto, byte[]> _tabelle = new();

   /// <summary>I valori che si possono dare alla luminosità</summary>
   public static (int Minimo, int Massimo) LimitiLuminosita(bool modoPrecedente) => modoPrecedente ? (-MassimoPrecedente, MassimoPrecedente) : (-150, 150);

   /// <summary>I valori che si possono dare al contrasto</summary>
   public static (int Minimo, int Massimo) LimitiContrasto(bool modoPrecedente) => modoPrecedente ? (-MassimoPrecedente, MassimoPrecedente) : (-50, 100);

   public override bool Neutra => Luminosita == 0 && Contrasto == 0;

   public override RegolazioneLivello Ripristinata => this with { Luminosita = 0, Contrasto = 0 };

   /// <summary>La stessa regolazione con i valori dentro i limiti del suo modo</summary>
   public LuminositaContrasto NeiLimiti()
   {
      (int Minimo, int Massimo) luminosita = LimitiLuminosita(ModoPrecedente), contrasto = LimitiContrasto(ModoPrecedente);
      return this with { Luminosita = Math.Clamp(Luminosita, luminosita.Minimo, luminosita.Massimo), Contrasto = Math.Clamp(Contrasto, contrasto.Minimo, contrasto.Massimo) };
   }

   /// <summary>Per ogni tono, da 0 a 255, quello che diventa. Vale per i tre canali</summary>
   public IReadOnlyList<byte> Tabella => Valori();

   public override SKColorFilter Filtro()
   {
      byte[] valori = Valori();
      return SKColorFilter.CreateTable(_piena, valori, valori, valori);
   }

   private static readonly byte[] _piena = [.. Enumerable.Repeat(byte.MaxValue, Toni)];

   private byte[] Valori() => _tabelle.GetOrAdd(NeiLimiti(), r => r.ModoPrecedente ? Precedente(r.Luminosita, r.Contrasto) : Attuale(r.Luminosita, r.Contrasto));

   #region Modo attuale

   private static byte[] Attuale(int luminosita, int contrasto) => [.. Enumerable.Range(0, Toni).Select(v => ATono(Contrastato(Illuminato(v / 255.0, luminosita), contrasto)))];

   private static byte ATono(double v) => (byte)Math.Clamp(Math.Floor((v * 255) + 0.5), 0, 255);

   private static double Illuminato(double v, int luminosita) => luminosita switch
   {
      0 => v,
      > 0 => Salito(v, luminosita),
      _ => Sceso(v, -luminosita)
   };

   //Una retta che parte dal nero fino a metà, e di lì una curva (Hermite) che arriva al bianco quasi piatta
   private static double Salito(double v, int quanto)
   {
      if (quanto > SalitaMassima)
      {
         return Salito(Salito(v, SalitaMassima), quanto - SalitaMassima);
      }

      double pendenza = Math.Pow(2, quanto / 110.0), finale = Math.Max(0.1, 1 / (1 + (12 * (pendenza - 1)))), giunto = 0.5 / pendenza;
      if (v < giunto)
      {
         return pendenza * v;
      }

      double lungo = 1 - giunto, t = Math.Clamp((v - giunto) / lungo, 0, 1), t2 = t * t, t3 = t2 * t;
      return (((2 * t3) - (3 * t2) + 1) * 0.5) + ((t3 - (2 * t2) + t) * lungo * pendenza) + (3 * t2) - (2 * t3) + ((t3 - t2) * lungo * finale);
   }

   //Scurire è il contrario di schiarire: si cerca il tono che salendo darebbe questo
   private static double Sceso(double v, int quanto)
   {
      const int Passi = 40;
      double da = 0, a = 1;
      for (int i = 0; i < Passi; i++)
      {
         double mezzo = (da + a) / 2;
         if (Salito(mezzo, quanto) < v)
         {
            da = mezzo;
         }
         else
         {
            a = mezzo;
         }
      }

      return (da + a) / 2;
   }

   //Nero, bianco e metà restano fermi; i quarti si spostano di più
   private static double Contrastato(double v, int contrasto)
   {
      double bordo = Math.Min(v, 1 - v), sposta = 1.52 * contrasto / 100 * bordo * (bordo - 0.5);
      return v <= 0.5 ? v + sposta : v - sposta;
   }

   #endregion

   #region Modo precedente

   private static byte[] Precedente(int luminosita, int contrasto)
   {
      //In quanti toni finisce tutta la scala, o quanti toni la riempiono
      int toni = 255 - (255 * Math.Abs(contrasto) / MassimoPrecedente);
      return [.. Enumerable.Range(0, Toni).Select(v => (byte)Math.Clamp(Tono(v), 0, 255))];

      double Tono(int v) => contrasto >= MassimoPrecedente ? (v + luminosita >= Centro ? 255 : 0)
         : contrasto > 0 ? Centro + Arrotonda((v + luminosita - Centro) * 255.0 / toni)
         : Centro + Arrotonda((v - Centro) * toni / 255.0) + luminosita;

      static double Arrotonda(double v) => Math.Round(v, MidpointRounding.AwayFromZero);
   }

   #endregion

   #region Automatica

   /// <summary>
   /// I valori che portano un'immagine con quell'istogramma verso una luminosità media e un contrasto equilibrati, senza bruciare luci e ombre e senza allontanarsi troppo
   /// da com'è. Un'immagine di un tono solo resta com'è
   /// </summary>
   /// <param name="istogramma">Quanto pesa ogni tono di grigio, da 0 a 255</param>
   public static LuminositaContrasto Automatica(IReadOnlyList<double> istogramma, bool modoPrecedente)
   {
      const double ScartoMinimo = 2, ScartoGiusto = 58, MediaGiusta = 135;
      const int Largo = 8;
      double somma = istogramma.Sum();
      LuminositaContrasto ferma = new(0, 0, modoPrecedente);
      if (somma <= 0)
      {
         return ferma;
      }

      double[] pesi = [.. istogramma.Select(p => p / somma)];
      (double media, double scarto, _) = Misura(ferma);
      if (scarto < ScartoMinimo)
      {
         return ferma;
      }

      //Un'immagine scura si schiarisce più di quanto una chiara si scurisca
      double verso = MediaGiusta + ((media - 128) * (media < 128 ? 0.3 : 0.55));
      (int Minimo, int Massimo) luminosita = LimitiLuminosita(modoPrecedente), contrasto = LimitiContrasto(modoPrecedente);
      double cautela = modoPrecedente ? 25 : 60;
      LuminositaContrasto migliore = Cerca(ferma, Math.Max(-luminosita.Minimo, contrasto.Massimo), Largo);
      return Cerca(migliore, Largo, 1);

      LuminositaContrasto Cerca(LuminositaContrasto intorno, int raggio, int passo)
      {
         LuminositaContrasto scelta = intorno;
         double minimo = double.MaxValue;
         for (int l = Math.Max(luminosita.Minimo, intorno.Luminosita - raggio); l <= Math.Min(luminosita.Massimo, intorno.Luminosita + raggio); l += passo)
         {
            for (int c = Math.Max(contrasto.Minimo, intorno.Contrasto - raggio); c <= Math.Min(contrasto.Massimo, intorno.Contrasto + raggio); c += passo)
            {
               LuminositaContrasto prova = new(l, c, modoPrecedente);
               (double m, double s, double persi) = Misura(prova);
               double errore = Quadrato((m - verso) / 20) + Quadrato((s - ScartoGiusto) / 12) + Quadrato(l / cautela) + Quadrato(c / cautela) + (persi * 8);
               if (errore < minimo)
               {
                  (minimo, scelta) = (errore, prova);
               }
            }
         }

         return scelta;
      }

      //Media, scarto e quanti punti diventano bianchi o neri senza esserlo
      (double Media, double Scarto, double Persi) Misura(LuminositaContrasto prova)
      {
         byte[] tabella = prova.Valori();
         double m = 0, q = 0, persi = 0;
         for (int v = 0; v < Toni; v++)
         {
            m += pesi[v] * tabella[v];
            q += pesi[v] * tabella[v] * tabella[v];
            persi += v is > 0 and < 255 && tabella[v] is 0 or 255 ? pesi[v] : 0;
         }

         return (m, Math.Sqrt(Math.Max(0, q - (m * m))), persi);
      }

      static double Quadrato(double v) => v * v;
   }

   #endregion
}
