using Avalonia.Media;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.ViewModels.Documenti;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.ViewModels;

/// <summary>I comandi di Tonalità/saturazione: quale fascia si regola, i suoi contagocce e lo strumento sull'immagine</summary>
public sealed partial class MainWindowViewModel
{
   /// <summary>La finestra chiede un colore, da quello di adesso e con quel titolo, e a ogni prova lo dice; null se si rinuncia</summary>
   public event Func<Color, string, Action<Color>, Task<Color?>>? RichiestaColoreTinte;

   private void EseguiTonalita(string idFunzione)
   {
      TonalitaRegolazioneViewModel tonalita = _factory.Proprieta.Regolazione.Tonalita;
      if (idFunzione == "layer.adjustment.hue.autoOnImage")
      {
         CambiaOpzioneRegolazioni(o => o.TonalitaSullImmagine = !o.TonalitaSullImmagine);
         return;
      }

      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      if (!tonalita.Ha)
      {
         Messaggio = Lingua.Istanza.T("regolazione.tonalita.nessuna", "Serve un livello di regolazione Tonalità/saturazione");
         return;
      }

      if (Fascia(idFunzione) is FasciaTinte fascia)
      {
         _factory.MostraPannello("proprieta");
         if (tonalita.Colora)
         {
            Messaggio = Lingua.Istanza.T("regolazione.tonalita.conColora", "Con Colora l'immagine ha una tinta sola: le fasce non servono");
         }

         tonalita.ScegliFascia(fascia);
         return;
      }

      if (RegolazioniDaCambiare(documento).Count == 0)
      {
         return;
      }

      _factory.MostraPannello("proprieta");
      switch (idFunzione)
      {
         case "layer.adjustment.hue.colorize":
            tonalita.Colora = !tonalita.Colora;
            break;
         case "layer.adjustment.hue.prominent":
            tonalita.UsaPrevalenti();
            break;
         case "layer.adjustment.hue.onImage":
            tonalita.UsaStrumento(StrumentoTinte.SullImmagine);
            break;
         case "layer.adjustment.hue.resetRange" or "layer.adjustment.channel.reset":
            if (!tonalita.FasciaModificata)
            {
               Messaggio = Lingua.Istanza.T("regolazione.tonalita.fascia.uguale", "Questa fascia è già com'era all'inizio");
            }

            tonalita.RipristinaFascia();
            break;
         default:
            if (!tonalita.PuoLimiti)
            {
               Messaggio = Lingua.Istanza.T("regolazione.tonalita.senzaFascia", "Prima scegli una fascia: tutte le tinte insieme non hanno limiti");
            }
            else if (idFunzione == "layer.adjustment.hue.invertRange")
            {
               tonalita.InvertiFascia();
            }
            else
            {
               tonalita.UsaStrumento(idFunzione switch { "layer.adjustment.hue.dropperAdd" => StrumentoTinte.Aggiungi, "layer.adjustment.hue.dropperSubtract" => StrumentoTinte.Togli, _ => StrumentoTinte.Scegli });
            }

            break;
      }
   }

   //La fascia di un comando; null se il comando fa altro
   private static FasciaTinte? Fascia(string idFunzione) => idFunzione switch
   {
      "layer.adjustment.channel.rgb" => FasciaTinte.Tutte,
      "layer.adjustment.channel.red" => FasciaTinte.Rossi,
      "layer.adjustment.channel.green" => FasciaTinte.Gialli,
      "layer.adjustment.channel.blue" => FasciaTinte.Verdi,
      "layer.adjustment.hue.cyans" => FasciaTinte.Cianici,
      "layer.adjustment.hue.blues" => FasciaTinte.Blu,
      "layer.adjustment.hue.magentas" => FasciaTinte.Magenta,
      _ => null
   };
}
