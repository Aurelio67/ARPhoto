using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Un effetto di un livello. Non cambia mai: una scelta ne crea uno nuovo con <c>with</c>, e due con gli stessi valori sono uguali.
/// Un effetto nuovo è un record derivato, con il suo <see cref="Tipo"/>, e si disegna in <see cref="Fusione"/>
/// </summary>
public abstract record EffettoLivello
{
   public abstract TipoEffetto Tipo { get; }

   /// <summary>L'occhio della sua riga nel pannello Livelli: un effetto spento resta, con i suoi valori</summary>
   public bool Acceso { get; init; } = true;

   /// <summary>Come si mescola con il livello</summary>
   public MetodoFusione Metodo { get; init; }

   /// <summary>Opacità da 0 a 1: non segue il riempimento del livello</summary>
   public double Opacita { get; init; } = 1;
}

/// <summary>Sovrapposizione colore: una tinta unita sopra i pixel del livello</summary>
public sealed record SovrapposizioneColore : EffettoLivello
{
   /// <summary>I valori con cui nasce l'effetto finché l'utente non ne sceglie altri: un grigio medio, che si vede su ogni immagine</summary>
   public static SovrapposizioneColore Iniziale { get; } = new() { Colore = new SKColor(128, 128, 128) };

   public override TipoEffetto Tipo => TipoEffetto.SovrapposizioneColore;

   /// <summary>La tinta, senza trasparenza: quella è l'opacità dell'effetto</summary>
   public SKColor Colore { get; init; }
}

/// <summary>Traccia: un bordo di tinta unita lungo la forma del livello, che può uscire dai suoi pixel (<see cref="FormaTraccia"/>)</summary>
public sealed record Traccia : EffettoLivello
{
   public const int DimensioneMassima = 250;

   /// <summary>I valori con cui nasce l'effetto finché l'utente non ne sceglie altri</summary>
   public static Traccia Iniziale { get; } = new();

   public override TipoEffetto Tipo => TipoEffetto.Traccia;

   /// <summary>Larghezza in pixel, da 1 a <see cref="DimensioneMassima"/></summary>
   public int Dimensione { get; init; } = 3;

   public PosizioneTraccia Posizione { get; init; }

   /// <summary>Con un'opacità sotto il 100%, o un metodo diverso da Normale, sotto la traccia si vede il livello; altrimenti quello che c'è dietro di lui, come se lì fosse bucato</summary>
   public bool Sovrastampa { get; init; }

   /// <summary>La tinta, senza trasparenza: quella è l'opacità dell'effetto</summary>
   public SKColor Colore { get; init; } = SKColors.Black;
}

/// <summary>Gli effetti di un livello, dal più alto al più basso, e l'interruttore che li mostra o li nasconde tutti</summary>
public sealed record EffettiLivello
{
   /// <summary>Un livello senza effetti</summary>
   public static EffettiLivello Nessuno { get; } = new();

   /// <summary>L'occhio della riga Effetti nel pannello: gli occhi dei singoli effetti restano come sono</summary>
   public bool Visibili { get; init; } = true;

   /// <summary>Gli effetti, accesi o spenti. Dello stesso tipo ce ne può essere più di uno</summary>
   public IReadOnlyList<EffettoLivello> Elenco { get; init; } = [];

   public bool Vuoto => Elenco.Count == 0;

   /// <summary>Almeno un effetto cambia l'immagine</summary>
   public bool SiVedono => Visibili && Elenco.Any(SiVede);

   /// <summary>Quelli che si disegnano, dal più basso: ognuno copre i precedenti</summary>
   public IEnumerable<EffettoLivello> DaDisegnare => Visibili ? Elenco.Reverse().Where(SiVede) : [];

   public EffettoLivello? Di(TipoEffetto tipo) => Elenco.FirstOrDefault(e => e.Tipo == tipo);

   /// <summary>Con l'effetto indicato al posto di quello dello stesso tipo o, se non c'era, al posto che gli spetta</summary>
   public EffettiLivello Con(EffettoLivello effetto)
   {
      List<EffettoLivello> nuovi = [.. Elenco];
      int posto = nuovi.FindIndex(e => e.Tipo == effetto.Tipo);
      if (posto >= 0)
      {
         nuovi[posto] = effetto;
      }
      else
      {
         posto = nuovi.FindIndex(e => e.Tipo > effetto.Tipo);
         nuovi.Insert(posto < 0 ? nuovi.Count : posto, effetto);
      }

      return this with { Elenco = nuovi };
   }

   /// <summary>Senza l'effetto al posto indicato; tolto l'ultimo, un livello torna come se non ne avesse mai avuti</summary>
   public EffettiLivello Senza(int posto) => Elenco.Count <= 1 ? Nessuno : this with { Elenco = [.. Elenco.Where((_, i) => i != posto)] };

   public bool Equals(EffettiLivello? altri) => altri is not null && Visibili == altri.Visibili && Elenco.SequenceEqual(altri.Elenco);

   public override int GetHashCode() => HashCode.Combine(Visibili, Elenco.Count, Elenco.FirstOrDefault());

   private static bool SiVede(EffettoLivello effetto) => effetto is { Acceso: true, Opacita: > 0 };
}
