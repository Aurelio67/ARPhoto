using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

namespace ARPhoto.Servizi.Aggiornamenti;

/// <summary>
/// La sostituzione del programma, fatta dalla versione nuova avviata senza finestra dalla sua cartella di preparazione:
/// aspetta che la vecchia si chiuda, mette da parte i suoi file, copia i propri e riapre ARPhoto.
/// Se la versione nuova non arriva ad aprire la finestra, tornano i file di prima.
/// </summary>
/// <remarks>
/// Gli argomenti li scrive la versione vecchia e li legge quella nuova: ordine e significato non vanno cambiati,
/// altrimenti chi ha già ARPhoto non riesce più ad aggiornarsi.
/// </remarks>
public static class Installatore
{
   /// <summary>Primo argomento della riga di comando che avvia l'installazione</summary>
   public const string Comando = "--installa-aggiornamento";

   //Variabili d'ambiente per il programma riaperto: file da creare quando la finestra è aperta, versione che non è riuscita
   private const string _variabileAvviata = "ARPHOTO_AVVIATA";
   private const string _variabileFallita = "ARPHOTO_NON_INSTALLATA";

   private const string _nuovo = ".nuovo";
   private const string _precedente = ".precedente";

   /// <summary>Riga di comando per la versione nuova</summary>
   public static IEnumerable<string> Argomenti(string programma, int processo, Version versione, bool riavvia, IEnumerable<string> file) =>
      [Comando, programma, processo.ToString(CultureInfo.InvariantCulture), versione.ToString(), riavvia ? "riavvia" : "chiudi", .. file];

   /// <summary>Installa e, se richiesto, riapre ARPhoto</summary>
   public static int Esegui(string[] argomenti)
   {
      if (argomenti.Length < 5 || !int.TryParse(argomenti[2], NumberStyles.None, CultureInfo.InvariantCulture, out int processo))
      {
         return 2;
      }

      (string programma, string versione, bool riavvia, string[] file) = (argomenti[1], argomenti[3], argomenti[4] == "riavvia", argomenti[5..]);
      string destinazione = Path.GetDirectoryName(programma)!;
      string registro = OperatingSystem.IsLinux() ? Sistema.CartellaDati : destinazione;
      Log.Logger = new LoggerConfiguration().WriteTo.File(Path.Combine(registro, "Logs", "Aggiornamento.log"), fileSizeLimitBytes: 1024 * 1024).CreateLogger();
      try
      {
         return Installa(programma, processo, versione, riavvia, file);
      }
      catch (Exception ex)
      {
         Log.Fatal(ex, "Installazione della versione {Versione} interrotta", versione);
         return 1;
      }
      finally
      {
         Log.CloseAndFlush();
      }
   }

   private static int Installa(string programma, int processo, string versione, bool riavvia, string[] file)
   {
      if (!AspettaChiusura(processo))
      {
         Log.Error("ARPhoto non si è chiuso: la versione {Versione} non si installa", versione);
         return 1;
      }

      List<(string Origine, string Destinazione)> copie = Copie(programma);
      //I file già messi da parte: solo questi si ripristinano (un vecchio .precedente rimasto lì non c'entra)
      List<string> spostati = [];
      try
      {
         Sostituisci(copie, spostati);
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         Log.Error(ex, "Versione {Versione} non installata: tornano i file di prima", versione);
         Ripristina(copie, spostati);
         if (riavvia)
         {
            using Process? vecchia = Avvia(programma, file, _variabileFallita, versione);
         }

         return 1;
      }

      Log.Information("Installata la versione {Versione} in {Programma}", versione, programma);
      if (!riavvia || SiApre(programma, file))
      {
         return 0;
      }

      Log.Error("La versione {Versione} non si è aperta: tornano i file di prima", versione);
      Ripristina(copie, spostati);
      using Process? prima = Avvia(programma, file, _variabileFallita, versione);
      return 1;
   }

   //Windows: tutti i file del pacchetto (exe, impostazioni del registro, licenze). Linux: il solo AppImage
   private static List<(string Origine, string Destinazione)> Copie(string programma)
   {
      if (OperatingSystem.IsLinux())
      {
         return [(Environment.GetEnvironmentVariable("APPIMAGE")!, programma)];
      }

      string origine = AppContext.BaseDirectory;
      string destinazione = Path.GetDirectoryName(programma)!;
      string exe = Environment.ProcessPath!;
      return [.. Directory.EnumerateFiles(origine, "*", SearchOption.AllDirectories)
         .Select(f => (f, Sistema.Percorsi.Equals(f, exe) ? programma : Path.Combine(destinazione, Path.GetRelativePath(origine, f))))];
   }

   //Prima si copia tutto accanto (la parte lenta, che può fallire per lo spazio), poi si scambiano i nomi
   private static void Sostituisci(List<(string Origine, string Destinazione)> copie, List<string> spostati)
   {
      foreach ((string origine, string destinazione) in copie)
      {
         _ = Directory.CreateDirectory(Path.GetDirectoryName(destinazione)!);
         File.Delete(destinazione + _precedente);
         File.Copy(origine, destinazione + _nuovo, overwrite: true);
      }

      foreach ((_, string destinazione) in copie)
      {
         if (File.Exists(destinazione))
         {
            Riprova(() => File.Move(destinazione, destinazione + _precedente));
            spostati.Add(destinazione);
         }

         Riprova(() => File.Move(destinazione + _nuovo, destinazione));
      }
   }

   private static void Ripristina(List<(string Origine, string Destinazione)> copie, List<string> spostati)
   {
      foreach ((_, string destinazione) in copie)
      {
         try
         {
            File.Delete(destinazione + _nuovo);
            if (spostati.Contains(destinazione))
            {
               Riprova(() => File.Move(destinazione + _precedente, destinazione, overwrite: true));
            }
         }
         catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
         {
            Log.Error(ex, "Non ripristinato {File}", destinazione);
         }
      }
   }

   //Un antivirus può tenere occupato per qualche istante un file appena scritto o appena chiuso
   private static void Riprova(Action azione)
   {
      for (int tentativo = 1; ; tentativo++)
      {
         try
         {
            azione();
            return;
         }
         catch (Exception ex) when (tentativo < 20 && (ex is IOException or UnauthorizedAccessException))
         {
            Thread.Sleep(500);
         }
      }
   }

   private static bool AspettaChiusura(int processo)
   {
      try
      {
         using Process vecchio = Process.GetProcessById(processo);
         return vecchio.WaitForExit(TimeSpan.FromSeconds(60));
      }
      catch (ArgumentException)
      {
         //Già chiuso
         return true;
      }
   }

   //Aspetta che la versione nuova apra la finestra; false se si chiude prima. Se è solo lenta, la si lascia fare
   private static bool SiApre(string programma, string[] file)
   {
      string segnale = Path.Combine(Directory.CreateDirectory(AggiornamentiService.Cartella).FullName, "avviata");
      File.Delete(segnale);
      using Process? nuova = Avvia(programma, file, _variabileAvviata, segnale);
      if (nuova is null)
      {
         return false;
      }

      for (Stopwatch tempo = Stopwatch.StartNew(); tempo.Elapsed < TimeSpan.FromSeconds(90);)
      {
         if (File.Exists(segnale))
         {
            return true;
         }

         if (nuova.WaitForExit(200))
         {
            return File.Exists(segnale);
         }
      }

      return true;
   }

   /// <summary>
   /// Un AppImage aperto senza FUSE si estrae in una cartella temporanea, uguale per i file uguali, e la cancella quando si chiude:
   /// chi installa e il programma riaperto sono lo stesso file, quindi ognuno ha la sua. Il modo senza FUSE vale anche per loro.
   /// </summary>
   public static void SenzaFuse(ProcessStartInfo avvio, string temporanea)
   {
      if (Environment.GetEnvironmentVariable("APPDIR")?.Contains("appimage_extracted_", StringComparison.Ordinal) == true)
      {
         avvio.Environment["APPIMAGE_EXTRACT_AND_RUN"] = "1";
         avvio.Environment["TMPDIR"] = temporanea;
      }
   }

   private static Process? Avvia(string programma, string[] file, string variabile, string valore)
   {
      ProcessStartInfo avvio = new(programma) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(programma) };
      foreach (string f in file)
      {
         avvio.ArgumentList.Add(f);
      }

      avvio.Environment[variabile] = valore;
      SenzaFuse(avvio, Path.Combine(Path.GetTempPath(), "arphoto"));
      try
      {
         return Process.Start(avvio);
      }
      catch (Win32Exception ex)
      {
         Log.Error(ex, "Non avviato {Programma}", programma);
         return null;
      }
   }

   /// <summary>
   /// Alla prima finestra aperta: dice a chi ha installato che va tutto bene, poi toglie i file della versione precedente
   /// e quelli scaricati che non servono più. Restituisce la versione che non è stato possibile installare, se c'è.
   /// </summary>
   public static string? FinestraAperta()
   {
      if (Environment.GetEnvironmentVariable(_variabileAvviata) is { Length: > 0 } segnale)
      {
         Environment.SetEnvironmentVariable(_variabileAvviata, null);
         try
         {
            File.WriteAllText(segnale, string.Empty);
         }
         catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
         {
            Log.Warning(ex, "Avvio riuscito non segnalato");
         }
      }

      if (AggiornamentiService.Programma is string programma)
      {
         _ = Task.Run(() => Pulisci(programma));
      }

      string? fallita = Environment.GetEnvironmentVariable(_variabileFallita);
      Environment.SetEnvironmentVariable(_variabileFallita, null);
      return string.IsNullOrEmpty(fallita) ? null : fallita;
   }

   private static async Task Pulisci(string programma)
   {
      //Chi ha installato deve prima vedere il segnale e chiudersi: gira dalla cartella da cancellare
      for (int tentativo = 0; tentativo < 5; tentativo++)
      {
         await Task.Delay(TimeSpan.FromSeconds(3));
         try
         {
            if (Directory.Exists(AggiornamentiService.Cartella))
            {
               File.Delete(Path.Combine(AggiornamentiService.Cartella, "avviata"));
               foreach (string cartella in Directory.EnumerateDirectories(AggiornamentiService.Cartella).ToList())
               {
                  if (Version.TryParse(Path.GetFileName(cartella), out Version? versione) && versione <= AggiornamentiService.Attuale)
                  {
                     Directory.Delete(cartella, recursive: true);
                  }
               }
            }

            if (OperatingSystem.IsLinux())
            {
               File.Delete(programma + _precedente);
               return;
            }

            //Solo i file del pacchetto: accanto all'exe e nella cartella Licenze
            string principale = Path.GetDirectoryName(programma)!;
            string licenze = Path.Combine(principale, "Licenze");
            foreach (string cartella in new[] { principale, licenze }.Where(Directory.Exists))
            {
               foreach (string file in Directory.EnumerateFiles(cartella, "*" + _precedente).ToList())
               {
                  File.Delete(file);
               }
            }

            return;
         }
         catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
         {
            Log.Debug(ex, "File dell'aggiornamento ancora occupati");
         }
      }
   }
}
