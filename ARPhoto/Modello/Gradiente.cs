using System.Text.Json.Serialization;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>Un colore lungo una sfumatura. Il punto medio dice, in percento, dove il passaggio dal colore precedente a questo è a metà</summary>
/// <param name="Posto">Da 0 a <see cref="Gradiente.Lunghezza"/></param>
public readonly record struct PuntoColore(int Posto, [property: JsonConverter(typeof(ColoreJson))] SKColor Colore, int Medio = 50, OrigineColore Origine = OrigineColore.Scelto);

/// <summary>Un'opacità in percento lungo una sfumatura, con il punto medio come per i colori</summary>
/// <param name="Posto">Da 0 a <see cref="Gradiente.Lunghezza"/></param>
public readonly record struct PuntoOpacita(int Posto, int Opacita, int Medio = 50);

/// <summary>Una sfumatura a disturbo: strisce di colori a caso, sempre le stesse con lo stesso <paramref name="Seme"/></summary>
/// <param name="Rugosita">Da 0 (passaggi larghi e morbidi) a 100 (righe fitte)</param>
/// <param name="Minimi">Per ogni canale del modello, in percento, da dove partono i valori</param>
/// <param name="Massimi">Per ogni canale del modello, in percento, fin dove arrivano</param>
/// <param name="LimitaColori">Senza colori troppo saturi</param>
/// <param name="ConTrasparenza">Anche l'opacità è a caso</param>
public sealed record Rumore(int Seme, int Rugosita, ModelloColoreRumore Modello, IReadOnlyList<int> Minimi, IReadOnlyList<int> Massimi, bool LimitaColori = false, bool ConTrasparenza = false)
{
   public static Rumore Iniziale { get; } = new(1, 50, ModelloColoreRumore.Rgb, [0, 0, 0], [100, 100, 100]);

   public bool Equals(Rumore? altro) => altro is not null && Seme == altro.Seme && Rugosita == altro.Rugosita && Modello == altro.Modello && LimitaColori == altro.LimitaColori
      && ConTrasparenza == altro.ConTrasparenza && Minimi.SequenceEqual(altro.Minimi) && Massimi.SequenceEqual(altro.Massimi);

   public override int GetHashCode() => HashCode.Combine(Seme, Rugosita, Modello, LimitaColori, ConTrasparenza);
}

/// <summary>
/// Una sfumatura: i colori e le opacità lungo una riga, senza dire dove e come si stende (<see cref="StesuraSfumatura"/>).
/// Non cambia mai, e due con gli stessi punti sono uguali anche se hanno nomi diversi
/// </summary>
public sealed class Gradiente : IEquatable<Gradiente>
{
   /// <summary>I posti dei punti vanno da 0 a qui</summary>
   public const int Lunghezza = 4096;

   public const int PuntiMassimi = 256;

   /// <param name="colori">In qualsiasi ordine; con meno di due punti diventa da nero a bianco</param>
   /// <param name="opacita">In qualsiasi ordine; senza punti è tutta piena</param>
   [JsonConstructor]
   public Gradiente(string nome, IReadOnlyList<PuntoColore>? colori, IReadOnlyList<PuntoOpacita>? opacita = null, int morbidezza = 100, Rumore? rumore = null)
   {
      Nome = nome ?? string.Empty;
      Colori = [.. (colori ?? []).Select(p => p with { Posto = Posto(p.Posto), Medio = Medio(p.Medio), Colore = p.Colore.WithAlpha(255) }).OrderBy(p => p.Posto).Take(PuntiMassimi)];
      Opacita = [.. (opacita ?? []).Select(p => p with { Posto = Posto(p.Posto), Medio = Medio(p.Medio), Opacita = Math.Clamp(p.Opacita, 0, 100) }).OrderBy(p => p.Posto).Take(PuntiMassimi)];
      if (Colori.Count == 0)
      {
         Colori = [new(0, SKColors.Black), new(Lunghezza, SKColors.White)];
      }

      if (Opacita.Count == 0)
      {
         Opacita = [new(0, 100), new(Lunghezza, 100)];
      }

      Morbidezza = Math.Clamp(morbidezza, 0, 100);
      Rumore = rumore is { Minimi.Count: 3, Massimi.Count: 3 } ? rumore : null;

      static int Posto(int valore) => Math.Clamp(valore, 0, Lunghezza);

      static int Medio(int valore) => Math.Clamp(valore, 5, 95);
   }

   /// <summary>Il nome che le ha dato l'utente, o la chiave di una di quelle incluse (<see cref="GradientiInclusi"/>); vuoto se è fatta a mano</summary>
   public string Nome { get; }

   public IReadOnlyList<PuntoColore> Colori { get; }

   public IReadOnlyList<PuntoOpacita> Opacita { get; }

   /// <summary>Da 0 a 100: quanto si arrotondano i passaggi. Non vale con <see cref="MetodoSfumatura.Uniforme"/> e <see cref="MetodoSfumatura.Strisce"/></summary>
   public int Morbidezza { get; }

   /// <summary>Se c'è, i colori vengono da qui e non dai punti</summary>
   public Rumore? Rumore { get; }

   /// <summary>Lascia vedere quello che c'è sotto</summary>
   [JsonIgnore]
   public bool ConTrasparenza => Rumore?.ConTrasparenza ?? Opacita.Any(p => p.Opacita < 100);

   /// <summary>Qualche colore si decide solo quando la sfumatura si sceglie</summary>
   [JsonIgnore]
   public bool ConColoriAttuali => Rumore is null && Colori.Any(p => p.Origine != OrigineColore.Scelto);

   public Gradiente Con(string nome) => new(nome, Colori, Opacita, Morbidezza, Rumore);

   /// <summary>Con il primo piano e lo sfondo di adesso al posto dei colori che li seguono</summary>
   public Gradiente ConAttuali(SKColor primoPiano, SKColor sfondo) => !ConColoriAttuali ? this
      : new(Nome, [.. Colori.Select(p => p.Origine == OrigineColore.Scelto ? p : p with { Colore = p.Origine == OrigineColore.PrimoPiano ? primoPiano : sfondo, Origine = OrigineColore.Scelto })], Opacita, Morbidezza);

   public bool Equals(Gradiente? altro) => altro is not null && (ReferenceEquals(this, altro)
      || (Morbidezza == altro.Morbidezza && Equals(Rumore, altro.Rumore) && Colori.SequenceEqual(altro.Colori) && Opacita.SequenceEqual(altro.Opacita)));

   public override bool Equals(object? obj) => Equals(obj as Gradiente);

   public override int GetHashCode() => HashCode.Combine(Morbidezza, Rumore, Colori.Aggregate(Colori.Count, HashCode.Combine), Opacita.Aggregate(Opacita.Count, HashCode.Combine));
}

/// <summary>Una sfumatura con tutto quello che dice come si stende sul livello</summary>
public sealed record StesuraSfumatura
{
   /// <summary>Per gli effetti</summary>
   public const int ScalaMinima = 10, ScalaMassima = 150;

   /// <summary>Per un livello di riempimento</summary>
   public const int ScalaMinimaRiempimento = 1, ScalaMassimaRiempimento = 1000;

   /// <summary>Di quanto si può spostare, da una parte e dall'altra, in percento</summary>
   public const double SpostamentoMassimo = 1000;

   public Gradiente Gradiente { get; init; } = GradientiInclusi.Iniziale;

   public MetodoSfumatura Metodo { get; init; } = MetodoSfumatura.Uniforme;

   public StileSfumatura Stile { get; init; }

   /// <summary>In gradi, da -180 a 180: 0 = verso destra, 90 = verso l'alto</summary>
   public int Angolo { get; init; } = 90;

   /// <summary>In percento, da <see cref="ScalaMinima"/> a <see cref="ScalaMassima"/>; in un livello di riempimento va da <see cref="ScalaMinimaRiempimento"/> a <see cref="ScalaMassimaRiempimento"/></summary>
   public int Scala { get; init; } = 100;

   public bool Inverti { get; init; }

   /// <summary>Si misura sul livello, invece che su tutto il documento</summary>
   public bool AllineaLivello { get; init; } = true;

   /// <summary>Un po' di grana fra un colore e l'altro, contro le fasce visibili</summary>
   public bool Dithering { get; init; }

   /// <summary>Quanto è spostata dal centro, in percento della larghezza e dell'altezza su cui si misura</summary>
   public double SpostamentoX { get; init; }

   public double SpostamentoY { get; init; }

   /// <summary>La stessa, al suo posto di partenza</summary>
   public StesuraSfumatura AlCentro() => this with { SpostamentoX = 0, SpostamentoY = 0 };

   /// <summary>La stessa, spostata di tanti pixel rispetto a <paramref name="da"/> su un riquadro di quella grandezza: lo spostamento è in percento, così resta al suo posto se il riquadro cambia</summary>
   public StesuraSfumatura Spostata(StesuraSfumatura da, double x, double y, SKSizeI misurata)
   {
      return this with { SpostamentoX = Percento(da.SpostamentoX, x, misurata.Width), SpostamentoY = Percento(da.SpostamentoY, y, misurata.Height) };

      static double Percento(double prima, double pixel, int lato) => Math.Round(Math.Clamp(prima + (pixel * 100 / Math.Max(1, lato)), -SpostamentoMassimo, SpostamentoMassimo), 2);
   }

   /// <summary>La stessa dopo una rotazione o un riflesso di tutto il quadro: segue il disegno</summary>
   public StesuraSfumatura Girata(TipoRotazione tipo)
   {
      (double x, double y) = tipo switch
      {
         TipoRotazione.Ruota180 => (-SpostamentoX, -SpostamentoY),
         TipoRotazione.Orario90 => (-SpostamentoY, SpostamentoX),
         TipoRotazione.Antiorario90 => (SpostamentoY, -SpostamentoX),
         TipoRotazione.RiflettiOrizzontale => (-SpostamentoX, SpostamentoY),
         _ => (SpostamentoX, -SpostamentoY)
      };
      return this with { Angolo = RotazioneImmagine.Ruota(Angolo, tipo), SpostamentoX = x, SpostamentoY = y };
   }

   /// <summary>
   /// La stessa, con il posto e la scala che la fanno andare da un bordo all'altro del documento anche se si misura su una sua parte: il primo colore e l'ultimo cadono sui bordi, o sugli angoli.
   /// Ad angolo si mette solo al centro, perché gira intorno a un punto e non ha una lunghezza
   /// </summary>
   /// <param name="misurata">Su che cosa si misura</param>
   public StesuraSfumatura SulDocumento(SKRectI misurata, int larghezza, int altezza)
   {
      double angolo = Angolo * Math.PI / 180, coseno = Math.Abs(Math.Cos(angolo)), seno = Math.Abs(Math.Sin(angolo)), l = Math.Max(1, misurata.Width), a = Math.Max(1, misurata.Height);
      //Quanto è lunga adesso, dal centro al bordo del riquadro, e quanto deve esserlo per coprire il documento
      double meta = Math.Min(coseno < 1e-9 ? double.MaxValue : l / 2 / coseno, seno < 1e-9 ? double.MaxValue : a / 2 / seno);
      double serve = Stile switch
      {
         StileSfumatura.Radiale => Math.Sqrt(((double)larghezza * larghezza) + ((double)altezza * altezza)) / 2,
         StileSfumatura.Rombo => Math.Max(Rombo(larghezza, altezza), Rombo(larghezza, -altezza)),
         StileSfumatura.Angolo => meta,
         _ => ((larghezza * coseno) + (altezza * seno)) / 2
      };
      return (this with
      {
         SpostamentoX = 0, SpostamentoY = 0, Scala = (int)Math.Clamp(Math.Ceiling((serve * 100 / meta) - 1e-6), ScalaMinimaRiempimento, ScalaMassimaRiempimento)
      }).Spostata(AlCentro(), (larghezza / 2.0) - (misurata.Left + (l / 2)), (altezza / 2.0) - (misurata.Top + (a / 2)), misurata.Size);

      //La distanza di un angolo del documento lungo i due assi del rombo, che sono girati con lui
      double Rombo(double x, double y) => (Math.Abs((x * coseno) + (y * seno)) + Math.Abs((y * coseno) - (x * seno))) / 2;
   }

   /// <summary>Letta da un file che può essere stato cambiato a mano: con tutti i valori dove possono stare</summary>
   /// <param name="riempimento">È di un livello di riempimento, che ha una scala più ampia</param>
   public StesuraSfumatura Sana(bool riempimento = false) => AlCentro() with
   {
      Gradiente = Gradiente ?? GradientiInclusi.Iniziale, Angolo = LuceGlobale.Giro(Angolo),
      Scala = riempimento ? Math.Clamp(Scala, ScalaMinimaRiempimento, ScalaMassimaRiempimento) : Math.Clamp(Scala, ScalaMinima, ScalaMassima)
   };
}
