using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>
/// Le opzioni di fusione di un livello oltre a metodo, opacità e riempimento: canali, foratura, come si uniscono ritagliati ed effetti, e le soglie di Fondi se.
/// Non cambia mai: una scelta ne crea una nuova con <c>with</c>, e due con gli stessi valori sono uguali
/// </summary>
public sealed record FusioneAvanzata
{
   /// <summary>Quelle di un livello nuovo: non cambiano niente</summary>
   public static FusioneAvanzata Predefinita { get; } = new();

   public CanaliFusione Canali { get; init; } = CanaliFusione.Tutti;

   public Foratura Foratura { get; init; }

   /// <summary>Gli effetti che stanno dentro il livello cambiano prima i suoi pixel, e poi si mescola tutto con il metodo e il riempimento del livello. Altrimenti si vedono sopra di lui, interi</summary>
   public bool EffettiInsieme { get; init; }

   /// <summary>I ritagliati si uniscono al loro fondo e poi entrano nell'immagine con il suo metodo; altrimenti ognuno si mescola con quello che c'è sotto al gruppo di ritaglio</summary>
   public bool RitagliatiInsieme { get; init; } = true;

   /// <summary>La trasparenza del livello dà la forma ai ritagliati, alla foratura e agli effetti; altrimenti valgono su tutto il quadro</summary>
   public bool TrasparenzaForma { get; init; } = true;

   /// <summary>La maschera di livello nasconde anche gli effetti, invece di dare loro la forma</summary>
   public bool MascheraNascondeEffetti { get; init; }

   /// <summary>Come <see cref="MascheraNascondeEffetti"/>, per la maschera vettoriale</summary>
   public bool VettorialeNascondeEffetti { get; init; }

   /// <summary>Le soglie sui colori del livello, una per <see cref="CanaleFondiSe"/></summary>
   public SoglieFusione GrigioLivello { get; init; } = SoglieFusione.Piene;
   public SoglieFusione RossoLivello { get; init; } = SoglieFusione.Piene;
   public SoglieFusione VerdeLivello { get; init; } = SoglieFusione.Piene;
   public SoglieFusione BluLivello { get; init; } = SoglieFusione.Piene;

   /// <summary>Le soglie sui colori di quello che c'è sotto</summary>
   public SoglieFusione GrigioSotto { get; init; } = SoglieFusione.Piene;
   public SoglieFusione RossoSotto { get; init; } = SoglieFusione.Piene;
   public SoglieFusione VerdeSotto { get; init; } = SoglieFusione.Piene;
   public SoglieFusione BluSotto { get; init; } = SoglieFusione.Piene;

   /// <summary>C'è qualcosa di diverso da un livello nuovo: la riga del pannello lo segnala e il filtro lo trova</summary>
   public bool Cambiata => this != Predefinita;

   /// <summary>Una soglia nasconde qualche colore, del livello o di quello che c'è sotto</summary>
   public bool ConSoglie => Enum.GetValues<CanaleFondiSe>().Any(c => Soglie(c, sotto: false) != SoglieFusione.Piene || Soglie(c, sotto: true) != SoglieFusione.Piene);

   /// <summary>Una soglia nasconde qualche colore del livello</summary>
   public bool ConSoglieLivello => Enum.GetValues<CanaleFondiSe>().Any(c => Soglie(c, sotto: false) != SoglieFusione.Piene);

   /// <summary>Una soglia guarda i colori che ci sono sotto</summary>
   public bool ConSoglieSotto => Enum.GetValues<CanaleFondiSe>().Any(c => Soglie(c, sotto: true) != SoglieFusione.Piene);

   /// <summary>Le stesse opzioni, ma senza le soglie sui colori di quello che c'è sotto. Non è una proprietà: il testo del record la scriverebbe senza finire mai</summary>
   public FusioneAvanzata SenzaSoglieSotto() => this with { GrigioSotto = SoglieFusione.Piene, RossoSotto = SoglieFusione.Piene, VerdeSotto = SoglieFusione.Piene, BluSotto = SoglieFusione.Piene };

   public SoglieFusione Soglie(CanaleFondiSe canale, bool sotto) => (canale, sotto) switch
   {
      (CanaleFondiSe.Rosso, false) => RossoLivello,
      (CanaleFondiSe.Verde, false) => VerdeLivello,
      (CanaleFondiSe.Blu, false) => BluLivello,
      (CanaleFondiSe.Rosso, true) => RossoSotto,
      (CanaleFondiSe.Verde, true) => VerdeSotto,
      (CanaleFondiSe.Blu, true) => BluSotto,
      (_, false) => GrigioLivello,
      _ => GrigioSotto
   };

   public FusioneAvanzata ConSoglia(CanaleFondiSe canale, bool sotto, SoglieFusione soglie) => (canale, sotto) switch
   {
      (CanaleFondiSe.Rosso, false) => this with { RossoLivello = soglie },
      (CanaleFondiSe.Verde, false) => this with { VerdeLivello = soglie },
      (CanaleFondiSe.Blu, false) => this with { BluLivello = soglie },
      (CanaleFondiSe.Rosso, true) => this with { RossoSotto = soglie },
      (CanaleFondiSe.Verde, true) => this with { VerdeSotto = soglie },
      (CanaleFondiSe.Blu, true) => this with { BluSotto = soglie },
      (_, false) => this with { GrigioLivello = soglie },
      _ => this with { GrigioSotto = soglie }
   };
}
