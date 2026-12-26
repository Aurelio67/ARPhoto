using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using ARPhoto.ViewModels;
using Serilog;

namespace ARPhoto.Views;

/// <summary>
/// L'elenco delle sfumature in gruppi: un clic o le frecce ne scelgono una; dal menu e con il tasto destro si aggiungono, si rinominano, si spostano, si eliminano,
/// si leggono da un file e si salvano. Sta nella tendina accanto alla sfumatura di un effetto, nella finestra che la modifica e nella finestra Sfumature
/// </summary>
public partial class ElencoSfumatureView : UserControl
{
   private bool _conAlt;

   public ElencoSfumatureView()
   {
      InitializeComponent();
      AddHandler(KeyDownEvent, Tasti, RoutingStrategies.Tunnel);
      AddHandler(PointerPressedEvent, (_, e) => _conAlt = e.KeyModifiers.HasFlag(KeyModifiers.Alt), RoutingStrategies.Tunnel, handledEventsToo: true);
   }

   /// <summary>Doppio clic su una sfumatura: la scelta è finita</summary>
   public event Action? Scelta;

   /// <summary>Una finestra aperta da qui si è chiusa: la tendina, che intanto è sparita, può tornare</summary>
   public event Action? Finito;

   /// <summary>La finestra a cui appartengono quelle aperte da qui</summary>
   public Window? Proprietaria { get; set; }

   /// <summary>La sfumatura che "Nuova" aggiunge all'elenco; null = se ne fa una</summary>
   public Func<Gradiente>? Attuale { get; set; }

   private ElencoSfumatureViewModel? Sfumature => DataContext as ElencoSfumatureViewModel;

   /// <summary>Porta in vista la voce scelta e le dà i tasti</summary>
   public void VaiAllaScelta() => Dispatcher.UIThread.Post(() =>
   {
      if (Bottoni().Find(b => b.DataContext == Sfumature?.Voce) is Button scelto)
      {
         scelto.BringIntoView();
         _ = scelto.Focus();
      }
   }, DispatcherPriority.Loaded);

   public Task Nuova() => Con(async (elenco, finestra) =>
   {
      Gradiente? nuova = Attuale?.Invoke() ?? await ModificaSfumaturaWindow.Mostra(finestra, elenco.Voce is VoceSfumatura voce ? ElencoSfumatureViewModel.ConAttuali(voce.Gradiente) : GradientiInclusi.Iniziale, MetodoSfumatura.Uniforme, elenco);
      if (nuova is not null && await NomeSfumaturaWindow.Chiedi(finestra, Testo("sfumature.nuova.titolo", "Nuova sfumatura"), VoceSfumatura.NomeDi(nuova), nuova) is string nome)
      {
         elenco.Evidenzia(elenco.Aggiungi(nuova, nome).Gradiente);
         VaiAllaScelta();
      }
   });

   public Task Carica() => Con(async (elenco, finestra) =>
   {
      if (await Leggi(finestra) is ({ } lette, string nome))
      {
         elenco.AggiungiGruppo(lette, nome);
         Dispatcher.UIThread.Post(Scorri.ScrollToEnd, DispatcherPriority.Loaded);
      }
   });

   public Task Ripristina() => Con(async (elenco, finestra) =>
   {
      if (!elenco.Originale && await ConfermaWindow.Chiedi(finestra, Testo("sfumature.ripristina.titolo", "Ripristina sfumature"),
         Testo("sfumature.ripristina.domanda", "L'elenco torna quello incluso: le sfumature e i gruppi che hai aggiunto o cambiato vanno persi. Per tenerli, prima salvali in un file.")))
      {
         elenco.Ripristina();
      }
   });

   /// <summary>Le sfumature di un file scelto dall'utente, con il nome del file; null se rinuncia o il file non va bene, e glielo dice</summary>
   internal static async Task<(IReadOnlyList<Gradiente> Lette, string Nome)?> Leggi(Window finestra)
   {
      IReadOnlyList<IStorageFile> scelti = await finestra.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = Testo("sfumature.carica.titolo", "Carica sfumature"), FileTypeFilter = [Tipo] });
      if (scelti.Count == 0 || scelti[0].TryGetLocalPath() is not string percorso)
      {
         return null;
      }

      try
      {
         IReadOnlyList<Gradiente> lette = FileSfumature.Leggi(percorso);
         if (lette.Count > 0)
         {
            return (lette, Path.GetFileNameWithoutExtension(percorso));
         }
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
      {
         Log.Warning(ex, "Sfumature non lette da {File}", percorso);
      }

      _ = await ConfermaWindow.Chiedi(finestra, Testo("sfumature.carica.titolo", "Carica sfumature"), Lingua.Istanza.F("sfumature.carica.errore", Path.GetFileName(percorso)));
      return null;
   }

   internal static async Task Scrivi(Window finestra, IReadOnlyList<Gradiente> sfumature, string nome)
   {
      IStorageFile? scelto = await finestra.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
      {
         Title = Testo("sfumature.salva.titolo", "Salva sfumature"),
         SuggestedFileName = string.Concat(nome.Split(Path.GetInvalidFileNameChars())),
         DefaultExtension = FileSfumature.Estensione,
         FileTypeChoices = [Tipo],
         ShowOverwritePrompt = true
      });
      if (scelto?.TryGetLocalPath() is not string percorso)
      {
         return;
      }

      try
      {
         FileSfumature.Scrivi(percorso, sfumature);
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         Log.Warning(ex, "Sfumature non salvate in {File}", percorso);
         _ = await ConfermaWindow.Chiedi(finestra, Testo("sfumature.salva.titolo", "Salva sfumature"), Lingua.Istanza.F("contorno.salva.errore", Path.GetFileName(percorso)));
      }
   }

   private static FilePickerFileType Tipo => new(Testo("sfumature.elenco", "Sfumature") + " (*." + FileSfumature.Estensione + ")") { Patterns = ["*." + FileSfumature.Estensione] };

   private static string Testo(string chiave, string italiano) => Lingua.Istanza.T(chiave, italiano);

   private void Voce_Click(object? sender, RoutedEventArgs e)
   {
      if ((sender as Control)?.DataContext is VoceSfumatura voce)
      {
         Sfumature?.Scegli(voce);
      }
   }

   private void Voce_DoubleTapped(object? sender, TappedEventArgs e) => Scelta?.Invoke();

   private void Gruppo_Click(object? sender, RoutedEventArgs e)
   {
      if ((sender as Control)?.DataContext is CartellaSfumature gruppo)
      {
         Sfumature?.ApriChiudi(gruppo, _conAlt);
      }
   }

   private void NuovoGruppo_Click(object? sender, RoutedEventArgs e) => _ = NuovoGruppo();

   private void Menu_Click(object? sender, RoutedEventArgs e)
   {
      if (Sfumature is not ElencoSfumatureViewModel elenco)
      {
         return;
      }

      MenuComparsa menu = new() { Placement = PlacementMode.BottomEdgeAlignedRight };
      Voce(menu, Testo("sfumature.nuova.voce", "Nuova sfumatura…"), Nuova);
      Voce(menu, Testo("sfumature.rinomina", "Rinomina sfumatura…"), () => Rinomina(elenco.Voce), elenco.Voce is not null);
      Voce(menu, Testo("sfumature.elimina", "Elimina sfumatura"), () => Elimina(elenco.Voce), elenco.Voce is not null);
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
      Voce(menu, Testo("sfumature.carica.voce", "Carica sfumature…"), Carica);
      Voce(menu, Testo("sfumature.salva.voce", "Salva tutte le sfumature…"), () => Con((x, finestra) => Scrivi(finestra, [.. x.Voci.Select(v => v.Gradiente)], Testo("sfumature.elenco", "Sfumature"))), elenco.Voci.Any());
      menu.Items.Add(new Separator());
      Voce(menu, Testo("sfumature.incluse", "Aggiungi quelle incluse che mancano"), () =>
      {
         _ = elenco.AggiungiIncluse();
         return Task.CompletedTask;
      }, !elenco.Originale);
      Voce(menu, Testo("sfumature.ripristina", "Ripristina sfumature…"), Ripristina, !elenco.Originale);
      menu.ShowAt(Menu);
   }

   private static void Voce(MenuFlyout menu, string testo, Func<Task> azione, bool attiva = true)
   {
      MenuItem voce = new() { Header = testo, IsEnabled = attiva };
      voce.Click += (_, _) => _ = azione();
      menu.Items.Add(voce);
   }

   private void Voce_ContextRequested(object? sender, ContextRequestedEventArgs e)
   {
      if (sender is not Control { DataContext: VoceSfumatura voce } posto || Sfumature is not ElencoSfumatureViewModel elenco)
      {
         return;
      }

      MenuComparsa menu = new() { Placement = PlacementMode.Pointer };
      Voce(menu, Testo("sfumature.rinomina", "Rinomina sfumatura…"), () => Rinomina(voce));
      Voce(menu, Testo("sfumature.elimina", "Elimina sfumatura"), () => Elimina(voce));
      MenuItem sposta = new() { Header = Testo("sfumature.sposta", "Sposta nel gruppo"), IsEnabled = elenco.Gruppi.Count > 1 };
      foreach (CartellaSfumature gruppo in elenco.Gruppi.Where(g => g != elenco.GruppoDi(voce)))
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
      Voce(menu, Testo("sfumature.salvaUna", "Salva sfumatura…"), () => Con((_, finestra) => Scrivi(finestra, [voce.Gradiente], voce.Nome)));
      menu.ShowAt(posto, showAtPointer: true);
      e.Handled = true;
   }

   private void Gruppo_ContextRequested(object? sender, ContextRequestedEventArgs e)
   {
      if (sender is not Control { DataContext: CartellaSfumature gruppo } posto)
      {
         return;
      }

      MenuComparsa menu = new() { Placement = PlacementMode.Pointer };
      Voce(menu, Testo("sfumature.gruppo.rinomina", "Rinomina gruppo…"), () => Con(async (elenco, finestra) =>
      {
         if (await NomeSfumaturaWindow.Chiedi(finestra, Testo("sfumature.gruppo.rinomina.titolo", "Rinomina gruppo"), gruppo.Titolo) is string nome)
         {
            elenco.Rinomina(gruppo, nome);
         }
      }));
      Voce(menu, Testo("sfumature.gruppo.elimina", "Elimina gruppo"), () => Con(async (elenco, finestra) =>
      {
         if (gruppo.Voci.Count == 0 || await ConfermaWindow.Chiedi(finestra, Testo("sfumature.gruppo.elimina", "Elimina gruppo"), Lingua.Istanza.F("sfumature.gruppo.elimina.domanda", gruppo.Titolo, gruppo.Voci.Count)))
         {
            elenco.Elimina(gruppo);
         }
      }));
      menu.Items.Add(new Separator());
      Voce(menu, Testo("sfumature.gruppo.salva", "Salva gruppo…"), () => Con((_, finestra) => Scrivi(finestra, [.. gruppo.Voci.Select(v => v.Gradiente)], gruppo.Titolo)), gruppo.Voci.Count > 0);
      Voce(menu, Testo("sfumature.gruppo.nuovo.voce", "Nuovo gruppo…"), NuovoGruppo);
      menu.ShowAt(posto, showAtPointer: true);
      e.Handled = true;
   }

   //Le frecce passano da una sfumatura all'altra e la scelgono; su e giù vanno alla riga accanto
   private void Tasti(object? sender, KeyEventArgs e)
   {
      _conAlt = false;
      if (e.Key == Key.Down && Cerca.IsKeyboardFocusWithin && Bottoni().FirstOrDefault() is Button { DataContext: VoceSfumatura trovata } primo)
      {
         _ = primo.Focus(NavigationMethod.Directional);
         Sfumature?.Scegli(trovata);
         e.Handled = true;
         return;
      }

      if ((e.Source as Visual)?.FindAncestorOfType<Button>(includeSelf: true) is not Button { DataContext: VoceSfumatura voce } qui)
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
      if (nuovo?.DataContext is VoceSfumatura scelta)
      {
         _ = nuovo.Focus(NavigationMethod.Directional);
         nuovo.BringIntoView();
         Sfumature?.Scegli(scelta);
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

   private List<Button> Bottoni() => [.. Gruppi.GetVisualDescendants().OfType<Button>().Where(b => b.DataContext is VoceSfumatura && b.IsEffectivelyVisible)];

   private Task Rinomina(VoceSfumatura? voce) => Con(async (elenco, finestra) =>
   {
      if (voce is not null && await NomeSfumaturaWindow.Chiedi(finestra, Testo("sfumature.rinomina.titolo", "Rinomina sfumatura"), voce.Nome, voce.Gradiente) is string nome)
      {
         elenco.Rinomina(voce, nome);
      }
   });

   //Una inclusa si riprende dal menu; una fatta dall'utente no, quindi si chiede
   private Task Elimina(VoceSfumatura? voce) => voce is null ? Task.CompletedTask : Con(async (elenco, finestra) =>
   {
      if (GradientiInclusi.Testo(voce.Gradiente.Nome) is not null
         || await ConfermaWindow.Chiedi(finestra, Testo("sfumature.elimina", "Elimina sfumatura"), Lingua.Istanza.F("sfumature.elimina.domanda", voce.Nome)))
      {
         //Chi usa la tastiera va avanti da quella accanto
         List<Button> tutti = Bottoni();
         int posto = tutti.FindIndex(b => b.DataContext == voce);
         VoceSfumatura? accanto = (tutti.ElementAtOrDefault(posto + 1) ?? tutti.ElementAtOrDefault(posto - 1))?.DataContext as VoceSfumatura;
         elenco.Elimina(voce);
         Dispatcher.UIThread.Post(() => Bottoni().Find(b => b.DataContext == accanto)?.Focus(), DispatcherPriority.Loaded);
      }
   });

   private Task NuovoGruppo() => Con(async (elenco, finestra) =>
   {
      if (await NomeSfumaturaWindow.Chiedi(finestra, Testo("sfumature.gruppo.nuovo.titolo", "Nuovo gruppo"), Testo("sfumature.gruppo.nuovo", "Gruppo")) is string nome)
      {
         _ = elenco.NuovoGruppo(nome);
         Dispatcher.UIThread.Post(Scorri.ScrollToEnd, DispatcherPriority.Loaded);
      }
   });

   private async Task Con(Func<ElencoSfumatureViewModel, Window, Task> azione)
   {
      if (Sfumature is ElencoSfumatureViewModel elenco && (Proprietaria ?? TopLevel.GetTopLevel(this) as Window) is Window finestra)
      {
         await azione(elenco, finestra);
         Finito?.Invoke();
      }
   }
}
