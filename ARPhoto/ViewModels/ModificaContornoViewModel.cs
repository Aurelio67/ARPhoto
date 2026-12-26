using ARPhoto.Modello;

namespace ARPhoto.ViewModels;

/// <summary>
/// La finestra dove si disegna un contorno: i punti della curva, quello scelto con i suoi numeri in percento, e i modelli da cui partire.
/// Ogni cambio si vede subito sul quadro
/// </summary>
public sealed partial class ModificaContornoViewModel : ObservableObject
{
   private const double PerCento = 2.55;

   private readonly Action<Contorno>? _prova;
   private IReadOnlyList<PuntoContorno> _punti;
   private int _scelto = -1;
   private string _nome;

   public ModificaContornoViewModel(Contorno iniziale, ElencoContorniViewModel elenco, Action<Contorno>? prova = null)
   {
      Elenco = elenco;
      _prova = prova;
      _punti = iniziale.Punti;
      _nome = elenco.Trova(iniziale)?.Contorno.Nome ?? string.Empty;
   }

   public ElencoContorniViewModel Elenco { get; }

   /// <summary>La curva di adesso, con il nome del modello a cui è uguale; senza nome se è fatta a mano</summary>
   public Contorno Contorno => new(_nome, _punti);

   public IReadOnlyList<PuntoContorno> Punti
   {
      get => _punti;
      set
      {
         if (value is null || _punti.SequenceEqual(value))
         {
            return;
         }

         _punti = value;
         _nome = Elenco.Trova(Contorno)?.Contorno.Nome ?? string.Empty;
         OnPropertyChanged(string.Empty);
         _prova?.Invoke(Contorno);
      }
   }

   /// <summary>Il posto del punto scelto; -1 se nessuno</summary>
   public int Scelto
   {
      get => _scelto;
      set
      {
         if (_scelto != value)
         {
            _scelto = value;
            OnPropertyChanged(string.Empty);
         }
      }
   }

   public bool HaPunto => _scelto >= 0 && _scelto < _punti.Count;

   /// <summary>Un angolo ha senso fra due tratti: non agli estremi</summary>
   public bool PuoAngolo => _scelto > 0 && _scelto < _punti.Count - 1;

   public bool Angolo
   {
      get => HaPunto && _punti[_scelto].Angolo;
      set
      {
         if (PuoAngolo)
         {
            ConPunto(_punti[_scelto] with { Angolo = value });
         }
      }
   }

   /// <summary>In percento; il punto resta fra quelli vicini</summary>
   public decimal? Ingresso
   {
      get => HaPunto ? InPercento(_punti[_scelto].Ingresso) : null;
      set
      {
         if (HaPunto && value is decimal v && v != Ingresso)
         {
            ConPunto(_punti[_scelto] with { Ingresso = Contorno.Fra(_punti, _scelto, Livello(v)) });
            //Se si è fermato prima, il campo mostra dov'è
            OnPropertyChanged(nameof(Ingresso));
         }
      }
   }

   public decimal? Uscita
   {
      get => HaPunto ? InPercento(_punti[_scelto].Uscita) : null;
      set
      {
         if (HaPunto && value is decimal v && v != Uscita)
         {
            ConPunto(_punti[_scelto] with { Uscita = Livello(v) });
         }
      }
   }

   /// <summary>I nomi dell'elenco, con "Personale" in testa per le curve fatte a mano</summary>
   public IReadOnlyList<string> Modelli => [VoceContorno.NomeDi(new Contorno(string.Empty, [])), .. Elenco.Voci.Select(v => v.Nome)];

   public int Modello => Elenco.Trova(Contorno) is VoceContorno voce ? Elenco.Voci.IndexOf(voce) + 1 : 0;

   /// <summary>Riparte da un'altra curva</summary>
   public void Usa(Contorno contorno)
   {
      _scelto = -1;
      _nome = contorno.Nome;
      if (_punti.SequenceEqual(contorno.Punti))
      {
         OnPropertyChanged(string.Empty);
      }

      Punti = contorno.Punti;
   }

   /// <summary>La curva di adesso entra nell'elenco</summary>
   public void Aggiungi(string nome)
   {
      _nome = Elenco.Aggiungi(Contorno, nome).Contorno.Nome;
      OnPropertyChanged(string.Empty);
   }

   /// <summary>Destra e sinistra si scambiano: quello che stava dove l'effetto finisce va dove è pieno</summary>
   [RelayCommand]
   private void Specchia()
   {
      _scelto = HaPunto ? _punti.Count - 1 - _scelto : -1;
      Punti = [.. _punti.Select(p => p with { Ingresso = 255 - p.Ingresso }).Reverse()];
      OnPropertyChanged(string.Empty);
   }

   /// <summary>Alto e basso si scambiano: dove si vedeva tutto non si vede niente</summary>
   [RelayCommand]
   private void Capovolgi() => Punti = [.. _punti.Select(p => p with { Uscita = 255 - p.Uscita })];

   private void ConPunto(PuntoContorno punto) => Punti = [.. _punti.Select((p, i) => i == _scelto ? punto : p)];

   private static decimal InPercento(int livello) => (decimal)Math.Round(livello / PerCento);

   private static int Livello(decimal percento) => (int)Math.Round((double)Math.Clamp(percento, 0, 100) * PerCento, MidpointRounding.AwayFromZero);
}
