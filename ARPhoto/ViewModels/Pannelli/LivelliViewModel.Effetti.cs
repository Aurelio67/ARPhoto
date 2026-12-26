using Material.Icons;
using ARPhoto.Catalogo;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Una riga sotto un livello: un suo effetto o, con <paramref name="posto"/> negativo, l'intestazione che li accende e li spegne tutti</summary>
public sealed class RigaEffetto(RigaLivello livello, EffettiLivello effetti, int posto)
{
   public const double Altezza = 22;

   public RigaLivello Livello { get; } = livello;

   /// <summary>Il posto nell'elenco degli effetti del livello; -1 = tutti</summary>
   public int Posto { get; } = posto;

   public TipoEffetto? Tipo { get; } = posto < 0 ? null : effetti.Elenco[posto].Tipo;

   public string Nome { get; } = posto < 0 ? Lingua.Istanza.T("effetti.titolo", "Effetti") : VoceStile.Nome(effetti.Elenco[posto].Tipo);

   /// <summary>Il suo occhio: indipendente da quello di tutti</summary>
   public bool Acceso { get; } = posto < 0 ? effetti.Visibili : effetti.Elenco[posto].Acceso;

   /// <summary>Non si vede: è spento lui, o lo sono tutti</summary>
   public bool Spento { get; } = !effetti.Visibili || (posto >= 0 && !effetti.Elenco[posto].Acceso);

   /// <summary>Gli effetti rientrano rispetto all'intestazione</summary>
   public Avalonia.Thickness Rientro { get; } = new((livello.Livello.Profondita * RigaLivello.Passo) + (posto < 0 ? 12 : 28), 0, 0, 0);

   public string SuggerimentoOcchio => Posto < 0
      ? Acceso ? Lingua.Istanza.T("effetti.occhio.tuttiNascondi", "Nascondi tutti gli effetti del livello") : Lingua.Istanza.T("effetti.occhio.tuttiMostra", "Mostra gli effetti del livello")
      : Acceso ? Lingua.Istanza.T("effetti.occhio.nascondi", "Nascondi l'effetto") : Lingua.Istanza.T("effetti.occhio.mostra", "Mostra l'effetto");

   public string Suggerimento => Posto < 0
      ? Lingua.Istanza.T("effetti.riga.tutti", "Doppio clic: opzioni di fusione · trascina sul cestino: elimina tutti gli effetti")
      : Lingua.Istanza.T("effetti.riga", "Doppio clic: cambia l'effetto · trascina sul cestino: elimina l'effetto");
}

public sealed partial class RigaLivello
{
   private EffettiLivello _effettiMostrati = EffettiLivello.Nessuno;
   private bool _effettiAperti;

   /// <summary>Gli effetti che si stanno provando nella finestra Stile livello; null = quelli del livello</summary>
   public EffettiLivello? EffettiInProva
   {
      get;
      set
      {
         field = value;
         AggiornaEffetti();
      }
   }

   public bool HaEffetti => !_effettiMostrati.Vuoto;

   public bool EffettiAperti => HaEffetti && _effettiAperti;

   public MaterialIconKind IconaFrecciaEffetti => EffettiAperti ? MaterialIconKind.ChevronUp : MaterialIconKind.ChevronDown;

   /// <summary>Il segno fx è attenuato quando nessun effetto si vede</summary>
   public bool EffettiSpenti => !_effettiMostrati.SiVedono;

   public string SuggerimentoFrecciaEffetti => (EffettiAperti ? Lingua.Istanza.T("effetti.freccia.chiudi", "Chiudi gli effetti") : Lingua.Istanza.T("effetti.freccia.apri", "Mostra gli effetti nel pannello"))
      + Environment.NewLine + Lingua.Istanza.T("effetti.freccia", "Alt+clic: di tutti i livelli");

   public string SuggerimentoEffetti => Lingua.Istanza.F("effetti.segno", string.Join(", ", _effettiMostrati.Elenco.GroupBy(e => e.Tipo).Select(g => VoceStile.Nome(g.Key) + (g.Count() > 1 ? $" ×{g.Count()}" : string.Empty))));

   public IReadOnlyList<RigaEffetto> RigheEffetti { get; private set; } = [];

   private void AggiornaEffetti(bool testi = false)
   {
      EffettiLivello effetti = EffettiInProva ?? Livello.Effetti;
      if (!testi && effetti == _effettiMostrati && Livello.EffettiAperti == _effettiAperti)
      {
         return;
      }

      _effettiMostrati = effetti;
      _effettiAperti = Livello.EffettiAperti;
      RigheEffetti = EffettiAperti ? [.. Enumerable.Range(-1, effetti.Elenco.Count + 1).Select(i => new RigaEffetto(this, effetti, i))] : [];
      foreach (string nome in (string[])
         [
            nameof(HaEffetti), nameof(EffettiAperti), nameof(EffettiSpenti), nameof(IconaFrecciaEffetti), nameof(SuggerimentoFrecciaEffetti), nameof(SuggerimentoEffetti), nameof(RigheEffetti), nameof(Altezza)
         ])
      {
         OnPropertyChanged(nome);
      }
   }
}

/// <summary>Gli effetti dei livelli nel pannello: ogni livello che ne ha mostra sotto di sé le loro righe, che si aprono e si chiudono</summary>
public sealed partial class LivelliViewModel
{
   /// <summary>L'occhio di un effetto (posto del livello, posto dell'effetto; -1 = tutti)</summary>
   public Action<int, int>? CommutaEffetto { get; set; }

   /// <summary>Doppio clic su un effetto (posto del livello, posto dell'effetto): la sua pagina, anche se è una copia</summary>
   public Action<int, int>? ApriEffetto { get; set; }

   /// <summary>Un effetto (o tutti, con -1) trascinato sul cestino</summary>
   public Action<int, int>? EliminaEffetto { get; set; }

   /// <summary>Le righe degli effetti dei livelli indicati si aprono o si chiudono</summary>
   public Action<IReadOnlyList<int>>? EspandiEffetti { get; set; }

   /// <summary>La freccia della riga; con <paramref name="tutti"/> anche gli altri livelli diventano come lei</summary>
   public void ApriChiudiEffetti(RigaLivello riga, bool tutti)
   {
      if (!tutti || Stato is not StatoDocumento stato)
      {
         EspandiEffetti?.Invoke([riga.Indice]);
         return;
      }

      bool apri = !riga.EffettiAperti;
      Documento?.Documento.ApriEffetti([.. Enumerable.Range(0, stato.Livelli.Count).Where(i => !stato.Livelli[i].Effetti.Vuoto)], apri);
   }

   /// <summary>Con la finestra Stile livello aperta la riga mostra già gli effetti che si provano; null = finita</summary>
   public void ProvaEffetti(int indice, EffettiLivello? effetti)
   {
      if (Righe.FirstOrDefault(r => r.Indice == indice) is RigaLivello riga)
      {
         riga.EffettiInProva = effetti;
      }
   }

   /// <summary>Il menu del pulsante dello stile: le opzioni di fusione e gli effetti, con la spunta su quelli che il livello ha</summary>
   public IReadOnlyList<VoceMenu> VociStile()
   {
      bool possibile = Stato is StatoDocumento s && StileLivello.Possibile(s);
      return
      [
         Voce("layer.layerStyle.opzioniDiFusione", possibile),
         VoceMenu.Separatore,
         .. Enum.GetValues<TipoEffetto>().Select(t =>
         {
            string id = VoceStile.IdFunzione(t);
            VoceMenu voce = Voce(id, possibile || CatalogoFunzioni.Trova(id)?.Stato != StatoFunzione.Completata);
            voce.Spuntata = HaEffettoAcceso(Stato, t);
            return voce;
         })
      ];
   }

   /// <summary>Tasto destro sul segno fx o su una riga degli effetti</summary>
   public IReadOnlyList<VoceMenu> VociEffetti() =>
   [
      Voce("layer.setEffectsVisible", Stato is StatoDocumento s && PossibileEffetti(s), TitoloMostraEffetti(Stato)),
      .. VociStile(),
      VoceMenu.Separatore,
      Voce("layer.layerStyle.copiaStileLivello"),
      Voce("layer.layerStyle.incollaStileLivello"),
      Voce("layer.layerStyle.cancellaStileLivello"),
      Voce("layer.layerStyle.clearDisabled"),
      VoceMenu.Separatore,
      Voce("layer.layerStyle.globalLight"),
      Voce("layer.layerStyle.creaLivello"),
      Voce("layer.layerStyle.nascondiTuttiGliEffetti"),
      Voce("layer.layerStyle.scalaEffetti")
   ];

   /// <summary>Fra i livelli selezionati ce n'è uno con degli effetti, che si può cambiare</summary>
   public static bool PossibileEffetti(StatoDocumento stato) =>
      stato.Selezionati.Any(i => !stato.Livelli[i].Effetti.Vuoto && !BlocchiLivelli.Vale(stato, i, BlocchiLivello.Tutto));

   /// <summary>"Disattiva effetti di livello" o, se quelli dei livelli selezionati sono tutti nascosti, "Attiva effetti di livello"</summary>
   public static string TitoloMostraEffetti(StatoDocumento? stato) => stato?.HaSelezionato(l => !l.Effetti.Vuoto) == true && !stato.HaSelezionato(l => !l.Effetti.Vuoto && l.Effetti.Visibili)
      ? Lingua.Istanza.T("effetti.attiva", "Attiva effetti di livello")
      : Lingua.Istanza.T("effetti.disattiva", "Disattiva effetti di livello");

   /// <summary>Il solo livello selezionato ha l'effetto, acceso</summary>
   public static bool HaEffettoAcceso(StatoDocumento? stato, TipoEffetto tipo) =>
      stato is { Selezionati.Count: 1, LivelloAttivo: Livello livello } && livello.Effetti.Elenco.Any(e => e.Tipo == tipo && e.Acceso);
}
