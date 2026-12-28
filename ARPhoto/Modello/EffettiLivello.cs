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

/// <summary>Sovrapposizione sfumatura: una sfumatura sopra i pixel del livello</summary>
public sealed record SovrapposizioneSfumatura : EffettoLivello
{
   /// <summary>I valori con cui nasce l'effetto finché l'utente non ne sceglie altri</summary>
   public static SovrapposizioneSfumatura Iniziale { get; } = new();

   public override TipoEffetto Tipo => TipoEffetto.SovrapposizioneSfumatura;

   public StesuraSfumatura Stesura { get; init; } = new();
}

/// <summary>Sovrapposizione pattern: un disegno che si ripete sopra i pixel del livello</summary>
public sealed record SovrapposizionePattern : EffettoLivello
{
   /// <summary>I valori con cui nasce l'effetto finché l'utente non ne sceglie altri</summary>
   public static SovrapposizionePattern Iniziale { get; } = new();

   public override TipoEffetto Tipo => TipoEffetto.SovrapposizionePattern;

   public StesuraPattern Stesura { get; init; } = new();
}

/// <summary>Traccia: un bordo di tinta unita, di una sfumatura o di un pattern, lungo la forma del livello, che può uscire dai suoi pixel (<see cref="FormaTraccia"/>)</summary>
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

   /// <summary>Si vede il <see cref="Colore"/>, la <see cref="Stesura"/> o il <see cref="Disegno"/>: gli altri restano, per quando si cambia idea</summary>
   public RiempimentoTraccia Riempimento { get; init; }

   public StesuraSfumatura Stesura { get; init; } = new();

   /// <summary>Il pattern e come si stende</summary>
   public StesuraPattern Disegno { get; init; } = new();

   /// <summary>Copre del tutto: né l'opacità né i suoi colori lasciano vedere quello che c'è sotto</summary>
   public bool Piena => Opacita >= 1 && Riempimento switch { RiempimentoTraccia.Sfumatura => !Stesura.Gradiente.ConTrasparenza, RiempimentoTraccia.Pattern => !Disegno.Pattern.ConTrasparenza, _ => true };
}

/// <summary>Quello che hanno in comune le ombre, i bagliori e la finitura lucida: una forma sfumata di tinta unita (<see cref="FormaOmbra"/>)</summary>
public abstract record EffettoSfumato : EffettoLivello
{
   public const int DimensioneMassima = 250;

   /// <summary>La tinta, senza trasparenza: quella è l'opacità dell'effetto</summary>
   public SKColor Colore { get; init; } = SKColors.Black;

   /// <summary>Da 0 a 100: la parte della dimensione che allarga la forma, invece di sfumarla. Per gli effetti interni è la riduzione</summary>
   public int Estensione { get; init; }

   /// <summary>Quanto è larga la sfumatura, in pixel, da 0 a <see cref="DimensioneMassima"/></summary>
   public int Dimensione { get; init; }

   /// <summary>Grana, da 0 a 100</summary>
   public int Disturbo { get; init; }

   /// <summary>Quanto si vede in ogni punto della sfumatura</summary>
   public Contorno Contorno { get; init; } = Contorno.Lineare;

   /// <summary>Ammorbidisce i salti che un contorno ripido lascia da un pixel all'altro</summary>
   public bool AntiAlias { get; init; }

   /// <summary>Sta sotto il livello, fuori dalla sua forma, invece che sopra i suoi pixel</summary>
   public abstract bool Esterno { get; }

   /// <summary>Di un effetto esterno: non si vede attraverso il livello, quando il riempimento o il metodo lo rendono trasparente</summary>
   public virtual bool Forato => true;
}

/// <summary>Quello che hanno in comune l'ombra esterna e quella interna</summary>
public abstract record Ombra : EffettoSfumato
{
   public const int DistanzaMassima = 30000;

   /// <summary>Da dove viene la luce, in gradi, quando l'ombra non segue quella globale: 0 = da destra, 90 = dall'alto. Resta anche mentre la segue</summary>
   public int Angolo { get; init; } = LuceGlobale.Predefinita.Angolo;

   /// <summary>L'angolo è quello della luce globale del documento</summary>
   public bool UsaLuceGlobale { get; init; } = true;

   /// <summary>L'angolo della luce globale: lo tiene aggiornato <see cref="StatoDocumento"/>, qui non si cambia</summary>
   public int AngoloGlobale { get; init; } = LuceGlobale.Predefinita.Angolo;

   public int AngoloVisto => UsaLuceGlobale ? AngoloGlobale : Angolo;

   /// <summary>Quanto l'ombra si allontana dal livello, in pixel</summary>
   public int Distanza { get; init; }
}

/// <summary>Ombra esterna: la forma del livello spostata e sfumata, dietro di lui</summary>
public sealed record OmbraEsterna : Ombra
{
   /// <summary>I valori con cui nasce l'effetto finché l'utente non ne sceglie altri</summary>
   public static OmbraEsterna Iniziale { get; } = new() { Metodo = MetodoFusione.Moltiplica, Opacita = 0.5, Distanza = 6, Dimensione = 8 };

   public override TipoEffetto Tipo => TipoEffetto.OmbraEsterna;

   public override bool Esterno => true;

   public override bool Forato => Fora;

   /// <summary>L'ombra non si vede attraverso il livello, quando il riempimento o il metodo lo rendono trasparente</summary>
   public bool Fora { get; init; } = true;
}

/// <summary>Ombra interna: quella che i bordi gettano sui pixel del livello, come se fosse incavato</summary>
public sealed record OmbraInterna : Ombra
{
   /// <summary>I valori con cui nasce l'effetto finché l'utente non ne sceglie altri</summary>
   public static OmbraInterna Iniziale { get; } = new() { Metodo = MetodoFusione.Moltiplica, Opacita = 0.5, Distanza = 4, Dimensione = 6 };

   public override TipoEffetto Tipo => TipoEffetto.OmbraInterna;

   public override bool Esterno => false;
}

/// <summary>Quello che hanno in comune il bagliore esterno e quello interno</summary>
public abstract record Bagliore : EffettoSfumato
{
   public const int IntervalloMinimo = 1;

   public TecnicaBagliore Tecnica { get; init; }

   /// <summary>Da <see cref="IntervalloMinimo"/> a 100: la parte della sfumatura su cui si stende il contorno. Più è piccola, prima il bagliore è pieno</summary>
   public int Intervallo { get; init; } = 50;

   /// <summary>Da 0 a 100: quanto si mescolano a caso i colori di una sfumatura. Con una tinta unita non cambia niente, ma si conserva</summary>
   public int Variazione { get; init; }

   /// <summary>Si vedono i colori del <see cref="Gradiente"/>, dal bordo del livello verso dove il bagliore finisce, invece della tinta unita</summary>
   public bool ConSfumatura { get; init; }

   public Gradiente Gradiente { get; init; } = GradientiInclusi.DiBagliore;

   public MetodoSfumatura MetodoColori { get; init; } = MetodoSfumatura.Uniforme;
}

/// <summary>Bagliore esterno: un alone intorno al livello, sotto di lui</summary>
public sealed record BaglioreEsterno : Bagliore
{
   /// <summary>I valori con cui nasce l'effetto finché l'utente non ne sceglie altri</summary>
   public static BaglioreEsterno Iniziale { get; } = new() { Metodo = MetodoFusione.Scolora, Opacita = 0.6, Colore = new SKColor(255, 244, 190), Dimensione = 12 };

   public override TipoEffetto Tipo => TipoEffetto.BaglioreEsterno;

   public override bool Esterno => true;
}

/// <summary>Bagliore interno: una luce sui pixel del livello, dal bordo verso dentro o dal centro verso il bordo</summary>
public sealed record BaglioreInterno : Bagliore
{
   /// <summary>I valori con cui nasce l'effetto finché l'utente non ne sceglie altri</summary>
   public static BaglioreInterno Iniziale { get; } = new() { Metodo = MetodoFusione.Scolora, Opacita = 0.6, Colore = new SKColor(255, 244, 190), Dimensione = 12 };

   public override TipoEffetto Tipo => TipoEffetto.BaglioreInterno;

   public OrigineBagliore Origine { get; init; }

   public override bool Esterno => false;
}

/// <summary>Finitura lucida: le pieghe di luce di una stoffa lucida, date dalla differenza fra due copie sfumate della forma, spostate in versi opposti (<see cref="FormaOmbra.Lucida"/>)</summary>
public sealed record Finitura : EffettoSfumato
{
   public const int DistanzaMinima = 1;
   public const int DistanzaMassima = 250;

   /// <summary>I valori con cui nasce l'effetto finché l'utente non ne sceglie altri</summary>
   public static Finitura Iniziale { get; } = new() { Metodo = MetodoFusione.Moltiplica, Opacita = 0.5, Distanza = 12, Dimensione = 19, AntiAlias = true, Inverti = true };

   public override TipoEffetto Tipo => TipoEffetto.Finitura;

   /// <summary>In che direzione si allontanano le due copie, in gradi. È suo: non segue la luce globale</summary>
   public int Angolo { get; init; } = 90;

   /// <summary>Di quanti pixel ogni copia si allontana dal livello, da <see cref="DistanzaMinima"/> a <see cref="DistanzaMassima"/></summary>
   public int Distanza { get; init; } = DistanzaMinima;

   /// <summary>La tinta sta dove le due copie sono uguali, invece che dove sono diverse</summary>
   public bool Inverti { get; init; }

   public override bool Esterno => false;
}

/// <summary>
/// Smusso ed effetto rilievo: una luce che viene di lato sulle pendenze di un rilievo lungo il bordo del livello (<see cref="FormaRilievo"/>), con una tinta per le parti in luce e una per quelle in ombra.
/// <see cref="EffettoLivello.Metodo"/> e <see cref="EffettoLivello.Opacita"/> sono quelli delle luci
/// </summary>
public sealed record SmussoRilievo : EffettoLivello
{
   public const int DimensioneMassima = 250;
   public const int ProfonditaMinima = 1;
   public const int ProfonditaMassima = 1000;
   public const int AttenuaMassima = 16;

   /// <summary>I valori con cui nasce l'effetto finché l'utente non ne sceglie altri</summary>
   public static SmussoRilievo Iniziale { get; } = new() { Metodo = MetodoFusione.Scolora, Opacita = 0.5 };

   public override TipoEffetto Tipo => TipoEffetto.SmussoRilievo;

   public StileSmusso Stile { get; init; } = StileSmusso.Interno;

   public TecnicaSmusso Tecnica { get; init; }

   /// <summary>Quanto sono ripide le pendenze, in percento, da <see cref="ProfonditaMinima"/> a <see cref="ProfonditaMassima"/></summary>
   public int Profondita { get; init; } = 100;

   /// <summary>Il rilievo scende invece di salire: luci e ombre si scambiano</summary>
   public bool Giu { get; init; }

   /// <summary>Quanto è largo il rilievo, in pixel, da 0 a <see cref="DimensioneMassima"/></summary>
   public int Dimensione { get; init; } = 7;

   /// <summary>Quanto si sfumano le luci e le ombre, in pixel, da 0 a <see cref="AttenuaMassima"/></summary>
   public int Attenua { get; init; }

   /// <summary>Da dove viene la luce, e quanto è alta, quando non segue quella globale. Resta anche mentre la segue</summary>
   public LuceGlobale Luce { get; init; } = LuceGlobale.Predefinita;

   /// <summary>L'angolo e l'altezza sono quelli della luce globale del documento</summary>
   public bool UsaLuceGlobale { get; init; } = true;

   /// <summary>La luce globale: la tiene aggiornata <see cref="StatoDocumento"/>, qui non si cambia</summary>
   public LuceGlobale Globale { get; init; } = LuceGlobale.Predefinita;

   public LuceGlobale LuceVista => UsaLuceGlobale ? Globale : Luce;

   /// <summary>Quanta luce si vede per ogni inclinazione: con una curva diversa dalla retta le superfici sembrano lucide</summary>
   public Contorno Contorno { get; init; } = Contorno.Lineare;

   /// <summary>Ammorbidisce i salti che un contorno ripido lascia da un pixel all'altro</summary>
   public bool AntiAlias { get; init; }

   /// <summary>La forma delle pendenze</summary>
   public ProfiloRilievo Profilo { get; init; } = ProfiloRilievo.Nessuno;

   /// <summary>Il disegno in rilievo sulla superficie</summary>
   public TramaRilievo Trama { get; init; } = TramaRilievo.Nessuna;

   /// <summary>La tinta delle parti in luce</summary>
   public SKColor ColoreLuci { get; init; } = SKColors.White;

   public MetodoFusione MetodoOmbre { get; init; } = MetodoFusione.Moltiplica;

   /// <summary>La tinta delle parti in ombra</summary>
   public SKColor ColoreOmbre { get; init; } = SKColors.Black;

   /// <summary>Opacità delle ombre, da 0 a 1</summary>
   public double OpacitaOmbre { get; init; } = 0.5;

   /// <summary>Si vede sui pixel del livello</summary>
   public bool Dentro => Stile != StileSmusso.Esterno;

   /// <summary>Si vede fuori dai pixel del livello</summary>
   public bool Fuori => Stile != StileSmusso.Interno;
}

/// <summary>
/// Il contorno di un rilievo: la curva con cui sale dal bordo del livello, al posto di una pendenza sempre uguale. Quello di <see cref="SmussoRilievo.Contorno"/> cambia invece la luce
/// </summary>
/// <param name="Acceso">Spento, il rilievo sale in linea retta e il resto non conta</param>
/// <param name="AntiAlias">Ammorbidisce i salti che un contorno ripido lascia da un pixel all'altro</param>
/// <param name="Intervallo">La parte del rilievo su cui si stende la curva, in percento: con meno di 100 finisce prima, vicino al bordo. Vale per uno smusso da una parte sola del bordo</param>
public sealed record ProfiloRilievo(bool Acceso, Contorno Contorno, bool AntiAlias = false, int Intervallo = ProfiloRilievo.IntervalloIniziale)
{
   public const int IntervalloIniziale = 50;
   public const int IntervalloMassimo = 100;

   /// <summary>Quello con cui nasce un rilievo: spento, e pronto da accendere</summary>
   public static ProfiloRilievo Nessuno { get; } = new(false, Contorno.Lineare);
}

/// <summary>
/// La texture di un rilievo: un pattern che diventa altezza. Più un suo punto è scuro più la superficie sporge, e i colori contano solo per quanto sono chiari
/// </summary>
/// <param name="Accesa">Spenta, la superficie è liscia e il resto non conta</param>
/// <param name="Stesura">Il pattern e come si stende; l'angolo resta 0</param>
/// <param name="Profondita">Quanto sporge, in percento della profondità del rilievo; sotto lo zero è scavata</param>
/// <param name="Inverti">Sporgono i punti chiari invece di quelli scuri</param>
public sealed record TramaRilievo(bool Accesa, StesuraPattern Stesura, int Profondita = TramaRilievo.ProfonditaIniziale, bool Inverti = false)
{
   public const int ProfonditaIniziale = 100;
   public const int ProfonditaMassima = 1000;

   /// <summary>Quella con cui nasce un rilievo: spenta, e pronta da accendere</summary>
   public static TramaRilievo Nessuna { get; } = new(false, new());

   /// <summary>Di quanto si moltiplica il chiaro del pattern, da 0 a 1, per avere l'altezza che aggiunge</summary>
   internal double Forza => Profondita / 100.0 * (Inverti ? 1 : -1);
}

/// <summary>Una delle parti con cui si disegna un <see cref="SmussoRilievo"/>: le luci o le ombre, sui pixel del livello o fuori</summary>
/// <param name="ConForma">La sua forma è già limitata a quella del livello</param>
/// <param name="Sopra">La traccia sopra la quale si vede soltanto, con <see cref="StileSmusso.Traccia"/>; <paramref name="Smusso"/> ha allora lo stile che le corrisponde</param>
internal sealed record ParteSmusso(SmussoRilievo Smusso, bool Ombre, bool Fuori, bool ConForma, bool SuTraccia = false) : EffettoSfumato
{
   public override TipoEffetto Tipo => TipoEffetto.SmussoRilievo;

   public override bool Esterno => Fuori;

   /// <summary>Le parti che si vedono, luci e ombre, da una parte del bordo.</summary>
   /// <param name="traccia">Quella del livello, se si vede</param>
   /// <param name="miste">Le tracce sono più di una, e quella che esce di più è esterna ma non tutte lo sono</param>
   public static IEnumerable<ParteSmusso> Di(SmussoRilievo smusso, bool fuori, bool conForma, Traccia? traccia, bool miste = false)
   {
      if (smusso.Stile == StileSmusso.Traccia)
      {
         //Con la sovrastampa una traccia trasparente non c'è; senza, prende comunque il posto del livello
         if (traccia is null or { Sovrastampa: true, Opacita: <= 0 })
         {
            return [];
         }

         //Le pendenze sono quelle del bordo del livello, anche dove la traccia è più stretta o più larga di loro
         smusso = smusso with { Stile = traccia.Posizione switch { PosizioneTraccia.Esterna => StileSmusso.Esterno, PosizioneTraccia.Interna => StileSmusso.Interno, _ => StileSmusso.Rilievo } };
            if (miste)
            {
               //Il rilievo di una traccia esterna, visto anche dentro il livello
               smusso = smusso with { Stile = StileSmusso.Esterno };
            }
      }
      else
      {
         (traccia, miste) = (null, false);
      }

      bool suTraccia = traccia is not null;
      return miste || (fuori ? smusso.Fuori : smusso.Dentro) ? new ParteSmusso[]
      {
         new(smusso, false, fuori, conForma, suTraccia) { Metodo = smusso.Metodo, Opacita = smusso.Opacita, Colore = smusso.ColoreLuci },
         new(smusso, true, fuori, conForma, suTraccia) { Metodo = smusso.MetodoOmbre, Opacita = smusso.OpacitaOmbre, Colore = smusso.ColoreOmbre }
      }.Where(p => p.Opacita > 0) : [];
   }
}

/// <summary>Gli effetti di un livello, dal più alto al più basso, e l'interruttore che li mostra o li nasconde tutti</summary>
public sealed record EffettiLivello
{
   /// <summary>Quante copie di uno stesso effetto può avere un livello</summary>
   public const int CopieMassime = 10;

   /// <summary>Un livello senza effetti</summary>
   public static EffettiLivello Nessuno { get; } = new();

   /// <summary>L'occhio della riga Effetti nel pannello: gli occhi dei singoli effetti restano come sono</summary>
   public bool Visibili { get; init; } = true;

   /// <summary>Sono nascosti tutti gli effetti del documento: lo tiene aggiornato <see cref="StatoDocumento"/>, qui non si cambia</summary>
   public bool NascostiOvunque { get; init; }

   /// <summary>Gli effetti, accesi o spenti. Dello stesso tipo ce ne può essere più di uno</summary>
   public IReadOnlyList<EffettoLivello> Elenco { get; init; } = [];

   public bool Vuoto => Elenco.Count == 0;

   /// <summary>C'è almeno un effetto in più di una copia, accesa o spenta</summary>
   public bool ConCopie => Elenco.Select(e => e.Tipo).Distinct().Count() < Elenco.Count;

   /// <summary>Almeno un effetto cambia l'immagine</summary>
   public bool SiVedono => Visibili && !NascostiOvunque && Elenco.Any(SiVede);

   /// <summary>Quelli che si disegnano, dal più basso: ognuno copre i precedenti</summary>
   public IEnumerable<EffettoLivello> DaDisegnare => Visibili && !NascostiOvunque ? Elenco.Reverse().Where(SiVede) : [];

   public EffettoLivello? Di(TipoEffetto tipo) => Elenco.FirstOrDefault(e => e.Tipo == tipo);

   /// <summary>Un livello può avere questo effetto più di una volta, fino a <see cref="CopieMassime"/></summary>
   public static bool AmmetteCopie(TipoEffetto tipo) => tipo is TipoEffetto.Traccia or TipoEffetto.OmbraInterna or TipoEffetto.SovrapposizioneColore or TipoEffetto.SovrapposizioneSfumatura or TipoEffetto.OmbraEsterna;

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

   /// <summary>Con un effetto in più, acceso: sopra le copie dello stesso tipo se il livello può averne, altrimenti al posto di quello che c'era. null = le copie sono già <see cref="CopieMassime"/></summary>
   public EffettiLivello? ConAggiunto(EffettoLivello effetto)
   {
      effetto = effetto with { Acceso = true };
      if (!AmmetteCopie(effetto.Tipo) || Di(effetto.Tipo) is null)
      {
         return Con(effetto);
      }

      if (Elenco.Count(e => e.Tipo == effetto.Tipo) >= CopieMassime)
      {
         return null;
      }

      List<EffettoLivello> nuovi = [.. Elenco];
      nuovi.Insert(nuovi.FindIndex(e => e.Tipo == effetto.Tipo), effetto);
      return this with { Elenco = nuovi };
   }

   public bool Equals(EffettiLivello? altri) => altri is not null && Visibili == altri.Visibili && NascostiOvunque == altri.NascostiOvunque && Elenco.SequenceEqual(altri.Elenco);

   public override int GetHashCode() => HashCode.Combine(Visibili, Elenco.Count, Elenco.FirstOrDefault());

   //Un rilievo sulla traccia ha bisogno di lei, e si vede anche se lei è trasparente
   private bool SiVede(EffettoLivello effetto) => effetto switch
   {
      SmussoRilievo { Stile: StileSmusso.Traccia } smusso => Presente(smusso) && Elenco.Any(e => e is Traccia { Acceso: true }),
      Traccia { Acceso: true, Opacita: <= 0 } traccia => !traccia.Sovrastampa,
      _ => Presente(effetto)
   };

   private static bool Presente(EffettoLivello effetto) => effetto is { Acceso: true, Opacita: > 0 } or SmussoRilievo { Acceso: true, OpacitaOmbre: > 0 };
}
