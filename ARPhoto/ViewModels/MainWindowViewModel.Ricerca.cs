using ARPhoto.Localizzazione;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.ViewModels;

/// <summary>I comandi di Ricerca colore: la tabella prima e dopo, il dithering e gli ordini. Tabelle pronte, salvate e file sono quelli di ogni regolazione</summary>
public sealed partial class MainWindowViewModel
{
   private void EseguiRicerca(string idFunzione)
   {
      if (DocumentoPerCronologia is not Documenti.DocumentoViewModel documento)
      {
         return;
      }

      RicercaRegolazioneViewModel ricerca = _factory.Proprieta.Regolazione.Ricerca;
      if (!ricerca.Ha)
      {
         Messaggio = Lingua.Istanza.T("regolazione.ricerca.nessuno", "Serve un livello di regolazione Ricerca colore");
         return;
      }

      if (RegolazioniDaCambiare(documento).Count == 0)
      {
         return;
      }

      _factory.MostraPannello("proprieta");
      switch (idFunzione)
      {
         case "layer.adjustment.lookup.previous":
            ricerca.Scorri(-1);
            break;
         case "layer.adjustment.lookup.next":
            ricerca.Scorri(1);
            break;
         case "layer.adjustment.lookup.dither":
            ricerca.Dithering = !ricerca.Dithering;
            break;
         case "layer.adjustment.lookup.dataOrder" or "layer.adjustment.lookup.tableOrder" when !ricerca.PuoOrdine:
            Messaggio = ricerca.SuggerimentoDati;
            break;
         case "layer.adjustment.lookup.dataOrder":
            ricerca.DatiBgr = !ricerca.DatiBgr;
            break;
         case "layer.adjustment.lookup.tableOrder":
            ricerca.TabellaRgb = !ricerca.TabellaRgb;
            break;
      }
   }
}
