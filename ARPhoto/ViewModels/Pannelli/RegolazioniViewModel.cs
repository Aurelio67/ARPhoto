using ARPhoto.Catalogo;
using ARPhoto.Localizzazione;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Pannello Regolazioni: un pulsante per ogni regolazione, che la aggiunge sopra il livello attivo. Quelle non ancora realizzate si vedono spente e dicono quando arrivano</summary>
public sealed partial class RegolazioniViewModel : PannelloViewModel
{
   private static readonly string[] _nuove = ["light", "colorVibrance", "clarityDehaze", "grain", "openColorIO"];

   /// <summary>Gli ID delle regolazioni che nel menu vengono dopo quelle classiche</summary>
   internal static IReadOnlyList<string> Altre { get; } = [.. _nuove.Select(n => "layer.newAdjustmentLayer." + n)];

   public RegolazioniViewModel()
   {
      Voci =
      [
         .. CatalogoFunzioni.IdRegolazioni.OfType<string>().Concat(Altre).Select(id => new VoceRegolazione(
            new PulsanteLivelli(id, NomiRegolazioni.Icona(id), i => Nuova?.Invoke(i),
               () => Lingua.Istanza.F("regolazioni.aggiungi", VoceRegolazione.NomeDi(id)), () => Documento is not null)))
      ];
      Predefiniti =
      [
         new("adjustment.presets.new", MaterialIconKind.PlusBoxOutline, i => Comando?.Invoke(i)),
         new("adjustment.presets.newGroup", MaterialIconKind.FolderOutline, i => Comando?.Invoke(i)),
         new("adjustment.presets.delete", MaterialIconKind.DeleteOutline, i => Comando?.Invoke(i))
      ];
   }

   /// <summary>Aggiunge subito la regolazione con quell'ID; con Alt, prima la finestra con nome e opzioni</summary>
   public Action<string>? Nuova { get; set; }

   /// <summary>Le scelte del pannello; le tiene chi ha le impostazioni</summary>
   public OpzioniRegolazioni Opzioni
   {
      get;
      set
      {
         field = value;
         AggiornaOpzioni();
      }
   } = new();

   public IReadOnlyList<VoceRegolazione> Voci { get; }

   /// <summary>I pulsanti dei predefiniti, in fondo: si accendono con la loro funzione</summary>
   public IReadOnlyList<PulsanteLivelli> Predefiniti { get; }

   /// <summary>Il documento attivo: senza, non c'è dove aggiungere</summary>
   public DocumentoViewModel? Documento
   {
      get;
      set
      {
         field = value;
         foreach (VoceRegolazione voce in Voci)
         {
            voce.Pulsante.AggiornaAttivo();
         }
      }
   }

   public bool InElenco => Opzioni.InElenco;

   public bool InGriglia => !InElenco;

   public string TitoloMenu => Lingua.Istanza.T("cronologia.menu", "Menu del pannello");

   /// <summary>Menu ☰ del pannello</summary>
   public IReadOnlyList<VoceMenu> VociMenu()
   {
      return
      [
         Spunta("adjustment.addMask", Opzioni.Maschera),
         Spunta("adjustment.clip", Opzioni.Ritaglia),
         Spunta("layer.adjustment.autoSelect", Opzioni.SelezionaParametro),
         VoceMenu.Separatore,
         Spunta("adjustment.listView", Opzioni.InElenco),
         VoceMenu.Separatore,
         .. Predefiniti.Select(p => Voce(p.Id))
      ];

      VoceMenu Spunta(string id, bool accesa)
      {
         VoceMenu voce = Voce(id);
         voce.Spuntata = accesa;
         return voce;
      }
   }

   public void AggiornaOpzioni()
   {
      OnPropertyChanged(nameof(InElenco));
      OnPropertyChanged(nameof(InGriglia));
   }

   public override void AggiornaTesti()
   {
      base.AggiornaTesti();
      foreach (VoceRegolazione voce in Voci)
      {
         voce.AggiornaTesti();
      }

      foreach (PulsanteLivelli pulsante in Predefiniti)
      {
         pulsante.AggiornaTesti();
      }

      OnPropertyChanged(nameof(TitoloMenu));
   }
}

/// <summary>Una regolazione del pannello: il suo pulsante e il nome senza i puntini</summary>
public sealed class VoceRegolazione(PulsanteLivelli pulsante) : ObservableObject
{
   public PulsanteLivelli Pulsante => pulsante;

   public string Nome => NomeDi(pulsante.Id);

   internal static string NomeDi(string id) => (CatalogoFunzioni.Trova(id)?.Titolo ?? id).TrimEnd('…');

   public void AggiornaTesti()
   {
      pulsante.AggiornaTesti();
      OnPropertyChanged(nameof(Nome));
   }
}
