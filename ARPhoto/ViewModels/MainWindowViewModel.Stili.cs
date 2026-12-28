using ARPhoto.Catalogo;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.ViewModels;

/// <summary>Gli stili dell'elenco: darli ai livelli selezionati, o a quello su cui si trascinano, provarli sul quadro e farne di nuovi. Un'operazione per volta nella cronologia</summary>
public sealed partial class MainWindowViewModel
{
   private const string IdApplicaStile = "style.presets.apply";

   //Il documento su cui si sta provando uno stile, e la prova che si vede
   private DocumentoViewModel? _stileProvato;

   /// <summary>La finestra chiede il nome di uno stile nuovo; null se si annulla</summary>
   public event Func<ElencoStiliViewModel, Task<StilePronto?>>? RichiestaNuovoStile;

   private StiliViewModel PannelloStili => _factory.Stili;

   private ElencoStiliViewModel Stili => PannelloStili.Elenco!;

   private void InizializzaStili()
   {
      Action<StilePronto?> prova = SoloUltima<StilePronto>(MostraStileProvato);
      PannelloStili.Elenco = new ElencoStiliViewModel(_impostazioni.Impostazioni, _impostazioni.Salva)
      {
         Uso = new((stile, unisci) => ApplicaStile(stile, unisci), prova, () => PannelloStili.DaSalvare)
      };
      _factory.Livelli.ApplicaStile = (stile, indice, unisci) => ApplicaStile(stile, unisci, indice);
   }

   //Quando si smette, il quadro torna com'era solo se lo stile si stava provando: un'altra prova in corso non si tocca
   private void MostraStileProvato(StilePronto? stile)
   {
      _stileProvato?.MostraAnteprima(null);
      _stileProvato = null;
      if (stile is not null && DocumentoPerCronologia is DocumentoViewModel documento && documento.Documento.Stato is StatoDocumento stato
          && GestioneStile.Applica(stato, stato.Selezionati, stile, unisci: false) is StatoDocumento prova && prova != stato)
      {
         _stileProvato = documento;
         documento.MostraAnteprima(prova);
      }
   }

   /// <summary>Dà uno stile ai livelli selezionati o, trascinandolo, al livello indicato, che diventa quello attivo</summary>
   private void ApplicaStile(StilePronto stile, bool unisci, int? indice = null)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         Messaggio = Lingua.Istanza.T("stili.senzaDocumento", "Apri un documento e seleziona un livello: lo stile si dà a lui");
         return;
      }

      ConfermaPannelli();
      StatoDocumento prima = documento.Documento.Stato, scelto = indice is int uno ? prima.ConSelezionati([uno]) : prima;
      if (!scelto.Selezionati.Any(i => GestioneStile.Modificabile(scelto, i)))
      {
         Messaggio = MotivoNoStile(scelto.Selezionati.Count > 1 ? scelto.ConSelezionati([scelto.IndiceAttivo]) : scelto);
         return;
      }

      if (indice is int suo)
      {
         documento.Documento.SelezionaLivello(suo);
      }

      CambiaStili(documento, Lingua.Istanza.T("stili.applica", "Applica stile"), IdApplicaStile, s => GestioneStile.Applica(s, s.Selezionati, stile, unisci));
      Stili.Ricorda(stile);
   }

   /// <summary>Uno stile lasciato in un punto del quadro va al livello che si vede lì</summary>
   /// <returns>Falso se in quel punto non c'è un livello</returns>
   public bool ApplicaStileNelPunto(DocumentoViewModel documento, StilePronto stile, double x, double y, bool unisci)
   {
      if (documento != DocumentoPerCronologia || GestioneStile.SottoPunto(documento.Documento.Stato, (int)Math.Floor(x), (int)Math.Floor(y)) is not int indice)
      {
         return false;
      }

      ApplicaStile(stile, unisci, indice);
      return true;
   }

   private bool EseguiStili(Funzione funzione)
   {
      switch (funzione.Id)
      {
         case IdApplicaStile:
            //Quello evidenziato o, se non ce n'è uno, l'ultimo usato; altrimenti si sceglie nel pannello
            if ((Stili.Voce ?? Stili.Recenti.FirstOrDefault()) is VoceStilePronto voce)
            {
               ApplicaStile(voce.Stile, unisci: false);
               return true;
            }

            MostraAreaDiLavoro();
            _factory.MostraPannello("stili");
            Messaggio = Lingua.Istanza.T("stili.scegli", "Scegli uno stile nel pannello Stili");
            return true;
         case "style.presets.new":
            _ = NuovoStile();
            return true;
         case "style.presets.edit" or "style.presets.importAsl" or "style.presets.exportAsl" or "style.presets.reset":
            _ = MostraStili(funzione.Id);
            return true;
         case "layer.layerStyle.makeDefault" or "layer.layerStyle.defaultFor":
            CambiaPredefiniti(funzione);
            return true;
         default:
            return false;
      }
   }

   private async Task NuovoStile()
   {
      if (!Stili.PuoCreare)
      {
         Messaggio = DocumentoPerCronologia?.Documento.Stato.LivelloAttivo is { Sfondo: false } ? Lingua.Istanza.T("stileLivello.senzaStile") : Lingua.Istanza.T("livelli.nessunoSelezionato");
         return;
      }

      if (RichiestaNuovoStile is not null && await RichiestaNuovoStile(Stili) is StilePronto stile)
      {
         _ = Stili.Aggiungi(stile);
         MostraAreaDiLavoro();
         _factory.MostraPannello("stili");
      }
   }

   //Nella finestra per mettere in ordine un clic sceglie e basta
   private async Task MostraStili(string comando)
   {
      UsoStili? uso = Stili.Uso;
      Stili.Uso = uso! with { Applica = null, Prova = null };
      try
      {
         if (RichiestaElenco is not null)
         {
            await RichiestaElenco(Stili, comando);
         }
      }
      finally
      {
         Stili.Uso = uso;
      }
   }

   //Gli effetti del livello attivo danno i valori con cui nasceranno i prossimi, o riprendono quelli
   private void CambiaPredefiniti(Funzione funzione)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      bool imposta = funzione.Id == "layer.layerStyle.makeDefault";
      if (stato.Selezionati.Count != 1 || (!imposta && !StileLivello.Possibile(stato)))
      {
         Messaggio = MotivoNoStile(stato);
         return;
      }

      if (stato.LivelloAttivo!.Effetti.Vuoto)
      {
         Messaggio = MotivoNoEffetti;
         return;
      }

      StileLivelloViewModel scelte = new(stato.LivelloAttivo, impostazioni: _impostazioni.Impostazioni, salva: _impostazioni.Salva, luce: stato.Luce);
      if (imposta)
      {
         scelte.ImpostaPredefiniti();
         Messaggio = Lingua.Istanza.F("stileLivello.predefinitiSalvati", stato.LivelloAttivo.Nome);
         return;
      }

      scelte.RipristinaPredefiniti();
      Modifica(documento, funzione.Titolo, funzione.Id, s => StileLivello.Imposta(s, s.IndiceAttivo, scelte.Opzioni));
   }
}
