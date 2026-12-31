using Avalonia.Threading;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>I toni di quello che c'è sotto la regolazione selezionata, per il suo istogramma: si misurano una volta, e di nuovo solo se sotto cambia qualcosa</summary>
/// <param name="documento">Il documento del pannello</param>
/// <param name="serve">La regolazione è di quelle che mostrano i toni</param>
/// <param name="pronti">Si sono appena misurati: chi li mostra si aggiorna</param>
internal sealed class ToniMisurati(Func<DocumentoViewModel?> documento, Func<bool> serve, Action pronti)
{
   //I toni, e lo stato in cui sono stati misurati
   private (StatoDocumento Stato, int Indice, ToniSotto Toni)? _misurati;
   private bool _inCoda;

   /// <summary>I toni sotto il livello che si regola; null se non sono pronti, e allora si misurano appena si può</summary>
   public ToniSotto? Adesso()
   {
      if (documento()?.Documento.Stato is not StatoDocumento stato || ParteRegolazioneViewModel.Posto(stato) is not int indice)
      {
         return null;
      }

      ToniSotto? toni = Misurati(stato, indice);
      if (toni is null)
      {
         Misura();
      }

      return toni;
   }

   /// <summary>I toni sotto quel livello: quelli già misurati, se sotto non è cambiato niente</summary>
   public ToniSotto Toni(StatoDocumento stato, int indice)
   {
      ToniSotto toni = Misurati(stato, indice) ?? RegolazioneLivelli.Toni(stato, indice);
      _misurati = (stato, indice, toni);
      return toni;
   }

   /// <summary>La regolazione non c'è più: lo stato in cui si era misurato si può liberare</summary>
   public void Dimentica() => _misurati = null;

   private ToniSotto? Misurati(StatoDocumento stato, int indice)
   {
      if (_misurati is not (StatoDocumento prima, int posto, ToniSotto toni) || posto != indice || !RegolazioneLivelli.StessiToni(prima, stato, indice))
      {
         return null;
      }

      _misurati = (stato, indice, toni);
      return toni;
   }

   //Comporre un'immagine grande richiede tempo: prima si aggiorna il pannello
   private void Misura()
   {
      if (_inCoda)
      {
         return;
      }

      _inCoda = true;
      Dispatcher.UIThread.Post(() =>
      {
         _inCoda = false;
         if (serve() && documento()?.Documento.Stato is StatoDocumento stato && ParteRegolazioneViewModel.Posto(stato) is int indice)
         {
            _ = Toni(stato, indice);
            pronti();
         }
      }, DispatcherPriority.Background);
   }
}
