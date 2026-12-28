using ARPhoto.Localizzazione;
using ARPhoto.Modello;

namespace ARPhoto.ViewModels;

/// <summary>
/// La finestra Scala effetti: la percentuale con cui si ingrandiscono o si rimpiccioliscono le misure degli effetti dei livelli selezionati.
/// Ogni scelta passa da <paramref name="prova"/>, che la mostra sul quadro; con null torna com'era
/// </summary>
public sealed class ScalaEffettiViewModel(StatoDocumento stato, Action<int?>? prova = null) : ObservableObject
{
   /// <summary>Fin dove arriva il cursore: oltre si scrive nel campo, e i valori di tutti i giorni restano facili da scegliere</summary>
   public const double CursoreMassimo = 400;

   private int _percento = 100;
   private bool _anteprima = true;

   public int Percento
   {
      get => _percento;
      set
      {
         if (SetProperty(ref _percento, Math.Clamp(value, ScalaEffetti.Minima, ScalaEffetti.Massima)))
         {
            OnPropertyChanged(nameof(Cursore));
            OnPropertyChanged(nameof(Limite));
            Mostra();
         }
      }
   }

   public double Cursore
   {
      get => Math.Min(_percento, CursoreMassimo);
      set
      {
         //Il cursore fermo in fondo non riporta indietro una percentuale più grande
         if (value < CursoreMassimo || _percento < CursoreMassimo)
         {
            Percento = (int)Math.Round(value);
         }
      }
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

   /// <summary>Quante misure non possono seguire la percentuale fino in fondo; null = la seguono tutte</summary>
   public string? Limite => ScalaEffetti.AlLimite(stato, _percento) switch
   {
      0 => null,
      1 => Lingua.Istanza.T("scalaEffetti.limiteUno", "Una misura si ferma al suo massimo"),
      int quante => Lingua.Istanza.F("scalaEffetti.limite", quante)
   };

   private void Mostra() => prova?.Invoke(_anteprima ? _percento : null);
}
