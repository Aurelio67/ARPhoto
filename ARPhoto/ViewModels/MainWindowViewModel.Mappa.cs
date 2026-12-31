using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.ViewModels;

/// <summary>I comandi di Mappa sfumatura: modificare la sfumatura, passare a quella prima o dopo, invertirla, il dithering</summary>
public sealed partial class MainWindowViewModel
{
   /// <summary>La finestra che modifica la sfumatura di una mappa, e fa provare quello che cambia; null se si annulla</summary>
   public event Func<Gradiente, MetodoSfumatura, ElencoSfumatureViewModel, Action<Gradiente>, Task<Gradiente?>>? RichiestaGradiente;

   private void InizializzaMappa(MappaRegolazioneViewModel mappa)
   {
      mappa.Elenco = () => new ElencoSfumatureViewModel(_impostazioni.Impostazioni, _impostazioni.Salva);
      mappa.ChiediGradiente = (iniziale, metodo, elenco, prova) => RichiestaGradiente?.Invoke(iniziale, metodo, elenco, prova) ?? Task.FromResult<Gradiente?>(null);
   }

   private void EseguiMappa(string idFunzione)
   {
      if (DocumentoPerCronologia is not Documenti.DocumentoViewModel documento)
      {
         return;
      }

      MappaRegolazioneViewModel mappa = _factory.Proprieta.Regolazione.Mappa;
      if (!mappa.Ha)
      {
         Messaggio = Lingua.Istanza.T("regolazione.mappa.nessuna", "Serve un livello di regolazione Mappa sfumatura");
         return;
      }

      if (RegolazioniDaCambiare(documento).Count == 0)
      {
         return;
      }

      _factory.MostraPannello("proprieta");
      switch (idFunzione)
      {
         case "layer.adjustment.gradient.edit":
            _ = mappa.Modifica();
            break;
         case "layer.adjustment.gradient.previous":
            mappa.Scorri(-1);
            break;
         case "layer.adjustment.gradient.next":
            mappa.Scorri(1);
            break;
         case "layer.adjustment.gradient.reverse":
            mappa.Inverti = mappa.Inverti != true;
            break;
         case "layer.adjustment.gradient.dither":
            mappa.Dithering = mappa.Dithering != true;
            break;
      }
   }
}
