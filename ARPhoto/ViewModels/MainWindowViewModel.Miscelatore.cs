using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.ViewModels.Documenti;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.ViewModels;

/// <summary>I comandi del Miscelatore canale: quale canale si rifà, il monocromatico e il totale. Valori pronti, file e contagocce sono quelli di ogni regolazione</summary>
public sealed partial class MainWindowViewModel
{
   private void EseguiMiscelatore(string idFunzione)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      MiscelatoreRegolazioneViewModel miscelatore = _factory.Proprieta.Regolazione.Miscelatore;
      if (!miscelatore.Ha)
      {
         Messaggio = Lingua.Istanza.T("regolazione.miscelatore.nessuno", "Serve un livello di regolazione Miscelatore canale");
         return;
      }

      CanaleToni? canale = idFunzione switch
      {
         "layer.adjustment.channel.rgb" => CanaleToni.Rgb,
         "layer.adjustment.channel.red" => CanaleToni.Rosso,
         "layer.adjustment.channel.green" => CanaleToni.Verde,
         "layer.adjustment.channel.blue" => CanaleToni.Blu,
         _ => null
      };
      if (canale is CanaleToni scelto)
      {
         _factory.MostraPannello("proprieta");
         if (miscelatore.Monocromatico)
         {
            Messaggio = Lingua.Istanza.T("regolazione.miscelatore.uno", "In monocromatico la miscela è una sola: togli la spunta per regolare i canali");
         }
         else if (scelto == CanaleToni.Rgb)
         {
            Messaggio = Lingua.Istanza.T("regolazione.miscelatore.tutti", "Il miscelatore si regola un canale alla volta: Alt+3 rosso, Alt+4 verde, Alt+5 blu");
         }
         else
         {
            miscelatore.ScegliCanale(scelto);
         }

         return;
      }

      if (RegolazioniDaCambiare(documento).Count == 0)
      {
         return;
      }

      _factory.MostraPannello("proprieta");
      switch (idFunzione)
      {
         case "layer.adjustment.mixer.monochrome":
            miscelatore.Monocromatico = !miscelatore.Monocromatico;
            break;
         case "layer.adjustment.mixer.normalize":
            miscelatore.Normalizza();
            break;
         case "layer.adjustment.channel.reset":
            if (!miscelatore.CanaleModificato)
            {
               Messaggio = Lingua.Istanza.T("regolazione.miscelatore.canale.uguale", "Questo canale è già com'era in partenza");
            }

            miscelatore.RipristinaCanale();
            break;
      }
   }
}
