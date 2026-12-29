using System.Text.Json.Serialization;
using ARPhoto.Enums;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Come si presenta il pannello Livelli (finestra Opzioni pannello): salvato nelle impostazioni</summary>
public sealed class OpzioniPannelloLivelli
{
   public DimensioneMiniatura Miniature { get; set; } = DimensioneMiniatura.Piccola;

   public ContenutoMiniatura Contenuto { get; set; } = ContenutoMiniatura.DocumentoIntero;

   /// <summary>Elimina livello chiede conferma (la domanda si può spegnere anche da lei)</summary>
   public bool ChiediElimina { get; set; } = true;

   /// <summary>Elimina livelli nascosti chiede conferma</summary>
   public bool ChiediEliminaNascosti { get; set; } = true;

   /// <summary>Unisci immagine chiede conferma se ci sono livelli nascosti, che andrebbero persi</summary>
   public bool ChiediUnisciImmagine { get; set; } = true;

   /// <summary>Avvisa che gli effetti diventati livelli non si regolano più</summary>
   public bool ChiediCreaLivelli { get; set; } = true;

   /// <summary>Togliendo una maschera dal cestino si chiede se applicarla o eliminarla</summary>
   public bool ChiediEliminaMaschera { get; set; } = true;

   /// <summary>Che cosa si è risposto spegnendo quella domanda: vero = le maschere si applicano</summary>
   public bool ApplicaMascheraTolta { get; set; }

   /// <summary>Trascinando una maschera su un livello che ne ha già una si chiede se sostituirla</summary>
   public bool ChiediSostituisciMaschera { get; set; } = true;

   /// <summary>Il colore della sovrapposizione della maschera (#RRGGBB)</summary>
   public string ColoreMaschera { get; set; } = "#FF0000";

   /// <summary>Quanto copre la sovrapposizione dov'è nascosto tutto, da 0 a 100</summary>
   public int OpacitaMaschera { get; set; } = 50;

   /// <summary>Le copie prendono "copia" (e il numero) nel nome; spenta, tengono il nome dell'originale</summary>
   public bool AggiungiCopia { get; set; } = true;

   /// <summary>Trascinando le righe, il quadro mostra già l'immagine con il nuovo ordine</summary>
   public bool AnteprimaRiordino { get; set; } = true;

   /// <summary>Il primo effetto di un livello apre le righe dei suoi effetti</summary>
   public bool EspandiEffetti { get; set; } = true;

   /// <summary>Un livello di riempimento nasce con una maschera bianca, pronta da dipingere</summary>
   public bool MaschereRiempimento { get; set; } = true;

   /// <summary>La riga del filtro in cima al pannello (☰ › Opzioni filtro)</summary>
   public bool MostraFiltro { get; set; } = true;

   /// <summary>Lato della miniatura in punti dello schermo (0 = nessuna)</summary>
   [JsonIgnore]
   public int Lato => LatoDi(Miniature);

   public static int LatoDi(DimensioneMiniatura dimensione) => dimensione switch
   {
      DimensioneMiniatura.Nessuna => 0,
      DimensioneMiniatura.Media => 56,
      DimensioneMiniatura.Grande => 96,
      _ => 32
   };
}
