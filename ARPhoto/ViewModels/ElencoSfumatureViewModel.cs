using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using SkiaSharp;

namespace ARPhoto.ViewModels;

/// <summary>Una sfumatura dell'elenco</summary>
public sealed class VoceSfumatura(Gradiente gradiente) : VoceElenco(NomeDi(gradiente))
{
   public Gradiente Gradiente { get; } = gradiente;

   public override bool Inclusa => GradientiInclusi.Testo(Gradiente.Nome) is not null;

   public override VoceElenco Con(string nome) => new VoceSfumatura(Gradiente.Con(nome));

   /// <summary>Il nome di una sfumatura nella lingua del programma; "Personale" se è fatta a mano</summary>
   public static string NomeDi(Gradiente gradiente) =>
      gradiente.Nome.Length == 0 ? Lingua.Istanza.T("sfumature.personale", "Personale")
      : GradientiInclusi.Testo(gradiente.Nome) is (string chiave, string italiano) ? Lingua.Istanza.T(chiave, italiano)
      : gradiente.Nome;
}

/// <summary>L'elenco delle sfumature</summary>
public sealed class ElencoSfumatureViewModel : ElencoGruppiViewModel
{
   public ElencoSfumatureViewModel(Impostazioni impostazioni, Action? salva = null) : base("sfumature", impostazioni, salva) => Riempi();

   /// <summary>L'utente ha scelto una sfumatura dall'elenco</summary>
   public event Action<Gradiente>? Scelta;

   public override bool Originale => Impostazioni.Sfumature is null;

   protected override VistaContorni VistaSalvata
   {
      get => Impostazioni.VistaSfumature;
      set => Impostazioni.VistaSfumature = value;
   }

   protected override IEnumerable<CartellaElenco>? Salvati => Impostazioni.Sfumature?.Where(g => g is { Nome: not null, Gradienti: not null }).Select(Cartella);

   protected override IEnumerable<CartellaElenco> Inclusi => GradientiInclusi.Tutti.Select(Cartella);

   /// <summary>I colori di primo piano e di sfondo arrivano con gli strumenti: per ora sono sempre nero e bianco</summary>
   public static Gradiente ConAttuali(Gradiente gradiente) => gradiente.ConAttuali(SKColors.Black, SKColors.White);

   /// <summary>Evidenzia la voce con la stessa sfumatura, senza sceglierla</summary>
   public void Evidenzia(Gradiente gradiente) => Voce = Trova(gradiente);

   /// <summary>La voce uguale: prima quella con lo stesso nome, se ce n'è più di una; null se non è nell'elenco</summary>
   public VoceSfumatura? Trova(Gradiente gradiente) => Voci.OfType<VoceSfumatura>()
      .Where(v => v.Gradiente.Equals(gradiente) || ConAttuali(v.Gradiente).Equals(gradiente)).OrderByDescending(v => v.Gradiente.Nome == gradiente.Nome).ThenByDescending(v => v.Gradiente.Equals(gradiente)).FirstOrDefault();

   public VoceSfumatura Aggiungi(Gradiente gradiente, string nome, CartellaElenco? gruppo = null) => (VoceSfumatura)Aggiungi(new VoceSfumatura(gradiente), nome, gruppo);

   public void AggiungiGruppo(IReadOnlyList<Gradiente> lette, string nome) =>
      AggiungiGruppo(lette.Select(g => new VoceSfumatura(g.Nome.Trim().Length == 0 ? g.Con(Testo("nuova")) : g)), nome);

   protected override void Usa(VoceElenco voce) => Scelta?.Invoke(ConAttuali(((VoceSfumatura)voce).Gradiente));

   protected override void Registra(IReadOnlyList<CartellaElenco>? gruppi) =>
      Impostazioni.Sfumature = gruppi is null ? null : [.. gruppi.Select(g => new GruppoGradienti(g.Nome, [.. g.Voci.OfType<VoceSfumatura>().Select(v => v.Gradiente)]))];

   protected override string Titolo(string gruppo) => GradientiInclusi.Testo(gruppo) is (string chiave, string italiano) ? Lingua.Istanza.T(chiave, italiano) : gruppo;

   private CartellaElenco Cartella(GruppoGradienti gruppo) => Cartella(gruppo.Nome, gruppo.Gradienti.Where(g => g is not null).Select(g => new VoceSfumatura(g)));
}
