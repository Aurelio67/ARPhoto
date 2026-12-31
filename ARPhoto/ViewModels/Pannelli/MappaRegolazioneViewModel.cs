using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Mappa sfumatura nel pannello Proprietà: i colori che prendono i toni, dal più scuro al più chiaro, e quanti punti ci sono per ogni tono</summary>
public sealed partial class MappaRegolazioneViewModel : ObservableObject
{
   private readonly ProprietaRegolazioneViewModel _regolazione;
   private readonly ToniMisurati _misurati;
   private IReadOnlyList<string>? _metodi;

   //La sfumatura del livello, e la stessa senza trasparenze
   private (Gradiente Sua, Gradiente Piena)? _piena;

   /// <param name="regolazione">Da dove si leggono i livelli e chi li cambia</param>
   /// <param name="documento">Il documento del pannello</param>
   public MappaRegolazioneViewModel(ProprietaRegolazioneViewModel regolazione, Func<DocumentoViewModel?> documento)
   {
      _regolazione = regolazione;
      _misurati = new(documento, () => Ha, () => OnPropertyChanged(nameof(Istogramma)));
   }

   /// <summary>Le sfumature pronte e quelle dell'utente: l'elenco si rifà ogni volta che serve, perché può essere cambiato altrove</summary>
   public Func<ElencoSfumatureViewModel>? Elenco { get; set; }

   /// <summary>Apre la finestra che modifica una sfumatura, e intanto fa provare quello che cambia; null se si annulla</summary>
   public Func<Gradiente, MetodoSfumatura, ElencoSfumatureViewModel, Action<Gradiente>, Task<Gradiente?>>? ChiediGradiente { get; set; }

   #region Che cosa c'è

   private MappaSfumatura? Valori => _regolazione.Regolazioni is { Count: > 0 } r ? r[^1] as MappaSfumatura : null;

   public bool Ha => Valori is not null;

   public bool Puo => Ha && _regolazione.Puo;

   public Gradiente Gradiente => Valori?.Gradiente ?? MappaSfumatura.Iniziale.Gradiente;

   /// <summary>La sfumatura come la usa la mappa: le opacità non contano</summary>
   public Gradiente Piena
   {
      get
      {
         Gradiente sua = Gradiente;
         if (_piena is not (Gradiente prima, Gradiente piena) || !ReferenceEquals(prima, sua))
         {
            piena = sua.ConTrasparenza ? new(sua.Nome, sua.Colori, null, sua.Morbidezza, sua.Rumore is Rumore r ? r with { ConTrasparenza = false } : null) : sua;
            _piena = (sua, piena);
         }

         return piena;
      }
   }

   /// <summary>La sfumatura scelta ha delle trasparenze, che qui non si vedono</summary>
   public bool ConTrasparenza => Gradiente.ConTrasparenza;

   public string Nome => VoceSfumatura.NomeDi(Gradiente);

   public string Suggerimento => Puo ? Lingua.Istanza.T("regolazione.mappa.modifica", "A sinistra il colore delle ombre, a destra quello delle luci\nClic: cambia i colori, e il quadro cambia intanto") : _regolazione.Motivo;

   /// <summary>Quanti punti ci sono sotto il livello per ogni luminosità; null finché non si è misurato</summary>
   public IReadOnlyList<double>? Istogramma => Ha ? _misurati.Adesso()?.Grigi : null;

   #endregion

   #region Che cosa si cambia

   public IReadOnlyList<string> Metodi => _metodi ??= StileLivelloViewModel.NomiMetodi();

   public MetodoSfumatura Metodo => Valori?.Metodo ?? MetodoSfumatura.Uniforme;

   /// <summary>Con metodi diversi nessuno è scelto, così ognuno si può dare a tutte</summary>
   public int MetodoScelto
   {
      get => Comune(m => m.Metodo) is MetodoSfumatura uno ? (int)uno : -1;
      set
      {
         //L'elenco manda -1 mentre si chiude
         if (value >= 0)
         {
            Metti(value, MetodoScelto, m => m with { Metodo = (MetodoSfumatura)value });
         }
      }
   }

   /// <summary>null se le mappe selezionate sono diverse fra loro</summary>
   public bool? Inverti
   {
      get => Ha ? Comune(m => m.Inverti) : false;
      set => Metti(value, Inverti, m => m with { Inverti = value == true });
   }

   /// <summary>La barra mostra la più alta</summary>
   public bool Invertita => Valori?.Inverti == true;

   /// <summary>null se le mappe selezionate sono diverse fra loro</summary>
   public bool? Dithering
   {
      get => Ha ? Comune(m => m.Dithering) : false;
      set => Metti(value, Dithering, m => m with { Dithering = value == true });
   }

   private T? Comune<T>(Func<MappaSfumatura, T> valore) where T : struct => _regolazione.Regolazioni.OfType<MappaSfumatura>().Select(valore).Distinct().ToArray() is [T uno] ? uno : null;

   //Cambiando livello un controllo rimanda il valore che mostra: non è una scelta
   private void Metti<T>(T nuovo, T adesso, Func<MappaSfumatura, MappaSfumatura> come)
   {
      if (Puo && nuovo is not null && !Equals(nuovo, adesso))
      {
         _regolazione.Cambia(r => r is MappaSfumatura m ? come(m) : r);
      }
   }

   /// <summary>Una sfumatura dell'elenco</summary>
   public void UsaGradiente(Gradiente gradiente) => _regolazione.Cambia(r => Con(r, gradiente));

   private static RegolazioneLivello Con(RegolazioneLivello regolazione, Gradiente gradiente) => regolazione is MappaSfumatura m ? m with { Gradiente = gradiente } : regolazione;

   /// <summary>Apre la finestra che modifica la sfumatura: sul quadro si vede cambiare, e vale solo se si conferma</summary>
   [RelayCommand]
   public async Task Modifica()
   {
      if (!Puo || ChiediGradiente is null || Elenco is null)
      {
         return;
      }

      Gradiente? nuovo;
      try
      {
         nuovo = await ChiediGradiente(Gradiente, Metodo, Elenco(), g => _regolazione.Prova(r => Con(r, g)));
      }
      finally
      {
         _regolazione.Prova(null);
      }

      if (nuovo is not null)
      {
         UsaGradiente(nuovo);
      }
   }

   [RelayCommand]
   public void Prima() => Scorri(-1);

   [RelayCommand]
   public void Dopo() => Scorri(1);

   /// <summary>La sfumatura prima o dopo di quella di adesso, nell'ordine dell'elenco: per provarle una dopo l'altra. Dopo l'ultima si torna alla prima</summary>
   public void Scorri(int passo)
   {
      if (!Puo || Elenco?.Invoke() is not ElencoSfumatureViewModel elenco || elenco.Voci.OfType<VoceSfumatura>().ToArray() is not { Length: > 0 } tutte)
      {
         return;
      }

      //Una cambiata a mano, o stesa sui toni, ha ancora il nome di quella da cui viene
      Gradiente adesso = Gradiente;
      int qui = Array.IndexOf(tutte, elenco.Trova(adesso));
      qui = qui < 0 && adesso.Nome.Length > 0 ? Array.FindIndex(tutte, v => v.Gradiente.Nome == adesso.Nome) : qui;
      VoceSfumatura nuova = tutte[qui < 0 ? passo > 0 ? 0 : tutte.Length - 1 : (qui + passo + tutte.Length) % tutte.Length];
      Gradiente gradiente = ElencoSfumatureViewModel.ConAttuali(nuova.Gradiente);
      _regolazione.Cambia(r => Con(r, gradiente), this);
      _regolazione.Avvisa(nuova.Nome);
   }

   #endregion

   /// <summary>Le voci di Mappa sfumatura nel menu ☰</summary>
   internal IReadOnlyList<VoceMenu> VociMenu(Func<string, bool, VoceMenu> voce)
   {
      VoceMenu inverti = voce("layer.adjustment.gradient.reverse", Puo), dithering = voce("layer.adjustment.gradient.dither", Puo);
      inverti.Spuntata = Inverti == true;
      inverti.Parziale = Puo && Inverti is null;
      dithering.Spuntata = Dithering == true;
      dithering.Parziale = Puo && Dithering is null;
      return [VoceMenu.Separatore, voce("layer.adjustment.gradient.edit", Puo), voce("layer.adjustment.gradient.previous", Puo), voce("layer.adjustment.gradient.next", Puo), inverti, dithering];
   }

   internal void Aggiorna()
   {
      if (!Ha)
      {
         _misurati.Dimentica();
         _piena = null;
      }

      OnPropertyChanged(string.Empty);
   }

   internal void AggiornaTesti()
   {
      _metodi = null;
      OnPropertyChanged(string.Empty);
   }
}
