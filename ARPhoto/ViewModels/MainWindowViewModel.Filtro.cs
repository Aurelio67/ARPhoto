using ARPhoto.Localizzazione;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.ViewModels;

/// <summary>I comandi del filtro fotografico: il colore, quello opposto e se la luminosità resta. Filtri pronti, file e contagocce sono quelli di ogni regolazione</summary>
public sealed partial class MainWindowViewModel
{
   private void EseguiFiltro(string idFunzione)
   {
      if (DocumentoPerCronologia is not Documenti.DocumentoViewModel documento)
      {
         return;
      }

      FiltroRegolazioneViewModel filtro = _factory.Proprieta.Regolazione.Filtro;
      if (!filtro.Ha)
      {
         Messaggio = Lingua.Istanza.T("regolazione.filtro.nessuno", "Serve un livello di regolazione Filtro fotografico");
         return;
      }

      if (RegolazioniDaCambiare(documento).Count == 0)
      {
         return;
      }

      _factory.MostraPannello("proprieta");
      switch (idFunzione)
      {
         case "layer.adjustment.photo.color":
            _ = filtro.ScegliColore();
            break;
         case "layer.adjustment.photo.opposite":
            filtro.UsaOpposto();
            break;
         case "layer.adjustment.photo.preserveLuminosity":
            filtro.MantieniLuminosita = !filtro.MantieniLuminosita;
            break;
      }
   }
}
