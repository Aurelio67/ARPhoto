using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.ViewModels;

/// <summary>La regolazione Colore e vividezza: il passaggio alla Vividezza di prima e ritorno. Valori pronti, file e contagocce sono quelli di ogni regolazione</summary>
public sealed partial class MainWindowViewModel
{
   private void EseguiVersioneColore(string idFunzione)
   {
      ConfermaPannelli();
      if (DocumentoPerCronologia is not Documenti.DocumentoViewModel documento)
      {
         return;
      }

      ProprietaRegolazioneViewModel regolazione = _factory.Proprieta.Regolazione;
      if (!regolazione.Colore.Ha && !regolazione.ConVividezza)
      {
         Messaggio = Lingua.Istanza.T("regolazione.colore.versione.nessuna", "Serve un livello di regolazione Colore e vividezza o Vividezza");
         return;
      }

      IReadOnlyList<int> indici = RegolazioniDaCambiare(documento);
      if (indici.Count == 0)
      {
         return;
      }

      string versione = idFunzione[(idFunzione.LastIndexOf('.') + 1)..];
      bool persi = versione == "vibrance" && indici.Any(i => documento.Documento.Stato.Livelli[i].Contenuto is ColoreVividezza c && (c.Temperatura != 0 || c.Tinta != 0));
      Modifica(documento, Lingua.Istanza.T("cronologia.regolazione.versioneColore", "Versione del colore"), idFunzione,
         s => RegolazioneLivelli.Converti(s, indici, Diventa, NomiRegolazioni.Automatico, NomiRegolazioni.NomeLivello), indici);
      if (persi)
      {
         Messaggio = Lingua.Istanza.T("regolazione.colore.versione.persi", "Vividezza non ha temperatura e tinta: sono andate via");
      }

      RegolazioneLivello Diventa(RegolazioneLivello valori) => (versione, valori) switch
      {
         ("latest", ColoreVividezza c) => c with { ModoPrecedente = false },
         ("legacy", ColoreVividezza c) => c with { ModoPrecedente = true },
         ("latest", VividezzaColori v) => ColoreVividezza.Da(v, modoPrecedente: false),
         ("legacy", VividezzaColori v) => ColoreVividezza.Da(v, modoPrecedente: true),
         ("vibrance", ColoreVividezza c) => c.InVividezza(),
         _ => valori
      };
   }
}
