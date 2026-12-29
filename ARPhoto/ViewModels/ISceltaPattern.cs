using System.ComponentModel;
using ARPhoto.Modello;
using CommunityToolkit.Mvvm.Input;

namespace ARPhoto.ViewModels;

/// <summary>Le scelte di un pattern e di come si stende (<c>PatternEffettoView</c>): sono le stesse per un effetto di livello e per un livello di riempimento</summary>
public interface ISceltaPattern : INotifyPropertyChanged
{
   ElencoPatternViewModel Patterns { get; }

   Pattern PatternEffetto { get; set; }

   string NomePattern { get; }

   /// <summary>Si può girare: la texture di un rilievo no</summary>
   bool ConAngoloPattern { get; }

   int AngoloPattern { get; set; }

   double ScalaPattern { get; set; }

   /// <summary>Da 0 a 200: la metà è il 100%</summary>
   double CursoreScalaPattern { get; set; }

   bool PatternCollegato { get; set; }

   /// <summary>Il disegno non comincia dalla sua origine</summary>
   bool PatternSpostato { get; }

   /// <summary>Che cos'è l'origine</summary>
   string SuggerimentoOrigine { get; }

   IRelayCommand AllineaPatternCommand { get; }
}
