using ARPhoto.Localizzazione;
using ARPhoto.Modello;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// Un valore in percentuale dei livelli selezionati nel pannello Livelli, l'opacità o il riempimento: si scrive nel campo, si cambia con le frecce o la rotella,
/// trascinando l'etichetta o con il cursore. Finché non si conferma si vede solo sul quadro
/// </summary>
/// <param name="pannello">Il pannello che dà il documento e mostra la prova</param>
/// <param name="regola">Quale valore è, e come si legge e si dà ai livelli</param>
/// <param name="chiave">Il gruppo dei suoi testi: livelli.(chiave)…</param>
public sealed partial class CampoPercento(LivelliViewModel pannello, PercentualeLivelli regola, string chiave) : ObservableObject
{
   //Il valore che si sta provando (cursore, frecce, rotella, etichetta): si vede sul quadro ma non è ancora del documento
   private int? _prova;

   /// <summary>Dà il valore ai livelli selezionati di un documento, in una sola operazione</summary>
   public Action<Documenti.DocumentoViewModel, int>? Imposta { get; set; }

   /// <summary>Il comando del menu o della tastiera: il fuoco va nel campo</summary>
   public event Action? DaScrivere;

   public LivelliViewModel Pannello => pannello;

   private StatoDocumento? Stato => pannello.Documento?.Documento.Stato;

   public string Etichetta => Testo("etichetta");

   public bool Possibile => Stato is StatoDocumento s && AspettoLivelli.Possibile(s) && !pannello.SoloMaschera;

   /// <summary>Come si usa il campo o, se è spento, perché</summary>
   public string Suggerimento => Stato is StatoDocumento s && !Possibile ? pannello.SoloMaschera ? LivelliViewModel.MotivoSoloMaschera : MainWindowViewModel.MotivoNoAspetto(s, chiave) : Testo("suggerimento");

   /// <summary>Il testo del campo: lo scrive l'utente, e il pannello quando il valore cambia altrove</summary>
   [ObservableProperty]
   public partial string Campo { get; set; } = string.Empty;

   /// <summary>Il valore da cui si parte: quello in prova o quello del più alto dei livelli selezionati</summary>
   public int Valore => _prova ?? (Stato is StatoDocumento s ? regola.Valore(s) : null) ?? 100;

   /// <summary>Il cursore della tendina: muovendolo si prova</summary>
   public double Cursore
   {
      get => Valore;
      set
      {
         if ((int)Math.Round(value) != Valore)
         {
            Prova(value);
         }
      }
   }

   //Con lo Sfondo o senza livelli selezionati il campo, spento, mostra 100%; con livelli bloccati, il loro
   private string TestoCampo => _prova is int prova ? $"{prova}%"
      : Stato is not StatoDocumento s || regola.Valore(s) is null ? "100%"
      : regola.Comune(s) is int comune ? $"{comune}%" : LivelliViewModel.Diversi;

   /// <summary>C'è un valore scritto o in prova che non è ancora del documento</summary>
   public bool InSospeso => _prova is not null || Campo != TestoCampo;

   /// <summary>Il documento è cambiato: la prova non vale più</summary>
   public void Lascia() => _prova = null;

   public void Aggiorna()
   {
      Campo = TestoCampo;
      OnPropertyChanged(nameof(Cursore));
      OnPropertyChanged(nameof(Possibile));
      OnPropertyChanged(nameof(Suggerimento));
   }

   public void AggiornaTesti() => OnPropertyChanged(nameof(Etichetta));

   public void Scrivi() => DaScrivere?.Invoke();

   /// <summary>Fa vedere sul quadro i livelli selezionati con questo valore; il documento cambia con <see cref="Conferma"/></summary>
   public void Prova(double percento)
   {
      if (Stato is StatoDocumento stato && Possibile)
      {
         int valore = (int)Math.Round(Math.Clamp(percento, 0, 100), MidpointRounding.AwayFromZero);
         _prova = valore;
         pannello.Anteprima(regola.Imposta(stato, valore));
         Aggiorna();
      }
   }

   /// <summary>Freccia o rotella: parte da quello che è scritto nel campo, se è un numero</summary>
   public void Passo(int passo) => Prova((PercentualeLivelli.Leggi(Campo) ?? Valore) + passo);

   /// <summary>Invio, clic altrove, cursore chiuso: vale quello che è scritto o in prova. Fuori da 0–100 si usa il limite, un testo che non è un numero non cambia niente</summary>
   public void Conferma()
   {
      bool scritto = Campo != TestoCampo;
      int? valore = scritto ? PercentualeLivelli.Leggi(Campo) : _prova;
      if (pannello.Documento is not Documenti.DocumentoViewModel documento || !Possibile || (!scritto && valore is null))
      {
         return;
      }

      bool inProva = _prova is not null;
      _prova = null;
      if (valore is int percento)
      {
         Imposta?.Invoke(documento, percento);
      }

      //Dopo l'operazione: così il quadro non torna un attimo com'era
      if (inProva)
      {
         pannello.FermaAnteprima();
      }

      Aggiorna();
      if (valore is null or < 0 or > 100)
      {
         pannello.Avvisa?.Invoke(valore is int limite ? Lingua.Istanza.F($"livelli.{chiave}.limite", Math.Clamp(limite, 0, 100)) : Testo("nonValida"));
      }
   }

   /// <summary>Esc: resta il valore del documento</summary>
   public void Annulla()
   {
      if (_prova is not null)
      {
         _prova = null;
         pannello.FermaAnteprima();
      }

      Aggiorna();
   }

   private string Testo(string nome) => Lingua.Istanza.T($"livelli.{chiave}.{nome}");
}
