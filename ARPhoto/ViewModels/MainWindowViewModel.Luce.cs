using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.ViewModels;

/// <summary>La regolazione Luce: il passaggio alle due versioni di prima, che sono Luminosità/contrasto, e ritorno</summary>
public sealed partial class MainWindowViewModel
{
   private void EseguiVersioneLuce(string idFunzione)
   {
      ConfermaPannelli();
      if (DocumentoPerCronologia is not Documenti.DocumentoViewModel documento)
      {
         return;
      }

      ProprietaRegolazioneViewModel regolazione = _factory.Proprieta.Regolazione;
      if (!regolazione.ConLuce && !regolazione.ConLuminosita)
      {
         Messaggio = Lingua.Istanza.T("regolazione.luce.versione.nessuna", "Serve un livello di regolazione Luce o Luminosità/contrasto");
         return;
      }

      IReadOnlyList<int> indici = RegolazioniDaCambiare(documento);
      if (indici.Count == 0)
      {
         return;
      }

      Modifica(documento, Lingua.Istanza.T("cronologia.regolazione.versioneLuce", "Versione della luce"), idFunzione,
         s => RegolazioneLivelli.Converti(s, indici, Diventa, NomiRegolazioni.Automatico, NomiRegolazioni.NomeLivello), indici);

      RegolazioneLivello Diventa(RegolazioneLivello valori) => (idFunzione[(idFunzione.LastIndexOf('.') + 1)..], valori) switch
      {
         ("latest", LuminositaContrasto l) => LuceImmagine.Da(l),
         ("brightness", LuceImmagine l) => l.InLuminosita(modoPrecedente: false),
         ("legacy", LuceImmagine l) => l.InLuminosita(modoPrecedente: true),
         ("brightness", LuminositaContrasto l) => (l with { ModoPrecedente = false }).NeiLimiti(),
         ("legacy", LuminositaContrasto l) => (l with { ModoPrecedente = true }).NeiLimiti(),
         _ => valori
      };
   }
}
