using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.ViewModels.Documenti;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.ViewModels;

/// <summary>I comandi di Bianco e nero: il campo di un colore, la tinta e lo strumento sull'immagine</summary>
public sealed partial class MainWindowViewModel
{
   private void EseguiBiancoENero(string idFunzione)
   {
      BiancoENeroRegolazioneViewModel biancoENero = _factory.Proprieta.Regolazione.BiancoENero;
      if (idFunzione == "layer.adjustment.bw.autoOnImage")
      {
         CambiaOpzioneRegolazioni(o => o.BiancoENeroSullImmagine = !o.BiancoENeroSullImmagine);
         return;
      }

      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      if (!biancoENero.Ha)
      {
         Messaggio = Lingua.Istanza.T("regolazione.biancoNero.nessuna", "Serve un livello di regolazione Bianco e nero");
         return;
      }

      if (RegolazioniDaCambiare(documento).Count == 0)
      {
         return;
      }

      _factory.MostraPannello("proprieta");
      switch (idFunzione)
      {
         case "layer.adjustment.bw.tint":
            biancoENero.ConTinta = !biancoENero.ConTinta;
            break;
         case "layer.adjustment.bw.onImage":
            biancoENero.UsaSullImmagine();
            break;
         default:
            //Gli stessi tasti che altrove scelgono le fasce di tinte vanno al campo di quel colore
            if (Fascia(idFunzione) is FasciaTinte colore and not FasciaTinte.Tutte)
            {
               _factory.Proprieta.Regolazione.ConfermaInSospeso();
               biancoENero.Campo(colore).Scrivi();
            }
            else
            {
               Messaggio = Lingua.Istanza.T("regolazione.biancoNero.senzaCanali", "Bianco e nero non ha canali: con Alt+3…Alt+8 si va al campo di un colore");
            }

            break;
      }
   }
}
