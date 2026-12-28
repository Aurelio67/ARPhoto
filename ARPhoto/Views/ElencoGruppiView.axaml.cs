using System.ComponentModel;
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

/// <summary>Le voci di un elenco, o un suo gruppo, mentre si trascinano</summary>
public sealed record VociTrascinate(IReadOnlyList<VoceElenco> Voci, CartellaElenco? Gruppo);

/// <summary>
/// Un elenco in gruppi, delle sfumature, dei pattern o degli stili: un clic o le frecce ne scelgono una; dal menu e con il tasto destro si aggiungono, si rinominano, si spostano, si eliminano,
/// si leggono da un file e si salvano. In quello degli stili le voci si trascinano (<see cref="Portato"/>) e se ne seleziona più di una. Sta nella tendina di un effetto e nella finestra dove si mette in ordine.
/// Chi deriva sa disegnare una voce, farne una nuova e leggere e scrivere i suoi file
/// </summary>
public abstract partial class ElencoGruppiView : UserControl
{
   //Quanto ci si sposta perché un clic diventi un trascinamento
   private const double SogliaTrascinamento = 6;

   //Vicino ai bordi, trascinando, l'elenco scorre
   private const double Bordo = 18;

   /// <summary>Quello che si sta trascinando: solo dentro il programma</summary>
   public static DataFormat<VociTrascinate> Portato { get; } = DataFormat.CreateInProcessFormat<VociTrascinate>("arphoto-voci");

   public static readonly StyledProperty<double> LarghezzaVoceProperty = AvaloniaProperty.Register<ElencoGruppiView, double>(nameof(LarghezzaVoce));

   public static readonly StyledProperty<bool> AdattabileProperty = AvaloniaProperty.Register<ElencoGruppiView, bool>(nameof(Adattabile));

   private bool _conAlt;
   private KeyModifiers _modificatori;
   private (PointerPressedEventArgs Evento, Point Dove, object Cosa)? _premuta;
   private ElencoGruppiViewModel? _ascoltato;

   public ElencoGruppiView()
   {
      InitializeComponent();
      DataTemplates.Add(new FuncDataTemplate<VoceElenco>((voce, _) => Miniatura(voce)));
      AddHandler(KeyDownEvent, Tasti, RoutingStrategies.Tunnel);
      AddHandler(PointerPressedEvent, Premuto, RoutingStrategies.Tunnel, handledEventsToo: true);
      AddHandler(PointerMovedEvent, Mosso, RoutingStrategies.Tunnel, handledEventsToo: true);
      AddHandler(PointerReleasedEvent, (_, _) => _premuta = null, RoutingStrategies.Tunnel, handledEventsToo: true);
      AddHandler(DragDrop.DragOverEvent, Trascinato);
      AddHandler(DragDrop.DragLeaveEvent, (_, _) => Segno.IsVisible = false);
      AddHandler(DragDrop.DropEvent, Lasciato);
      SizeChanged += (_, _) => AggiornaLarghezza();
      //L'elenco degli stili è uno solo e vive quanto il programma: chi non si vede più non lo ascolta
      AttachedToVisualTree += (_, _) => Ascolta(Elencate);
      DetachedFromVisualTree += (_, _) => Ascolta(null);
      DataContextChanged += (_, _) => Ascolta(this.IsAttachedToVisualTree() ? Elencate : null);
   }

   /// <summary>Doppio clic su una voce: la scelta è finita</summary>
   public event Action? Scelta;

   /// <summary>Una finestra aperta da qui si è chiusa: la tendina, che intanto è sparita, può tornare</summary>
   public event Action? Finito;

   /// <summary>La finestra a cui appartengono quelle aperte da qui</summary>
   public Window? Proprietaria { get; set; }

   /// <summary>Con il nome le voci stanno una per riga, altrimenti affiancate</summary>
   public double LarghezzaVoce
   {
      get => GetValue(LarghezzaVoceProperty);
      private set => SetValue(LarghezzaVoceProperty, value);
   }

   /// <summary>L'elenco è largo quanto il suo posto, invece di averne una larghezza sua</summary>
   public bool Adattabile
   {
      get => GetValue(AdattabileProperty);
      set
      {
         SetValue(AdattabileProperty, value);
         Tutto.Width = value ? double.NaN : 306;
      }
   }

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
      if (elenco.PuoCreare && await Crea(elenco, finestra) is VoceElenco nuova)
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

   /// <summary>Altre voci del menu, sotto quelle che cambiano la vista</summary>
   protected virtual void AltreViste(MenuFlyout menu)
   {
   }

   /// <summary>Il puntatore, o le frecce, sono su una voce; null = su nessuna</summary>
   protected virtual void Sopra(VoceElenco? voce)
   {
   }

   /// <summary>Chiede il nome e la aggiunge</summary>
   protected virtual async Task Aggiungi(ElencoGruppiViewModel elenco, Window finestra, VoceElenco nuova)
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
      if ((sender as Control)?.DataContext is not VoceElenco voce || Elencate is not ElencoGruppiViewModel elenco)
      {
         return;
      }

      KeyModifiers tasti = _modificatori;
      _modificatori = KeyModifiers.None;
      if (elenco.Trascinabile && (tasti & (KeyModifiers.Shift | KeyModifiers.Control)) != 0 && elenco.Vera(voce) is VoceElenco vera)
      {
         if (tasti.HasFlag(KeyModifiers.Shift))
         {
            elenco.SelezionaFino(vera);
         }
         else
         {
            elenco.Commuta(vera);
         }

         return;
      }

      elenco.Scegli(voce);
   }

   private void Voce_PointerEntered(object? sender, PointerEventArgs e) => Sopra((sender as Control)?.DataContext as VoceElenco);

   private void Voce_PointerExited(object? sender, PointerEventArgs e) => Sopra(null);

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
      Voce(menu, elenco.Testo("nuova.voce"), Nuova, elenco.PuoCreare);
      if (elenco.Trascinabile)
      {
         Voce(menu, elenco.Testo("gruppo.nuovo.voce"), NuovoGruppo);
      }

      AltreNuove(menu);
      Voce(menu, elenco.Testo("rinomina"), () => Rinomina(elenco.Voce), elenco.Selezionate.Count == 1);
      Voce(menu, elenco.Testo("elimina"), EliminaSelezionate, elenco.Voce is not null);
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

      AltreViste(menu);
      menu.Items.Add(new Separator());
      Voce(menu, elenco.Testo("carica.voce"), Carica);
      if (elenco.Trascinabile)
      {
         Voce(menu, elenco.Testo("salvaUna"), () => SalvaVoci(elenco.Selezionate), elenco.Voce is not null);
      }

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

   protected static void Interruttore(MenuFlyout menu, string testo, bool acceso, Action<bool> cambia)
   {
      MenuItem voce = new() { Header = testo, ToggleType = MenuItemToggleType.CheckBox, IsChecked = acceso };
      voce.Click += (_, _) => cambia(!acceso);
      menu.Items.Add(voce);
   }

   private void Voce_ContextRequested(object? sender, ContextRequestedEventArgs e)
   {
      if (sender is not Control { DataContext: VoceElenco premuta } posto || Elencate is not ElencoGruppiViewModel elenco || elenco.Vera(premuta) is not VoceElenco voce)
      {
         return;
      }

      IReadOnlyList<VoceElenco> voci = [voce];
      if (elenco.Trascinabile)
      {
         elenco.Seleziona(voce);
         voci = elenco.Selezionate;
      }

      MenuComparsa menu = new() { Placement = PlacementMode.Pointer };
      Voce(menu, elenco.Testo("rinomina"), () => Rinomina(voce), voci.Count == 1);
      Voce(menu, elenco.Testo("elimina"), () => Elimina(voci));
      MenuItem sposta = new() { Header = elenco.Testo("sposta"), IsEnabled = elenco.Gruppi.Count > 1 };
      foreach (CartellaElenco gruppo in elenco.Gruppi.Where(g => voci.Any(v => elenco.GruppoDi(v) != g)))
      {
         MenuItem dove = new() { Header = gruppo.Titolo };
         dove.Click += (_, _) =>
         {
            elenco.Sposta(voci, gruppo);
            VaiAllaScelta();
         };
         sposta.Items.Add(dove);
      }

      menu.Items.Add(sposta);
      menu.Items.Add(new Separator());
      Voce(menu, elenco.Testo("salvaUna"), () => SalvaVoci(voci));
      if (elenco.Trascinabile)
      {
         menu.Items.Add(new Separator());
         Voce(menu, elenco.Testo("nuova.voce"), Nuova, elenco.PuoCreare);
         Voce(menu, elenco.Testo("gruppo.nuovo.voce"), NuovoGruppo);
      }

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
      _modificatori = KeyModifiers.None;
      if (e.Key == Key.Down && Cerca.IsKeyboardFocusWithin && Bottoni().FirstOrDefault() is Button { DataContext: VoceElenco trovata } primo)
      {
         _ = primo.Focus(NavigationMethod.Directional);
         Raggiunta(trovata);
         e.Handled = true;
         return;
      }

      if ((e.Source as Visual)?.FindAncestorOfType<Button>(includeSelf: true) is not Button { DataContext: VoceElenco voce } qui)
      {
         return;
      }

      if (e.Key is Key.Delete or Key.F2)
      {
         voce = Elencate?.Vera(voce) ?? voce;
         _ = e.Key == Key.F2 ? Rinomina(voce) : voce.Scelta ? EliminaSelezionate() : Elimina([voce]);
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
         Raggiunta(scelta);
      }

      e.Handled = true;
   }

   //Dare uno stile cambia il documento: con le frecce si prova soltanto, e lo si dà con Invio o la barra spaziatrice
   private void Raggiunta(VoceElenco voce)
   {
      if (Elencate is { Trascinabile: true })
      {
         Sopra(voce);
      }
      else
      {
         Elencate?.Scegli(voce);
      }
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

   /// <summary>Toglie quelle evidenziate</summary>
   public Task EliminaSelezionate() => Elimina(Elencate?.Selezionate ?? []);

   private Task SalvaVoci(IReadOnlyList<VoceElenco> voci) => Con((elenco, finestra) =>
      SalvaFile(finestra, [new CartellaElenco(string.Empty, string.Empty, voci)], voci.Count == 1 ? voci[0].Nome : elenco.Testo("elenco")));

   //Una inclusa si riprende dal menu; una fatta dall'utente no, quindi si chiede
   private Task Elimina(IReadOnlyList<VoceElenco> voci) => voci.Count == 0 ? Task.CompletedTask : Con(async (elenco, finestra) =>
   {
      if (voci.All(v => v.Inclusa)
         || await ConfermaWindow.Chiedi(finestra, elenco.Testo("elimina"), voci.Count == 1 ? elenco.Testo("elimina.domanda", voci[0].Nome) : elenco.Testo("elimina.domande", voci.Count)))
      {
         //Chi usa la tastiera va avanti da quella accanto
         List<Button> tutti = Bottoni();
         int posto = tutti.FindLastIndex(b => b.DataContext is VoceElenco v && voci.Contains(v));
         VoceElenco? accanto = (tutti.ElementAtOrDefault(posto + 1) ?? tutti.Take(Math.Max(posto, 0)).LastOrDefault(b => b.DataContext is VoceElenco v && !voci.Contains(v)))?.DataContext as VoceElenco;
         elenco.Elimina(voci);
         Dispatcher.UIThread.Post(() => Bottoni().Find(b => b.DataContext == accanto)?.Focus(), DispatcherPriority.Loaded);
      }
   });

   //Con più voci evidenziate il gruppo nasce con loro
   private Task NuovoGruppo() => Con(async (elenco, finestra) =>
   {
      IReadOnlyList<VoceElenco> insieme = elenco.Selezionate.Count > 1 ? elenco.Selezionate : [];
      if (await NomeVoceWindow.Chiedi(finestra, elenco.Testo("gruppo.nuovo.titolo"), elenco.Testo("gruppo.nuovo")) is string nome)
      {
         CartellaElenco nuovo = elenco.NuovoGruppo(nome);
         if (insieme.Count > 0)
         {
            elenco.Sposta(insieme, nuovo);
         }

         Dispatcher.UIThread.Post(Scorri.ScrollToEnd, DispatcherPriority.Loaded);
      }
   });

   #region Trascinamento

   private void Premuto(object? sender, PointerPressedEventArgs e)
   {
      _modificatori = e.KeyModifiers;
      _conAlt = e.KeyModifiers.HasFlag(KeyModifiers.Alt);
      _premuta = Elencate is { Trascinabile: true } && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed
         && (e.Source as Visual)?.FindAncestorOfType<Button>(includeSelf: true)?.DataContext is object cosa and (VoceElenco or CartellaElenco) ? (e, e.GetPosition(this), cosa) : null;
   }

   private void Mosso(object? sender, PointerEventArgs e)
   {
      if (_premuta is not { } premuta || Elencate is not ElencoGruppiViewModel elenco)
      {
         return;
      }

      Point spostamento = e.GetPosition(this) - premuta.Dove;
      if (Math.Max(Math.Abs(spostamento.X), Math.Abs(spostamento.Y)) < SogliaTrascinamento)
      {
         return;
      }

      _premuta = null;
      Sopra(null);
      VociTrascinate portate = premuta.Cosa is VoceElenco voce
         ? new(voce.Scelta ? elenco.Selezionate : [voce], null)
         : new([], (CartellaElenco)premuta.Cosa);
      //Il pulsante lascia il puntatore, così il clic non arriva
      e.Pointer.Capture(null);
      DataTransfer dati = new();
      dati.Add(DataTransferItem.Create(Portato, portate));
      _ = DragDrop.DoDragDropAsync(premuta.Evento, dati, DragDropEffects.Copy | DragDropEffects.Move);
   }

   private void Trascinato(object? sender, DragEventArgs e)
   {
      if (Elencate is not { Trascinabile: true } || e.DataTransfer.TryGetValue(Portato) is not VociTrascinate portate)
      {
         return;
      }

      e.Handled = true;
      double y = e.GetPosition(Scorri).Y;
      if (y < Bordo)
      {
         Scorri.LineUp();
      }
      else if (y > Scorri.Bounds.Height - Bordo)
      {
         Scorri.LineDown();
      }

      Arrivo? arrivo = Dove(portate, e);
      e.DragEffects = arrivo is null ? DragDropEffects.None : DragDropEffects.Move;
      Segno.IsVisible = arrivo is not null;
      if (arrivo is not null)
      {
         (Segno.Width, Segno.Height) = (Math.Max(2, arrivo.Segno.Width), Math.Max(2, arrivo.Segno.Height));
         Canvas.SetLeft(Segno, arrivo.Segno.X);
         Canvas.SetTop(Segno, arrivo.Segno.Y);
      }
   }

   private void Lasciato(object? sender, DragEventArgs e)
   {
      Segno.IsVisible = false;
      if (Elencate is not { Trascinabile: true } elenco || e.DataTransfer.TryGetValue(Portato) is not VociTrascinate portate)
      {
         return;
      }

      e.Handled = true;
      if (Dove(portate, e) is not Arrivo arrivo)
      {
         return;
      }

      if (portate.Gruppo is CartellaElenco gruppo)
      {
         elenco.Sposta(gruppo, arrivo.Posto);
      }
      else
      {
         //Una dei recenti sposta la sua voce nell'elenco
         elenco.Sposta([.. portate.Voci.Select(elenco.Vera).OfType<VoceElenco>()], arrivo.Gruppo!, arrivo.Posto);
      }
   }

   //Dove finirebbe quello che si trascina, e la riga che lo mostra
   private sealed record Arrivo(CartellaElenco? Gruppo, int Posto, Rect Segno);

   //Una voce va prima o dopo quella sotto il puntatore, o in fondo al gruppo di cui si tocca il nome; un gruppo va prima o dopo un altro
   private Arrivo? Dove(VociTrascinate portate, DragEventArgs e)
   {
      if (Elencate is not ElencoGruppiViewModel elenco)
      {
         return null;
      }

      Point qui = e.GetPosition(Scorri);
      List<(Button Bottone, Rect Posto)> visti =
      [
         .. Gruppi.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && b.DataContext is VoceElenco or CartellaElenco)
            .Select(b => (b, new Rect(b.TranslatePoint(default, Scorri) ?? default, b.Bounds.Size)))
      ];
      if (portate.Gruppo is not null)
      {
         List<(Button Bottone, Rect Posto)> nomi = [.. visti.Where(v => v.Bottone.DataContext is CartellaElenco)];
         int prima = nomi.FindIndex(n => qui.Y < n.Posto.Center.Y);
         return nomi.Count == 0 ? null
            : prima >= 0 ? new(null, elenco.Gruppi.IndexOf((CartellaElenco)nomi[prima].Bottone.DataContext!), new Rect(0, nomi[prima].Posto.Y, nomi[prima].Posto.Width, 2))
            : new(null, elenco.Gruppi.Count, new Rect(0, visti.Max(v => v.Posto.Bottom), nomi[0].Posto.Width, 2));
      }

      //Nello spazio fra due voci vale quella più vicina della stessa riga
      (Button Bottone, Rect Posto) sotto = visti.Where(v => qui.Y >= v.Posto.Y && qui.Y < v.Posto.Bottom).OrderBy(v => Math.Max(0, Math.Max(v.Posto.X - qui.X, qui.X - v.Posto.Right))).FirstOrDefault();
      if (sotto.Bottone?.DataContext is CartellaElenco gruppo)
      {
         return new(gruppo, int.MaxValue, new Rect(0, sotto.Posto.Bottom - 2, sotto.Posto.Width, 2));
      }

      if (sotto.Bottone?.DataContext is not VoceElenco voce || elenco.GruppoDi(voce) is not CartellaElenco suo)
      {
         return null;
      }

      bool dopo = elenco.ConNome ? qui.Y > sotto.Posto.Center.Y : qui.X > sotto.Posto.Center.X;
      return new(suo, suo.Voci.IndexOf(voce) + (dopo ? 1 : 0),
         elenco.ConNome ? new Rect(sotto.Posto.X, dopo ? sotto.Posto.Bottom - 1 : sotto.Posto.Y - 1, sotto.Posto.Width, 2) : new Rect(dopo ? sotto.Posto.Right - 1 : sotto.Posto.X - 1, sotto.Posto.Y, 2, sotto.Posto.Height));
   }

   #endregion

   private void Ascolta(ElencoGruppiViewModel? elenco)
   {
      if (_ascoltato is not null)
      {
         _ascoltato.PropertyChanged -= Elenco_PropertyChanged;
      }

      _ascoltato = elenco;
      if (elenco is not null)
      {
         elenco.PropertyChanged += Elenco_PropertyChanged;
         DragDrop.SetAllowDrop(this, elenco.Trascinabile);
      }

      AggiornaLarghezza();
   }

   private void Elenco_PropertyChanged(object? sender, PropertyChangedEventArgs e) => AggiornaLarghezza();

   private void AggiornaLarghezza()
   {
      if (Elencate is ElencoGruppiViewModel elenco)
      {
         LarghezzaVoce = !elenco.ConNome ? elenco.Lato : Adattabile ? Math.Max(elenco.Lato, Bounds.Width - 44) : 262;
      }
   }

   protected async Task Con(Func<ElencoGruppiViewModel, Window, Task> azione)
   {
      if (Elencate is ElencoGruppiViewModel elenco && (Proprietaria ?? TopLevel.GetTopLevel(this) as Window) is Window finestra)
      {
         await azione(elenco, finestra);
         Finito?.Invoke();
      }
   }
}
