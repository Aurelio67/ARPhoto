using ARPhoto.Catalogo;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.ViewModels;

/// <summary>
/// File › Nuovo: la finestra con i formati pronti, le impostazioni e Parti da un'immagine (la mostra la View, attraverso l'evento),
/// e le schede della Home che creano subito un documento. I formati usati e i predefiniti personali restano nelle impostazioni.
/// </summary>
public sealed partial class MainWindowViewModel
{
   /// <summary>La finestra mostra File › Nuovo: restituisce il formato da creare, o null se si annulla</summary>
   public event Func<NuovoDocumentoViewModel, Task<FormatoDocumento?>>? RichiestaNuovoDocumento;

   /// <summary>Scheda della Home: documento nuovo nel formato, senza passare dalla finestra</summary>
   [RelayCommand]
   private void NuovoDocumento(PredefinitoDocumento? predefinito)
   {
      predefinito ??= Predefiniti[0];
      Crea(predefinito.Formato, null);
   }

   /// <summary>File › Nuovo… (Ctrl+N, pulsante della Home): la finestra riparte dall'ultimo formato usato</summary>
   [RelayCommand]
   private async Task NuovoConFinestra()
   {
      if (RichiestaNuovoDocumento is null)
      {
         return;
      }

      FormatoDocumento iniziale = _impostazioni.Impostazioni.UltimoNuovo ?? Predefiniti[0].Formato;
      NuovoDocumentoViewModel finestra = new(iniziale, _factory.ProssimoSenzaTitolo, _impostazioni.Impostazioni.FormatiRecenti,
         _impostazioni.Impostazioni.PredefinitiPersonali, _impostazioni.Impostazioni.PreferitiNuovo,
         _factory.Documenti.Select(d => (d.Nome, new FormatoDocumento
         {
            Larghezza = d.Documento.Larghezza,
            Altezza = d.Documento.Altezza,
            Risoluzione = d.Documento.Risoluzione
         })))
      {
         //Parti da un'immagine: la stessa scelta di File › Apri, dall'ultima cartella usata
         ScegliImmagini = async () => RichiestaFileDaAprire is null
            ? []
            : await RichiestaFileDaAprire(_impostazioni.Impostazioni.UltimaCartella)
      };

      FormatoDocumento? formato = await RichiestaNuovoDocumento(finestra);

      //Recenti tolti, predefiniti salvati e preferiti restano anche se si chiude senza creare
      _impostazioni.Impostazioni.FormatiRecenti = [.. finestra.Recenti];
      _impostazioni.Impostazioni.PredefinitiPersonali = [.. finestra.Personali];
      _impostazioni.Impostazioni.PreferitiNuovo = [.. finestra.Preferiti];
      if (formato is null)
      {
         if (finestra.ImmaginiDaAprire.Count > 0)
         {
            _impostazioni.Impostazioni.UltimaCartella = Path.GetDirectoryName(finestra.ImmaginiDaAprire[0]);
            _impostazioni.Salva();
            await ApriFile(finestra.ImmaginiDaAprire);
            return;
         }

         _impostazioni.Salva();
         return;
      }

      Crea(formato, finestra.Nome);
   }

   //Crea il documento e ricorda il formato (in cima ai recenti, e la prossima finestra Nuovo riparte da lì)
   private void Crea(FormatoDocumento formato, string? nome)
   {
      formato = formato with { Nome = string.Empty };
      DocumentoViewModel documento;
      try
      {
         documento = _factory.NuovoDocumento(formato, nome);
      }
      catch (OutOfMemoryException ex)
      {
         Log.Warning(ex, "Documento nuovo non creato: {Larghezza} × {Altezza}", formato.LarghezzaPixel, formato.AltezzaPixel);
         Avviso?.Invoke(CatalogoFunzioni.Trova("file.new")?.Titolo ?? "ARPhoto",
            Lingua.Istanza.F("nuovo.erroreCreazione", formato.LarghezzaPixel, formato.AltezzaPixel));
         return;
      }

      List<FormatoDocumento> recenti = _impostazioni.Impostazioni.FormatiRecenti;
      _ = recenti.RemoveAll(f => f.StessoDocumento(formato));
      recenti.Insert(0, formato);
      if (recenti.Count > NuovoDocumentoViewModel.MassimoRecenti)
      {
         recenti.RemoveRange(NuovoDocumentoViewModel.MassimoRecenti, recenti.Count - NuovoDocumentoViewModel.MassimoRecenti);
      }

      _impostazioni.Impostazioni.UltimoNuovo = formato;
      _impostazioni.Salva();
      HomeVisibile = false;
      Log.Information("Nuovo documento {Nome}: {Larghezza} × {Altezza} a {Risoluzione} ppi, sfondo {Sfondo}",
         documento.Nome, formato.LarghezzaPixel, formato.AltezzaPixel, formato.Risoluzione, formato.Sfondo);
   }
}
