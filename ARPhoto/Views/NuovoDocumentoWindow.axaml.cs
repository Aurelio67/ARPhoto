using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using ARPhoto.Modello;
using ARPhoto.ViewModels;

namespace ARPhoto.Views;

/// <summary>
/// Finestra File › Nuovo (vedi <see cref="NuovoDocumentoViewModel"/>): restituisce il formato del documento da creare,
/// o null se si chiude senza crearlo (anche quando si parte da un'immagine: i file li apre chi ha aperto la finestra)
/// </summary>
public partial class NuovoDocumentoWindow : Window
{
   private NuovoDocumentoViewModel? _viewModel;

   public NuovoDocumentoWindow()
   {
      InitializeComponent();
      DragDrop.SetAllowDrop(ZonaImmagine, true);
      ZonaImmagine.AddHandler(DragDrop.DragOverEvent, ZonaImmagine_DragOver);
      ZonaImmagine.AddHandler(DragDrop.DropEvent, ZonaImmagine_Drop);
   }

   /// <summary>Apre la finestra sopra <paramref name="proprietaria"/></summary>
   public static Task<FormatoDocumento?> Mostra(Window proprietaria, NuovoDocumentoViewModel viewModel) =>
      new NuovoDocumentoWindow { DataContext = viewModel }.ShowDialog<FormatoDocumento?>(proprietaria);

   protected override void OnDataContextChanged(EventArgs e)
   {
      base.OnDataContextChanged(e);
      if (_viewModel is not null)
      {
         _viewModel.Chiusura -= Chiudi;
         _viewModel.RichiestaColore -= ScegliColore;
         _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
      }

      _viewModel = DataContext as NuovoDocumentoViewModel;
      if (_viewModel is not null)
      {
         _viewModel.Chiusura += Chiudi;
         _viewModel.RichiestaColore += ScegliColore;
         _viewModel.PropertyChanged += ViewModel_PropertyChanged;
      }
   }

   //Si parte dal nome, già selezionato: si scrive subito quello giusto o si va avanti
   protected override void OnOpened(EventArgs e)
   {
      base.OnOpened(e);
      _ = CampoNome.Focus();
      CampoNome.SelectAll();
      if (_viewModel?.PredefinitoScelto is PredefinitoDocumento scelto)
      {
         Schede.ScrollIntoView(scelto);
      }
   }

   private void Chiudi(FormatoDocumento? formato) => Close(formato);

   private Task<Color?> ScegliColore(Color iniziale) => SceltaColoreWindow.Scegli(this, iniziale);

   //Il riquadro del nome si è aperto: la casella si mette a fuoco con il nome selezionato, da riscrivere subito
   private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
   {
      if (e.PropertyName == nameof(NuovoDocumentoViewModel.RiquadroNomeAperto) && _viewModel?.RiquadroNomeAperto == true)
      {
         Dispatcher.UIThread.Post(() =>
         {
            _ = CampoNomePredefinito.Focus();
            CampoNomePredefinito.SelectAll();
         }, DispatcherPriority.Input);
      }
   }

   //Doppio clic su una scheda: si crea subito con quel formato
   private void Schede_DoubleTapped(object? sender, TappedEventArgs e)
   {
      if (e.Source is Control { DataContext: PredefinitoDocumento voce })
      {
         _viewModel?.CreaDa(voce);
      }
   }

   //Stella e menu delle schede: la scheda è il DataContext del pulsante o della voce di menu
   private void Stella_Click(object? sender, RoutedEventArgs e)
   {
      if (sender is Control { DataContext: PredefinitoDocumento voce })
      {
         _viewModel?.CambiaPreferitoCommand.Execute(voce);
      }
   }

   private void Rinomina_Click(object? sender, RoutedEventArgs e)
   {
      if (sender is Control { DataContext: PredefinitoDocumento voce })
      {
         _viewModel?.RinominaPredefinitoCommand.Execute(voce);
      }
   }

   private void Elimina_Click(object? sender, RoutedEventArgs e)
   {
      if (sender is Control { DataContext: PredefinitoDocumento voce })
      {
         _viewModel?.RimuoviPredefinitoCommand.Execute(voce);
      }
   }

   //Parti da un'immagine: si accettano solo file
   private void ZonaImmagine_DragOver(object? sender, DragEventArgs e) =>
      e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;

   private void ZonaImmagine_Drop(object? sender, DragEventArgs e)
   {
      //Le cartelle trascinate si ignorano
      string[] file = [.. (e.DataTransfer.TryGetFiles() ?? []).OfType<IStorageFile>().Select(f => f.TryGetLocalPath()).OfType<string>()];
      if (file.Length > 0)
      {
         e.Handled = true;
         _viewModel?.ApriImmagini(file);
      }
   }
}
