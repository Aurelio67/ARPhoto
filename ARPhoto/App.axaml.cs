using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using ARPhoto.Localizzazione;
using ARPhoto.Servizi;
using ARPhoto.ViewModels;
using ARPhoto.ViewModels.Dock;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;
using ARPhoto.Views;

namespace ARPhoto;

public partial class App : Application
{
   /// <summary>Host .NET creato in Program: servizi, configurazione e log</summary>
   public static IHost? Host { get; set; }

   /// <summary>Argomenti della riga di comando</summary>
   public static IReadOnlyList<string> Argomenti { get; set; } = [];

   public static IServiceProvider Services => Host?.Services ?? throw new InvalidOperationException("Host non inizializzato");

   public override void Initialize()
   {
      AvaloniaXamlLoader.Load(this);
   }

   public override void OnFrameworkInitializationCompleted()
   {
      //Il previewer XAML dell'IDE non passa da Program.Main: nessun Host, nessuna finestra
      if (Host != null && ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
      {
         Avalonia.Threading.Dispatcher.UIThread.UnhandledException += (_, e) =>
         {
            Log.Error(e.Exception, "Errore non gestito nell'interfaccia");

            //Un errore interno dei pannelli agganciabili (es. trascinando una scheda) non deve chiudere l'applicazione
            if (e.Exception.StackTrace?.Contains(" Dock.", StringComparison.Ordinal) == true)
            {
               e.Handled = true;
            }
         };

         InvioConferma.Attiva();

         //Lingua e tema dell'ultima sessione (la prima volta: lingua di Windows)
         Impostazioni impostazioni = Services.GetRequiredService<ImpostazioniService>().Impostazioni;
         Lingua.Istanza.Imposta(string.IsNullOrEmpty(impostazioni.Lingua) ? Lingua.Istanza.LinguaDelSistema() : impostazioni.Lingua);
         RequestedThemeVariant = impostazioni.TemaScuro ? ThemeVariant.Dark : ThemeVariant.Light;

         //Testi dei pannelli agganciabili (Dock): seguono la lingua anche loro
         TraduciTestiDock();
         Lingua.Istanza.Cambiata += TraduciTestiDock;

         //ARPhoto.exe --esporta-lingua en: salva i testi da tradurre e si chiude, senza aprire la finestra
         int esporta = Argomenti.ToList().IndexOf("--esporta-lingua");
         if (esporta >= 0)
         {
            string codice = esporta + 1 < Argomenti.Count ? Argomenti[esporta + 1] : "en";
            Log.Information("Testi da tradurre salvati in {File}", EsportaTestiDaTradurre(codice));
            Avalonia.Threading.Dispatcher.UIThread.Post(() => desktop.Shutdown());
         }
         else
         {
            MainWindowViewModel finestra = Services.GetRequiredService<MainWindowViewModel>();
            desktop.MainWindow = new MainWindow { DataContext = finestra };

            //Il sistema chiede di chiudere (su Linux SIGTERM, anche all'uscita dalla sessione): la finestra si chiude come con la X
            _ = Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping.Register(
               () => Avalonia.Threading.Dispatcher.UIThread.Post(() => desktop.MainWindow?.Close()));

            //ARPhoto.exe foto.jpg altra.png (anche "Apri con" di Esplora file): i file si aprono appena la finestra è pronta
            string[] file = [.. Argomenti.Where(a => !a.StartsWith("--", StringComparison.Ordinal) && File.Exists(a))];
            if (file.Length > 0)
            {
               desktop.MainWindow.Opened += (_, _) => _ = finestra.ApriFile(file);
            }
         }
      }

      base.OnFrameworkInitializationCompleted();
   }

   /// <summary>Salva in Lingue\CODICE.da-tradurre.json i testi che la lingua non ha ancora; restituisce il percorso</summary>
   public static string EsportaTestiDaTradurre(string codice)
   {
      //Il ViewModel crea la disposizione dei pannelli: senza, i loro testi non ci sarebbero
      MainWindowViewModel vm = Services.GetRequiredService<MainWindowViewModel>();
      ARPhotoDockFactory factory = Services.GetRequiredService<ARPhotoDockFactory>();
      SortedDictionary<string, string> tutti = EsportaTesti.Tutti(factory.Pannelli, TestiDockItaliani());
      foreach (PredefinitoDocumento predefinito in PredefinitiDocumento.Tutti)
      {
         tutti[predefinito.Chiave] = predefinito.NomeBase ?? string.Empty;
      }

      return EsportaTesti.SalvaMancanti(codice, tutti);
   }

   /// <summary>Dizionario DockItaliano.axaml: il compilatore XAML mette al posto del ResourceInclude il dizionario già caricato</summary>
   private static IResourceDictionary? TestiDockItaliani() =>
      Current?.Resources.MergedDictionaries.FirstOrDefault() switch
      {
         ResourceInclude include => include.Loaded as IResourceDictionary,
         IResourceDictionary dizionario => dizionario,
         _ => null
      };

   /// <summary>Le risorse dell'applicazione hanno la precedenza su quelle del dizionario italiano incluso</summary>
   private void TraduciTestiDock()
   {
      if (TestiDockItaliani() is not IResourceDictionary italiani)
      {
         return;
      }

      foreach ((string chiave, string testo) in EsportaTesti.Stringhe(italiani))
      {
         Resources[chiave] = Lingua.Istanza.T("dock." + chiave, testo);
      }
   }
}
