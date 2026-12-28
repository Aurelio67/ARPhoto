using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using ARPhoto.ViewModels;
using Serilog;

namespace ARPhoto.Views;

/// <summary>L'elenco degli stili: nel pannello Stili, nella finestra Stile livello e in quella dove si mette in ordine. Uno stile si dà con un clic, o trascinandolo su un livello</summary>
public sealed class ElencoStiliView : ElencoGruppiView
{
   //Attraversando l'elenco non si prova ogni stile che si tocca: solo quello su cui ci si ferma
   private readonly DispatcherTimer _attesa = new() { Interval = TimeSpan.FromMilliseconds(120) };
   private VoceElenco? _sopra;

   //Dato uno stile, i recenti cambiano ordine e sotto il puntatore fermo ne arriva un altro: si prova solo quando il puntatore si muove
   private Point? _datoQui;

   public ElencoStiliView()
   {
      _attesa.Tick += (_, _) =>
      {
         _attesa.Stop();
         Stili?.Prova(_sopra);
      };
      DetachedFromVisualTree += (_, _) => Sopra(null);
      AddHandler(KeyDownEvent, (_, _) => _datoQui = null, RoutingStrategies.Tunnel, handledEventsToo: true);
      AddHandler(PointerReleasedEvent, (_, e) => _datoQui = e.GetPosition(this), RoutingStrategies.Tunnel, handledEventsToo: true);
      AddHandler(PointerMovedEvent, (_, e) =>
      {
         if (_datoQui is Point qui && Point.Distance(qui, e.GetPosition(this)) > 4)
         {
            _datoQui = null;
            _attesa.Stop();
            if (_sopra is not null)
            {
               _attesa.Start();
            }
         }
      }, RoutingStrategies.Tunnel, handledEventsToo: true);
   }

   private ElencoStiliViewModel? Stili => DataContext as ElencoStiliViewModel;

   protected override async Task<VoceElenco?> Crea(ElencoGruppiViewModel elenco, Window finestra) =>
      await NuovoStileWindow.Chiedi(finestra, (ElencoStiliViewModel)elenco) is StilePronto stile ? new VoceStilePronto(stile) : null;

   //Il nome si è già scelto nella finestra Nuovo stile
   protected override Task Aggiungi(ElencoGruppiViewModel elenco, Window finestra, VoceElenco nuova)
   {
      Aggiungi(elenco, nuova, nuova.Nome);
      VaiAllaScelta();
      return Task.CompletedTask;
   }

   protected override void Aggiungi(ElencoGruppiViewModel elenco, VoceElenco voce, string nome) => ((ElencoStiliViewModel)elenco).Aggiungi(((VoceStilePronto)voce).Stile with { Nome = nome });

   protected override Control Miniatura(VoceElenco voce) => new MiniaturaStile
   {
      Stile = ((VoceStilePronto)voce).Stile, [!MiniaturaStile.BordoProperty] = Application.Current!.GetResourceObservable("SemiColorBorder").ToBinding()
   };

   protected override void AltreViste(MenuFlyout menu)
   {
      if (Stili is not ElencoStiliViewModel elenco)
      {
         return;
      }

      menu.Items.Add(new Separator());
      Interruttore(menu, elenco.Testo("mostraRicerca"), elenco.MostraRicerca, si => elenco.MostraRicerca = si);
      Interruttore(menu, elenco.Testo("mostraRecenti"), elenco.MostraRecenti, si => elenco.MostraRecenti = si);
      Interruttore(menu, elenco.Testo("anteprima"), elenco.Anteprima, si => elenco.Anteprima = si);
   }

   protected override void Sopra(VoceElenco? voce)
   {
      if (_sopra == voce)
      {
         return;
      }

      _sopra = voce;
      _attesa.Stop();
      if (voce is null)
      {
         Stili?.Prova(null);
      }
      else if (_datoQui is null)
      {
         _attesa.Start();
      }
   }

   protected override async Task<bool> CaricaFile(ElencoGruppiViewModel elenco, Window finestra)
   {
      string titolo = Lingua.Istanza.T("stili.carica.titolo", "Carica stili");
      if (await Scegli(finestra, titolo, Tipo(NomeElenco, FileStili.Estensione)) is not string percorso)
      {
         return false;
      }

      try
      {
         IReadOnlyList<GruppoStili> letti = await Task.Run(() => FileStili.Leggi(percorso));
         if (letti.Count > 0)
         {
            ((ElencoStiliViewModel)elenco).AggiungiGruppi(letti, Path.GetFileNameWithoutExtension(percorso));
            return true;
         }
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
      {
         Log.Warning(ex, "Stili non letti da {File}", percorso);
      }

      _ = await ConfermaWindow.Chiedi(finestra, titolo, Lingua.Istanza.F("stili.carica.errore", Path.GetFileName(percorso)));
      return false;
   }

   protected override Task SalvaFile(Window finestra, IReadOnlyList<CartellaElenco> gruppi, string nome) => Scrivi(finestra, Lingua.Istanza.T("stili.salva.titolo", "Salva stili"), nome,
      Tipo(NomeElenco, FileStili.Estensione), FileStili.Estensione,
      percorso => FileStili.Scrivi(percorso, [.. gruppi.Select(g => new GruppoStili(g.Nome, [.. g.Voci.OfType<VoceStilePronto>().Select(v => v.Stile)]))]));

   private static string NomeElenco => Lingua.Istanza.T("stili.elenco", "Stili");
}
