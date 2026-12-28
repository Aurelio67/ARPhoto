using ARPhoto.Catalogo;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.ViewModels;

/// <summary>
/// I comandi sugli stili che i livelli hanno già: copia, incolla, cancella, nascondi, scala e lo spostamento degli effetti da un livello a un altro.
/// Lo stile copiato è uno per tutto il programma, e vale per ogni documento
/// </summary>
public sealed partial class MainWindowViewModel
{
   private void GestisciStile(Funzione funzione)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      if (!LivelliViewModel.PossibileGestione(funzione.Id, stato, _factory.Livelli.StileCopiato))
      {
         Messaggio = MotivoNoGestione(funzione.Id, stato);
         return;
      }

      switch (funzione.Id)
      {
         case "layer.layerStyle.copiaStileLivello":
            //Il documento non cambia, e la cronologia non ha una riga in più
            _factory.Livelli.StileCopiato = StileCopiato.Di(stato.LivelloAttivo!);
            Messaggio = Lingua.Istanza.F("stileLivello.copiato", stato.LivelloAttivo!.Nome);
            break;
         case "layer.layerStyle.incollaStileLivello":
            CambiaStili(documento, funzione.Titolo, funzione.Id, s => GestioneStile.Incolla(s, _factory.Livelli.StileCopiato!));
            break;
         case "layer.layerStyle.cancellaStileLivello":
            CambiaStili(documento, funzione.Titolo, funzione.Id, GestioneStile.Cancella);
            break;
         case "layer.layerStyle.clearDisabled":
            CambiaStili(documento, funzione.Titolo, funzione.Id, s => GestioneStile.CancellaSpenti(s, tutti: false));
            break;
         case "layer.layerStyle.clearAllDisabled":
            Modifica(documento, funzione.Titolo, funzione.Id, s => GestioneStile.CancellaSpenti(s, tutti: true));
            break;
         case "layer.layerStyle.nascondiTuttiGliEffetti" or "layer.layerStyle.showAllEffects":
            CambiaVisibilita(funzione.Titolo, funzione.Id, s => s.ConEffettiNascosti(funzione.Id == "layer.layerStyle.nascondiTuttiGliEffetti"));
            break;
         case "layer.layerStyle.scalaEffetti":
            _ = MostraScalaEffetti(documento);
            break;
         case "layer.layerStyle.creaLivello":
            _ = CreaDagliEffetti(documento);
            break;
         default:
            break;
      }
   }

   //Lo Sfondo e i livelli bloccati restano com'erano: se ce ne sono fra i selezionati si dice
   private void CambiaStili(DocumentoViewModel documento, string nome, string idFunzione, Func<StatoDocumento, StatoDocumento> operazione)
   {
      StatoDocumento prima = documento.Documento.Stato;
      int fermi = prima.Selezionati.Count(i => !GestioneStile.Modificabile(prima, i));
      Modifica(documento, nome, idFunzione, s => ConEffettiNuovi(s, operazione(s)));
      if (fermi > 0 && documento.Documento.Stato != prima)
      {
         Messaggio = Lingua.Istanza.F("stileLivello.saltati", nome, prima.Selezionati.Count - fermi, prima.Selezionati.Count);
      }
   }

   //Con l'opzione del pannello spenta i primi effetti di un livello arrivano con le righe già chiuse
   private StatoDocumento ConEffettiNuovi(StatoDocumento prima, StatoDocumento dopo) => _impostazioni.Impostazioni.PannelloLivelli.EspandiEffetti || dopo == prima
      ? dopo
      : Enumerable.Range(0, dopo.Livelli.Count).Aggregate(dopo, (s, i) => ConRigheChiuse(s, i, prima.Livelli[i].Effetti.Vuoto && !dopo.Livelli[i].Effetti.Vuoto));

   private static string MotivoNoGestione(string id, StatoDocumento stato)
   {
      switch (id)
      {
         case "layer.layerStyle.clearAllDisabled":
            return Lingua.Istanza.T("stileLivello.nessunoSpento", "Non ci sono effetti disattivati da togliere");
         case "layer.layerStyle.nascondiTuttiGliEffetti":
            return stato.EffettiNascosti ? RigaLivello.MotivoNascosti : Lingua.Istanza.T("stileLivello.senzaEffetti", "Nessun livello del documento ha effetti");
         case "layer.layerStyle.showAllEffects":
            return Lingua.Istanza.T("stileLivello.giaMostrati", "Gli effetti del documento non sono nascosti");
         default:
            break;
      }

      if (id == "layer.layerStyle.incollaStileLivello" && stato.Selezionati.Count > 0 && stato.Selezionati.Any(i => GestioneStile.Modificabile(stato, i)))
      {
         return Lingua.Istanza.T("stileLivello.nienteCopiato", "Prima copia lo stile di un livello");
      }

      bool copia = id == "layer.layerStyle.copiaStileLivello";
      if (stato.Selezionati.Count == 0 || (copia && (stato.Selezionati.Count > 1 || stato.LivelloAttivo!.Sfondo)))
      {
         return MotivoNoStile(stato);
      }

      if (id == "layer.layerStyle.creaLivello" && stato.Selezionati.Count > 1)
      {
         return Lingua.Istanza.T("creaLivelli.unoSolo", "Seleziona un livello solo: gli effetti si trasformano un livello per volta");
      }

      return !copia && !stato.Selezionati.Any(i => GestioneStile.Modificabile(stato, i)) ? MotivoNoStile(stato.ConSelezionati([stato.IndiceAttivo]))
         : id switch
         {
            "layer.layerStyle.clearDisabled" => Lingua.Istanza.T("stileLivello.nessunoSpento", "Non ci sono effetti disattivati da togliere"),
            "layer.layerStyle.scalaEffetti" => Lingua.Istanza.T("stileLivello.nessunoAcceso", "I livelli selezionati non hanno effetti accesi"),
            "layer.layerStyle.creaLivello" => Lingua.Istanza.T("creaLivelli.nessunoAcceso", "Il livello selezionato non ha effetti accesi"),
            _ => Lingua.Istanza.T("stileLivello.senzaStile", "I livelli selezionati non hanno effetti né opzioni di fusione cambiate")
         };
   }

   /// <summary>Un effetto o, con <paramref name="posto"/> negativo, tutti, trascinati su un altro livello</summary>
   private void SpostaEffetto(int da, int posto, int a, bool copia)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento || da == a)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      if (!GestioneStile.Spostabile(stato, da, a, copia))
      {
         Messaggio = MotivoNoStile(stato.ConSelezionati([GestioneStile.Modificabile(stato, a) ? da : a]));
         return;
      }

      if (GestioneStile.Sposta(stato, da, posto, a, copia) is null)
      {
         Messaggio = Lingua.Istanza.F("stileLivello.copia.troppe", EffettiLivello.CopieMassime);
         return;
      }

      string nome = (posto < 0, copia) switch
      {
         (true, false) => Lingua.Istanza.T("effetti.spostaTutti", "Sposta effetti di livello"),
         (true, true) => Lingua.Istanza.T("effetti.duplicaTutti", "Duplica effetti di livello"),
         (false, false) => Lingua.Istanza.T("effetti.sposta", "Sposta effetto di livello"),
         _ => Lingua.Istanza.T("effetti.duplica", "Duplica effetto di livello")
      };
      Modifica(documento, nome, "layer.layerStyle.transferEffects", s => ConEffettiNuovi(s, GestioneStile.Sposta(s, da, posto, a, copia)!));
   }

   //Gli effetti del livello selezionato diventano livelli, dopo un avviso che si può spegnere
   private async Task CreaDagliEffetti(DocumentoViewModel documento)
   {
      StatoDocumento prima = documento.Documento.Stato;
      Livello livello = prima.LivelloAttivo!;
      string titolo = LivelliViewModel.TitoloCreaLivelli(prima);
      OpzioniPannelloLivelli opzioni = _impostazioni.Impostazioni.PannelloLivelli;
      if (opzioni.ChiediCreaLivelli && RichiestaConfermaElimina is not null)
      {
         RispostaConferma risposta = await RichiestaConfermaElimina(titolo, Lingua.Istanza.F("creaLivelli.avviso", livello.Nome));
         if (!risposta.Conferma)
         {
            return;
         }

         if (risposta.NonChiederePiu)
         {
            opzioni.ChiediCreaLivelli = false;
            _impostazioni.Salva();
         }
      }

      Modifica(documento, titolo, "layer.layerStyle.creaLivello", s => CreaLivelli.Applica(s, (parte, copia) => NomeCreato(livello.Nome, parte, copia)));
      StatoDocumento dopo = documento.Documento.Stato;
      if (dopo == prima)
      {
         return;
      }

      int quanti = dopo.Livelli.Count - prima.Livelli.Count;
      Messaggio = quanti == 0 ? Lingua.Istanza.F("creaLivelli.niente", livello.Nome)
         : !livello.Visibile || !livello.Effetti.Visibili || prima.EffettiNascosti ? Lingua.Istanza.F("creaLivelli.nascosti", quanti, livello.Nome)
         : quanti == 1 ? Lingua.Istanza.F("creaLivelli.uno", livello.Nome) : Lingua.Istanza.F("creaLivelli.fatti", quanti, livello.Nome);
   }

   //La copia più alta di un effetto non ha un numero, le altre hanno il loro posto
   private static string NomeCreato(string livello, ParteEffetto parte, int copia)
   {
      string chiave = parte.ToString(), nome = Lingua.Istanza.F("creaLivelli.nome", livello, Lingua.Istanza.T($"creaLivelli.parte.{char.ToLowerInvariant(chiave[0])}{chiave[1..]}"));
      return copia == 0 ? nome : $"{nome} {copia}";
   }

   /// <summary>La finestra mostra Scala effetti: vero se si conferma</summary>
   public event Func<ScalaEffettiViewModel, Task<bool>>? RichiestaScalaEffetti;

   private async Task MostraScalaEffetti(DocumentoViewModel documento)
   {
      if (RichiestaScalaEffetti is null)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      bool finita = false;
      Action<StatoDocumento?> mostra = SoloUltima<StatoDocumento>(prova =>
      {
         if (!finita)
         {
            documento.MostraAnteprima(prova);
         }
      });
      try
      {
         ScalaEffettiViewModel finestra = new(stato, percento => mostra(percento is int p ? ScalaEffetti.Applica(stato, p) : null));
         if (await RichiestaScalaEffetti(finestra))
         {
            CambiaStili(documento, Lingua.Istanza.T("scalaEffetti.titolo", "Scala effetti"), "layer.layerStyle.scalaEffetti", s => ScalaEffetti.Applica(s, finestra.Percento));
         }
      }
      finally
      {
         finita = true;
         documento.MostraAnteprima(null);
      }
   }
}
