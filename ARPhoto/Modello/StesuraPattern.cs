namespace ARPhoto.Modello;

/// <summary>Un pattern con tutto quello che dice come si stende sul livello</summary>
public sealed record StesuraPattern
{
   public const int ScalaMinima = 1, ScalaMassima = 1000;

   public Pattern Pattern { get; init; } = PatternInclusi.Iniziale;

   /// <summary>In gradi, da -179 a 180, in senso antiorario</summary>
   public int Angolo { get; init; }

   /// <summary>In percento, da <see cref="ScalaMinima"/> a <see cref="ScalaMassima"/></summary>
   public int Scala { get; init; } = 100;

   /// <summary>Segue il livello quando si sposta</summary>
   public bool Collegato { get; init; } = true;

   /// <summary>Dove comincia il disegno, in pixel dall'angolo in alto a sinistra del documento</summary>
   public double InizioX { get; init; }

   public double InizioY { get; init; }

   /// <summary>La stessa, al suo posto di partenza</summary>
   public StesuraPattern DaCapo() => this with { InizioX = 0, InizioY = 0 };

   /// <summary>Letta da un file che può essere stato cambiato a mano: con tutti i valori dove possono stare</summary>
   public StesuraPattern Sana() => DaCapo() with { Pattern = Pattern ?? PatternInclusi.Iniziale, Angolo = LuceGlobale.Giro(Angolo), Scala = Math.Clamp(Scala, ScalaMinima, ScalaMassima) };

   /// <summary>
   /// Con il quadro ruotato o riflesso il disegno gira insieme a lui, e quello che si vede resta uguale. Le misure sono quelle di prima.
   /// Un riflesso cambia il verso dell'angolo, una rotazione no: il disegno è già girato
   /// </summary>
   public StesuraPattern Girata(TipoRotazione tipo, int larghezza, int altezza)
   {
      (double x, double y) = tipo switch
      {
         TipoRotazione.Ruota180 => (larghezza - InizioX, altezza - InizioY),
         TipoRotazione.Orario90 => (altezza - InizioY, InizioX),
         TipoRotazione.Antiorario90 => (InizioY, larghezza - InizioX),
         TipoRotazione.RiflettiOrizzontale => (larghezza - InizioX, InizioY),
         _ => (InizioX, altezza - InizioY)
      };
      return this with
      {
         Pattern = Pattern.Girato(tipo), InizioX = x, InizioY = y, Angolo = tipo is TipoRotazione.RiflettiOrizzontale or TipoRotazione.RiflettiVerticale ? LuceGlobale.Giro(-Angolo) : Angolo
      };
   }
}
