using ARPhoto.Enums;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// Il metodo di fusione dei livelli selezionati: un elenco che, passando sulle voci, le prova sul quadro; il documento cambia solo scegliendone una
/// </summary>
public sealed partial class LivelliViewModel
{
   private IReadOnlyList<VoceFiltro>? _vociMetodo;
   private bool _provaMetodo;
   private bool _rifaVoci;

   /// <summary>Dà il metodo di fusione ai livelli selezionati di un documento, in una sola operazione</summary>
   public Action<DocumentoViewModel, MetodoFusione>? ImpostaMetodo { get; set; }

   /// <summary>Il comando Metodo di fusione: l'elenco si apre</summary>
   public event Action? MetodoDaScegliere;

   //Con un gruppo fra i livelli selezionati l'elenco comincia con Attraversa
   private bool _conAttraversa;

   /// <summary>I metodi, a gruppi: ognuno dice che cosa fa e con che tasti si sceglie</summary>
   public IReadOnlyList<VoceFiltro> VociMetodo => _vociMetodo ??= [.. (_conAttraversa ? AspettoLivelli.MetodiGruppo : AspettoLivelli.Metodi).Select(m => new VoceFiltro(m, NomiLivelli.Metodo(m))
   {
      InizioGruppo = NomiLivelli.Separato(m, _conAttraversa),
      Spiegazione = NomiLivelli.SpiegaMetodo(m)
   })];

   /// <summary>Il metodo comune ai livelli selezionati (null = diversi: si vede un trattino). Sceglierne uno lo dà a tutti</summary>
   public VoceFiltro? MetodoScelto
   {
      get => !_rifaVoci && (Stato is StatoDocumento s ? AspettoLivelli.MetodoComune(s) : MetodoFusione.Normale) is MetodoFusione metodo
         ? VociMetodo.FirstOrDefault(v => (MetodoFusione)v.Valore == metodo) : null;
      set
      {
         if (value is not { Valore: MetodoFusione metodo } || Documento is not DocumentoViewModel documento || !PuoMetodo || value == MetodoScelto)
         {
            return;
         }

         ImpostaMetodo?.Invoke(documento, metodo);
         FermaProvaMetodo();
         OnPropertyChanged();
      }
   }

   public bool PuoMetodo => Stato is StatoDocumento s && AspettoLivelli.Possibile(s) && !SoloMaschera;

   /// <summary>Che cosa fa il metodo in uso e come si cambia o, se l'elenco è spento, perché</summary>
   public string SuggerimentoMetodo => Stato is StatoDocumento s && !PuoMetodo
      ? SoloMaschera ? MotivoSoloMaschera : MainWindowViewModel.MotivoNoAspetto(s, "metodo")
      : (MetodoScelto is VoceFiltro voce ? $"{voce.Testo}: {voce.Spiegazione}" : Localizzazione.Lingua.Istanza.T("livelli.metodo.diversi"))
         + Environment.NewLine + Localizzazione.Lingua.Istanza.T("livelli.metodo.suggerimento");

   public string TestoDiversi => Diversi;

   //Le voci si rifanno nella lingua nuova. L'elenco deve prima restare senza scelta: cambiando insieme voci e scelta resterebbe vuoto
   private void RifaiVociMetodo()
   {
      _rifaVoci = true;
      OnPropertyChanged(nameof(MetodoScelto));
      _vociMetodo = null;
      OnPropertyChanged(nameof(VociMetodo));
      _rifaVoci = false;
      AggiornaMetodo();
   }

   private void AggiornaMetodo()
   {
      bool conAttraversa = Stato is StatoDocumento stato && AspettoLivelli.ConGruppi(stato);
      if (conAttraversa != _conAttraversa)
      {
         _conAttraversa = conAttraversa;
         RifaiVociMetodo();
         return;
      }

      OnPropertyChanged(nameof(MetodoScelto));
      OnPropertyChanged(nameof(PuoMetodo));
      OnPropertyChanged(nameof(SuggerimentoMetodo));
   }

   public void ScegliMetodo() => MetodoDaScegliere?.Invoke();

   /// <summary>Il puntatore o le frecce sono su una voce dell'elenco: il quadro mostra i livelli selezionati con quel metodo</summary>
   public void ProvaMetodo(VoceFiltro voce)
   {
      if (Stato is StatoDocumento stato && PuoMetodo && voce.Valore is MetodoFusione metodo)
      {
         _provaMetodo = true;
         StatoDocumento prova = AspettoLivelli.ImpostaMetodo(stato, metodo);
         Anteprima(prova == stato ? null : prova);
      }
   }

   /// <summary>L'elenco si è chiuso: il quadro torna a mostrare il documento</summary>
   public void FermaProvaMetodo()
   {
      if (_provaMetodo)
      {
         _provaMetodo = false;
         FermaAnteprima();
      }
   }
}
