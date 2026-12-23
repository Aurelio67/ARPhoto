using Avalonia;
using ARPhoto.Servizi;
using ARPhoto.Servizi.Aggiornamenti;
using ARPhoto.ViewModels;
using ARPhoto.ViewModels.Dock;

namespace ARPhoto;

internal static class Program
{
   [STAThread]
   public static void Main(string[] args)
   {
      //Avviato dalla versione vecchia per prendere il suo posto: niente finestra
      if (args.Length > 0 && args[0] == Installatore.Comando)
      {
         Environment.ExitCode = Installatore.Esegui(args);
         return;
      }

      //I file indicati nella riga di comando partono dalla cartella di chi avvia, prima che cambi qui sotto
      args = [.. args.Select(a => !a.StartsWith("--", StringComparison.Ordinal) && File.Exists(a) ? Path.GetFullPath(a) : a)];

      //Il registro ha un percorso relativo (appsettings.json): parte dalla cartella dei dati, non da quella di chi avvia
      Environment.CurrentDirectory = Sistema.CartellaDati;

      //Host .NET: configurazione (appsettings.json), log Serilog e servizi condivisi
      App.Argomenti = args;
      IHost host = CreaHost(args);
      App.Host = host;
      host.Start();

      //Errori sui thread in sottofondo: il programma si chiude comunque, ma prima l'errore finisce nel log
      AppDomain.CurrentDomain.UnhandledException += (_, e) =>
      {
         Log.Fatal(e.ExceptionObject as Exception, "Errore non gestito su un thread in sottofondo, l'applicazione viene chiusa");
         Log.CloseAndFlush();
      };

      TaskScheduler.UnobservedTaskException += (_, e) =>
      {
         Log.Error(e.Exception, "Errore non letto in un'operazione in sottofondo");
         e.SetObserved();
      };

      try
      {
         Log.Information("Avvio ARPhoto {Versione}", typeof(Program).Assembly.GetName().Version);
         _ = BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
         host.Services.GetRequiredService<AggiornamentiService>().AvviaInstallazione();
      }
      catch (Exception ex)
      {
         Log.Fatal(ex, "Errore non gestito, l'applicazione viene chiusa");
         throw;
      }
      finally
      {
         host.StopAsync().GetAwaiter().GetResult();
         host.Dispose();
         Log.CloseAndFlush();
      }
   }

   /// <summary>Configurazione di Avalonia, usata anche dal previewer XAML dell'IDE</summary>
   public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
      .UsePlatformDetect()
      .WithInterFont()
      .AfterSetup(_ => Avalonia.Logging.Logger.Sink = new LogAvalonia());

   private static IHost CreaHost(string[] args) => Host.CreateDefaultBuilder(args)
      .UseContentRoot(AppContext.BaseDirectory)
      .UseSerilog((context, configuration) => configuration.ReadFrom.Configuration(context.Configuration))
      .ConfigureServices(services =>
      {
         _ = services.AddSingleton<ImpostazioniService>();
         _ = services.AddSingleton<FileRecentiService>();
         _ = services.AddSingleton<AggiornamentiService>();
         _ = services.AddSingleton<AggiornamentiViewModel>();
         _ = services.AddSingleton<ARPhotoDockFactory>();
         _ = services.AddSingleton<MainWindowViewModel>();
      })
      .Build();
}
