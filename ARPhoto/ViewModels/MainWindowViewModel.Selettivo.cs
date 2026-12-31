using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.ViewModels.Documenti;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.ViewModels;

/// <summary>I comandi di Colore selettivo: il gruppo di colori, il metodo e lo strumento sull'immagine</summary>
public sealed partial class MainWindowViewModel
{
   private void EseguiSelettivo(string idFunzione)
   {
      SelettivoRegolazioneViewModel selettivo = _factory.Proprieta.Regolazione.Selettivo;
      if (idFunzione == "layer.adjustment.selective.autoOnImage")
      {
         CambiaOpzioneRegolazioni(o => o.SelettivoSullImmagine = !o.SelettivoSullImmagine);
         return;
      }

      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      if (!selettivo.Ha)
      {
         Messaggio = Lingua.Istanza.T("regolazione.selettivo.nessuno", "Serve un livello di regolazione Colore selettivo");
         return;
      }

      GruppoColori? gruppo = idFunzione switch
      {
         "layer.adjustment.selective.whites" => GruppoColori.Bianchi,
         "layer.adjustment.selective.neutrals" => GruppoColori.Neutri,
         "layer.adjustment.selective.blacks" => GruppoColori.Neri,
         //Gli stessi tasti che altrove scelgono le fasce di tinte
         _ => Fascia(idFunzione) is FasciaTinte tinta and not FasciaTinte.Tutte ? (GruppoColori)((int)tinta - 1) : null
      };
      if (gruppo is GruppoColori scelto)
      {
         _factory.MostraPannello("proprieta");
         selettivo.ScegliGruppo(scelto);
         return;
      }

      if (idFunzione == "layer.adjustment.channel.rgb")
      {
         Messaggio = Lingua.Istanza.T("regolazione.selettivo.tutti", "Colore selettivo cambia un gruppo di colori alla volta: Alt+3…Alt+8 le tinte, Alt+9 i bianchi, Alt+0 i neutri, Alt+1 i neri");
         return;
      }

      if (RegolazioniDaCambiare(documento).Count == 0)
      {
         return;
      }

      _factory.MostraPannello("proprieta");
      switch (idFunzione)
      {
         case "layer.adjustment.selective.absolute":
            //Con metodi diversi diventano tutte assolute
            if (selettivo.Assoluto)
            {
               selettivo.Relativo = true;
            }
            else
            {
               selettivo.Assoluto = true;
            }

            break;
         case "layer.adjustment.selective.onImage":
            selettivo.UsaSullImmagine();
            break;
         case "layer.adjustment.channel.reset":
            if (!selettivo.GruppoModificato)
            {
               Messaggio = Lingua.Istanza.T("regolazione.selettivo.gruppo.uguale", "Gli inchiostri di questi colori sono già a zero");
            }

            selettivo.RipristinaGruppo();
            break;
      }
   }
}
