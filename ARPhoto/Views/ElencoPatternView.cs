using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using ARPhoto.ViewModels;
using Serilog;
using SkiaSharp;

namespace ARPhoto.Views;

/// <summary>L'elenco dei pattern: nella tendina accanto al pattern di un effetto e in una finestra sua</summary>
public sealed class ElencoPatternView : ElencoGruppiView
{
   /// <summary>Il pattern che "Nuovo" aggiunge all'elenco; null = si parte da un'immagine</summary>
   public Func<Pattern>? Attuale { get; set; }

   /// <summary>Le immagini che si possono leggere</summary>
   private static FilePickerFileType Immagini => new(Lingua.Istanza.T("patterns.immagini", "Immagini")) { Patterns = [.. LetturaImmagini.Formati.SelectMany(f => f.Estensioni).Select(e => "*." + e)] };

   protected override async Task<VoceElenco?> Crea(ElencoGruppiViewModel elenco, Window finestra) => Attuale?.Invoke() is Pattern attuale ? new VocePattern(attuale) : await DaImmagine(finestra);

   protected override void Aggiungi(ElencoGruppiViewModel elenco, VoceElenco voce, string nome)
   {
      VocePattern nuova = ((ElencoPatternViewModel)elenco).Aggiungi(((VocePattern)voce).Pattern, nome);
      //Una copia di quello che si sta usando non cambia niente; uno fatto adesso si vuole vedere
      elenco.Scegli(nuova);
   }

   protected override Control Miniatura(VoceElenco voce) => new MiniaturaPattern
   {
      Pattern = ((VocePattern)voce).Pattern, [!MiniaturaPattern.BordoProperty] = Application.Current!.GetResourceObservable("SemiColorBorder").ToBinding()
   };

   protected override void AltreNuove(MenuFlyout menu)
   {
      if (DataContext is ElencoPatternViewModel elenco)
      {
         Voce(menu, elenco.Testo("daImmagine"), () => Con(async (_, finestra) =>
         {
            if (await DaImmagine(finestra) is VocePattern nuova)
            {
               await Aggiungi(elenco, finestra, nuova);
            }
         }));
      }
   }

   protected override async Task<bool> CaricaFile(ElencoGruppiViewModel elenco, Window finestra)
   {
      string titolo = Lingua.Istanza.T("patterns.carica.titolo", "Carica pattern");
      if (await Scegli(finestra, titolo, Tipo(NomeElenco, FilePattern.Estensione)) is not string percorso)
      {
         return false;
      }

      try
      {
         IReadOnlyList<GruppoPattern> letti = await Task.Run(() => FilePattern.Leggi(percorso));
         if (letti.Count > 0)
         {
            ((ElencoPatternViewModel)elenco).AggiungiGruppi(letti, Path.GetFileNameWithoutExtension(percorso));
            return true;
         }
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
      {
         Log.Warning(ex, "Pattern non letti da {File}", percorso);
      }

      _ = await ConfermaWindow.Chiedi(finestra, titolo, Lingua.Istanza.F("patterns.carica.errore", Path.GetFileName(percorso)));
      return false;
   }

   protected override Task SalvaFile(Window finestra, IReadOnlyList<CartellaElenco> gruppi, string nome) => Scrivi(finestra, Lingua.Istanza.T("patterns.salva.titolo", "Salva pattern"),
      nome, Tipo(NomeElenco, FilePattern.Estensione), FilePattern.Estensione, percorso => FilePattern.Scrivi(percorso, [.. gruppi.Select(g => new GruppoPattern(g.Nome, [.. g.Voci.OfType<VocePattern>().Select(v => v.Pattern)]))]));

   private static string NomeElenco => Lingua.Istanza.T("patterns.elenco", "Pattern");

   //Un'immagine intera, com'è: i suoi bordi si toccano quando il disegno si ripete
   private static async Task<VocePattern?> DaImmagine(Window finestra)
   {
      string titolo = Lingua.Istanza.T("patterns.daImmagine.titolo", "Pattern da un'immagine");
      if (await Scegli(finestra, titolo, Immagini) is not string percorso)
      {
         return null;
      }

      try
      {
         return new(await Task.Run(() =>
         {
            using Documento documento = LetturaImmagini.Leggi(percorso);
            SKBitmap pixel = documento.Stato.Livelli[0].Pixel;
            return (long)pixel.Width * pixel.Height <= Pattern.PixelMassimi ? Pattern.Da(Path.GetFileNameWithoutExtension(percorso), pixel) : throw new InvalidDataException("Immagine troppo grande per un pattern");
         }));
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ImmagineNonLeggibileException)
      {
         Log.Warning(ex, "Pattern non creato da {File}", percorso);
         _ = await ConfermaWindow.Chiedi(finestra, titolo, Lingua.Istanza.F("patterns.daImmagine.errore", Path.GetFileName(percorso), Pattern.PixelMassimi >> 20));
         return null;
      }
   }
}
