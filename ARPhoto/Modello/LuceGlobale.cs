namespace ARPhoto.Modello;

/// <summary>
/// La luce che gli effetti di tutto il documento hanno in comune: cambiandola si spostano insieme le ombre che la seguono.
/// L'altezza serve agli effetti con un rilievo; le ombre guardano solo l'angolo
/// </summary>
public readonly record struct LuceGlobale(int Angolo, int Altezza)
{
   public const int AltezzaMassima = 90;

   /// <summary>Quella di un documento nuovo: dall'alto</summary>
   public static LuceGlobale Predefinita { get; } = new(90, 30);

   /// <summary>Lo stesso angolo fra -179 e 180</summary>
   public static int Giro(int angolo)
   {
      int resto = angolo % 360;
      return resto > 180 ? resto - 360 : resto <= -180 ? resto + 360 : resto;
   }

   /// <summary>Di quanti pixel si sposta un'ombra: verso il lato opposto alla luce, con i mezzi lontano dallo zero</summary>
   public static (int X, int Y) Spostamento(int angolo, double distanza)
   {
      double radianti = angolo * Math.PI / 180;
      return (Intero(-distanza * Math.Cos(radianti)), Intero(distanza * Math.Sin(radianti)));

      //Il seno e il coseno di un mezzo esatto possono cadere appena sotto
      static int Intero(double valore) => (int)Math.Round(Math.Round(valore, 6), MidpointRounding.AwayFromZero);
   }

   /// <summary>L'angolo e la distanza che spostano un'ombra di tanto (il contrario di <see cref="Spostamento"/>)</summary>
   public static (int Angolo, int Distanza) DaSpostamento(double x, double y) =>
      (Giro((int)Math.Round(Math.Atan2(y, -x) * 180 / Math.PI)), (int)Math.Min(Ombra.DistanzaMassima, Math.Round(Math.Sqrt((x * x) + (y * y)))));

   /// <summary>Un effetto che segue questa luce, se la usa</summary>
   public EffettoLivello Su(EffettoLivello effetto) => effetto is Ombra ombra && ombra.AngoloGlobale != Angolo ? ombra with { AngoloGlobale = Angolo } : effetto;

   /// <summary>I livelli con gli effetti che seguono questa luce. Se la seguono già sono gli stessi oggetti</summary>
   public IReadOnlyList<Livello> Su(IReadOnlyList<Livello> livelli)
   {
      int angolo = Angolo;
      if (!livelli.Any(DaCambiare))
      {
         return livelli;
      }

      LuceGlobale luce = this;
      return [.. livelli.Select(l => DaCambiare(l) ? l with { Effetti = l.Effetti with { Elenco = [.. l.Effetti.Elenco.Select(luce.Su)] } } : l)];

      bool DaCambiare(Livello livello) => livello.Effetti.Elenco.Any(e => e is Ombra ombra && ombra.AngoloGlobale != angolo);
   }
}
