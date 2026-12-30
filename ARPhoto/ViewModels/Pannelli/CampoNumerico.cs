using Avalonia.Media;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// Un numero dei livelli selezionati in un pannello: si scrive nel campo, si cambia con le frecce o la rotella, trascinando l'etichetta o con il cursore.
/// Finché non si conferma si vede solo sul quadro
/// </summary>
public abstract partial class CampoNumerico : ObservableObject
{
   //Il valore che si sta provando (cursore, frecce, rotella, etichetta): si vede sul quadro ma non è ancora del documento
   private double? _prova;

   /// <summary>Il comando del menu o della tastiera: il fuoco va nel campo</summary>
   public event Action? DaScrivere;

   public abstract string Etichetta { get; }

   public abstract bool Possibile { get; }

   /// <summary>Come si usa il campo o, se è spento, perché</summary>
   public abstract string Suggerimento { get; }

   /// <summary>Il cursore sta sempre sotto il campo, invece che in una tendina</summary>
   public virtual bool CursoreInVista => false;

   /// <summary>Accanto al campo c'è la freccia che apre il cursore nella sua tendina</summary>
   public virtual bool ConFreccia => !CursoreInVista;

   /// <summary>L'etichetta sta sopra il campo, invece che a sinistra: così più campi stanno in una riga</summary>
   public virtual bool EtichettaSopra => false;

   /// <summary>I colori sotto il cursore sempre in vista; null = nessuno</summary>
   public virtual IBrush? Colori => null;

   /// <summary>Larghezza del campo: quanto serve al valore più lungo</summary>
   public virtual double Larghezza => 46;

   public virtual double Minimo => 0;

   public virtual double Massimo => 100;

   /// <summary>Oltre alle cifre, che cosa si può scrivere nel campo</summary>
   public virtual string Segni => ",.%-";

   /// <summary>Quanto cambia con una freccia o uno scatto della rotella; con Shift dieci volte tanto</summary>
   public virtual double PassoFreccia => 1;

   /// <summary>Il testo del campo: lo scrive l'utente, e il pannello quando il valore cambia altrove</summary>
   [ObservableProperty]
   public partial string Campo { get; set; } = string.Empty;

   /// <summary>Il valore da cui si parte: quello in prova o quello del più alto dei livelli selezionati</summary>
   public double Valore => _prova ?? DelDocumento ?? Predefinito;

   /// <summary>Il cursore, da 0 a 100: muovendolo si prova</summary>
   public double Cursore
   {
      get => InCursore(Valore);
      set
      {
         if (Possibile && Arrotonda(DaCursore(value)) != Valore)
         {
            Prova(DaCursore(value));
         }
      }
   }

   /// <summary>Si sta provando un valore con il cursore, le frecce, la rotella o l'etichetta</summary>
   public bool SiProva => _prova is not null;

   /// <summary>C'è un valore scritto o in prova che non è ancora del documento</summary>
   public bool InSospeso => _prova is not null || Campo != TestoCampo;

   /// <summary>Il valore del più alto dei livelli; null se non ce ne sono</summary>
   protected abstract double? DelDocumento { get; }

   /// <summary>Lo hanno tutti lo stesso: altrimenti il campo mostra un trattino</summary>
   protected abstract bool Uguali { get; }

   /// <summary>Senza un valore del documento, quello che mostra il campo spento</summary>
   protected virtual double Predefinito => 100;

   protected virtual string TestoSpento => Scritto(Predefinito);

   private string TestoCampo => _prova is double prova ? Scritto(prova)
      : DelDocumento is not double valore ? TestoSpento
      : Uguali ? Scritto(valore) : LivelliViewModel.Diversi;

   /// <summary>Mentre si trascina l'etichetta: Esc la annulla e non fa altro</summary>
   public abstract void InTrascinamento(bool si);

   public abstract void Esegui(string idFunzione);

   /// <summary>Quanto diventa il valore trascinando l'etichetta di tanti pixel</summary>
   public virtual double Trascinato(double valore, double pixel) => Limita(DaCursore(Math.Clamp(InCursore(valore) + pixel, 0, 100)));

   /// <summary>Il valore più vicino che va bene</summary>
   protected virtual double Limita(double valore) => Math.Clamp(valore, Minimo, Massimo);

   /// <summary>Dal posto del cursore, da 0 a 100, al valore e viceversa</summary>
   protected virtual double DaCursore(double posto) => posto;

   protected virtual double InCursore(double valore) => valore;

   protected abstract string Scritto(double valore);

   protected abstract double Arrotonda(double valore);

   protected abstract double? Leggi(string testo);

   protected abstract void MostraProva(double valore);

   protected abstract void FermaProva();

   /// <summary>Dà il valore ai livelli selezionati, in una sola operazione</summary>
   protected abstract void Applica(double valore);

   /// <summary>Il valore scritto non era un numero (null) o era fuori dai limiti</summary>
   protected abstract void AvvisaValore(double? limite);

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

   public void AggiornaColori() => OnPropertyChanged(nameof(Colori));

   public void Scrivi() => DaScrivere?.Invoke();

   /// <summary>Fa vedere sul quadro i livelli selezionati con questo valore; il documento cambia con <see cref="Conferma"/></summary>
   public void Prova(double valore)
   {
      if (Possibile)
      {
         double nuovo = Arrotonda(Limita(valore));
         _prova = nuovo;
         MostraProva(nuovo);
         Aggiorna();
      }
   }

   /// <summary>Freccia o rotella: parte da quello che è scritto nel campo, se è un numero</summary>
   public void Passo(int passi) => Prova((Leggi(Campo) ?? Valore) + (passi * PassoFreccia));

   /// <summary>Invio, clic altrove, cursore lasciato: vale quello che è scritto o in prova. Fuori dai limiti si usa il più vicino, un testo che non è un numero non cambia niente</summary>
   public void Conferma()
   {
      bool scritto = Campo != TestoCampo;
      double? valore = scritto ? Leggi(Campo) : _prova;
      if (!Possibile || (!scritto && valore is null))
      {
         return;
      }

      bool inProva = _prova is not null;
      _prova = null;
      double? limite = valore is double numero ? Limita(numero) : null;
      if (limite is double nuovo)
      {
         Applica(nuovo);
      }

      //Dopo l'operazione: così il quadro non torna un attimo com'era
      if (inProva)
      {
         FermaProva();
      }

      Aggiorna();
      if (limite != valore || valore is null)
      {
         AvvisaValore(limite);
      }
   }

   /// <summary>Esc: resta il valore del documento</summary>
   public void Annulla()
   {
      if (_prova is not null)
      {
         _prova = null;
         FermaProva();
      }

      Aggiorna();
   }
}
