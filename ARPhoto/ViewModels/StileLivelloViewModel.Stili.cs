using ARPhoto.Modello;

namespace ARPhoto.ViewModels;

/// <summary>La pagina Stili: l'elenco di tutto il programma, che intanto lavora sulle scelte di questa finestra</summary>
public sealed partial class StileLivelloViewModel
{
   private UsoStili? _usoDiPrima;

   private VoceStile VoceStili { get; } = new("window.panel.stili", casella: false);

   public bool PaginaStili => Pagina == VoceStili;

   /// <summary>La risoluzione del documento: con più punti gli effetti di uno stile crescono in proporzione</summary>
   public double Risoluzione { get; init; } = StilePronto.RisoluzioneBase;

   /// <summary>L'elenco degli stili; null nell'anteprima dell'IDE</summary>
   public ElencoStiliViewModel? Stili { get; private set; }

   /// <summary>C'è qualcosa di cui fare uno stile nuovo</summary>
   public bool PuoCreareStile => Stili is not null && DaSalvare is not null;

   private StileDaSalvare? DaSalvare => ConStile(_livello) is Livello livello && GestioneStile.HaStile(livello) ? new(StileCopiato.Di(livello), Risoluzione) : null;

   /// <summary>L'elenco lavora per la finestra finché <see cref="LasciaStili"/> non lo restituisce</summary>
   public void PrendiStili(ElencoStiliViewModel stili)
   {
      Stili = stili;
      _usoDiPrima = stili.Uso;
      stili.Uso = new(ApplicaStile, stile => _prova?.Invoke(stile is null ? (_anteprima ? _opzioni : null) : ConStile(stile, unisci: false)), () => DaSalvare);
   }

   public void LasciaStili()
   {
      if (Stili is not null)
      {
         Stili.Uso = _usoDiPrima;
      }
   }

   /// <summary>Gli effetti che ci sono danno i valori con cui nasceranno i prossimi dello stesso tipo; di più copie conta la prima</summary>
   public void ImpostaPredefiniti() => PerOgniEffetto(ImpostaPredefinito, soloPrimi: true);

   /// <summary>Gli effetti che ci sono riprendono i valori predefiniti</summary>
   public void RipristinaPredefiniti() => PerOgniEffetto(() => RipristinaPredefinito(originali: false), soloPrimi: false);

   private void PerOgniEffetto(Action fai, bool soloPrimi)
   {
      List<VoceStile> righe = [.. Effetti.Where(v => v.Valore is not null)];
      foreach (VoceStile riga in soloPrimi ? righe.DistinctBy(v => v.Tipo) : righe)
      {
         Scegli(riga);
         fai();
      }
   }

   private void ApplicaStile(StilePronto stile, bool unisci)
   {
      OpzioniFusione scelte = ConStile(stile, unisci);
      Disponi([.. Effetti.Select(v => v.Tipo!.Value)], scelte.Effetti);
      Opzioni = scelte;
      AggiornaCaselle();
      Mostra();
      Stili?.Ricorda(stile);
   }

   private OpzioniFusione ConStile(StilePronto stile, bool unisci)
   {
      Livello livello = stile.Su(ConStile(_livello), Risoluzione, unisci);
      return _opzioni with
      {
         Metodo = livello.Metodo, Opacita = livello.Opacita, Riempimento = livello.Riempimento, Avanzata = livello.Avanzata,
         Effetti = livello.Effetti with { Elenco = [.. livello.Effetti.Elenco.Select(_opzioni.Luce.Su)] }
      };
   }

   //Il livello con le scelte fatte finora
   private Livello ConStile(Livello livello) => livello with
   {
      Metodo = _opzioni.Metodo, Opacita = _opzioni.Opacita, Riempimento = _opzioni.Riempimento, Avanzata = _opzioni.Avanzata, Effetti = _opzioni.Effetti
   };
}
