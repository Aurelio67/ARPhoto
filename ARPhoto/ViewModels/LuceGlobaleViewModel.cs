using ARPhoto.Modello;

namespace ARPhoto.ViewModels;

/// <summary>
/// La finestra Luce globale: l'angolo e l'altezza della luce che gli effetti del documento hanno in comune.
/// Ogni scelta passa da <paramref name="prova"/>, che la mostra sul quadro; con null torna com'era
/// </summary>
public sealed class LuceGlobaleViewModel(LuceGlobale iniziale, Action<LuceGlobale?>? prova = null) : ObservableObject
{
   private LuceGlobale _luce = iniziale;
   private bool _anteprima = true;

   public LuceGlobale Luce
   {
      get => _luce;
      private set
      {
         if (value != _luce)
         {
            _luce = value;
            Mostra();
            OnPropertyChanged(string.Empty);
         }
      }
   }

   /// <summary>Da dove viene, in gradi; fuori dal giro torna fra -179 e 180</summary>
   public int Angolo
   {
      get => _luce.Angolo;
      set => Luce = _luce with { Angolo = LuceGlobale.Giro(value) };
   }

   /// <summary>Quanto è alta sull'immagine: 0 = radente, 90 = dall'alto</summary>
   public int Altezza
   {
      get => _luce.Altezza;
      set => Luce = _luce with { Altezza = Math.Clamp(value, 0, LuceGlobale.AltezzaMassima) };
   }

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

   private void Mostra() => prova?.Invoke(_anteprima ? _luce : null);
}
