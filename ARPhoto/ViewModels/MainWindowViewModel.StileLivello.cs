using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.ViewModels;

/// <summary>La finestra Stile livello, per ora con le opzioni di fusione: si provano sul quadro e valgono alla conferma, in una sola operazione</summary>
public sealed partial class MainWindowViewModel
{
   /// <summary>La finestra mostra Stile livello (livello, prova sul quadro): restituisce le opzioni confermate, o null</summary>
   public event Func<Livello, Action<OpzioniFusione?>, Task<OpzioniFusione?>>? RichiestaStileLivello;

   private async Task MostraStileLivello()
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento || RichiestaStileLivello is null)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      if (!StileLivello.Possibile(stato))
      {
         Messaggio = MotivoNoStile(stato);
         return;
      }

      int indice = stato.IndiceAttivo;
      OpzioniFusione? scelte = null;
      try
      {
         scelte = await RichiestaStileLivello(stato.Livelli[indice], prova => documento.MostraAnteprima(prova is null ? null : StileLivello.Imposta(stato, indice, prova)));
         if (scelte is not null)
         {
            Modifica(documento, Lingua.Istanza.T("stileLivello.titolo", "Stile livello"), "layer.layerStyle.opzioniDiFusione", s => StileLivello.Imposta(s, indice, scelte));
         }
      }
      finally
      {
         //Dopo l'operazione: così il quadro non torna un attimo com'era
         documento.MostraAnteprima(null);
      }
   }

   /// <summary>Perché la finestra non si può aprire: nessun livello, più di uno, lo Sfondo o un livello bloccato</summary>
   internal static string MotivoNoStile(StatoDocumento stato) =>
      stato.Selezionati.Count == 0 ? Lingua.Istanza.T("livelli.nessunoSelezionato", "Nessun livello è selezionato")
      : stato.Selezionati.Count > 1 ? Lingua.Istanza.T("stileLivello.uno", "Lo stile si cambia a un livello per volta: selezionane uno solo")
      : stato.LivelloAttivo!.Sfondo ? Lingua.Istanza.T("stileLivello.sfondo", "Lo Sfondo non può avere uno stile: prima trasformalo in un livello")
      : Lingua.Istanza.F("stileLivello.bloccato", stato.LivelloAttivo.Nome);
}
