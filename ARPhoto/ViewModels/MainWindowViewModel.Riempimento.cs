using ARPhoto.Catalogo;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;
using Serilog;
using SkiaSharp;

namespace ARPhoto.ViewModels;

/// <summary>
/// I livelli di riempimento: Nuovo livello di riempimento, Opzioni contenuto livello e Rasterizza. Il colore si prova sul quadro e nei pannelli mentre lo si sceglie,
/// e vale alla conferma, in una sola operazione; annullando non resta niente
/// </summary>
public sealed partial class MainWindowViewModel
{
   /// <summary>La finestra mostra Nuovo livello per un riempimento (stato del documento, nome proposto): restituisce le scelte, o null</summary>
   public event Func<StatoDocumento, string, Task<OpzioniNuovoLivello?>>? RichiestaNuovoRiempimento;

   /// <summary>La finestra mostra la scelta del colore di un riempimento, con il contagocce sul quadro del documento: vero se si conferma</summary>
   public event Func<SceltaTintaViewModel, DocumentoViewModel, Task<bool>>? RichiestaTinta;

   private void InizializzaRiempimento()
   {
      //Dal pannello si sceglie subito il colore; con Alt, prima nome, metodo e opacità
      _factory.Livelli.NuovaTinta = () => _ = NuovaTinta(conFinestra: AltSullaVoce);
      _factory.Proprieta.ColoriRecenti = () => ColoreRecente.Elenco(_impostazioni.Impostazioni);
      _factory.Proprieta.UsaTinta = colore =>
      {
         if (DocumentoPerCronologia is DocumentoViewModel documento)
         {
            CambiaTinta(documento, colore, continua: false);
         }
      };
   }

   /// <summary>Comandi dei livelli di riempimento; false se la funzione non è di questa parte</summary>
   private bool EseguiRiempimento(Funzione funzione)
   {
      switch (funzione.Id)
      {
         case "layer.newFillLayer.tintaUnita":
            _ = NuovaTinta(conFinestra: !AltSullaVoce);
            return true;
         case "layer.contentOptions":
            _ = CambiaContenuto();
            return true;
         case "layer.rasterize.riempimento" or "layer.rasterize.livello" or "layer.rasterize.tuttiILivelli":
            Rasterizza(funzione.Id);
            return true;
      }

      return false;
   }

   private async Task NuovaTinta(bool conFinestra)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      OpzioniNuovoLivello? opzioni = new(NuovoLivello.NomeProposto(stato, Lingua.Istanza.T("riempimento.tinta.nome", "Tinta unita {0}"))) { Colore = GruppiLivelli.ColoreDelGruppo(stato) };
      if (conFinestra && RichiestaNuovoRiempimento is not null)
      {
         opzioni = await RichiestaNuovoRiempimento(stato, opzioni.Nome);
      }

      if (opzioni is null || documento.Documento.Stato != stato)
      {
         return;
      }

      //La stessa maschera per ogni prova e per il livello confermato: non cambia mai
      MascheraLivello? maschera = _impostazioni.Impostazioni.PannelloLivelli.MaschereRiempimento ? MascheraLivello.Uniforme(stato.Larghezza, stato.Altezza, 255) : null;
      SKColor iniziale = ColoreRecente.Elenco(_impostazioni.Impostazioni) is [ColoreRecente primo, ..] ? new SKColor(primo.Colore.R, primo.Colore.G, primo.Colore.B) : SKColors.Black;
      //Anche il livello è sempre lo stesso, o a ogni colore il pannello ne vedrebbe uno nuovo
      long id = 0;
      bool attiva = documento.MascheraAttiva;
      documento.LavoraSullaMaschera(false);
      if (!await ScegliTinta(documento, iniziale, Lingua.Istanza.T("riempimento.tinta.scegli", "Colore della tinta unita"), stato, Nuovo,
             Lingua.Istanza.T("cronologia.nuovaTinta", "Nuova tinta unita"), "layer.newFillLayer.tintaUnita"))
      {
         documento.LavoraSullaMaschera(attiva);
      }

      StatoDocumento Nuovo(StatoDocumento s, SKColor colore)
      {
         StatoDocumento nuovo = RiempimentoLivelli.Nuovo(s, opzioni, new TintaUnita(colore), maschera);
         id = id == 0 ? nuovo.LivelloAttivo!.Id : id;
         return MascheraLivelli.Cambia(nuovo, [nuovo.IndiceAttivo], l => l with { Id = id });
      }
   }

   /// <summary>Opzioni contenuto livello: il colore dei livelli di riempimento selezionati, tutti insieme. Si parte da quello del più alto</summary>
   private async Task CambiaContenuto()
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      IReadOnlyList<int> indici = RiempimentoLivelli.Modificabili(stato);
      if (indici.Count == 0)
      {
         Messaggio = MotivoNoContenuto(stato);
      }
      else if (stato.Livelli[indici[^1]].Contenuto is TintaUnita tinta)
      {
         //Il colore si sceglie guardando l'immagine, non la maschera
         documento.MostraMaschera(VistaMaschera.Nessuna);
         _ = await ScegliTinta(documento, tinta.Colore,
            indici.Count == 1 ? Lingua.Istanza.F("riempimento.tinta.scegliDi", stato.Livelli[indici[0]].Nome) : Lingua.Istanza.F("riempimento.tinta.scegliPiu", indici.Count),
            RiempimentoLivelli.Senza(stato, indici), (s, colore) => RiempimentoLivelli.Cambia(s, indici, new TintaUnita(colore)), Lingua.Istanza.T("cronologia.modificaTinta", "Modifica tinta unita"), "layer.contentOptions");
      }
   }

   //Un colore scelto direttamente nel pannello Proprietà
   private void CambiaTinta(DocumentoViewModel documento, SKColor colore, bool continua)
   {
      StatoDocumento stato = documento.Documento.Stato;
      IReadOnlyList<int> indici = RiempimentoLivelli.Modificabili(stato);
      if (indici.Count == 0)
      {
         Messaggio = MotivoNoContenuto(stato);
         return;
      }

      Modifica(documento, Lingua.Istanza.T("cronologia.modificaTinta", "Modifica tinta unita"), "layer.contentOptions", s => RiempimentoLivelli.Cambia(s, indici, new TintaUnita(colore)), indici, continua);
      ColoreRecente.Ricorda(_impostazioni.Impostazioni, colore);
      _impostazioni.Salva();
      _factory.Proprieta.AggiornaTinta();
   }

   /// <summary>La finestra del colore, con le prove sul quadro e nei pannelli. Vero se si è confermato</summary>
   /// <param name="senza">Il documento senza il riempimento, per il contagocce</param>
   /// <param name="con">Il documento con il riempimento di quel colore</param>
   private async Task<bool> ScegliTinta(DocumentoViewModel documento, SKColor iniziale, string titolo, StatoDocumento senza, Func<StatoDocumento, SKColor, StatoDocumento> con, string nome, string idFunzione)
   {
      if (RichiestaTinta is null)
      {
         return false;
      }

      StatoDocumento stato = documento.Documento.Stato;
      HashSet<SKBitmap> sue = [.. stato.Bitmap];
      SKBitmap? provata = null;
      SceltaTintaViewModel? scelta = null;
      bool finita = false, scoperto = false;
      Action<TintaUnita?> mostra = SoloUltima<TintaUnita>(Mostra);
      scelta = new(iniziale, _impostazioni.Impostazioni, colore => mostra(new TintaUnita(colore)), senza.Unisci, scopri =>
      {
         scoperto = scopri;
         mostra(null);
      }) { Titolo = titolo };
      try
      {
         Mostra(null);
         if (!await RichiestaTinta(scelta, documento))
         {
            return false;
         }

         finita = true;
         Modifica(documento, nome, idFunzione, s => con(s, scelta.Scelto));
         ColoreRecente.Ricorda(_impostazioni.Impostazioni, scelta.Scelto);
         _impostazioni.Salva();
         _factory.Proprieta.AggiornaTinta();
         return true;
      }
      finally
      {
         finita = true;
         //Dopo l'operazione: così il quadro non torna un attimo com'era
         documento.MostraInCorso(null, null);
         provata?.Dispose();
         scelta.Dispose();
      }

      //Il colore di adesso, sempre: chi chiede può dire solo che qualcosa è cambiato
      void Mostra(TintaUnita? _)
      {
         if (finita)
         {
            return;
         }

         try
         {
            StatoDocumento prova = con(stato, scelta!.Scelto);
            SKBitmap? nuova = prova.Livelli.FirstOrDefault(l => l.Contenuto is not null && !sue.Contains(l.Pixel))?.Pixel;
            documento.MostraInCorso(prova, scoperto ? senza : prova);
            provata?.Dispose();
            provata = nuova;
         }
         catch (OutOfMemoryException ex)
         {
            Log.Warning(ex, "Prova della tinta unita non mostrata");
         }
      }
   }

   private void Rasterizza(string idFunzione)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      bool tutti = idFunzione == "layer.rasterize.tuttiILivelli";
      IReadOnlyList<int> indici = RiempimentoLivelli.Rasterizzabili(stato, tutti);
      if (indici.Count == 0)
      {
         Messaggio = MotivoNoRasterizza(stato, tutti);
         return;
      }

      Modifica(documento, idFunzione switch
      {
         "layer.rasterize.riempimento" => Lingua.Istanza.T("cronologia.rasterizza.riempimento", "Rasterizza riempimento"),
         "layer.rasterize.livello" when indici.Count == 1 => Lingua.Istanza.T("cronologia.rasterizza.livello", "Rasterizza livello"),
         _ => Lingua.Istanza.T("cronologia.rasterizza.livelli", "Rasterizza livelli")
      }, idFunzione, s => RiempimentoLivelli.Rasterizza(s, indici));
      Messaggio = indici.Count == 1 ? Lingua.Istanza.F("riempimento.rasterizzato", stato.Livelli[indici[0]].Nome) : Lingua.Istanza.F("riempimento.rasterizzati", indici.Count);
   }

   /// <summary>Perché dei livelli selezionati non si può cambiare il contenuto: nessuno, non di riempimento o bloccati</summary>
   internal static string MotivoNoContenuto(StatoDocumento stato) =>
      stato.Selezionati.Count == 0 ? MotivoNoElimina(stato)
      : stato.Selezionati.FirstOrDefault(i => stato.Livelli[i].Contenuto is not null, -1) is >= 0 and int bloccato ? Lingua.Istanza.F("riempimento.bloccato", stato.Livelli[bloccato].Nome)
      : Lingua.Istanza.T("riempimento.nessuno", "Serve un livello di riempimento: gli altri non hanno un contenuto da scegliere");

   private static string MotivoNoRasterizza(StatoDocumento stato, bool tutti) =>
      !tutti && stato.Selezionati.Count == 0 ? MotivoNoElimina(stato)
      : (tutti ? Enumerable.Range(0, stato.Livelli.Count) : GruppiLivelli.ConContenuto(stato, stato.Selezionati)).FirstOrDefault(i => stato.Livelli[i].Contenuto is not null, -1) is >= 0 and int bloccato
         ? Lingua.Istanza.F("riempimento.bloccato", stato.Livelli[bloccato].Nome)
      : tutti ? Lingua.Istanza.T("riempimento.giaTutti", "I livelli del documento sono già tutti di pixel") : Lingua.Istanza.T("riempimento.giaPixel", "I livelli selezionati sono già di pixel");

   /// <summary>Prima di aprire il menu: le voci dei riempimenti secondo i livelli selezionati</summary>
   private static void AggiornaVociRiempimento(VoceMenu voce, Funzione funzione, StatoDocumento? stato)
   {
      switch (funzione.Id)
      {
         case "layer.newFillLayer.tintaUnita":
            voce.Attiva = stato is not null;
            break;
         case "layer.contentOptions":
            voce.Attiva = stato is not null && RiempimentoLivelli.Modificabili(stato).Count > 0;
            break;
         case "layer.rasterize.riempimento" or "layer.rasterize.livello" or "layer.rasterize.tuttiILivelli":
            voce.Attiva = stato is not null && RiempimentoLivelli.Rasterizzabili(stato, funzione.Id == "layer.rasterize.tuttiILivelli").Count > 0;
            break;
      }
   }
}
