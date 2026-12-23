using ARPhoto.Localizzazione;
using ARPhoto.Servizi.Aggiornamenti;

namespace ARPhoto.ViewModels;

//Aiuto › Aggiornamenti e il controllo all'avvio
public sealed partial class MainWindowViewModel
{
   /// <summary>Stato dell'aggiornamento: pulsante nella barra del titolo e finestra Aggiornamenti</summary>
   public AggiornamentiViewModel Aggiornamenti { get; }

   /// <summary>La finestra mostra Aggiornamenti</summary>
   public event Func<AggiornamentiViewModel, Task>? RichiestaAggiornamenti;

   [RelayCommand]
   private async Task MostraAggiornamenti()
   {
      if (RichiestaAggiornamenti is null)
      {
         return;
      }

      _ = Aggiornamenti.CercaCommand.ExecuteAsync(null);
      await RichiestaAggiornamenti(Aggiornamenti);
   }

   /// <summary>La finestra principale si è aperta: conferma l'eventuale aggiornamento appena fatto e cerca il prossimo</summary>
   public async Task AvviaAggiornamenti()
   {
      string? fallita = Installatore.FinestraAperta();

      //Prima la finestra e i file da aprire, poi gli avvisi e la rete
      await Task.Delay(TimeSpan.FromSeconds(3));
      if (fallita is not null)
      {
         Aggiornamenti.NonInstallata(fallita);
         Avviso?.Invoke(Lingua.Istanza.T("aggiornamenti.titolo", "Aggiornamenti"), Lingua.Istanza.F("aggiornamenti.nonInstallata", fallita));
      }

      await Aggiornamenti.ControllaAllAvvio();
   }

   //I documenti salvati si riaprono nella versione nuova; se si annulla una domanda non cambia niente
   private async Task RiavviaAggiornato()
   {
      string[] file = [.. _factory.Documenti.Select(d => d.Percorso).OfType<string>()];
      if (CiSonoModifiche && !await ChiudiPerUscire())
      {
         return;
      }

      Aggiornamenti.Prenota(riavvia: true, file.Where(File.Exists));
      RichiestaChiusura?.Invoke();
   }
}
