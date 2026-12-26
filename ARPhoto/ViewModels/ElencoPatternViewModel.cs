using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;

namespace ARPhoto.ViewModels;

/// <summary>Un pattern dell'elenco</summary>
public sealed class VocePattern(Pattern pattern) : VoceElenco(NomeDi(pattern))
{
   public Pattern Pattern { get; } = pattern;

   public override string Suggerimento => Lingua.Istanza.F("patterns.misure", Nome, Pattern.Larghezza, Pattern.Altezza);

   public override bool Inclusa => PatternInclusi.Testo(Pattern.Nome) is not null;

   public override VoceElenco Con(string nome) => new VocePattern(Pattern.Con(nome));

   /// <summary>Il nome di un pattern nella lingua del programma; "Personale" se non ne ha uno</summary>
   public static string NomeDi(Pattern pattern) =>
      pattern.Nome.Length == 0 ? Lingua.Istanza.T("patterns.personale", "Personale")
      : PatternInclusi.Testo(pattern.Nome) is (string chiave, string italiano) ? Lingua.Istanza.T(chiave, italiano)
      : pattern.Nome;
}

/// <summary>L'elenco dei pattern. Nelle impostazioni ci sono i nomi e i gruppi: i disegni dell'utente stanno in <see cref="ArchivioPattern"/></summary>
public sealed class ElencoPatternViewModel : ElencoGruppiViewModel
{
   public ElencoPatternViewModel(Impostazioni impostazioni, Action? salva = null) : base("patterns", impostazioni, salva) => Riempi();

   /// <summary>L'utente ha scelto un pattern dall'elenco</summary>
   public event Action<Pattern>? Scelta;

   public override bool Originale => Impostazioni.Pattern is null;

   protected override VistaContorni VistaSalvata
   {
      get => Impostazioni.VistaPattern;
      set => Impostazioni.VistaPattern = value;
   }

   protected override IEnumerable<CartellaElenco>? Salvati => Impostazioni.Pattern?.Where(g => g is { Nome: not null, Pattern: not null }).Select(Cartella);

   protected override IEnumerable<CartellaElenco> Inclusi => PatternInclusi.Tutti.Select(Cartella);

   /// <summary>Evidenzia la voce con lo stesso pattern, senza sceglierla</summary>
   public void Evidenzia(Pattern pattern) => Voce = Trova(pattern);

   /// <summary>La voce uguale: prima quella con lo stesso nome, se ce n'è più di una; null se non è nell'elenco</summary>
   public VocePattern? Trova(Pattern pattern) => Voci.OfType<VocePattern>().Where(v => v.Pattern.Equals(pattern)).OrderByDescending(v => v.Pattern.Nome == pattern.Nome).FirstOrDefault();

   public VocePattern Aggiungi(Pattern pattern, string nome, CartellaElenco? gruppo = null) => (VocePattern)Aggiungi(new VocePattern(pattern), nome, gruppo);

   /// <summary>I pattern di un file, nei suoi gruppi; quelli fuori da ogni gruppo in uno con il nome del file</summary>
   public void AggiungiGruppi(IReadOnlyList<GruppoPattern> letti, string nome)
   {
      foreach (GruppoPattern gruppo in letti)
      {
         AggiungiGruppo(gruppo.Pattern.Select(p => new VocePattern(p.Nome.Trim().Length == 0 ? p.Con(Testo("nuova")) : p)), gruppo.Nome.Length == 0 ? nome : gruppo.Nome);
      }
   }

   protected override void Usa(VoceElenco voce) => Scelta?.Invoke(((VocePattern)voce).Pattern);

   //I disegni che nessuno usa più, neppure i valori predefiniti, si cancellano
   protected override void Registra(IReadOnlyList<CartellaElenco>? gruppi)
   {
      List<Pattern> prima = Usati();
      Impostazioni.Pattern = gruppi is null ? null : [.. gruppi.Select(g => new GruppoPattern(g.Nome, [.. g.Voci.OfType<VocePattern>().Select(v => v.Pattern)]))];
      HashSet<string> restano = [.. Usati().Select(p => p.Id)];
      foreach (Pattern tolto in prima.Where(p => !restano.Contains(p.Id)))
      {
         ArchivioPattern.Togli(tolto);
      }

      List<Pattern> Usati() => [.. (Impostazioni.Pattern ?? []).SelectMany(g => g.Pattern ?? []).Append(Impostazioni.SovrapposizionePattern?.Stesura?.Pattern!).Append(Impostazioni.Traccia?.Disegno?.Pattern!).Append(Impostazioni.Smusso?.Trama?.Stesura?.Pattern!)
         .Where(p => p is not null && PatternInclusi.Trova(p.Nome) is null)];
   }

   protected override string Titolo(string gruppo) => PatternInclusi.Testo(gruppo) is (string chiave, string italiano) ? Lingua.Istanza.T(chiave, italiano) : gruppo;

   private CartellaElenco Cartella(GruppoPattern gruppo) => Cartella(gruppo.Nome, gruppo.Pattern.Where(p => p is not null).Select(p => new VocePattern(p)));
}
