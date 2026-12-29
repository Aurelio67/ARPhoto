using System.Globalization;
using ARPhoto.Catalogo;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;
using ARPhoto.ViewModels.Pannelli;
using SkiaSharp;

namespace ARPhoto.ViewModels;

/// <summary>
/// Le maschere di livello: aggiungi, elimina, applica, disattiva, scollega, sposta su un altro livello; lavorare sulla maschera o sui pixel,
/// vedere sul quadro la maschera da sola o in sovrapposizione e le sue opzioni. I comandi valgono per tutti i livelli selezionati che possono
/// </summary>
public sealed partial class MainWindowViewModel
{
   /// <summary>La finestra fa una domanda con una o due risposte</summary>
   public event Func<Domanda, Task<RispostaDomanda>>? RichiestaDomanda;

   /// <summary>La finestra mostra Opzioni maschera (colore con l'alfa, prova sul quadro): restituisce il colore confermato, o null</summary>
   public event Func<SKColor, Action<SKColor>, Task<SKColor?>>? RichiestaOpzioniMaschera;

   private void InizializzaMaschere()
   {
      LivelliViewModel pannello = _factory.Livelli;
      pannello.DisattivaMaschera = indice => CambiaMaschera([indice], disattiva: true);
      pannello.ScollegaMaschera = indice => CambiaMaschera([indice], disattiva: false);
      pannello.TogliMaschera = (indice, chiedi) => _ = TogliMaschera(indice, chiedi);
      pannello.SpostaMaschera = (da, a, copia, inverti) => _ = SpostaMaschera(da, a, copia, inverti);
      pannello.VediMaschera = VediMaschera;

      ProprietaViewModel proprieta = _factory.Proprieta;
      proprieta.Comando = id => Esegui(CatalogoFunzioni.Trova(id));
      proprieta.Avvisa = testo => Messaggio = testo;
      proprieta.Densita.Imposta = (documento, valore) => CambiaProprietaMaschera(documento, "layer.layerMask.density", Lingua.Istanza.T("cronologia.maschera.densita", "Densità maschera di livello"),
         s => ProprietaMaschera.Densita(s, (int)valore), Lingua.Istanza.F("proprieta.densita", $"{valore:0}%"), continua: true);
      proprieta.Sfumatura.Imposta = (documento, valore) => CambiaProprietaMaschera(documento, "layer.layerMask.feather", Lingua.Istanza.T("cronologia.maschera.sfumatura", "Sfumatura maschera di livello"),
         s => ProprietaMaschera.Sfumatura(s, valore), Lingua.Istanza.F("proprieta.sfumatura", valore.ToString("0.0", CultureInfo.CurrentCulture)), continua: true);
   }

   //Il nome, l'opacità, la sfumatura... che si stanno scrivendo in un pannello valgono già per il comando che parte (Salva, Duplica...)
   private void ConfermaPannelli()
   {
      _factory.Livelli.ConfermaInSospeso();
      _factory.Proprieta.ConfermaInSospeso();
   }

   /// <summary>Comandi delle maschere; false se la funzione non è di questa parte</summary>
   private bool EseguiMaschere(Funzione funzione)
   {
      switch (funzione.Id)
      {
         case "layer.layerMask.mostraTutto":
            AggiungiMaschera(TipoMaschera.MostraTutto, funzione.Id);
            return true;
         case "layer.layerMask.nascondiTutto":
            AggiungiMaschera(TipoMaschera.NascondiTutto, funzione.Id);
            return true;
         case "layer.layerMask.daTrasparenza":
            AggiungiMaschera(TipoMaschera.DaTrasparenza, funzione.Id);
            return true;
         case "layer.layerMask.elimina" or "layer.layerMask.applica":
            TogliMaschere(applica: funzione.Id == "layer.layerMask.applica");
            return true;
         //Canc con la maschera attiva toglie lei, non il livello
         case "layer.deleteQuick" when DocumentoPerCronologia?.MascheraAttiva == true:
            TogliMaschere(applica: false);
            return true;
         case "layer.layerMask.disattiva" or "layer.layerMask.scollega":
            CambiaMaschera(Selezionati, disattiva: funzione.Id == "layer.layerMask.disattiva");
            return true;
         case "layer.layerMask.density":
            VaiProprietaMaschera(_factory.Proprieta.Densita);
            return true;
         case "layer.layerMask.feather":
            VaiProprietaMaschera(_factory.Proprieta.Sfumatura);
            return true;
         //Con la maschera attiva Inverti rovescia lei, non i pixel
         case "layer.layerMask.invert":
         case "image.adjustments.inverti" when DocumentoPerCronologia?.MascheraAttiva == true:
            if (DocumentoPerCronologia is DocumentoViewModel daInvertire)
            {
               string inverti = Lingua.Istanza.T("cronologia.maschera.inverti", "Inverti maschera di livello");
               CambiaProprietaMaschera(daInvertire, "layer.layerMask.invert", inverti, ProprietaMaschera.Inverti, inverti, continua: false);
            }

            return true;
         case "layer.layerMask.resetProperties":
            if (DocumentoPerCronologia is DocumentoViewModel daRipristinare)
            {
               CambiaProprietaMaschera(daRipristinare, funzione.Id, Lingua.Istanza.T("cronologia.maschera.ripristina", "Ripristina densità e sfumatura"), ProprietaMaschera.Ripristina,
                  Lingua.Istanza.T("proprieta.ripristinata", "La maschera è com'è: densità 100%, nessuna sfumatura"), continua: false);
            }

            return true;
         case "layer.layerMask.edit" or "channel.target.layerMask":
            if (ConUnaMaschera() is DocumentoViewModel conMaschera)
            {
               conMaschera.LavoraSullaMaschera(true);
               Messaggio = Lingua.Istanza.F("livelli.maschera.attiva", conMaschera.Documento.LivelloAttivo!.Nome);
            }

            return true;
         case "channel.target.composite":
            DocumentoPerCronologia?.LavoraSullaMaschera(false);
            return true;
         case "view.layerMask":
            VediMaschera(VistaMaschera.Sola);
            return true;
         case "layer.toggleMaskOverlay":
            VediMaschera(VistaMaschera.Sovrapposta);
            return true;
         case "layer.layerMask.options":
            _ = MostraOpzioniMaschera();
            return true;
         case "layer.layerMask.moveTo":
            //Si trascina nel pannello: il comando lo mostra e dice come
            MostraAreaDiLavoro();
            _factory.MostraPannello("livelli");
            Messaggio = Lingua.Istanza.T("livelli.maschera.comeSpostare", "Trascina la miniatura della maschera sulla riga di un altro livello · Alt: copia · Shift: invertita");
            return true;
      }

      return false;
   }

   //Densità, sfumatura e inversione: valgono per tutte le maschere selezionate; quelle dei livelli bloccati del tutto restano com'erano, e lo si dice
   private void CambiaProprietaMaschera(DocumentoViewModel documento, string idFunzione, string nome, Func<StatoDocumento, StatoDocumento> operazione, string messaggio, bool continua)
   {
      StatoDocumento stato = documento.Documento.Stato;
      IReadOnlyList<int> maschere = ProprietaMaschera.Modificabili(stato);
      if (maschere.Count == 0)
      {
         Messaggio = MotivoNoTogliMaschera(stato, applica: false);
         return;
      }

      Modifica(documento, nome, idFunzione, operazione, maschere, continua);
      int bloccate = MascheraLivelli.ConMaschera(stato).Count - maschere.Count;
      Messaggio = messaggio + (bloccate > 0 ? " · " + Lingua.Istanza.F("livelli.blocchi.saltati", bloccate) : string.Empty);
   }

   //Il comando porta nel pannello, dove il valore si scrive
   private void VaiProprietaMaschera(CampoMaschera campo)
   {
      MostraAreaDiLavoro();
      _factory.MostraPannello("proprieta");
      if (campo.Possibile)
      {
         campo.Scrivi();
      }
      else if (DocumentoPerCronologia is DocumentoViewModel documento)
      {
         Messaggio = MotivoNoTogliMaschera(documento.Documento.Stato, applica: false);
      }
   }

   private void AggiungiMaschera(TipoMaschera tipo, string idFunzione)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      if (MascheraLivelli.Aggiungibili(stato, tipo).Count == 0)
      {
         Messaggio = MotivoNoMaschera(stato, tipo);
         return;
      }

      Modifica(documento, Lingua.Istanza.T("cronologia.maschera.aggiungi", "Aggiungi maschera di livello"), idFunzione, s => MascheraLivelli.Aggiungi(s, tipo, NomeDaSfondo(s)));
      documento.LavoraSullaMaschera(true);
   }

   //Lo Sfondo che prende una maschera diventa un livello
   private static string NomeDaSfondo(StatoDocumento stato) => SfondoLivello.NomeProposto(stato, Lingua.Istanza.T("livello.nome", "Livello {0}"));

   private void TogliMaschere(bool applica)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      IReadOnlyList<int> indici = applica ? MascheraLivelli.Applicabili(stato) : MascheraLivelli.Eliminabili(stato);
      if (indici.Count == 0)
      {
         Messaggio = MotivoNoTogliMaschera(stato, applica);
         return;
      }

      TogliMaschere(documento, indici, applica);
   }

   private void TogliMaschere(DocumentoViewModel documento, IReadOnlyList<int> indici, bool applica) =>
      Modifica(documento, applica ? Lingua.Istanza.T("cronologia.maschera.applica", "Applica maschera di livello") : Lingua.Istanza.T("cronologia.maschera.elimina", "Elimina maschera di livello"),
         applica ? "layer.layerMask.applica" : "layer.layerMask.elimina", s => applica ? MascheraLivelli.Applica(s, indici) : MascheraLivelli.Elimina(s, indici));

   /// <summary>Dal cestino: prima di togliere la maschera di un livello si chiede se applicarla; quella di un gruppo o di un riempimento si può solo eliminare</summary>
   private async Task TogliMaschera(int indice, bool chiedi)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      if (MascheraLivelli.Eliminabili(stato.ConSelezionati([indice])).Count == 0)
      {
         Messaggio = MotivoNoTogliMaschera(stato.ConSelezionati([indice]), applica: false);
         return;
      }

      Livello livello = stato.Livelli[indice];
      OpzioniPannelloLivelli opzioni = _impostazioni.Impostazioni.PannelloLivelli;
      bool conPixel = livello is { Gruppo: false, Contenuto: null }, applica = chiedi && conPixel && opzioni.ApplicaMascheraTolta;
      if (chiedi && opzioni.ChiediEliminaMaschera && RichiestaDomanda is not null)
      {
         string titolo = Lingua.Istanza.T("cronologia.maschera.elimina", "Elimina maschera di livello"), elimina = Lingua.Istanza.T("livelli.maschera.elimina", "Elimina");
         RispostaDomanda risposta = await RichiestaDomanda(!conPixel
            ? new Domanda(titolo, livello.Gruppo ? Lingua.Istanza.F("livelli.maschera.domandaGruppo", livello.Nome) : Lingua.Istanza.F("livelli.maschera.domandaRiempimento", livello.Nome), elimina, Spegnibile: true)
            : new Domanda(titolo, Lingua.Istanza.F("livelli.maschera.domanda", livello.Nome), Lingua.Istanza.T("livelli.maschera.applica", "Applica"), elimina, Spegnibile: true));
         if (risposta.Scelta == SceltaDomanda.Annulla)
         {
            return;
         }

         applica = conPixel && risposta.Scelta == SceltaDomanda.Prima;
         if (risposta.NonChiederePiu)
         {
            opzioni.ChiediEliminaMaschera = false;
            opzioni.ApplicaMascheraTolta = applica;
            _impostazioni.Salva();
         }
      }

      TogliMaschere(documento, [indice], applica);
   }

   /// <summary>Disattiva o attiva, scollega o collega, le maschere dei livelli indicati: se ce n'è una attiva (o collegata) vale per tutte</summary>
   private void CambiaMaschera(IReadOnlyList<int> indici, bool disattiva)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato.ConSelezionati(indici);
      if (MascheraLivelli.ConMaschera(stato).Count == 0)
      {
         Messaggio = MotivoNoTogliMaschera(stato, applica: false);
         return;
      }

      bool metti = disattiva ? MascheraLivelli.DaDisattivare(stato) : MascheraLivelli.DaScollegare(stato);
      if (disattiva)
      {
         Modifica(documento, metti ? Lingua.Istanza.T("cronologia.maschera.disattiva", "Disattiva maschera di livello") : Lingua.Istanza.T("cronologia.maschera.attiva", "Attiva maschera di livello"),
            "layer.layerMask.disattiva", s => MascheraLivelli.Disattiva(s, indici, metti));
      }
      else
      {
         Modifica(documento, metti ? Lingua.Istanza.T("cronologia.maschera.scollega", "Scollega maschera") : Lingua.Istanza.T("cronologia.maschera.collega", "Collega maschera"),
            "layer.layerMask.scollega", s => MascheraLivelli.Scollega(s, indici, metti));
      }
   }

   /// <summary>Maschera trascinata su un altro livello; se ne ha già una si chiede prima di sostituirla</summary>
   private async Task SpostaMaschera(int da, int a, bool copia, bool inverti)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento || da == a)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      if (!MascheraLivelli.Spostabile(stato, da, a, copia))
      {
         int bloccato = BlocchiLivelli.Vale(stato, a, BlocchiLivello.Tutto) ? a : da;
         Messaggio = Lingua.Istanza.F("livelli.maschera.bloccato", stato.Livelli[bloccato].Nome);
         return;
      }

      OpzioniPannelloLivelli opzioni = _impostazioni.Impostazioni.PannelloLivelli;
      string titolo = copia ? Lingua.Istanza.T("cronologia.maschera.copia", "Copia maschera di livello") : Lingua.Istanza.T("cronologia.maschera.sposta", "Sposta maschera di livello");
      if (stato.Livelli[a].Maschera is not null && opzioni.ChiediSostituisciMaschera && RichiestaDomanda is not null)
      {
         RispostaDomanda risposta = await RichiestaDomanda(new Domanda(titolo, Lingua.Istanza.F("livelli.maschera.sostituire", stato.Livelli[a].Nome),
            Lingua.Istanza.T("livelli.maschera.sostituisci", "Sostituisci"), Spegnibile: true));
         if (risposta.Scelta == SceltaDomanda.Annulla)
         {
            return;
         }

         if (risposta.NonChiederePiu)
         {
            opzioni.ChiediSostituisciMaschera = false;
            _impostazioni.Salva();
         }
      }

      documento.LavoraSullaMaschera(false);
      Modifica(documento, titolo, "layer.layerMask.moveTo", s => MascheraLivelli.Sposta(s, da, a, copia, inverti, NomeDaSfondo(s)));
   }

   #region Vedere la maschera

   //Il documento, se è selezionato un solo livello con la maschera; altrimenti la barra di stato dice perché no
   private DocumentoViewModel? ConUnaMaschera()
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return null;
      }

      if (documento.MascheraSelezionata is null)
      {
         Messaggio = documento.Documento.Stato.Selezionati.Count > 1
            ? Lingua.Istanza.T("livelli.maschera.unoSolo", "Per lavorare su una maschera va selezionato un solo livello")
            : MotivoNoTogliMaschera(documento.Documento.Stato, applica: false);
         return null;
      }

      return documento;
   }

   /// <summary>Accende la vista indicata o, se è già quella, torna all'immagine</summary>
   private void VediMaschera(VistaMaschera vista)
   {
      if (ConUnaMaschera() is not DocumentoViewModel documento)
      {
         return;
      }

      documento.ColoreMaschera = ColoreMaschera;
      documento.MostraMaschera(documento.VistaMaschera == vista ? VistaMaschera.Nessuna : vista);
      Messaggio = documento.VistaMaschera switch
      {
         VistaMaschera.Sola => Lingua.Istanza.T("livelli.maschera.vistaSola", "Il quadro mostra solo la maschera · Alt+clic sulla sua miniatura: torna l'immagine"),
         VistaMaschera.Sovrapposta => Lingua.Istanza.T("livelli.maschera.vistaSopra", "Il colore copre dove la maschera nasconde · \\: torna l'immagine"),
         _ => string.Empty
      };
   }

   private SKColor ColoreMaschera
   {
      get
      {
         OpzioniPannelloLivelli opzioni = _impostazioni.Impostazioni.PannelloLivelli;
         return (SKColor.TryParse(opzioni.ColoreMaschera, out SKColor colore) ? colore : SKColors.Red).WithAlpha((byte)Math.Round(Math.Clamp(opzioni.OpacitaMaschera, 0, 100) * 2.55));
      }
   }

   /// <summary>Colore e opacità della sovrapposizione: mentre si scelgono si vedono sul quadro; annullando torna tutto com'era</summary>
   private async Task MostraOpzioniMaschera()
   {
      if (RichiestaOpzioniMaschera is null)
      {
         return;
      }

      DocumentoViewModel? documento = DocumentoPerCronologia?.MascheraSelezionata is null ? null : DocumentoPerCronologia;
      SKColor prima = ColoreMaschera;
      bool attiva = documento?.MascheraAttiva == true;
      VistaMaschera vista = documento?.VistaMaschera ?? VistaMaschera.Nessuna;
      if (documento is not null)
      {
         documento.ColoreMaschera = prima;
         documento.MostraMaschera(VistaMaschera.Sovrapposta);
      }

      SKColor? scelto = await RichiestaOpzioniMaschera(prima, colore =>
      {
         if (documento is not null)
         {
            documento.ColoreMaschera = colore;
         }
      });

      if (scelto is SKColor nuovo)
      {
         OpzioniPannelloLivelli opzioni = _impostazioni.Impostazioni.PannelloLivelli;
         opzioni.ColoreMaschera = $"#{nuovo.Red:X2}{nuovo.Green:X2}{nuovo.Blue:X2}";
         opzioni.OpacitaMaschera = (int)Math.Round(nuovo.Alpha / 2.55);
         _impostazioni.Salva();
      }

      if (documento is not null)
      {
         documento.MostraMaschera(vista);
         documento.LavoraSullaMaschera(attiva);
         documento.ColoreMaschera = scelto ?? prima;
      }
   }

   #endregion

   /// <summary>Perché ai livelli selezionati non si può aggiungere una maschera: nessuno, ce l'hanno già, bloccati, o senza trasparenza da prendere</summary>
   internal static string MotivoNoMaschera(StatoDocumento stato, TipoMaschera tipo) =>
      stato.Selezionati.Count == 0 ? MotivoNoElimina(stato)
      : stato.Selezionati.All(i => stato.Livelli[i].Maschera is not null) ? Lingua.Istanza.T("livelli.maschera.gia", "Il livello ha già una maschera")
      : stato.Selezionati.FirstOrDefault(i => stato.Livelli[i].Maschera is null && BlocchiLivelli.Vale(stato, i, BlocchiLivello.Tutto), -1) is >= 0 and int bloccato
         && MascheraLivelli.Aggiungibili(stato, TipoMaschera.MostraTutto).Count == 0 ? Lingua.Istanza.F("livelli.maschera.bloccato", stato.Livelli[bloccato].Nome)
      : tipo == TipoMaschera.DaTrasparenza ? Lingua.Istanza.T("livelli.maschera.senzaTrasparenza", "Serve un livello con parti trasparenti")
      : Lingua.Istanza.T("livelli.maschera.gia", "Il livello ha già una maschera");

   /// <summary>Perché le maschere dei livelli selezionati non si possono togliere o applicare: non ce ne sono, bloccate, o di un gruppo</summary>
   internal static string MotivoNoTogliMaschera(StatoDocumento stato, bool applica)
   {
      IReadOnlyList<int> con = MascheraLivelli.ConMaschera(stato);
      return stato.Selezionati.Count == 0 ? Lingua.Istanza.T("livelli.nessunoSelezionato", "Nessun livello è selezionato")
         : con.Count == 0 ? Lingua.Istanza.T("livelli.maschera.nessuna", "Nessuno dei livelli selezionati ha una maschera")
         : applica && MascheraLivelli.Eliminabili(stato).Count > 0 ? MascheraLivelli.Eliminabili(stato).Any(i => stato.Livelli[i].Contenuto is RegolazioneLivello)
            ? Lingua.Istanza.T("livelli.maschera.regolazione", "La maschera di un livello di regolazione non si può applicare: il livello non ha pixel suoi")
            : MascheraLivelli.Eliminabili(stato).Any(i => stato.Livelli[i].Contenuto is not null)
            ? Lingua.Istanza.T("livelli.maschera.riempimento", "La maschera di un livello di riempimento non si può applicare finché non lo si rasterizza: il suo contenuto copre sempre tutto il quadro")
            : Lingua.Istanza.T("livelli.maschera.gruppo", "La maschera di un gruppo non si può applicare: il gruppo non ha pixel suoi")
         : Lingua.Istanza.F("livelli.maschera.bloccato", stato.Livelli[con[^1]].Nome);
   }

   /// <summary>Prima di aprire il menu: le voci delle maschere secondo i livelli selezionati</summary>
   private void AggiornaVociMaschere(VoceMenu voce, Funzione funzione)
   {
      DocumentoViewModel? documento = DocumentoPerCronologia;
      if (LivelliViewModel.MascheraPossibile(documento, funzione.Id) is bool possibile)
      {
         voce.Attiva = possibile;
         voce.Titolo = LivelliViewModel.TitoloMaschera(documento?.Documento.Stato, funzione.Id) ?? voce.Titolo;
         voce.Spuntata = possibile && LivelliViewModel.MascheraAccesa(documento, funzione.Id);
      }
   }
}
