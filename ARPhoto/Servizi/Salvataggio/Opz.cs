using ARPhoto.Localizzazione;
using SkiaSharp;

namespace ARPhoto.Servizi.Salvataggio;

/// <summary>Mattoni comuni delle finestre delle opzioni (qualità, mascherino, metadati) e scorciatoie per i testi tradotti</summary>
internal static class Opz
{
   /// <summary>Testo tradotto con la chiave "formati.&lt;chiave&gt;"</summary>
   public static string T(string chiave, string testo) => Lingua.Istanza.T("formati." + chiave, testo);

   /// <summary>Una voce di una scelta; il testo ha la chiave "formati.&lt;chiave&gt;"</summary>
   public static VoceScelta V(string valore, string chiave, string testo, string? funzione = null, Func<bool>? attivaSe = null) =>
      new(valore, T(chiave, testo), funzione) { AttivaSe = attivaSe };

   /// <summary>Una scelta a pulsanti di opzione</summary>
   public static OpzioneScelta Scelta(string chiave, string titolo, string predefinita, params VoceScelta[] voci) =>
      new(chiave, titolo, voci, predefinita);

   /// <summary>Una scelta a elenco a discesa che vale solo in certe condizioni</summary>
   public static OpzioneScelta ElencoSe(Func<bool> attivaSe, string chiave, string titolo, string predefinita, params VoceScelta[] voci) =>
      new(chiave, titolo, voci, predefinita, comeElenco: true) { AttivaSe = attivaSe };

   /// <summary>Una scelta a elenco a discesa</summary>
   public static OpzioneScelta Elenco(string chiave, string titolo, string predefinita, params VoceScelta[] voci) =>
      new(chiave, titolo, voci, predefinita, comeElenco: true);

   public static OpzioneCasella Casella(string chiave, string titolo, bool predefinita) => new(chiave, titolo, predefinita);

   /// <summary>
   /// Qualità da 0 a 100 con i livelli pronti (Bassa, Media, Alta, Massima) e il cursore tra file più leggero e più fedele
   /// </summary>
   public static OpzioneNumero Qualita(int predefinita, int bassa = 30, int media = 60, int alta = 80, int massima = 95, Func<bool>? attivaSe = null, int minimo = 0) =>
      new("qualita", T("qualita", "Qualità"), minimo, 100, predefinita,
      [
         V(bassa.ToString(), "qualita.bassa", "Bassa"),
         V(media.ToString(), "qualita.media", "Media"),
         V(alta.ToString(), "qualita.alta", "Alta"),
         V(massima.ToString(), "qualita.massima", "Massima")
      ])
      {
         EtichettaMinimo = T("qualita.leggero", "file più leggero"),
         EtichettaMassimo = T("qualita.fedele", "file più fedele"),
         AttivaSe = attivaSe
      };

   /// <summary>Compressione senza perdita o con perdita (WebP, AVIF, JPEG XL)</summary>
   public static OpzioneScelta Compressione(string predefinita = "perdita") =>
      Scelta("compressione", T("compressione", "Compressione"), predefinita,
         V("senzaPerdita", "compressione.senzaPerdita", "Senza perdita"),
         V("perdita", "compressione.perdita", "Con perdita"));

   /// <summary>
   /// Colore su cui si fondono le parti trasparenti, nei formati che non le tengono. Primo piano, sfondo e colore
   /// personale arrivano con i colori di primo piano e di sfondo.
   /// </summary>
   public static OpzioneScelta Mascherino(bool conNessuno = false, bool conGrigioWeb = false, Func<bool>? attivaSe = null)
   {
      List<VoceScelta> voci = [];
      if (conNessuno)
      {
         voci.Add(V("nessuno", "mascherino.nessuno", "Nessuno"));
      }

      voci.Add(V("primoPiano", "mascherino.primoPiano", "Colore di primo piano", "tools.defaultColors"));
      voci.Add(V("sfondo", "mascherino.sfondo", "Colore di sfondo", "tools.defaultColors"));
      voci.Add(V("bianco", "mascherino.bianco", "Bianco"));
      voci.Add(V("nero", "mascherino.nero", "Nero"));
      voci.Add(V("grigio50", "mascherino.grigio50", "Grigio 50%"));
      if (conGrigioWeb)
      {
         voci.Add(V("grigioWeb", "mascherino.grigioWeb", "Grigio dei browser"));
      }

      voci.Add(V("personale", "mascherino.personale", "Personale…", "tools.defaultColors"));
      return new OpzioneScelta("mascherino", T("mascherino", "Mascherino"), voci, "bianco", comeElenco: true) { AttivaSe = attivaSe };
   }

   /// <summary>Il colore del mascherino scelto (bianco se non c'è o è "nessuno")</summary>
   public static SKColor ColoreMascherino(OpzioniFormato? opzioni) => (opzioni?.Scelta("mascherino") ?? string.Empty) switch
   {
      "nero" => SKColors.Black,
      "grigio50" => new SKColor(128, 128, 128),
      "grigioWeb" => new SKColor(192, 192, 192),
      _ => SKColors.White
   };

   /// <summary>Metadati XMP, EXIF e dati in più dell'editor: arrivano con Info file, che li legge e li tiene nel documento</summary>
   public static GruppoOpzioni Metadati() => new(T("metadati", "Metadati"),
      new OpzioneCasella("xmp", T("metadati.xmp", "Includi metadati XMP"), false) { Funzione = "file.info" },
      new OpzioneCasella("exif", T("metadati.exif", "Includi metadati EXIF"), false) { Funzione = "file.info" },
      new OpzioneCasella("extra", T("metadati.extra", "Includi i dati in più dell'editor"), false) { Funzione = "file.info" });

   /// <summary>Velocità di codifica: più lenta, file più piccolo</summary>
   public static OpzioneScelta Velocita(string predefinita) => Elenco("velocita", T("velocita", "Velocità"), predefinita,
      V("velocissima", "velocita.velocissima", "Velocissima (file più grande)"),
      V("veloce", "velocita.veloce", "Veloce (più grande)"),
      V("media", "velocita.media", "Media (buon peso)"),
      V("lenta", "velocita.lenta", "Lenta (più piccolo)"),
      V("lentissima", "velocita.lentissima", "Lentissima (file più piccolo)"));

   /// <summary>Avviso per i formati che non tengono la trasparenza</summary>
   public static string? AvvisoTrasparenza(ImmagineDaSalvare immagine, string nome) =>
      immagine.Trasparente ? Lingua.Istanza.F("formati.senzaTrasparenza", nome) : null;
}
