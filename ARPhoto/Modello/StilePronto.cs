using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>Le opzioni di fusione che uno stile dà a un livello</summary>
public sealed record OpzioniStile(MetodoFusione Metodo, double Opacita, double Riempimento, FusioneAvanzata Avanzata)
{
   public static OpzioniStile Predefinite { get; } = new(MetodoFusione.Normale, 1, 1, FusioneAvanzata.Predefinita);
}

/// <summary>
/// Uno stile dell'elenco: gli effetti, le opzioni di fusione o tutti e due, pronti da dare a un livello. Quello che non contiene resta com'era;
/// se non contiene niente è lo stile vuoto, che riporta il livello com'era da nuovo. Non cambia mai
/// </summary>
/// <param name="Nome">Quello scelto dall'utente, o la chiave di uno incluso (<see cref="StiliInclusi"/>)</param>
/// <param name="Effetti">Null = gli effetti del livello non cambiano</param>
/// <param name="Opzioni">Null = le opzioni di fusione del livello non cambiano</param>
/// <param name="Risoluzione">Quella del documento in cui è nato, in ppi: in uno con più punti le misure crescono in proporzione</param>
public sealed record StilePronto(string Nome, EffettiLivello? Effetti, OpzioniStile? Opzioni, double Risoluzione = StilePronto.RisoluzioneBase)
{
   /// <summary>La risoluzione degli stili inclusi, e di un file che non la dice</summary>
   public const double RisoluzioneBase = 72;

   /// <summary>Toglie tutto quello che uno stile può aver messo</summary>
   public bool Vuoto => Effetti is null && Opzioni is null;

   /// <summary>I pattern che gli servono</summary>
   public IEnumerable<Pattern> Pattern => (Effetti?.Elenco ?? []).Select(PatternDi).OfType<Pattern>();

   /// <summary>Lo stile di un livello. Un effetto che manca non è una scelta: senza effetti restano le sole opzioni</summary>
   public static StilePronto Di(string nome, StileCopiato livello, bool conEffetti, bool conOpzioni, double risoluzione) => new(nome,
      conEffetti && !livello.Effetti.Vuoto ? Fermi(livello.Effetti) : null,
      conOpzioni ? new(livello.Metodo == MetodoFusione.Attraversa ? MetodoFusione.Normale : livello.Metodo, livello.Opacita, livello.Riempimento, livello.Avanzata) : null,
      risoluzione);

   /// <summary>
   /// Il livello con questo stile. Gli effetti prendono il posto dei suoi o, con <paramref name="unisci"/>, si aggiungono come incollandoli (<see cref="StileCopiato.Unisci"/>)
   /// </summary>
   /// <param name="risoluzione">Quella del documento</param>
   public Livello Su(Livello livello, double risoluzione, bool unisci)
   {
      if (Vuoto)
      {
         return livello with { Metodo = StileCopiato.MetodoIniziale(livello), Opacita = 1, Riempimento = 1, Avanzata = FusioneAvanzata.Predefinita, Effetti = EffettiLivello.Nessuno };
      }

      EffettiLivello effetti = Effetti is null ? livello.Effetti : unisci ? StileCopiato.Unisci(livello.Effetti, Scalati(risoluzione)) : Scalati(risoluzione);
      return Opzioni is null ? livello with { Effetti = effetti }
         : livello with { Metodo = Opzioni.Metodo, Opacita = Opzioni.Opacita, Riempimento = Opzioni.Riempimento, Avanzata = Opzioni.Avanzata, Effetti = effetti };
   }

   /// <summary>Gli effetti con le misure per un documento di questa risoluzione</summary>
   public EffettiLivello Scalati(double risoluzione)
   {
      double percento = risoluzione > 0 && Risoluzione > 0 ? risoluzione * 100 / Risoluzione : 100;
      return Effetti is null ? EffettiLivello.Nessuno : percento == 100 ? Effetti : Effetti with { Elenco = [.. Effetti.Elenco.Select(e => ScalaEffetti.Scala(e, percento).Effetto)] };
   }

   /// <summary>Lo stesso, con il nome e i valori dove possono stare: può venire da un file cambiato a mano</summary>
   public StilePronto Sano() => this with
   {
      Nome = Nome ?? string.Empty,
      Effetti = Effetti is { Elenco.Count: > 0 } ? Fermi(Effetti with { Elenco = [.. Effetti.Elenco.Where(e => e is not null).Select(LimitiEffetti.Sano)] }) : null,
      Opzioni = Opzioni is null ? null : new(Enum.IsDefined(Opzioni.Metodo) && Opzioni.Metodo != MetodoFusione.Attraversa ? Opzioni.Metodo : MetodoFusione.Normale,
         LimitiEffetti.Parte(Opzioni.Opacita), LimitiEffetti.Parte(Opzioni.Riempimento), Opzioni.Avanzata ?? FusioneAvanzata.Predefinita),
      Risoluzione = double.IsFinite(Risoluzione) && Risoluzione is >= 1 and <= 100000 ? Risoluzione : RisoluzioneBase
   };

   /// <summary>Il pattern che un effetto usa davvero; null se non ne usa</summary>
   public static Pattern? PatternDi(EffettoLivello effetto) => effetto switch
   {
      SovrapposizionePattern p => p.Stesura.Pattern,
      Traccia { Riempimento: RiempimentoTraccia.Pattern } t => t.Disegno.Pattern,
      SmussoRilievo { Trama.Accesa: true } r => r.Trama.Stesura.Pattern,
      _ => null
   };

   //Quello che dipende dal documento non fa parte dello stile
   private static EffettiLivello Fermi(EffettiLivello effetti) => new() { Elenco = [.. effetti.Elenco.Select(LuceGlobale.Predefinita.Su)] };
}
