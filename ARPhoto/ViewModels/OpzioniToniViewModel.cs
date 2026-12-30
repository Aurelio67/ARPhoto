using Avalonia.Media;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using SkiaSharp;

namespace ARPhoto.ViewModels;

/// <summary>
/// La finestra con cui si dice come scegliere i valori automatici dei livelli tonali: l'algoritmo, i colori a cui portare ombre, mezzi toni e luci e quanti punti si possono perdere.
/// Ogni scelta passa da <paramref name="prova"/>, che la mostra sul quadro; con null torna com'era
/// </summary>
public sealed class OpzioniToniViewModel(OpzioniToni iniziali, Action<OpzioniToni?>? prova = null) : ObservableObject
{
   private bool _anteprima = true;

   public OpzioniToni Opzioni
   {
      get;
      private set
      {
         if (value != field)
         {
            field = value;
            Mostra();
            OnPropertyChanged(string.Empty);
         }
      }
   } = iniziali;

   public IReadOnlyList<SceltaAlgoritmo> Algoritmi => [.. Enum.GetValues<AlgoritmoToni>().Select(a => new SceltaAlgoritmo(a, a == Opzioni.Algoritmo, () => Opzioni = Opzioni with { Algoritmo = a }))];

   /// <summary>Con luminosità e contrasto i colori non si toccano: colori e mezzi toni neutri non servono</summary>
   public bool ConColori => Opzioni.Algoritmo != AlgoritmoToni.LuminositaContrasto;

   public bool MezziToniNeutri
   {
      get => Opzioni.MezziToniNeutri;
      set => Opzioni = Opzioni with { MezziToniNeutri = value };
   }

   public double TaglioOmbre
   {
      get => Opzioni.TaglioOmbre;
      set => Opzioni = (Opzioni with { TaglioOmbre = value }).NeiLimiti();
   }

   public double TaglioLuci
   {
      get => Opzioni.TaglioLuci;
      set => Opzioni = (Opzioni with { TaglioLuci = value }).NeiLimiti();
   }

   public IBrush Ombre => Pennello(Opzioni.Ombre);

   public IBrush MezziToni => Pennello(Opzioni.MezziToni);

   public IBrush Luci => Pennello(Opzioni.Luci);

   /// <summary>Le scelte valgono anche la prossima volta che si apre il programma; altrimenti solo finché è aperto</summary>
   public bool Predefinite { get; set; }

   public bool Anteprima
   {
      get => _anteprima;
      set
      {
         if (SetProperty(ref _anteprima, value))
         {
            Mostra();
         }
      }
   }

   public Color Colore(PuntoToni punto) => Schermo(Opzioni.Destinazione(punto));

   /// <summary>Mentre si sceglie un colore, e quando è scelto</summary>
   public void CambiaColore(PuntoToni punto, Color colore) => Opzioni = Opzioni.ConDestinazione(punto, new SKColor(colore.R, colore.G, colore.B));

   /// <summary>Torna ai valori dell'app</summary>
   public void Ripristina() => Opzioni = new OpzioniToni();

   /// <summary>Le scelte di adesso si vedono sul quadro</summary>
   public void Mostra() => prova?.Invoke(_anteprima ? Opzioni : null);

   private static IBrush Pennello(SKColor colore) => new SolidColorBrush(Schermo(colore));

   private static Color Schermo(SKColor c) => Color.FromRgb(c.Red, c.Green, c.Blue);
}

/// <summary>Un algoritmo da scegliere, con che cosa fa</summary>
public sealed class SceltaAlgoritmo(AlgoritmoToni algoritmo, bool scelto, Action scegli)
{
   private readonly string _chiave = "opzioniToni." + char.ToLowerInvariant(algoritmo.ToString()[0]) + algoritmo.ToString()[1..];

   public string Titolo => Lingua.Istanza.T(_chiave);

   public string Descrizione => Lingua.Istanza.T(_chiave + ".descrizione");

   public bool Scelto
   {
      get => scelto;
      set
      {
         if (value && !scelto)
         {
            scegli();
         }
      }
   }
}
