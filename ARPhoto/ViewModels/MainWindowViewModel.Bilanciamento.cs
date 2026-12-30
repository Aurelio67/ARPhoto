using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.ViewModels;

/// <summary>I comandi di Bilanciamento colore: quale fascia di toni si regola e se la luminosità resta. Valori pronti, file e contagocce sono quelli di ogni regolazione</summary>
public sealed partial class MainWindowViewModel
{
   private void EseguiBilanciamento(string idFunzione)
   {
      if (DocumentoPerCronologia is not Documenti.DocumentoViewModel documento)
      {
         return;
      }

      BilanciamentoRegolazioneViewModel bilanciamento = _factory.Proprieta.Regolazione.Bilanciamento;
      if (!bilanciamento.Ha)
      {
         Messaggio = Lingua.Istanza.T("regolazione.bilanciamento.nessuno", "Serve un livello di regolazione Bilanciamento colore");
         return;
      }

      FasciaToni? fascia = idFunzione switch
      {
         "layer.adjustment.balance.shadows" or "layer.adjustment.channel.red" => FasciaToni.Ombre,
         "layer.adjustment.balance.midtones" or "layer.adjustment.channel.green" => FasciaToni.Mezzitoni,
         "layer.adjustment.balance.highlights" or "layer.adjustment.channel.blue" => FasciaToni.Luci,
         _ => null
      };
      if (fascia is FasciaToni scelta)
      {
         _factory.MostraPannello("proprieta");
         bilanciamento.ScegliFascia(scelta);
         return;
      }

      if (idFunzione == "layer.adjustment.channel.rgb")
      {
         Messaggio = Lingua.Istanza.T("regolazione.bilanciamento.tutti", "Bilanciamento colore si regola una fascia alla volta: Alt+3 ombre, Alt+4 mezzi toni, Alt+5 luci");
         return;
      }

      if (RegolazioniDaCambiare(documento).Count == 0)
      {
         return;
      }

      _factory.MostraPannello("proprieta");
      if (idFunzione == "layer.adjustment.balance.preserveLuminosity")
      {
         bilanciamento.MantieniLuminosita = !bilanciamento.MantieniLuminosita;
      }
      else
      {
         if (!bilanciamento.FasciaModificata)
         {
            Messaggio = Lingua.Istanza.T("regolazione.bilanciamento.fascia.uguale", "Questa fascia è già a zero");
         }

         bilanciamento.RipristinaFascia();
      }
   }
}
