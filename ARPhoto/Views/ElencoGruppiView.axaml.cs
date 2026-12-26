using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.ViewModels;
using Serilog;

namespace ARPhoto.Views;

/// <summary>
/// Un elenco in gruppi, delle sfumature o dei pattern: un clic o le frecce ne scelgono una; dal menu e con il tasto destro si aggiungono, si rinominano, si spostano, si eliminano,
/// si leggono da un file e si salvano. Sta nella tendina di un effetto e nella finestra dove si mette in ordine.
/// Chi deriva sa disegnare una voce, farne una nuova e leggere e scrivere i suoi file
/// </summary>
public abstract partial class ElencoGruppiView : UserControl
{
   private bool _conAlt;

   public ElencoGruppiView()
   {
      InitializeComponent();
      DataTemplates.Add(new FuncDataTemplate<VoceElenco>((voce, _) => Miniatura(voce)));
      AddHandler(KeyDownEvent, Tasti, RoutingStrategies.Tunnel);
      AddHandler(PointerPressedEvent, (_, e) => _conAlt = e.KeyModifiers.HasFlag(KeyModifiers.Alt), RoutingStrategies.Tunnel, handledEventsToo: true);
   }

   /// <summary>Doppio clic su una voce: la scelta è finita</summary>
   public event Action? Scelta;

   /// <summary>Una finestra aperta da qui si è chiusa: la tendina, che intanto è sparita, può tornare</summary>
   public event Action? Finito;

   /// <summary>La finestra a cui appartengono quelle aperte da qui</summary>
   public Window? Proprietaria { get; set; }

   private ElencoGruppiViewModel? Elencate => DataContext as ElencoGruppiViewModel;

   /// <summary>Porta in vista la voce scelta e le dà i tasti</summary>
   public void VaiAllaScelta() => Dispatcher.UIThread.Post(() =>
   {
      if (Bottoni().Find(b => b.DataContext == Elencate?.Voce) is Button scelto)
      {
         scelto.BringIntoView();
         _ = scelto.Focus();
      }
   }, DispatcherPriority.Loaded);

   /// <summary>Quello che si sta usando, o uno nuovo, entra nell'elenco con il nome scelto</summary>
   public Task Nuova() => Con(async (elenco, finestra) =>
   {
      if (await Crea(elenco, finestra) is VoceElenco nuova)
      {
         await Aggiungi(elenco, finestra, nuova);
      }
   });

   public Task Carica() => Con(async (elenco, finestra) =>
   {
      if (await CaricaFile(elenco, finestra))
      {
         Dispatcher.UIThread.Post(Scorri.ScrollToEnd, DispatcherPriority.Loaded);
      }
   });

   public Task SalvaTutto() => Con((elenco, finestra) => SalvaFile(finestra, [.. elenco.Gruppi.Where(g => g.Voci.Count > 0)], elenco.Testo("elenco")));

   public Task Ripristina() => Con(async (elenco, finestra) =>
   {
      if (!elenco.Originale && await ConfermaWindow.Chiedi(finestra, elenco.Testo("ripristina.titolo"), elenco.Testo("ripristina.domanda")))
      {
         elenco.Ripristina();
      }
   });

   //Mentre è aperta un'altra finestra la tendina si chiude e perde il suo contesto: l'elenco arriva sempre da chi chiama
   /// <summary>La voce che "Nuova" aggiunge: quella che si sta usando, se si sa qual è, o una fatta adesso; null se si rinuncia</summary>
   protected abstract Task<VoceElenco?> Crea(ElencoGruppiViewModel elenco, Window finestra);

   /// <summary>La mette nell'elenco e la evidenzia</summary>
   protected abstract void Aggiungi(ElencoGruppiViewModel elenco, VoceElenco voce, string nome);

   protected abstract Control Miniatura(VoceElenco voce);

   /// <summary>Legge un file scelto dall'utente; falso se rinuncia, o se il file non va bene, e allora glielo dice</summary>
   protected abstract Task<bool> CaricaFile(ElencoGruppiViewModel elenco, Window finestra);

   protected abstract Task SalvaFile(Window finestra, IReadOnlyList<CartellaElenco> gruppi, string nome);

   /// <summary>Altre voci del menu, sotto quelle che ne aggiungono una</summary>
   protected virtual void AltreNuove(MenuFlyout menu)
   {
   }

   /// <summary>Chiede il nome e la aggiunge</summary>
   protected async Task Aggiungi(ElencoGruppiViewModel elenco, Window finestra, VoceElenco nuova)
   {
      if (await NomeVoceWindow.Chiedi(finestra, elenco.Testo("nuova.titolo"), nuova.Nome, Miniatura(nuova)) is string nome)
      {
         Aggiungi(elenco, nuova, nome);
         VaiAllaScelta();
      }
   }

   /// <summary>Il file che l'utente sceglie di leggere; null se rinuncia</summary>
   protected static async Task<string?> Scegli(Window finestra, string titolo, FilePickerFileType tipo)
   {
      IReadOnlyList<IStorageFile> scelti = await finestra.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = titolo, FileTypeFilter = [tipo] });
      return scelti.Count == 0 ? null : scelti[0].TryGetLocalPath();
   }

   /// <summary>Scrive nel file scelto dall'utente, e gli dice se non si può</summary>
   protected static async Task Scrivi(Window finestra, string titolo, string nome, FilePickerFileType tipo, string estensione, Action<string> scrivi)
   {
      IStorageFile? scelto = await finestra.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
      {
         Title = titolo, SuggestedFileName = string.Concat(nome.Split(Path.GetInvalidFileNameChars())), DefaultExtension = estensione, FileTypeChoices = [tipo], ShowOverwritePrompt = true
      });
      if (scelto?.TryGetLocalPath() is not string percorso)
      {
         return;
      }

      try
      {
         scrivi(percorso);
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         Log.Warning(ex, "Elenco non salvato in {File}", percorso);
         _ = await ConfermaWindow.Chiedi(finestra, titolo, Lingua.Istanza.F("contorno.salva.errore", Path.GetFileName(percorso)));
      }
   }

   protected static FilePickerFileType Tipo(string nome, string estensione) => new(nome + " (*." + estensione + ")") { Patterns = ["*." + estensione] };

   private static string Testo(string chiave, string italiano) => Lingua.Istanza.T(chiave, italiano);

   private void Voce_Click(object? sender, RoutedEventArgs e)
   {
      if ((sender as Control)?.DataContext is VoceElenco voce)
      {
         Elencate?.Scegli(voce);
      }
   }

   private void Voce_DoubleTapped(object? sender, TappedEventArgs e) => Scelta?.Invoke();

   private void Gruppo_Click(object? sender, RoutedEventArgs e)
   {
      if ((sender as Control)?.DataContext is CartellaElenco gruppo)
      {
         Elencate?.ApriChiudi(gruppo, _conAlt);
      }
   }

   private void NuovoGruppo_Click(object? sender, RoutedEventArgs e) => _ = NuovoGruppo();

   private void Menu_Click(object? sender, RoutedEventArgs e)
   {
      if (Elencate is not ElencoGruppiViewModel elenco)
      {
         return;
      }

      MenuComparsa menu = new() { Placement = PlacementMode.BottomEdgeAlignedRight };
      Voce(menu, elenco.Testo("nuova.voce"), Nuova);
      AltreNuove(menu);
      Voce(menu, elenco.Testo("rinomina"), () => Rinomina(elenco.Voce), elenco.Voce is not null);
      Voce(menu, elenco.Testo("elimina"), () => Elimina(elenco.Voce), elenco.Voce is not null);
      menu.Items.Add(new Separator());
      foreach ((VistaContorni vista, string testo) in new[]
      {
         (VistaContorni.SoloTesto, Testo("contorno.vista.testo", "Solo testo")),
         (VistaContorni.MiniaturePiccole, Testo("contorno.vista.piccole", "Miniature piccole")),
         (VistaContorni.MiniatureGrandi, Testo("contorno.vista.grandi", "Miniature grandi")),
         (VistaContorni.ElencoPiccolo, Testo("contorno.vista.elencoPiccolo", "Elenco con miniature piccole")),
         (VistaContorni.ElencoGrande, Testo("contorno.vista.elencoGrande", "Elenco con miniature grandi"))
      })
      {
         MenuItem voce = new() { Header = testo, ToggleType = MenuItemToggleType.Radio, IsChecked = elenco.Vista == vista };
         voce.Click += (_, _) => elenco.Vista = vista;
         menu.Items.Add(voce);
      }

      menu.Items.Add(new Separator());
      Voce(menu, elenco.Testo("carica.voce"), Carica);
      Voce(menu, elenco.Testo("salva.voce"), SalvaTutto, elenco.Voci.Any());
      menu.Items.Add(new Separator());
      Voce(menu, elenco.Testo("incluse"), () =>
      {
         _ = elenco.AggiungiIncluse();
         return Task.CompletedTask;
      }, !elenco.Originale);
      Voce(menu, elenco.Testo("ripristina"), Ripristina, !elenco.Originale);
      menu.ShowAt(Menu);
   }

   protected static void Voce(MenuFlyout menu, string testo, Func<Task> azione, bool attiva = true)
   {
      MenuItem voce = new() { Header = testo, IsEnabled = attiva };
      voce.Click += (_, _) => _ = azione();
      menu.Items.Add(voce);
   }

   private void Voce_ContextRequested(object? sender, ContextRequestedEventArgs e)
   {
      if (sender is not Control { DataContext: VoceElenco voce } posto || Elencate is not ElencoGruppiViewModel elenco)
      {
         return;
      }

      MenuComparsa menu = new() { Placement = PlacementMode.Pointer };
      Voce(menu, elenco.Testo("rinomina"), () => Rinomina(voce));
      Voce(menu, elenco.Testo("elimina"), () => Elimina(voce));
      MenuItem sposta = new() { Header = elenco.Testo("sposta"), IsEnabled = elenco.Gruppi.Count > 1 };
      foreach (CartellaElenco gruppo in elenco.Gruppi.Where(g => g != elenco.GruppoDi(voce)))
      {
         MenuItem dove = new() { Header = gruppo.Titolo };
         dove.Click += (_, _) =>
         {
            elenco.Sposta(voce, gruppo);
            VaiAllaScelta();
         };
         sposta.Items.Add(dove);
      }

      menu.Items.Add(sposta);
      menu.Items.Add(new Separator());
      Voce(menu, elenco.Testo("salvaUna"), () => Con((_, finestra) => SalvaFile(finestra, [new CartellaElenco(string.Empty, string.Empty, [voce])], voce.Nome)));
      menu.ShowAt(posto, showAtPointer: true);
      e.Handled = true;
   }

   private void Gruppo_ContextRequested(object? sender, ContextRequestedEventArgs e)
   {
      if (sender is not Control { DataContext: CartellaElenco gruppo } posto || Elencate is not ElencoGruppiViewModel elenco)
      {
         return;
      }

      MenuComparsa menu = new() { Placement = PlacementMode.Pointer };
      Voce(menu, elenco.Testo("gruppo.rinomina"), () => Con(async (_, finestra) =>
      {
         if (await NomeVoceWindow.Chiedi(finestra, elenco.Testo("gruppo.rinomina.titolo"), gruppo.Titolo) is string nome)
         {
            elenco.Rinomina(gruppo, nome);
         }
      }));
      Voce(menu, elenco.Testo("gruppo.elimina"), () => Con(async (_, finestra) =>
      {
         if (gruppo.Voci.Count == 0 || await ConfermaWindow.Chiedi(finestra, elenco.Testo("gruppo.elimina"), elenco.Testo("gruppo.elimina.domanda", gruppo.Titolo, gruppo.Voci.Count)))
         {
            elenco.Elimina(gruppo);
         }
      }));
      menu.Items.Add(new Separator());
      Voce(menu, elenco.Testo("gruppo.salva"), () => Con((_, finestra) => SalvaFile(finestra, [gruppo], gruppo.Titolo)), gruppo.Voci.Count > 0);
      Voce(menu, elenco.Testo("gruppo.nuovo.voce"), NuovoGruppo);
      menu.ShowAt(posto, showAtPointer: true);
      e.Handled = true;
   }

   //Le frecce passano da una voce all'altra e la scelgono; su e giù vanno alla riga accanto
   private void Tasti(object? sender, KeyEventArgs e)
   {
      _conAlt = false;
      if (e.Key == Key.Down && Cerca.IsKeyboardFocusWithin && Bottoni().FirstOrDefault() is Button { DataContext: VoceElenco trovata } primo)
      {
         _ = primo.Focus(NavigationMethod.Directional);
         Elencate?.Scegli(trovata);
         e.Handled = true;
         return;
      }

      if ((e.Source as Visual)?.FindAncestorOfType<Button>(includeSelf: true) is not Button { DataContext: VoceElenco voce } qui)
      {
         return;
      }

      if (e.Key is Key.Delete or Key.F2)
      {
         _ = e.Key == Key.F2 ? Rinomina(voce) : Elimina(voce);
         e.Handled = true;
         return;
      }

      if (e.KeyModifiers != KeyModifiers.None || e.Key is not (Key.Left or Key.Right or Key.Up or Key.Down or Key.Home or Key.End))
      {
         return;
      }

      List<Button> tutti = Bottoni();
      int posto = tutti.IndexOf(qui);
      Button? nuovo = e.Key switch
      {
         Key.Left => tutti.ElementAtOrDefault(posto - 1),
         Key.Right => tutti.ElementAtOrDefault(posto + 1),
         Key.Home => tutti[0],
         Key.End => tutti[^1],
         _ => Accanto(tutti, qui, e.Key == Key.Down)
      };
      if (nuovo?.DataContext is VoceElenco scelta)
      {
         _ = nuovo.Focus(NavigationMethod.Directional);
         nuovo.BringIntoView();
         Elencate?.Scegli(scelta);
      }

      e.Handled = true;
   }

   private Button? Accanto(List<Button> tutti, Button qui, bool sotto)
   {
      Point centro = Centro(qui);
      var righe = tutti.Select(b => (Bottone: b, Posto: Centro(b))).Where(b => sotto ? b.Posto.Y > centro.Y + 4 : b.Posto.Y < centro.Y - 4).ToList();
      if (righe.Count == 0)
      {
         return null;
      }

      double riga = sotto ? righe.Min(b => b.Posto.Y) : righe.Max(b => b.Posto.Y);
      return righe.Where(b => Math.Abs(b.Posto.Y - riga) < 4).MinBy(b => Math.Abs(b.Posto.X - centro.X)).Bottone;

      Point Centro(Button b) => b.TranslatePoint(new Point(b.Bounds.Width / 2, b.Bounds.Height / 2), Gruppi) ?? default;
   }

   private List<Button> Bottoni() => [.. Gruppi.GetVisualDescendants().OfType<Button>().Where(b => b.DataContext is VoceElenco && b.IsEffectivelyVisible)];

   private Task Rinomina(VoceElenco? voce) => Con(async (elenco, finestra) =>
   {
      if (voce is not null && await NomeVoceWindow.Chiedi(finestra, elenco.Testo("rinomina.titolo"), voce.Nome, Miniatura(voce)) is string nome)
      {
         elenco.Rinomina(voce, nome);
      }
   });

   //Una inclusa si riprende dal menu; una fatta dall'utente no, quindi si chiede
   private Task Elimina(VoceElenco? voce) => voce is null ? Task.CompletedTask : Con(async (elenco, finestra) =>
   {
      if (voce.Inclusa
         || await ConfermaWindow.Chiedi(finestra, elenco.Testo("elimina"), elenco.Testo("elimina.domanda", voce.Nome)))
      {
         //Chi usa la tastiera va avanti da quella accanto
         List<Button> tutti = Bottoni();
         int posto = tutti.FindIndex(b => b.DataContext == voce);
         VoceElenco? accanto = (tutti.ElementAtOrDefault(posto + 1) ?? tutti.ElementAtOrDefault(posto - 1))?.DataContext as VoceElenco;
         elenco.Elimina(voce);
         Dispatcher.UIThread.Post(() => Bottoni().Find(b => b.DataContext == accanto)?.Focus(), DispatcherPriority.Loaded);
      }
   });

   private Task NuovoGruppo() => Con(async (elenco, finestra) =>
   {
      if (await NomeVoceWindow.Chiedi(finestra, elenco.Testo("gruppo.nuovo.titolo"), elenco.Testo("gruppo.nuovo")) is string nome)
      {
         _ = elenco.NuovoGruppo(nome);
         Dispatcher.UIThread.Post(Scorri.ScrollToEnd, DispatcherPriority.Loaded);
      }
   });

   protected async Task Con(Func<ElencoGruppiViewModel, Window, Task> azione)
   {
      if (Elencate is ElencoGruppiViewModel elenco && (Proprietaria ?? TopLevel.GetTopLevel(this) as Window) is Window finestra)
      {
         await azione(elenco, finestra);
         Finito?.Invoke();
      }
   }
}
