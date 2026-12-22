using System.Globalization;
using Avalonia.Media.Imaging;
using ARPhoto.Localizzazione;
using ARPhoto.Servizi;

namespace ARPhoto.ViewModels;

/// <summary>Scheda di un file recente nella Home: miniatura, nome, tipo, quando è stato aperto e cartella</summary>
public sealed partial class RecenteViewModel(FileRecente recente) : ObservableObject, IDisposable
{
   public string Percorso { get; } = recente.Percorso;

   //Comandi della finestra, con la scheda come parametro: il menu del tasto destro sta in un popup
   //fuori dalla Home e non arriva al suo DataContext

   public System.Windows.Input.ICommand? ComandoApri { get; init; }

   public System.Windows.Input.ICommand? ComandoMostraNellaCartella { get; init; }

   public System.Windows.Input.ICommand? ComandoRimuovi { get; init; }

   /// <summary>Nome senza estensione</summary>
   public string Nome { get; } = Path.GetFileNameWithoutExtension(recente.Percorso);

   /// <summary>Estensione in maiuscolo (JPG, PNG...)</summary>
   public string Tipo { get; } = Path.GetExtension(recente.Percorso).TrimStart('.').ToUpperInvariant();

   /// <summary>Nome della cartella che lo contiene</summary>
   public string Cartella { get; } = Path.GetFileName(Path.GetDirectoryName(recente.Percorso)) ?? string.Empty;

   public DateTime Aperto { get; } = recente.Aperto;

   /// <summary>"JPG · 22 minuti fa"</summary>
   public string Dettagli => $"{Tipo} · {QuantoTempoFa(Aperto)}";

   /// <summary>Suggerimento: percorso completo e data di apertura</summary>
   public string Suggerimento => Lingua.Istanza.F("recenti.suggerimento", Percorso, Aperto.ToString("g", CultureInfo.CurrentCulture));

   /// <summary>Sotto il nome: la cartella, o "File non trovato" se il file non c'è più</summary>
   public string TestoCartella => Esiste ? Cartella : Lingua.Istanza.T("recenti.fileMancante", "File non trovato");

   /// <summary>Il file è ancora al suo posto</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(TestoCartella))]
   public partial bool Esiste { get; set; } = true;

   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(SenzaMiniatura))]
   public partial Bitmap? Miniatura { get; set; }

   public bool SenzaMiniatura => Miniatura is null;

   /// <summary>Legge la miniatura (dalla memoria delle miniature o creandola) fuori dal thread dell'interfaccia</summary>
   public async Task CaricaMiniatura()
   {
      string? png = await Task.Run(() => MiniatureService.Miniatura(Percorso));
      Esiste = File.Exists(Percorso);
      if (png is not null)
      {
         try
         {
            Miniatura = new Bitmap(png);
         }
         catch (Exception ex) when (ex is IOException or ArgumentException)
         {
            Log.Debug(ex, "Miniatura non leggibile {File}", png);
         }
      }
   }

   /// <summary>"adesso", "22 minuti fa", "ieri", "3 giorni fa"; oltre un mese la data</summary>
   public static string QuantoTempoFa(DateTime quando)
   {
      TimeSpan passato = DateTime.Now - quando;
      return passato switch
      {
         { TotalMinutes: < 1 } => Lingua.Istanza.T("tempo.adesso", "adesso"),
         { TotalMinutes: < 2 } => Lingua.Istanza.T("tempo.unMinuto", "1 minuto fa"),
         { TotalHours: < 1 } => Lingua.Istanza.F("tempo.minuti", (int)passato.TotalMinutes),
         { TotalHours: < 2 } => Lingua.Istanza.T("tempo.unOra", "1 ora fa"),
         { TotalDays: < 1 } => Lingua.Istanza.F("tempo.ore", (int)passato.TotalHours),
         { TotalDays: < 2 } => Lingua.Istanza.T("tempo.ieri", "ieri"),
         { TotalDays: < 31 } => Lingua.Istanza.F("tempo.giorni", (int)passato.TotalDays),
         _ => quando.ToString("d MMM yyyy", CultureInfo.CurrentCulture)
      };
   }

   /// <summary>Il tempo passato cambia: si ricalcola quando si torna alla Home</summary>
   public void AggiornaTesti()
   {
      OnPropertyChanged(nameof(Dettagli));
      OnPropertyChanged(nameof(Suggerimento));
      OnPropertyChanged(nameof(TestoCartella));
   }

   public void Dispose() => Miniatura?.Dispose();
}
