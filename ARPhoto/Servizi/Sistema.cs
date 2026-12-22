using System.ComponentModel;
using System.Diagnostics;

namespace ARPhoto.Servizi;

/// <summary>Quello che cambia fra Windows e Linux: percorsi, cartelle dell'utente, gestore di file</summary>
public static class Sistema
{
   /// <summary>Confronto fra percorsi: su Linux Foto.png e foto.png sono due file diversi</summary>
   public static StringComparer Percorsi { get; } = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;

   /// <summary>
   /// Cartella di ARPhoto fra quelle dell'utente. Con Create la cartella madre nasce se manca:
   /// su Linux, senza ~/.config, il percorso sarebbe vuoto e le impostazioni finirebbero accanto al programma.
   /// </summary>
   public static string CartellaUtente(Environment.SpecialFolder cartella) => Path.Combine(
      Environment.GetFolderPath(cartella, Environment.SpecialFolderOption.Create), "ARPhoto");

   /// <summary>
   /// Dove stanno il registro (Logs) e le lingue aggiunte (Lingue): accanto all'exe su Windows;
   /// su Linux in ~/.local/share/ARPhoto, perché un AppImage è in sola lettura.
   /// </summary>
   public static string CartellaDati { get; } = OperatingSystem.IsLinux()
      ? Directory.CreateDirectory(CartellaUtente(Environment.SpecialFolder.LocalApplicationData)).FullName
      : AppContext.BaseDirectory;

   /// <summary>Apre il gestore di file sulla cartella del file, con il file selezionato (o solo la cartella, se il file non c'è più)</summary>
   public static async Task MostraNellaCartella(string percorso)
   {
      try
      {
         string? cartella = Path.GetDirectoryName(percorso);
         bool esiste = File.Exists(percorso);
         if (!esiste && !Directory.Exists(cartella))
         {
            return;
         }

         if (OperatingSystem.IsWindows())
         {
            using Process? esplora = Process.Start("explorer.exe", esiste ? $"/select,\"{percorso}\"" : $"\"{cartella}\"");
         }
         else if (!esiste || !await SelezionaSuLinux(percorso))
         {
            using Process? apri = Process.Start("xdg-open", [cartella!]);
         }
      }
      catch (Win32Exception ex)
      {
         Log.Warning(ex, "Gestore di file non avviato per {File}", percorso);
      }
   }

   //I gestori di file dei desktop Linux si comandano con D-Bus; false se manca dbus-send o se nessuno risponde
   private static async Task<bool> SelezionaSuLinux(string percorso)
   {
      try
      {
         //La virgola separa gli elementi di array:string, quindi nell'indirizzo va codificata
         string indirizzo = new Uri(percorso).AbsoluteUri.Replace(",", "%2C");
         using Process? invio = Process.Start("dbus-send",
         [
            "--session", "--print-reply=literal", "--reply-timeout=3000", "--dest=org.freedesktop.FileManager1",
            "/org/freedesktop/FileManager1", "org.freedesktop.FileManager1.ShowItems", $"array:string:{indirizzo}", "string:"
         ]);
         if (invio is null)
         {
            return false;
         }

         await invio.WaitForExitAsync();
         return invio.ExitCode == 0;
      }
      catch (Win32Exception ex)
      {
         Log.Debug(ex, "dbus-send non disponibile");
         return false;
      }
   }
}
