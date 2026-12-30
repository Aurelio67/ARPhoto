using ARPhoto.Localizzazione;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.ViewModels;

/// <summary>I comandi delle sole curve: gli strumenti del grafico e come si vede</summary>
public sealed partial class MainWindowViewModel
{
   //Le curve sono quelle del pannello Proprietà: se non ci sono, lo dice
   private bool ConCurve()
   {
      if (_factory.Proprieta.Regolazione.Curve.Ha)
      {
         return true;
      }

      if (DocumentoPerCronologia is not null)
      {
         Messaggio = Lingua.Istanza.T("regolazione.curve.nessuna", "Serve un livello di regolazione Curve");
      }

      return false;
   }

   private void EseguiCurve(string idFunzione)
   {
      CurveRegolazioneViewModel curve = _factory.Proprieta.Regolazione.Curve;
      if (Vista(idFunzione) is Action<OpzioniCurve> cambia)
      {
         CambiaOpzioneRegolazioni(o => cambia(o.Curve));
         curve.AggiornaCurva();
         return;
      }

      if (!ConCurve() || DocumentoPerCronologia is null || RegolazioniDaCambiare(DocumentoPerCronologia).Count == 0)
      {
         return;
      }

      MostraAreaDiLavoro();
      _factory.MostraPannello("proprieta");
      switch (idFunzione)
      {
         case "layer.adjustment.curve.points":
            curve.UsaPunti();
            break;
         case "layer.adjustment.curve.pencil":
            curve.UsaMatita();
            break;
         case "layer.adjustment.curve.smooth":
            if (!curve.PuoAmmorbidire)
            {
               Messaggio = curve.SuggerimentoAmmorbidisci;
            }

            curve.Ammorbidisci();
            break;
         case "layer.adjustment.curve.reflect":
            if (!curve.PuoRiflettere)
            {
               Messaggio = curve.SuggerimentoRifletti;
            }

            curve.Rifletti();
            break;
         case "layer.adjustment.curve.onImage":
            curve.UsaSullImmagine();
            break;
      }
   }

   //Le scelte della vista valgono anche senza curve selezionate; null se il comando è un altro
   private static Action<OpzioniCurve>? Vista(string idFunzione) => idFunzione["layer.adjustment.curve.".Length..] switch
   {
      "autoOnImage" => o => o.SubitoSullImmagine = !o.SubitoSullImmagine,
      "light" => o => o.Inchiostro = false,
      "ink" => o => o.Inchiostro = true,
      "quarterGrid" => o => o.GrigliaFitta = false,
      "tenthGrid" => o => o.GrigliaFitta = true,
      "overlays" => o => o.AltriCanali = !o.AltriCanali,
      "histogram" => o => o.Istogramma = !o.Istogramma,
      "baseline" => o => o.Diagonale = !o.Diagonale,
      "intersection" => o => o.Incrocio = !o.Incrocio,
      "channelBackground" => o => o.SfondoCanale = !o.SfondoCanale,
      _ => null
   };
}
