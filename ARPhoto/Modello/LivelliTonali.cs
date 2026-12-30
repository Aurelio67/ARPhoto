using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// I toni di un canale: da <paramref name="Nero"/> in giù diventano nero, da <paramref name="Bianco"/> in su bianco, e la gamma sposta i mezzi toni (sopra 1 schiarisce).
/// Poi tutta la scala si stringe fra i due valori di uscita, che si possono anche scambiare: l'immagine si inverte
/// </summary>
public sealed record ToniCanale(int Nero = 0, double Gamma = 1, int Bianco = 255, int UscitaNero = 0, int UscitaBianco = 255)
{
   public const int Toni = 256;

   /// <summary>Il più chiaro dei toni</summary>
   public const int Massimo = Toni - 1;

   public const double GammaMinima = 0.01, GammaMassima = 9.99;

   /// <summary>Fra nero e bianco restano sempre almeno questi toni</summary>
   public const int Distanza = 2;

   public static ToniCanale Neutro { get; } = new();

   /// <summary>Gli stessi toni con i valori dentro i limiti</summary>
   public ToniCanale NeiLimiti()
   {
      int nero = Math.Clamp(Nero, 0, Massimo - Distanza);
      return new(nero, ConGamma(Gamma), Math.Clamp(Bianco, nero + Distanza, Massimo), Math.Clamp(UscitaNero, 0, Massimo), Math.Clamp(UscitaBianco, 0, Massimo));
   }

   /// <summary>La gamma più vicina che va bene, con due decimali</summary>
   public static double ConGamma(double gamma) => double.IsNaN(gamma) ? 1 : Math.Round(Math.Clamp(gamma, GammaMinima, GammaMassima), 2, MidpointRounding.AwayFromZero);

   /// <summary>Per ogni tono, da 0 a 255, quello che diventa. Ogni passaggio arrotonda: prima il taglio, poi la gamma e l'uscita</summary>
   public byte[] Tabella()
   {
      byte[] tabella = new byte[Toni], mezzi = Mezzi(Gamma);
      for (int v = 0; v < Toni; v++)
      {
         int tagliato = (int)Arrotonda(Math.Clamp((v - Nero) * (double)Massimo / (Bianco - Nero), 0, Massimo));
         tabella[v] = (byte)Arrotonda(UscitaNero + (mezzi[tagliato] * (double)(UscitaBianco - UscitaNero) / Massimo));
      }

      return tabella;
   }

   //Una potenza. Sopra 1 vicino al nero salirebbe quasi in verticale: lì una curva (Hermite) la raccorda con una salita finita
   private static byte[] Mezzi(double gamma)
   {
      byte[] mezzi = new byte[Toni];
      double giunto = gamma > 1 ? Arrotonda(Massimo * Math.Pow(2, -(gamma + (1 / (gamma - 1))))) : 0;
      double altezza = giunto > 0 ? Arrotonda(Potenza(giunto)) : 0, salita = Math.Pow(2, gamma), arrivo = giunto > 0 ? Potenza(giunto) / gamma / giunto : 0;
      for (int v = 0; v < Toni; v++)
      {
         mezzi[v] = (byte)Math.Clamp(Arrotonda(v < giunto ? Raccordo(v / giunto) : Potenza(v)), 0, Massimo);
      }

      return mezzi;

      double Potenza(double v) => Massimo * Math.Pow(v / Massimo, 1 / gamma);

      double Raccordo(double u)
      {
         double u2 = u * u, u3 = u2 * u;
         return (((3 * u2) - (2 * u3)) * altezza) + ((u3 - (2 * u2) + u) * giunto * salita) + ((u3 - u2) * giunto * arrivo);
      }
   }

   private static double Arrotonda(double v) => Math.Floor(v + 0.5);
}

/// <summary>
/// Livelli: il punto del nero, quello del bianco e i mezzi toni, di tutti i canali insieme (<paramref name="Rgb"/>) e di ognuno. Prima cambia ogni canale da solo, poi i tre insieme
/// </summary>
public sealed record LivelliTonali(ToniCanale Rgb, ToniCanale Rosso, ToniCanale Verde, ToniCanale Blu) : RegolazioneLivello
{
   private static readonly byte[] _piena = [.. Enumerable.Repeat(byte.MaxValue, ToniCanale.Toni)];

   public static LivelliTonali Neutri { get; } = new(ToniCanale.Neutro, ToniCanale.Neutro, ToniCanale.Neutro, ToniCanale.Neutro);

   /// <summary>I valori dei canali nell'ordine di <see cref="CanaleToni"/></summary>
   public IReadOnlyList<ToniCanale> Canali => [Rgb, Rosso, Verde, Blu];

   /// <summary>Solo mentre si prova: al posto dell'immagine, i punti che il nero o il bianco di un canale tagliano</summary>
   public (CanaleToni Canale, PuntoToni Punto)? Taglio { get; init; }

   public override bool Neutra => Canali.All(c => c == ToniCanale.Neutro);

   public override RegolazioneLivello Ripristinata => Neutri;

   public static LivelliTonali DaCanali(IReadOnlyList<ToniCanale> canali) => new(canali[0], canali[1], canali[2], canali[3]);

   public ToniCanale Di(CanaleToni canale) => canale switch
   {
      CanaleToni.Rosso => Rosso,
      CanaleToni.Verde => Verde,
      CanaleToni.Blu => Blu,
      _ => Rgb
   };

   /// <summary>Gli stessi livelli con un canale cambiato</summary>
   public LivelliTonali Con(CanaleToni canale, Func<ToniCanale, ToniCanale> come)
   {
      ToniCanale nuovo = come(Di(canale)).NeiLimiti();
      return canale switch
      {
         CanaleToni.Rosso => this with { Rosso = nuovo },
         CanaleToni.Verde => this with { Verde = nuovo },
         CanaleToni.Blu => this with { Blu = nuovo },
         _ => this with { Rgb = nuovo }
      };
   }

   public override SKColorFilter Filtro()
   {
      if (Taglio is (CanaleToni canale, PuntoToni punto))
      {
         return Tagliati(canale, punto);
      }

      byte[] insieme = Rgb.Tabella();
      return SKColorFilter.CreateTable(_piena, Poi(Rosso), Poi(Verde), Poi(Blu));

      byte[] Poi(ToniCanale primo) => [.. primo.Tabella().Select(v => insieme[v])];
   }

   //Ogni canale è acceso dove resta qualcosa: con il nero i punti persi sono scuri, con il bianco sono chiari. Con un canale solo gli altri non dicono niente
   private SKColorFilter Tagliati(CanaleToni canale, PuntoToni punto)
   {
      bool nero = punto == PuntoToni.Nero;
      return SKColorFilter.CreateTable(_piena, Uno(CanaleToni.Rosso), Uno(CanaleToni.Verde), Uno(CanaleToni.Blu));

      byte[] Uno(CanaleToni questo)
      {
         if (canale != CanaleToni.Rgb && canale != questo)
         {
            return [.. Enumerable.Repeat(nero ? byte.MaxValue : byte.MinValue, ToniCanale.Toni)];
         }

         byte[]? prima = canale == CanaleToni.Rgb ? Di(questo).Tabella() : null;
         ToniCanale limiti = Di(canale);
         return [.. Enumerable.Range(0, ToniCanale.Toni).Select(v => prima?[v] ?? v).Select(v => (nero ? v > limiti.Nero : v >= limiti.Bianco) ? byte.MaxValue : byte.MinValue)];
      }
   }

   #region Valori pronti

   /// <summary>I valori pronti, con la chiave del loro nome</summary>
   public static IReadOnlyList<(string Chiave, LivelliTonali Valori)> Predefiniti { get; } =
   [
      ("piuScuro", SoloRgb(15, 1, 255)),
      ("contrasto1", SoloRgb(10, 1, 245)),
      ("contrasto2", SoloRgb(20, 1, 235)),
      ("contrasto3", SoloRgb(30, 1, 225)),
      ("ombreChiare", SoloRgb(0, 1.6, 255)),
      ("piuChiaro", SoloRgb(0, 1, 230)),
      ("mezziToniChiari", SoloRgb(0, 1.25, 255)),
      ("mezziToniScuri", SoloRgb(0, 0.75, 255))
   ];

   private static LivelliTonali SoloRgb(int nero, double gamma, int bianco) => Neutri with { Rgb = new(nero, gamma, bianco) };

   #endregion
}
