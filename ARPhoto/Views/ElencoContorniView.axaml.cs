using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using ARPhoto.ViewModels;
using Serilog;

namespace ARPhoto.Views;

/// <summary>
/// L'elenco dei contorni: un clic o le frecce ne scelgono uno, dal menu si aggiungono, si rinominano, si eliminano, si leggono da un file e si salvano.
/// Sta nella tendina accanto al contorno di un effetto e nella finestra Contorni
/// </summary>
public partial class ElencoContorniView : UserControl
{
   public ElencoContorniView()
   {
      InitializeComponent();
      Lista.ContextRequested += Lista_ContextRequested;
      Lista.DoubleTapped += (_, _) => Scelta?.Invoke();
      Lista.KeyDown += Lista_KeyDown;
   }

   /// <summary>Doppio clic su un contorno: la scelta è finita</summary>
   public event Action? Scelta;

   /// <summary>Una finestra aperta da qui si è chiusa: la tendina, che intanto è sparita, può tornare</summary>
   public event Action? Finito;

   /// <summary>La finestra a cui appartengono quelle aperte da qui</summary>
   public Window? Proprietaria { get; set; }

   /// <summary>Il contorno che "Nuovo" aggiunge all'elenco; null = se ne disegna uno</summary>
   public Contorno? Attuale { get; set; }

   //Dove stava l'ultima voce eliminata: chi usa la tastiera va avanti da lì
   private int _posto;

   private ElencoContorniViewModel? Elenco => DataContext as ElencoContorniViewModel;

   /// <summary>Porta in vista la voce scelta e le dà i tasti; se non ce n'è una scelta li prende quella dove si era</summary>
   public void VaiAllaScelta() => Dispatcher.UIThread.Post(() =>
   {
      int posto = Math.Min(Lista.SelectedIndex >= 0 ? Lista.SelectedIndex : _posto, Lista.ItemCount - 1);
      if (posto >= 0)
      {
         Lista.ScrollIntoView(posto);
         _ = Lista.ContainerFromIndex(posto)?.Focus();
      }
   }, DispatcherPriority.Loaded);

   public Task Nuovo() => Con(async (elenco, finestra) =>
   {
      Contorno? contorno = Attuale ?? await ModificaContornoWindow.Mostra(finestra, Contorno.Lineare, elenco);
      if (contorno is not null && await NomeContornoWindow.Chiedi(finestra, Lingua.Istanza.T("contorno.nuovo.titolo", "Nuovo contorno"), contorno, Lingua.Istanza.T("contorno.nuovo", "Contorno")) is string nome)
      {
         elenco.Evidenzia(elenco.Aggiungi(contorno, nome).Contorno);
      }
   });

   public Task Carica(bool sostituisci) => Con(async (elenco, finestra) =>
   {
      if (await Leggi(finestra) is not { } letti)
      {
         return;
      }

      if (!sostituisci || elenco.Originale
         || await ConfermaWindow.Chiedi(finestra, Lingua.Istanza.T("contorno.sostituisci.titolo", "Sostituisci contorni"), Lingua.Istanza.F("contorno.sostituisci.domanda", elenco.Voci.Count)))
      {
         elenco.Aggiungi(letti, sostituisci);
      }
   });

   public Task Salva() => Con((elenco, finestra) => Scrivi(finestra, [.. elenco.Voci.Select(v => v.Contorno)], Lingua.Istanza.T("contorno.elenco", "Contorni")));

   /// <summary>I contorni di un file scelto dall'utente; null se rinuncia o il file non va bene, e glielo dice</summary>
   internal static async Task<IReadOnlyList<Contorno>?> Leggi(Window finestra)
   {
      IReadOnlyList<IStorageFile> scelti = await finestra.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
      {
         Title = Lingua.Istanza.T("contorno.carica.titolo", "Carica contorni"),
         FileTypeFilter = [Tipo]
      });
      if (scelti.Count == 0 || scelti[0].TryGetLocalPath() is not string percorso)
      {
         return null;
      }

      try
      {
         IReadOnlyList<Contorno> letti = FileContorni.Leggi(percorso);
         if (letti.Count > 0)
         {
            return letti;
         }
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
      {
         Log.Warning(ex, "Contorni non letti da {File}", percorso);
      }

      _ = await ConfermaWindow.Chiedi(finestra, Lingua.Istanza.T("contorno.carica.titolo", "Carica contorni"), Lingua.Istanza.F("contorno.carica.errore", Path.GetFileName(percorso)));
      return null;
   }

   internal static async Task Scrivi(Window finestra, IReadOnlyList<Contorno> contorni, string nome)
   {
      IStorageFile? scelto = await finestra.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
      {
         Title = Lingua.Istanza.T("contorno.salva.titolo", "Salva contorni"),
         SuggestedFileName = nome,
         DefaultExtension = FileContorni.Estensione,
         FileTypeChoices = [Tipo],
         ShowOverwritePrompt = true
      });
      if (scelto?.TryGetLocalPath() is not string percorso)
      {
         return;
      }

      try
      {
         FileContorni.Scrivi(percorso, contorni);
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         Log.Warning(ex, "Contorni non salvati in {File}", percorso);
         _ = await ConfermaWindow.Chiedi(finestra, Lingua.Istanza.T("contorno.salva.titolo", "Salva contorni"), Lingua.Istanza.F("contorno.salva.errore", Path.GetFileName(percorso)));
      }
   }

   private static FilePickerFileType Tipo => new(Lingua.Istanza.T("contorno.elenco", "Contorni") + " (*." + FileContorni.Estensione + ")") { Patterns = ["*." + FileContorni.Estensione] };

   private void Menu_Click(object? sender, RoutedEventArgs e)
   {
      if (Elenco is not ElencoContorniViewModel elenco)
      {
         return;
      }

      MenuComparsa menu = new() { Placement = PlacementMode.BottomEdgeAlignedRight };
      Voce(menu, Lingua.Istanza.T("contorno.nuovo.voce", "Nuovo contorno…"), () => Nuovo());
      Voce(menu, Lingua.Istanza.T("contorno.rinomina", "Rinomina contorno…"), () => Rinomina(elenco.Voce), elenco.Voce is not null);
      Voce(menu, Lingua.Istanza.T("contorno.elimina", "Elimina contorno"), () => Elimina(elenco.Voce), elenco.Voce is not null);
      menu.Items.Add(new Separator());
      foreach ((VistaContorni vista, string testo) in new[]
      {
         (VistaContorni.SoloTesto, Lingua.Istanza.T("contorno.vista.testo", "Solo testo")),
         (VistaContorni.MiniaturePiccole, Lingua.Istanza.T("contorno.vista.piccole", "Miniature piccole")),
         (VistaContorni.MiniatureGrandi, Lingua.Istanza.T("contorno.vista.grandi", "Miniature grandi")),
         (VistaContorni.ElencoPiccolo, Lingua.Istanza.T("contorno.vista.elencoPiccolo", "Elenco con miniature piccole")),
         (VistaContorni.ElencoGrande, Lingua.Istanza.T("contorno.vista.elencoGrande", "Elenco con miniature grandi"))
      })
      {
         MenuItem voce = new() { Header = testo, ToggleType = MenuItemToggleType.Radio, IsChecked = elenco.Vista == vista };
         voce.Click += (_, _) => elenco.Vista = vista;
         menu.Items.Add(voce);
      }

      menu.Items.Add(new Separator());
      Voce(menu, Lingua.Istanza.T("contorno.carica.voce", "Carica contorni…"), () => Carica(sostituisci: false));
      Voce(menu, Lingua.Istanza.T("contorno.sostituisci.voce", "Sostituisci contorni…"), () => Carica(sostituisci: true));
      Voce(menu, Lingua.Istanza.T("contorno.salva.voce", "Salva contorni…"), Salva, elenco.Voci.Count > 0);
      menu.Items.Add(new Separator());
      Voce(menu, Lingua.Istanza.T("contorno.inclusi", "Aggiungi quelli inclusi che mancano"), () =>
      {
         _ = elenco.AggiungiInclusi();
         return Task.CompletedTask;
      }, !elenco.Originale);
      Voce(menu, Lingua.Istanza.T("contorno.ripristina", "Ripristina contorni…"), Ripristina, !elenco.Originale);
      menu.ShowAt(Menu);
   }

   private static void Voce(MenuFlyout menu, string testo, Func<Task> azione, bool attiva = true)
   {
      MenuItem voce = new() { Header = testo, IsEnabled = attiva };
      voce.Click += (_, _) => _ = azione();
      menu.Items.Add(voce);
   }

   private void Lista_ContextRequested(object? sender, ContextRequestedEventArgs e)
   {
      if ((e.Source as StyledElement)?.DataContext is VoceContorno voce && e.Source is Control posto)
      {
         MenuComparsa menu = new() { Placement = PlacementMode.Pointer };
         Voce(menu, Lingua.Istanza.T("contorno.rinomina", "Rinomina contorno…"), () => Rinomina(voce));
         Voce(menu, Lingua.Istanza.T("contorno.elimina", "Elimina contorno"), () => Elimina(voce));
         menu.ShowAt(posto, showAtPointer: true);
         e.Handled = true;
      }
   }

   private void Lista_KeyDown(object? sender, KeyEventArgs e)
   {
      if (Elenco?.Voce is VoceContorno voce && e.Key is Key.Delete or Key.F2)
      {
         _ = e.Key == Key.F2 ? Rinomina(Elenco?.Voce) : Elimina(Elenco?.Voce);
         e.Handled = true;
      }
   }

   private Task Rinomina(VoceContorno? voce) => Con(async (elenco, finestra) =>
   {
      if (voce is not null && await NomeContornoWindow.Chiedi(finestra, Lingua.Istanza.T("contorno.rinomina.titolo", "Rinomina contorno"), voce.Contorno, voce.Nome) is string nome)
      {
         elenco.Rinomina(voce, nome);
      }
   });

   //Uno incluso si riprende dal menu; uno fatto dall'utente no, quindi si chiede
   private Task Elimina(VoceContorno? voce) => voce is null ? Task.CompletedTask : Con(async (elenco, finestra) =>
   {
      if (ContorniInclusi.Testo(voce.Contorno.Nome) is not null
         || await ConfermaWindow.Chiedi(finestra, Lingua.Istanza.T("contorno.elimina", "Elimina contorno"), Lingua.Istanza.F("contorno.elimina.domanda", voce.Nome)))
      {
         _posto = elenco.Voci.IndexOf(voce);
         elenco.Elimina(voce);
         VaiAllaScelta();
      }
   });

   private Task Ripristina() => Con(async (elenco, finestra) =>
   {
      if (await ConfermaWindow.Chiedi(finestra, Lingua.Istanza.T("contorno.ripristina.titolo", "Ripristina contorni"), Lingua.Istanza.T("contorno.ripristina.domanda", "L'elenco torna quello incluso: i contorni che hai aggiunto o cambiato vanno persi. Per tenerli, prima salvali in un file.")))
      {
         elenco.Ripristina();
      }
   });

   private async Task Con(Func<ElencoContorniViewModel, Window, Task> azione)
   {
      if (Elenco is ElencoContorniViewModel elenco && (Proprietaria ?? TopLevel.GetTopLevel(this) as Window) is Window finestra)
      {
         await azione(elenco, finestra);
         Finito?.Invoke();
      }
   }
}
