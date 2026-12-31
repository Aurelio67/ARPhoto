using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.ViewModels;

/// <summary>I comandi della regolazione Inverti: che cosa si rovescia</summary>
public sealed partial class MainWindowViewModel
{
   private void EseguiInverti(string idFunzione)
   {
      if (DocumentoPerCronologia is not Documenti.DocumentoViewModel documento)
      {
         return;
      }

      ProprietaRegolazioneViewModel regolazione = _factory.Proprieta.Regolazione;
      if (!regolazione.ConInversione)
      {
         Messaggio = Lingua.Istanza.T("regolazione.inverti.nessuno", "Serve un livello di regolazione Inverti");
         return;
      }

      if (RegolazioniDaCambiare(documento).Count == 0)
      {
         return;
      }

      _factory.MostraPannello("proprieta");
      regolazione.Inverti(idFunzione switch
      {
         "layer.adjustment.invert.lightness" => ParteInvertita.Luminosita,
         "layer.adjustment.invert.colors" => ParteInvertita.Colori,
         _ => ParteInvertita.Tutto
      });
   }
}
