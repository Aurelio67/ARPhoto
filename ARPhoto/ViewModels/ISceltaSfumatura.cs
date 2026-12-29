using System.ComponentModel;
using ARPhoto.Enums;
using ARPhoto.Modello;
using CommunityToolkit.Mvvm.Input;

namespace ARPhoto.ViewModels;

/// <summary>Le scelte di una sfumatura e di come si stende (<c>SfumaturaEffettoView</c>): sono le stesse per un effetto di livello e per un livello di riempimento</summary>
public interface ISceltaSfumatura : INotifyPropertyChanged
{
   ElencoSfumatureViewModel Sfumature { get; }

   Gradiente GradienteEffetto { get; set; }

   string NomeSfumatura { get; }

   IReadOnlyList<string> MetodiColori { get; }

   MetodoSfumatura MetodoColori { get; }

   int MetodoColoriScelto { get; set; }

   /// <summary>Si stende con uno stile, un angolo e una scala; altrimenti si scelgono solo i colori</summary>
   bool ConStesura { get; }

   bool InvertiSfumatura { get; set; }

   bool DitheringSfumatura { get; set; }

   /// <summary>È di una traccia, che ha uno stile in più</summary>
   bool PaginaTraccia { get; }

   IReadOnlyList<string> StiliSfumatura { get; }

   IReadOnlyList<string> StiliTraccia { get; }

   int StileSfumaturaScelto { get; set; }

   /// <summary>Angolo, scala e posto contano</summary>
   bool ConDirezione { get; }

   bool AllineaSfumatura { get; set; }

   string SuggerimentoAllinea { get; }

   int AngoloSfumatura { get; set; }

   double ScalaSfumatura { get; set; }

   double ScalaMinima { get; }

   double ScalaMassima { get; }

   /// <summary>Il cursore della scala: può non andare di pari passo con il numero</summary>
   double CursoreScala { get; set; }

   double CursoreMinimo { get; }

   double CursoreMassimo { get; }

   bool SfumaturaSpostata { get; }

   IRelayCommand RimettiSfumaturaCommand { get; }

   /// <summary>C'è il comando che la porta da un bordo all'altro del documento</summary>
   bool ConAdatta { get; }

   IRelayCommand AdattaSfumaturaCommand { get; }

   bool SfumaturaTrascinabile { get; }
}
