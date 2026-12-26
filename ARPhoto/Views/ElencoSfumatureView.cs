using Avalonia;
using Avalonia.Controls;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using ARPhoto.ViewModels;
using Serilog;

namespace ARPhoto.Views;

/// <summary>L'elenco delle sfumature: nella tendina accanto alla sfumatura di un effetto, nella finestra che la modifica e in una finestra sua</summary>
public sealed class ElencoSfumatureView : ElencoGruppiView
{
   /// <summary>La sfumatura che "Nuova" aggiunge all'elenco; null = se ne fa una</summary>
   public Func<Gradiente>? Attuale { get; set; }

   /// <summary>Le sfumature di un file scelto dall'utente, con il nome del file; null se rinuncia o il file non va bene, e glielo dice</summary>
   internal static async Task<(IReadOnlyList<Gradiente> Lette, string Nome)?> Leggi(Window finestra)
   {
      string titolo = Lingua.Istanza.T("sfumature.carica.titolo", "Carica sfumature");
      if (await Scegli(finestra, titolo, Tipo(NomeElenco, FileSfumature.Estensione)) is not string percorso)
      {
         return null;
      }

      try
      {
         IReadOnlyList<Gradiente> lette = FileSfumature.Leggi(percorso);
         if (lette.Count > 0)
         {
            return (lette, Path.GetFileNameWithoutExtension(percorso));
         }
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
      {
         Log.Warning(ex, "Sfumature non lette da {File}", percorso);
      }

      _ = await ConfermaWindow.Chiedi(finestra, titolo, Lingua.Istanza.F("sfumature.carica.errore", Path.GetFileName(percorso)));
      return null;
   }

   internal static Task Scrivi(Window finestra, IReadOnlyList<Gradiente> sfumature, string nome) => Scrivi(finestra, Lingua.Istanza.T("sfumature.salva.titolo", "Salva sfumature"),
      nome, Tipo(NomeElenco, FileSfumature.Estensione), FileSfumature.Estensione, percorso => FileSfumature.Scrivi(percorso, sfumature));

   protected override async Task<VoceElenco?> Crea(ElencoGruppiViewModel elenco, Window finestra) =>
      (Attuale?.Invoke() ?? await ModificaSfumaturaWindow.Mostra(finestra, elenco.Voce is VoceSfumatura voce ? ElencoSfumatureViewModel.ConAttuali(voce.Gradiente) : GradientiInclusi.Iniziale, MetodoSfumatura.Uniforme, (ElencoSfumatureViewModel)elenco))
         is Gradiente nuova ? new VoceSfumatura(nuova) : null;

   protected override void Aggiungi(ElencoGruppiViewModel elenco, VoceElenco voce, string nome) => ((ElencoSfumatureViewModel)elenco).Evidenzia(((ElencoSfumatureViewModel)elenco).Aggiungi(((VoceSfumatura)voce).Gradiente, nome).Gradiente);

   protected override Control Miniatura(VoceElenco voce) => new MiniaturaSfumatura
   {
      Gradiente = ((VoceSfumatura)voce).Gradiente, [!MiniaturaSfumatura.BordoProperty] = Application.Current!.GetResourceObservable("SemiColorBorder").ToBinding()
   };

   protected override async Task<bool> CaricaFile(ElencoGruppiViewModel elenco, Window finestra)
   {
      if (await Leggi(finestra) is not ({ } lette, string nome))
      {
         return false;
      }

      ((ElencoSfumatureViewModel)elenco).AggiungiGruppo(lette, nome);
      return true;
   }

   protected override Task SalvaFile(Window finestra, IReadOnlyList<CartellaElenco> gruppi, string nome) =>
      Scrivi(finestra, [.. gruppi.SelectMany(g => g.Voci).OfType<VoceSfumatura>().Select(v => v.Gradiente)], nome);

   private static string NomeElenco => Lingua.Istanza.T("sfumature.elenco", "Sfumature");
}
