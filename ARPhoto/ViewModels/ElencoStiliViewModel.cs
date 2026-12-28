using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;

namespace ARPhoto.ViewModels;

/// <summary>Uno stile dell'elenco</summary>
public sealed class VoceStilePronto(StilePronto stile) : VoceElenco(StiliInclusi.Scritto(stile.Nome))
{
   public StilePronto Stile { get; } = stile;

   public override string Suggerimento => Stile.Vuoto ? Lingua.Istanza.F("stili.vuoto", Nome)
      : Stile.Effetti is null ? Lingua.Istanza.F("stili.soloOpzioni", Nome)
      : Stile.Opzioni is null ? Nome
      : Lingua.Istanza.F("stili.conOpzioni", Nome);

   public override bool Inclusa => StiliInclusi.Testo(Stile.Nome) is not null;

   public override VoceElenco Con(string nome) => new VoceStilePronto(Stile with { Nome = nome });
}

/// <summary>Lo stile di un livello, che può diventare uno di quelli dell'elenco</summary>
/// <param name="Risoluzione">Quella del suo documento</param>
public sealed record StileDaSalvare(StileCopiato Stile, double Risoluzione);

/// <summary>Che cosa fa chi sta mostrando l'elenco degli stili: il pannello lavora sul documento, la finestra Stile livello sulle sue scelte</summary>
/// <param name="Applica">Dà lo stile; con true gli effetti si aggiungono. Null = l'elenco si può solo mettere in ordine</param>
/// <param name="Prova">Lo fa vedere sul quadro senza darlo; con null smette</param>
/// <param name="DaSalvare">Lo stile da cui ne nasce uno nuovo; null se adesso non c'è</param>
public sealed record UsoStili(Action<StilePronto, bool>? Applica, Action<StilePronto?>? Prova, Func<StileDaSalvare?> DaSalvare);

/// <summary>
/// L'elenco degli stili, uno solo per il pannello, la finestra Stile livello e quella dove si mette in ordine: a turno ne decidono l'<see cref="Uso"/>
/// </summary>
public sealed class ElencoStiliViewModel : ElencoGruppiViewModel
{
   private const int RecentiMassimi = 8;

   public ElencoStiliViewModel(Impostazioni impostazioni, Action? salva = null) : base("stili", impostazioni, salva) => Riempi();

   public UsoStili? Uso { get; set; }

   public override bool Trascinabile => true;

   public override bool PuoCreare => Uso?.DaSalvare() is not null;

   public override bool Originale => Impostazioni.Stili is null;

   //Cercando si vedono solo i risultati
   public override bool ConRecenti => Impostazioni.RecentiStili && Recenti.Count > 0 && Ricerca.Length == 0;

   public override bool ConRicerca => Impostazioni.RicercaStili;

   public bool MostraRecenti
   {
      get => Impostazioni.RecentiStili;
      set => Cambia(() => Impostazioni.RecentiStili = value);
   }

   public bool MostraRicerca
   {
      get => Impostazioni.RicercaStili;
      set => Cambia(() =>
      {
         Impostazioni.RicercaStili = value;
         //Senza il campo non si capirebbe perché mancano degli stili
         Ricerca = string.Empty;
      });
   }

   /// <summary>Passando sopra uno stile si vede sul quadro</summary>
   public bool Anteprima
   {
      get => Impostazioni.AnteprimaStili;
      set => Cambia(() => Impostazioni.AnteprimaStili = value);
   }

   /// <summary>Le ultime scelte della finestra Nuovo stile</summary>
   public (bool Effetti, bool Opzioni) Parti
   {
      get => (Impostazioni.NuovoStileConEffetti, Impostazioni.NuovoStileConOpzioni);
      set => Cambia(() => (Impostazioni.NuovoStileConEffetti, Impostazioni.NuovoStileConOpzioni) = value);
   }

   /// <summary>Il nome proposto per uno stile nuovo</summary>
   public string NomeNuovo
   {
      get
      {
         HashSet<string> usati = new(Voci.Select(v => v.Nome), StringComparer.CurrentCultureIgnoreCase);
         return Enumerable.Range(1, usati.Count + 1).Select(n => Testo("nuova") + " " + n).First(n => !usati.Contains(n));
      }
   }

   protected override VistaContorni VistaSalvata
   {
      get => Impostazioni.VistaStili;
      set => Impostazioni.VistaStili = value;
   }

   protected override IEnumerable<CartellaElenco>? Salvati => Impostazioni.Stili?.Where(g => g is { Nome: not null, Stili: not null }).Select(Cartella);

   protected override IEnumerable<CartellaElenco> Inclusi => StiliInclusi.Tutti.Select(Cartella);

   public override VoceElenco? Vera(VoceElenco voce) => Voci.Contains(voce) ? voce : Voci.OfType<VoceStilePronto>().FirstOrDefault(v => v.Stile == ((VoceStilePronto)voce).Stile);

   public VoceStilePronto Aggiungi(StilePronto stile, CartellaElenco? gruppo = null)
   {
      VoceStilePronto nuova = (VoceStilePronto)Aggiungi(new VoceStilePronto(stile), stile.Nome, gruppo);
      Voce = nuova;
      return nuova;
   }

   /// <summary>Gli stili di un file, nei suoi gruppi; quelli fuori da ogni gruppo in uno con il nome del file</summary>
   public void AggiungiGruppi(IReadOnlyList<GruppoStili> letti, string nome)
   {
      foreach (GruppoStili gruppo in letti)
      {
         AggiungiGruppo(gruppo.Stili.Select(s => new VoceStilePronto(s.Nome.Trim().Length == 0 ? s with { Nome = Testo("nuova") } : s)), gruppo.Nome.Length == 0 ? nome : gruppo.Nome);
      }
   }

   /// <summary>Lo stile si vede sul quadro, se l'utente lo vuole; con null il quadro torna com'era</summary>
   public void Prova(VoceElenco? voce) => Uso?.Prova?.Invoke(Anteprima ? (voce as VoceStilePronto)?.Stile : null);

   /// <summary>Uno stile appena dato a un livello è il primo dei recenti</summary>
   public void Ricorda(StilePronto stile)
   {
      ArchivioPattern.Aggiorna(Impostazioni, () => Impostazioni.StiliRecenti = [.. (Impostazioni.StiliRecenti ?? []).Where(s => s is not null && s != stile).Prepend(stile).Take(RecentiMassimi)]);
      Salva();
      RiempiRecenti();
   }

   protected override void Usa(VoceElenco voce) => Applica(((VoceStilePronto)voce).Stile, unisci: false);

   //Uno stile rinominato lo è anche fra i recenti, uno eliminato sparisce. I disegni che nessuno usa più si cancellano
   protected override void Registra(IReadOnlyList<CartellaElenco>? gruppi)
   {
      ArchivioPattern.Aggiorna(Impostazioni, () =>
      {
         Impostazioni.Stili = gruppi is null ? null : [.. gruppi.Select(g => new GruppoStili(g.Nome, [.. g.Voci.OfType<VoceStilePronto>().Select(v => v.Stile)]))];
         List<StilePronto> tutti = [.. (Impostazioni.Stili ?? StiliInclusi.Tutti).SelectMany(g => g.Stili)];
         List<StilePronto> recenti =
         [
            .. (Impostazioni.StiliRecenti ?? []).Where(s => s is not null).Select(s => tutti.Find(t => t == s) ?? tutti.Find(t => t with { Nome = s.Nome } == s)).OfType<StilePronto>().Distinct()
         ];
         Impostazioni.StiliRecenti = recenti.Count == 0 ? null : recenti;
      });
      RiempiRecenti();
   }

   protected override void Riempi()
   {
      base.Riempi();
      RiempiRecenti();
   }

   protected override string Titolo(string gruppo) => StiliInclusi.Scritto(gruppo);

   private void Applica(StilePronto stile, bool unisci) => Uso?.Applica?.Invoke(stile, unisci);

   private void RiempiRecenti()
   {
      Recenti.Clear();
      foreach (StilePronto stile in (Impostazioni.StiliRecenti ?? []).Where(s => s is not null))
      {
         Recenti.Add(new VoceStilePronto(stile));
      }

      OnPropertyChanged(nameof(ConRecenti));
   }

   private void Cambia(Action cambia)
   {
      cambia();
      Salva();
      OnPropertyChanged(string.Empty);
   }

   private CartellaElenco Cartella(GruppoStili gruppo) => Cartella(gruppo.Nome, gruppo.Stili.Where(s => s is not null).Select(s => new VoceStilePronto(s)));
}
