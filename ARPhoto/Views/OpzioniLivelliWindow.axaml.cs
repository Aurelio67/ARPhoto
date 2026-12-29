using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.Catalogo;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Views;

/// <summary>Opzioni pannello Livelli: grandezza e contenuto delle miniature, e le opzioni delle funzioni che arriveranno (spente)</summary>
public partial class OpzioniLivelliWindow : Window
{
   public OpzioniLivelliWindow()
   {
      InitializeComponent();
   }

   public static async Task<OpzioniPannelloLivelli?> Mostra(Window proprietaria, OpzioniPannelloLivelli attuali)
   {
      OpzioniLivelliWindow finestra = new();
      RadioButton dimensione = attuali.Miniature switch
      {
         DimensioneMiniatura.Nessuna => finestra.Nessuna,
         DimensioneMiniatura.Media => finestra.Media,
         DimensioneMiniatura.Grande => finestra.Grande,
         _ => finestra.Piccola
      };
      dimensione.IsChecked = true;
      (attuali.Contenuto == ContenutoMiniatura.LimitiLivello ? finestra.Limiti : finestra.Intero).IsChecked = true;

      finestra.ChiediElimina.IsChecked = attuali.ChiediElimina;
      finestra.ChiediEliminaNascosti.IsChecked = attuali.ChiediEliminaNascosti;
      finestra.ChiediUnisciImmagine.IsChecked = attuali.ChiediUnisciImmagine;
      finestra.ChiediCreaLivelli.IsChecked = attuali.ChiediCreaLivelli;
      finestra.ChiediEliminaMaschera.IsChecked = attuali.ChiediEliminaMaschera;
      finestra.ChiediSostituisciMaschera.IsChecked = attuali.ChiediSostituisciMaschera;
      finestra.AggiungiCopia.IsChecked = attuali.AggiungiCopia;
      finestra.AnteprimaRiordino.IsChecked = attuali.AnteprimaRiordino;
      finestra.EspandiEffetti.IsChecked = attuali.EspandiEffetti;
      finestra.MaschereRiempimento.IsChecked = attuali.MaschereRiempimento;

      Spegni(finestra.SegniMaschere, "layer.layerMask.mostraTutto");

      return await finestra.ShowDialog<bool>(proprietaria) ? finestra.Scelte(attuali) : null;
   }

   //Chi realizza la funzione aggiunge l'opzione a OpzioniPannelloLivelli e toglie la riga da qui sopra
   private static void Spegni(CheckBox casella, string idFunzione)
   {
      casella.IsEnabled = false;
      ToolTip.SetShowOnDisabled(casella, true);
      if (CatalogoFunzioni.Trova(idFunzione) is Funzione funzione)
      {
         ToolTip.SetTip(casella, Lingua.Istanza.F("avviso.daRealizzare", funzione.FaseRoadmap.TitoloCompleto));
      }
   }

   private OpzioniPannelloLivelli Scelte(OpzioniPannelloLivelli attuali) => new()
   {
      Miniature = Nessuna.IsChecked == true ? DimensioneMiniatura.Nessuna
         : Media.IsChecked == true ? DimensioneMiniatura.Media
         : Grande.IsChecked == true ? DimensioneMiniatura.Grande
         : DimensioneMiniatura.Piccola,
      Contenuto = Limiti.IsChecked == true ? ContenutoMiniatura.LimitiLivello : ContenutoMiniatura.DocumentoIntero,
      ChiediElimina = ChiediElimina.IsChecked == true,
      ChiediEliminaNascosti = ChiediEliminaNascosti.IsChecked == true,
      ChiediUnisciImmagine = ChiediUnisciImmagine.IsChecked == true,
      ChiediCreaLivelli = ChiediCreaLivelli.IsChecked == true,
      ChiediEliminaMaschera = ChiediEliminaMaschera.IsChecked == true,
      ApplicaMascheraTolta = attuali.ApplicaMascheraTolta,
      ChiediSostituisciMaschera = ChiediSostituisciMaschera.IsChecked == true,
      AggiungiCopia = AggiungiCopia.IsChecked == true,
      AnteprimaRiordino = AnteprimaRiordino.IsChecked == true,
      EspandiEffetti = EspandiEffetti.IsChecked == true,
      MaschereRiempimento = MaschereRiempimento.IsChecked == true,
      //Si scelgono altrove: Opzioni filtro e Opzioni maschera
      MostraFiltro = attuali.MostraFiltro,
      ColoreMaschera = attuali.ColoreMaschera,
      OpacitaMaschera = attuali.OpacitaMaschera
   };

   private void Ok_Click(object? sender, RoutedEventArgs e) => Close(true);

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close(false);
}
