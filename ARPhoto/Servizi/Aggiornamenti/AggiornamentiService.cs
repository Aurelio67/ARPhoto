using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;

namespace ARPhoto.Servizi.Aggiornamenti;

/// <summary>
/// Cerca l'ultima versione pubblicata, la scarica controllandone l'impronta e, alla chiusura, avvia chi la installa
/// (<see cref="Installatore"/>). Non manda nessun dato: chiede solo l'elenco pubblico delle versioni.
/// </summary>
public sealed partial class AggiornamentiService : IDisposable
{
   private const string _indirizzoPredefinito = "https://api.github.com/repos/Aurelio67/ARPhoto/releases/latest";

   //Senza dati per tutto questo tempo lo scaricamento si considera interrotto
   private static readonly TimeSpan _attesaMassima = TimeSpan.FromSeconds(60);

   private readonly HttpClient _rete = new() { Timeout = Timeout.InfiniteTimeSpan };
   private readonly Uri _indirizzo;

   //Installazione chiesta: parte quando ARPhoto si è chiuso del tutto (vedi AvviaInstallazione)
   private Installazione? _daInstallare;

   public AggiornamentiService(IConfiguration configurazione)
   {
      //Solo per le prove: un altro elenco delle versioni, in appsettings.json o --Aggiornamenti:Indirizzo=...
      _indirizzo = new Uri(configurazione["Aggiornamenti:Indirizzo"] ?? _indirizzoPredefinito);
      _rete.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("ARPhoto", Attuale.ToString()));
   }

   /// <summary>La versione in uso, a tre cifre</summary>
   public static Version Attuale { get; } = TreCifre(typeof(AggiornamentiService).Assembly.GetName().Version ?? new Version(0, 0, 0));

   /// <summary>Dove si scaricano e si preparano le versioni nuove</summary>
   public static string Cartella { get; } = Path.Combine(Sistema.CartellaUtente(Environment.SpecialFolder.LocalApplicationData), "Aggiornamenti");

   /// <summary>
   /// Il file che l'aggiornamento sostituisce: l'exe unico su Windows, l'AppImage su Linux.
   /// Null se ARPhoto è stato compilato dai sorgenti: lì una versione nuova non si installa da sola.
   /// </summary>
   public static string? Programma { get; } = OperatingSystem.IsLinux()
      ? Environment.GetEnvironmentVariable("APPIMAGE")
      : File.Exists(Path.Combine(AppContext.BaseDirectory, "ARPhoto.dll")) ? null : Environment.ProcessPath;

   /// <summary>Nella cartella del programma si può scrivere (non è Programmi, né un disco in sola lettura)</summary>
   public static bool PuoInstallare()
   {
      if (Programma is null)
      {
         return false;
      }

      try
      {
         string prova = Path.Combine(Path.GetDirectoryName(Programma)!, $".arphoto-{Guid.NewGuid():N}");
         using FileStream file = new(prova, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
         return true;
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         Log.Information("La cartella di ARPhoto non si può scrivere: {Motivo}", ex.Message);
         return false;
      }
   }

   /// <summary>Un altro ARPhoto avviato dallo stesso exe: su Windows impedirebbe la sostituzione</summary>
   public static bool AltroAperto()
   {
      if (!OperatingSystem.IsWindows())
      {
         return false;
      }

      bool trovato = false;
      foreach (Process processo in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Environment.ProcessPath!)))
      {
         using (processo)
         {
            try
            {
               trovato |= processo.Id != Environment.ProcessId && Sistema.Percorsi.Equals(processo.MainModule?.FileName, Environment.ProcessPath);
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
               //Di un altro utente, o appena chiuso
            }
         }
      }

      return trovato;
   }

   /// <summary>Legge l'ultima versione pubblicata (anche se è quella in uso)</summary>
   /// <exception cref="AggiornamentoException">Rete assente o risposta non comprensibile</exception>
   public async Task<VersionePubblicata> Cerca(CancellationToken annulla = default)
   {
      using CancellationTokenSource limite = CancellationTokenSource.CreateLinkedTokenSource(annulla);
      limite.CancelAfter(TimeSpan.FromSeconds(20));
      try
      {
         using HttpRequestMessage richiesta = new(HttpMethod.Get, _indirizzo);
         richiesta.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
         using HttpResponseMessage risposta = await _rete.SendAsync(richiesta, limite.Token);
         _ = risposta.EnsureSuccessStatusCode();
         using JsonDocument json = JsonDocument.Parse(await risposta.Content.ReadAsStringAsync(limite.Token));
         return Leggi(json.RootElement);
      }
      catch (OperationCanceledException) when (annulla.IsCancellationRequested)
      {
         throw;
      }
      catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or IOException
         or FormatException or KeyNotFoundException or InvalidOperationException)
      {
         throw new AggiornamentoException("Ultima versione non letta", ex);
      }
   }

   private static VersionePubblicata Leggi(JsonElement rilascio)
   {
      string etichetta = rilascio.GetProperty("tag_name").GetString()!;
      Version versione = TreCifre(Version.Parse(etichetta.TrimStart('v', 'V')));
      Uri pagina = new(rilascio.GetProperty("html_url").GetString()!);
      string fine = OperatingSystem.IsLinux() ? "-x86_64.AppImage" : "-win-x64.zip";
      foreach (JsonElement file in rilascio.GetProperty("assets").EnumerateArray())
      {
         if (file.GetProperty("name").GetString()!.EndsWith(fine, StringComparison.OrdinalIgnoreCase))
         {
            string? impronta = file.TryGetProperty("digest", out JsonElement d) ? d.GetString() : null;
            return new VersionePubblicata(versione, Novita(rilascio, SezioneNovita()), Novita(rilascio, SezioneInglese()), pagina, new Uri(file.GetProperty("browser_download_url").GetString()!),
               file.GetProperty("size").GetInt64(), impronta?.StartsWith("sha256:", StringComparison.Ordinal) == true ? impronta["sha256:".Length..] : null);
         }
      }

      return new VersionePubblicata(versione, Novita(rilascio, SezioneNovita()), Novita(rilascio, SezioneInglese()), pagina, null, 0, null);
   }

   //Solo una sezione della pagina (il resto spiega come si scarica), senza i segni del Markdown. Vuoto se non c'è: le pagine fino alla 0.4.0 sono solo in italiano
   private static string Novita(JsonElement rilascio, Regex titolo)
   {
      string testo = (rilascio.TryGetProperty("body", out JsonElement corpo) ? corpo.GetString() : null) ?? string.Empty;
      testo = testo.ReplaceLineEndings("\n");
      testo = titolo.Match(testo).Groups[1].Value;
      testo = Collegamento().Replace(testo, "$1");
      testo = Punto().Replace(testo, "• ");
      return testo.Replace("*", string.Empty, StringComparison.Ordinal).Replace("`", string.Empty, StringComparison.Ordinal).Trim();
   }

   /// <summary>
   /// Scarica la versione, ne controlla l'impronta e la prepara per l'installazione. Se era già stata scaricata si ricontrolla soltanto.
   /// </summary>
   /// <param name="avanzamento">Da 0 a 1</param>
   /// <exception cref="AggiornamentoException">Scaricamento interrotto, file rovinato o disco pieno</exception>
   public async Task Scarica(VersionePubblicata versione, IProgress<double>? avanzamento, CancellationToken annulla)
   {
      if (versione is not { Indirizzo: Uri indirizzo, Impronta: string impronta })
      {
         throw new AggiornamentoException("La versione non ha un file con l'impronta per questo sistema");
      }

      try
      {
         string cartella = Path.Combine(Cartella, versione.Versione.ToString());
         _ = Directory.CreateDirectory(cartella);
         string pacchetto = Path.Combine(cartella, OperatingSystem.IsLinux() ? "ARPhoto.AppImage" : "ARPhoto.zip");
         if (!File.Exists(pacchetto) || !await Corrisponde(pacchetto, impronta, annulla))
         {
            string parte = pacchetto + ".parte";
            await ScaricaFile(indirizzo, parte, versione.Dimensione, avanzamento, annulla);
            if (!await Corrisponde(parte, impronta, annulla))
            {
               File.Delete(parte);
               throw new AggiornamentoException("L'impronta del file scaricato non corrisponde");
            }

            File.Move(parte, pacchetto, overwrite: true);
         }

         await Task.Run(() => Prepara(cartella, pacchetto), annulla);
         Log.Information("Versione {Versione} pronta in {Cartella}", versione.Versione, cartella);
      }
      catch (OperationCanceledException) when (annulla.IsCancellationRequested)
      {
         throw;
      }
      catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException or UnauthorizedAccessException or InvalidDataException)
      {
         throw new AggiornamentoException("Versione non scaricata", ex);
      }
   }

   private async Task ScaricaFile(Uri indirizzo, string percorso, long dimensione, IProgress<double>? avanzamento, CancellationToken annulla)
   {
      using CancellationTokenSource limite = CancellationTokenSource.CreateLinkedTokenSource(annulla);
      limite.CancelAfter(_attesaMassima);
      using HttpResponseMessage risposta = await _rete.GetAsync(indirizzo, HttpCompletionOption.ResponseHeadersRead, limite.Token);
      _ = risposta.EnsureSuccessStatusCode();
      await using Stream origine = await risposta.Content.ReadAsStreamAsync(limite.Token);

      //FileShare.None: due ARPhoto aperti insieme non scrivono lo stesso file
      await using FileStream file = new(percorso, FileMode.Create, FileAccess.Write, FileShare.None);
      byte[] blocco = new byte[128 * 1024];
      long scritti = 0;
      int letti;
      while ((letti = await origine.ReadAsync(blocco, limite.Token)) > 0)
      {
         limite.CancelAfter(_attesaMassima);
         scritti += letti;
         if (scritti > dimensione)
         {
            throw new InvalidDataException("Il file è più grande di quello annunciato");
         }

         await file.WriteAsync(blocco.AsMemory(0, letti), limite.Token);
         avanzamento?.Report((double)scritti / dimensione);
      }
   }

   private static async Task<bool> Corrisponde(string percorso, string impronta, CancellationToken annulla)
   {
      await using FileStream file = File.OpenRead(percorso);
      return string.Equals(Convert.ToHexString(await SHA256.HashDataAsync(file, annulla)), impronta, StringComparison.OrdinalIgnoreCase);
   }

   //Windows: lo ZIP si estrae ogni volta da capo. Linux: l'AppImage è già pronto, basta renderlo eseguibile
   private static void Prepara(string cartella, string pacchetto)
   {
      if (!OperatingSystem.IsWindows())
      {
         File.SetUnixFileMode(pacchetto, (UnixFileMode)0b111_101_101);
         return;
      }

      string estratta = Path.Combine(cartella, "estratta");
      if (Directory.Exists(estratta))
      {
         Directory.Delete(estratta, recursive: true);
      }

      ZipFile.ExtractToDirectory(pacchetto, estratta);
      _ = ProgrammaPreparato(cartella);
   }

   //Il programma nuovo, che installa sé stesso
   private static string ProgrammaPreparato(string cartella) => OperatingSystem.IsWindows()
      ? Directory.EnumerateFiles(Path.Combine(cartella, "estratta"), "ARPhoto.exe", SearchOption.AllDirectories).FirstOrDefault()
         ?? throw new InvalidDataException("Nello ZIP non c'è ARPhoto.exe")
      : Path.Combine(cartella, "ARPhoto.AppImage");

   /// <summary>Alla chiusura di ARPhoto si installa la versione già preparata</summary>
   /// <param name="riavvia">Poi si riapre ARPhoto, con questi file</param>
   public void InstallaAllaChiusura(Version versione, bool riavvia, IEnumerable<string> file) =>
      _daInstallare = new Installazione(Path.Combine(Cartella, versione.ToString()), versione, riavvia, [.. file]);

   /// <summary>Ultima cosa prima di uscire (Program): avvia la versione nuova, che aspetta la fine di questa e la sostituisce</summary>
   public void AvviaInstallazione()
   {
      if (_daInstallare is not { } i || Programma is not string programma || AltroAperto())
      {
         return;
      }

      try
      {
         ProcessStartInfo avvio = new(ProgrammaPreparato(i.Cartella)) { UseShellExecute = false, WorkingDirectory = i.Cartella };
         foreach (string argomento in Installatore.Argomenti(programma, Environment.ProcessId, i.Versione, i.Riavvia, i.File))
         {
            avvio.ArgumentList.Add(argomento);
         }

         Installatore.SenzaFuse(avvio, Path.Combine(i.Cartella, "temporanea"));
         using Process? processo = Process.Start(avvio);
         Log.Information("Alla chiusura si installa la versione {Versione}", i.Versione);
      }
      catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or UnauthorizedAccessException)
      {
         Log.Error(ex, "Installazione della versione {Versione} non avviata", i.Versione);
      }
   }

   public void Dispose() => _rete.Dispose();

   private static Version TreCifre(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));

   [GeneratedRegex(@"^##\s+Novità[^\n]*\n(.*?)(?=^##\s|\z)", RegexOptions.Multiline | RegexOptions.Singleline)]
   private static partial Regex SezioneNovita();

   [GeneratedRegex(@"^##\s+What's new[^\n]*\n(.*?)(?=^##\s|\z)", RegexOptions.Multiline | RegexOptions.Singleline)]
   private static partial Regex SezioneInglese();

   [GeneratedRegex(@"\[([^\]]+)\]\([^)]+\)")]
   private static partial Regex Collegamento();

   [GeneratedRegex(@"^[-*]\s+", RegexOptions.Multiline)]
   private static partial Regex Punto();

   private sealed record Installazione(string Cartella, Version Versione, bool Riavvia, string[] File);
}

/// <summary>L'aggiornamento non è riuscito (rete, file rovinato, disco): il motivo tecnico è nell'eccezione interna</summary>
public sealed class AggiornamentoException(string messaggio, Exception? interna = null) : Exception(messaggio, interna);
