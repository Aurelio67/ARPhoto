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
   public const int ScalaMinima = 10, ScalaMassima = 150;

   public Gradiente Gradiente { get; init; } = GradientiInclusi.Iniziale;

   public MetodoSfumatura Metodo { get; init; } = MetodoSfumatura.Uniforme;

   public StileSfumatura Stile { get; init; }

   /// <summary>In gradi, da -180 a 180: 0 = verso destra, 90 = verso l'alto</summary>
   public int Angolo { get; init; } = 90;

   /// <summary>In percento, da <see cref="ScalaMinima"/> a <see cref="ScalaMassima"/></summary>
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

   /// <summary>Letta da un file che può essere stato cambiato a mano: con tutti i valori dove possono stare</summary>
   public StesuraSfumatura Sana() => AlCentro() with { Gradiente = Gradiente ?? GradientiInclusi.Iniziale, Angolo = LuceGlobale.Giro(Angolo), Scala = Math.Clamp(Scala, ScalaMinima, ScalaMassima) };
}
