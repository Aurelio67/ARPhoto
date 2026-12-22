using System.Globalization;
using Avalonia.Controls;
using Avalonia.Interactivity;
using ARPhoto.Localizzazione;
using ARPhoto.Servizi;
using ARPhoto.Servizi.Salvataggio;

namespace ARPhoto.Views;

/// <summary>
/// Opzioni di un formato prima di salvare (una finestra sola per tutti i formati, costruita dalle opzioni)
/// e il peso del file che ne verrebbe, ricalcolato poco dopo ogni cambio. Restituisce true se si conferma.
/// </summary>
public partial class OpzioniFormatoWindow : Window
{
   private readonly OpzioniFormato? _opzioni;
   private readonly Func<OpzioniFormato, byte[]>? _codifica;
   private CancellationTokenSource? _stima;

   //Una stima alla volta: una codifica lenta (PNG più piccolo, JPEG XL) non si sovrappone alla successiva
   private readonly SemaphoreSlim _codificaInCorso = new(1, 1);

   public OpzioniFormatoWindow() => InitializeComponent();

   private OpzioniFormatoWindow(OpzioniFormato opzioni, Func<OpzioniFormato, byte[]> codifica) : this()
   {
      _opzioni = opzioni;
      _codifica = codifica;
      DataContext = opzioni;
      Title = Lingua.Istanza.F("formati.titoloFinestra", opzioni.Titolo);
      opzioni.Cambiate += Cambiate;
      _ = StimaPeso();
   }

   /// <summary>Apre la finestra sopra <paramref name="proprietaria"/>; <paramref name="codifica"/> scrive il file in memoria per stimarne il peso</summary>
   public static async Task<bool> Mostra(Window proprietaria, OpzioniFormato opzioni, Func<OpzioniFormato, byte[]> codifica) =>
      await new OpzioniFormatoWindow(opzioni, codifica).ShowDialog<bool?>(proprietaria) == true;

   private void Cambiate() => _ = StimaPeso();

   //Il file si scrive davvero in memoria, fuori dal thread dell'interfaccia, con una copia ferma delle opzioni;
   //un cambio nuovo annulla la stima in attesa
   private async Task StimaPeso()
   {
      if (_opzioni is null || _codifica is null)
      {
         return;
      }

      _stima?.Cancel();
      CancellationTokenSource stima = _stima = new CancellationTokenSource();
      Peso.Text = Lingua.Istanza.T("formati.pesoInCalcolo", "Peso del file: calcolo…");
      try
      {
         await Task.Delay(300, stima.Token);
         await _codificaInCorso.WaitAsync(stima.Token);
         try
         {
            stima.Token.ThrowIfCancellationRequested();
            OpzioniFormato istantanea = _opzioni.Istantanea();
            long byte_ = await Task.Run(() => _codifica(istantanea).LongLength, stima.Token);
            if (!stima.IsCancellationRequested)
            {
               Peso.Text = Lingua.Istanza.F("formati.peso", FormattaPeso(byte_));
            }
         }
         finally
         {
            _ = _codificaInCorso.Release();
         }
      }
      catch (OperationCanceledException)
      {
         //Arrivato un cambio più recente
      }
      catch (ImmagineNonSalvataException ex)
      {
         if (!stima.IsCancellationRequested)
         {
            Peso.Text = ex.Message;
         }
      }
   }

   /// <summary>Peso leggibile: KB fino a un mega, poi MB con un decimale</summary>
   public static string FormattaPeso(long byte_) => byte_ >= 1024 * 1024
      ? (byte_ / 1024.0 / 1024.0).ToString("0.0", CultureInfo.CurrentCulture) + " MB"
      : Math.Max(1, byte_ / 1024).ToString(CultureInfo.CurrentCulture) + " KB";

   protected override void OnClosed(EventArgs e)
   {
      _stima?.Cancel();
      if (_opzioni is not null)
      {
         _opzioni.Cambiate -= Cambiate;
      }

      base.OnClosed(e);
   }

   private void Conferma_Click(object? sender, RoutedEventArgs e) => Close((bool?)true);

   private void Annulla_Click(object? sender, RoutedEventArgs e) => Close((bool?)false);
}
