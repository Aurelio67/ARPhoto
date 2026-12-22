using System.Globalization;
using Avalonia;
using Avalonia.Media;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;

namespace ARPhoto.ViewModels;

/// <summary>Da dove viene un formato pronto: decide il nome mostrato e se si può togliere dall'elenco</summary>
public enum TipoPredefinito
{
   /// <summary>Uno dei formati inclusi nell'app (nome tradotto)</summary>
   Incluso,

   /// <summary>Un formato usato di recente</summary>
   Recente,

   /// <summary>Un predefinito salvato dall'utente (nome suo)</summary>
   Personale,

   /// <summary>Le dimensioni di un documento aperto</summary>
   Aperto,

   /// <summary>Un formato segnato con la stella (con il nome che aveva la sua scheda)</summary>
   Preferito
}

/// <summary>Formato pronto per un nuovo documento: schede della Home e della finestra Nuovo</summary>
public sealed partial class PredefinitoDocumento : ObservableObject
{
   private readonly string? _nomeBase;

   /// <summary>Formato incluso, in pixel</summary>
   public PredefinitoDocumento(string chiave, string nomeBase, int larghezza, int altezza, int risoluzione, MaterialIconKind icona)
      : this(chiave, nomeBase, larghezza, altezza, UnitaMisura.Pixel, risoluzione, icona)
   {
   }

   /// <summary>Formato incluso, nell'unità indicata (per la stampa: millimetri, centimetri, pollici); sigla: la serie del foglio (A, B, C)</summary>
   public PredefinitoDocumento(string chiave, string nomeBase, double larghezza, double altezza, UnitaMisura unita, double risoluzione,
      MaterialIconKind icona, string? sigla = null)
   {
      Chiave = "predefinito." + chiave;
      _nomeBase = nomeBase;
      Icona = icona;
      Sigla = sigla;
      Tipo = TipoPredefinito.Incluso;
      Formato = new FormatoDocumento
      {
         Larghezza = larghezza,
         Altezza = altezza,
         Unita = unita,
         Risoluzione = risoluzione
      };
   }

   private PredefinitoDocumento(FormatoDocumento formato, TipoPredefinito tipo, string? nome, MaterialIconKind icona)
   {
      Chiave = string.Empty;
      Formato = formato;
      Tipo = tipo;
      _nomeBase = nome;
      Icona = icona;
   }

   /// <summary>Formato usato di recente, predefinito personale, preferito o documento aperto</summary>
   public static PredefinitoDocumento Da(FormatoDocumento formato, TipoPredefinito tipo, string? nome = null) => new(formato, tipo, nome, tipo switch
   {
      TipoPredefinito.Recente => MaterialIconKind.History,
      TipoPredefinito.Personale => MaterialIconKind.BookmarkOutline,
      TipoPredefinito.Preferito => MaterialIconKind.StarOutline,
      _ => MaterialIconKind.FileImageOutline
   });

   /// <summary>Chiave del nome nei file delle lingue (vuota se il nome non si traduce)</summary>
   public string Chiave { get; }

   /// <summary>Nome italiano scritto nel codice (per i formati inclusi), usato se manca nei file delle lingue</summary>
   public string? NomeBase => Tipo == TipoPredefinito.Incluso ? _nomeBase : null;

   public TipoPredefinito Tipo { get; }

   public FormatoDocumento Formato { get; }

   public MaterialIconKind Icona { get; }

   /// <summary>Serie del foglio (A, B, C) scritta nell'anteprima al posto dell'icona</summary>
   public string? Sigla { get; }

   public bool HaSigla => Sigla is not null;

   /// <summary>Segnato con la stella: compare fra i Preferiti</summary>
   [ObservableProperty]
   public partial bool Preferito { get; set; }

   /// <summary>Nome della scheda: tradotto per quelli inclusi, le dimensioni per i recenti</summary>
   public string Nome => Tipo switch
   {
      TipoPredefinito.Incluso => Lingua.Istanza.T(Chiave, _nomeBase),
      TipoPredefinito.Personale or TipoPredefinito.Preferito => Formato.Nome,
      TipoPredefinito.Aperto => _nomeBase ?? string.Empty,
      _ => Misura(Formato)
   };

   public int Larghezza => Formato.LarghezzaPixel;

   public int Altezza => Formato.AltezzaPixel;

   public int Risoluzione => (int)Math.Round(Formato.Risoluzione);

   /// <summary>Riga sotto il nome nella Home: misure e risoluzione (per i recenti, che hanno le misure nel nome: risoluzione e sfondo)</summary>
   public string Dimensioni => Tipo == TipoPredefinito.Recente
      ? $"{Risoluzione} ppi · {NomeSfondo(Formato.Sfondo)}"
      : $"{Misura(Formato)} · {Risoluzione} ppi";

   /// <summary>Prima riga delle schede della finestra Nuovo: le misure nell'unità del formato</summary>
   public string TestoMisura => Misura(Formato);

   /// <summary>Seconda riga delle schede: il nome (per i recenti, che non ne hanno: risoluzione e sfondo)</summary>
   public string TestoNome => Tipo == TipoPredefinito.Recente ? Dimensioni : Nome;

   /// <summary>Suggerimento della scheda: "210 × 297 mm - A4 · 300 ppi"</summary>
   public string Suggerimento => $"{TestoMisura} - {TestoNome}" + (Tipo == TipoPredefinito.Recente ? string.Empty : $" · {Risoluzione} ppi");

   /// <summary>Si può togliere dall'elenco (recenti e predefiniti personali)</summary>
   public bool Rimovibile => Tipo is TipoPredefinito.Recente or TipoPredefinito.Personale;

   /// <summary>Si può rinominare (i predefiniti personali)</summary>
   public bool Rinominabile => Tipo == TipoPredefinito.Personale;

   /// <summary>Voce del menu per toglierlo</summary>
   public string TestoRimuovi => Tipo == TipoPredefinito.Personale
      ? Lingua.Istanza.T("nuovo.eliminaPredefinito", "Elimina")
      : Lingua.Istanza.T("nuovo.togliRecente", "Togli dall'elenco");

   /// <summary>Proporzioni dell'anteprima nella scheda (lato lungo 56)</summary>
   public double AnteprimaLarghezza => Larghezza >= Altezza ? 56 : Math.Max(6, 56.0 * Larghezza / Altezza);

   public double AnteprimaAltezza => Altezza >= Larghezza ? 56 : Math.Max(6, 56.0 * Altezza / Larghezza);

   /// <summary>Colore dello sfondo nell'anteprima (trasparente: si vede la scacchiera sotto)</summary>
   public IBrush PennelloAnteprima => Pennello(Formato);

   /// <summary>L'icona si vede sulle anteprime chiare; su quelle scure si attenua</summary>
   public bool AnteprimaScura => Formato.Sfondo == ContenutoSfondo.Nero;

   /// <summary>Lo stesso formato con lo stesso nome (per riconoscere i preferiti)</summary>
   public bool Uguale(FormatoDocumento formato) => formato.StessoDocumento(Formato) && formato.Unita == Formato.Unita && formato.Nome == Nome;

   /// <summary>Si cerca nel nome e nelle misure</summary>
   public bool Corrisponde(string testo) =>
      Nome.Contains(testo, StringComparison.CurrentCultureIgnoreCase) || Dimensioni.Contains(testo, StringComparison.CurrentCultureIgnoreCase);

   /// <summary>"1920 × 1080 px", "210 × 297 mm"</summary>
   public static string Misura(FormatoDocumento formato)
   {
      int decimali = Misure.Decimali(formato.Unita);
      string larghezza = Math.Round(formato.Larghezza, decimali).ToString(CultureInfo.CurrentCulture);
      string altezza = Math.Round(formato.Altezza, decimali).ToString(CultureInfo.CurrentCulture);
      return $"{larghezza} × {altezza} {SiglaUnita(formato.Unita)}";
   }

   public static string SiglaUnita(UnitaMisura unita) => unita switch
   {
      UnitaMisura.Pollici => "in",
      UnitaMisura.Centimetri => "cm",
      UnitaMisura.Millimetri => "mm",
      UnitaMisura.Punti => "pt",
      UnitaMisura.Pica => "pc",
      _ => "px"
   };

   public static string NomeSfondo(ContenutoSfondo sfondo) => sfondo switch
   {
      ContenutoSfondo.Nero => Lingua.Istanza.T("nuovo.sfondo.nero", "Nero"),
      ContenutoSfondo.Trasparente => Lingua.Istanza.T("nuovo.sfondo.trasparente", "Trasparente"),
      ContenutoSfondo.Personale => Lingua.Istanza.T("nuovo.sfondo.personale", "Personale"),
      _ => Lingua.Istanza.T("nuovo.sfondo.bianco", "Bianco")
   };

   /// <summary>Colore con cui si mostra lo sfondo del formato</summary>
   public static IBrush Pennello(FormatoDocumento formato) => formato.Sfondo switch
   {
      ContenutoSfondo.Nero => Brushes.Black,
      ContenutoSfondo.Trasparente => Brushes.Transparent,
      ContenutoSfondo.Personale when Color.TryParse(formato.ColorePersonale, out Color colore) => new SolidColorBrush(colore),
      _ => Brushes.White
   };
}

/// <summary>
/// Una voce della colonna di sinistra della finestra Nuovo: un gruppo di formati pronti (Stampa, Social, Video...)
/// o un'intestazione (I tuoi predefiniti, Formati documento) che non si sceglie
/// </summary>
public sealed class CategoriaPredefiniti(string chiave, string nomeBase, MaterialIconKind icona, IEnumerable<PredefinitoDocumento> voci,
   bool intestazione = false, bool rientro = true)
{
   /// <summary>Intestazione</summary>
   public CategoriaPredefiniti(string chiave, string nomeBase) : this(chiave, nomeBase, MaterialIconKind.Folder, [], true, false)
   {
   }

   public string Chiave { get; } = chiave;

   public string Nome => Lingua.Istanza.T("nuovo.categoria." + Chiave, nomeBase);

   public MaterialIconKind Icona { get; } = icona;

   /// <summary>Riga di gruppo: non si sceglie, raccoglie le voci rientrate sotto</summary>
   public bool Intestazione { get; } = intestazione;

   public bool Selezionabile => !Intestazione;

   /// <summary>Voce rientrata sotto un'intestazione</summary>
   public bool Rientro { get; } = rientro;

   public Thickness Margine => Rientro ? new Thickness(14, 0, 0, 0) : default;

   public ObservableCollection<PredefinitoDocumento> Voci { get; } = [.. voci];
}

/// <summary>I formati inclusi nell'app, per categoria. I nomi si traducono con le chiavi "predefinito.*"</summary>
public static class PredefinitiDocumento
{
   /// <summary>Quelli più usati: anche le schede della Home</summary>
   public static IReadOnlyList<PredefinitoDocumento> Rapidi { get; } =
   [
      new("web", "Web Full HD", 1920, 1080, 72, MaterialIconKind.Monitor),
      new("4k", "Ultra HD 4K", 3840, 2160, 72, MaterialIconKind.Television),
      new("quadrato", "Post quadrato", 1080, 1080, 72, MaterialIconKind.CropSquare),
      new("storia", "Storia verticale", 1080, 1920, 72, MaterialIconKind.Cellphone),
      new("foto", "Foto 15 × 10 cm", 1772, 1181, 300, MaterialIconKind.ImageOutline),
      new("a4", "A4 per la stampa", 2480, 3508, 300, MaterialIconKind.FileDocumentOutline)
   ];

   /// <summary>Tutti i formati inclusi (per l'esportazione dei testi da tradurre)</summary>
   public static IEnumerable<PredefinitoDocumento> Tutti => Rapidi.Concat(TuttiIFormati);

   /// <summary>Le categorie dei formati documento, una dopo l'altra (Formati documento › Tutti i formati)</summary>
   public static IEnumerable<PredefinitoDocumento> TuttiIFormati => Stampa.Concat(Social).Concat(Web).Concat(ArteDigitale).Concat(Video);

   public static IReadOnlyList<PredefinitoDocumento> Stampa { get; } =
   [
      new("stampa.a4", "A4", 210, 297, UnitaMisura.Millimetri, 300, MaterialIconKind.FileDocumentOutline, "A"),
      new("stampa.a3", "A3", 297, 420, UnitaMisura.Millimetri, 300, MaterialIconKind.FileDocumentOutline, "A"),
      new("stampa.a5", "A5", 148, 210, UnitaMisura.Millimetri, 300, MaterialIconKind.FileDocumentOutline, "A"),
      new("stampa.a6", "A6", 105, 148, UnitaMisura.Millimetri, 300, MaterialIconKind.FileDocumentOutline, "A"),
      new("stampa.a2", "A2", 420, 594, UnitaMisura.Millimetri, 300, MaterialIconKind.FileDocumentOutline, "A"),
      new("stampa.a1", "A1", 594, 841, UnitaMisura.Millimetri, 300, MaterialIconKind.FileDocumentOutline, "A"),
      new("stampa.b3", "B3", 353, 500, UnitaMisura.Millimetri, 300, MaterialIconKind.FileDocumentOutline, "B"),
      new("stampa.b4", "B4", 250, 353, UnitaMisura.Millimetri, 300, MaterialIconKind.FileDocumentOutline, "B"),
      new("stampa.b5", "B5", 176, 250, UnitaMisura.Millimetri, 300, MaterialIconKind.FileDocumentOutline, "B"),
      new("stampa.c4", "Busta C4", 229, 324, UnitaMisura.Millimetri, 300, MaterialIconKind.EmailOutline, "C"),
      new("stampa.c5", "Busta C5", 162, 229, UnitaMisura.Millimetri, 300, MaterialIconKind.EmailOutline, "C"),
      new("stampa.c6", "Busta C6", 114, 162, UnitaMisura.Millimetri, 300, MaterialIconKind.EmailOutline, "C"),
      new("stampa.dl", "Busta DL", 110, 220, UnitaMisura.Millimetri, 300, MaterialIconKind.EmailOutline),
      new("stampa.foto10x15", "Foto 10 × 15 cm", 10, 15, UnitaMisura.Centimetri, 300, MaterialIconKind.ImageOutline),
      new("stampa.foto13x18", "Foto 13 × 18 cm", 13, 18, UnitaMisura.Centimetri, 300, MaterialIconKind.ImageOutline),
      new("stampa.foto15x20", "Foto 15 × 20 cm", 15, 20, UnitaMisura.Centimetri, 300, MaterialIconKind.ImageOutline),
      new("stampa.foto20x30", "Foto 20 × 30 cm", 20, 30, UnitaMisura.Centimetri, 300, MaterialIconKind.ImageOutline),
      new("stampa.foto30x40", "Foto 30 × 40 cm", 30, 40, UnitaMisura.Centimetri, 300, MaterialIconKind.ImageOutline),
      new("stampa.foto4x6", "Foto verticale 4 × 6 in", 4, 6, UnitaMisura.Pollici, 300, MaterialIconKind.ImageOutline),
      new("stampa.foto5x7", "Foto verticale 5 × 7 in", 5, 7, UnitaMisura.Pollici, 300, MaterialIconKind.ImageOutline),
      new("stampa.foto8x10", "Foto verticale 8 × 10 in", 8, 10, UnitaMisura.Pollici, 300, MaterialIconKind.ImageOutline),
      new("stampa.biglietto", "Biglietto da visita", 85, 55, UnitaMisura.Millimetri, 300, MaterialIconKind.CardAccountDetailsOutline),
      new("stampa.lettera", "Lettera", 8.5, 11, UnitaMisura.Pollici, 300, MaterialIconKind.FileDocumentOutline),
      new("stampa.legale", "Legale", 8.5, 14, UnitaMisura.Pollici, 300, MaterialIconKind.FileDocumentOutline),
      new("stampa.tabloid", "Tabloid", 11, 17, UnitaMisura.Pollici, 300, MaterialIconKind.FileDocumentOutline)
   ];

   public static IReadOnlyList<PredefinitoDocumento> Social { get; } =
   [
      new("social.quadrato", "Post quadrato", 1080, 1080, 72, MaterialIconKind.CropSquare),
      new("social.verticale", "Post verticale 4:5", 1080, 1350, 72, MaterialIconKind.CropPortrait),
      new("social.storia", "Storia e video verticale", 1080, 1920, 72, MaterialIconKind.Cellphone),
      new("social.link", "Anteprima di un link", 1200, 630, 72, MaterialIconKind.LinkVariant),
      new("social.copertina", "Copertina del profilo", 1500, 500, 72, MaterialIconKind.PanoramaHorizontalOutline),
      new("social.miniatura", "Miniatura di un video", 1280, 720, 72, MaterialIconKind.PlayBoxOutline),
      new("social.profilo", "Foto del profilo", 400, 400, 72, MaterialIconKind.AccountCircleOutline)
   ];

   public static IReadOnlyList<PredefinitoDocumento> Web { get; } =
   [
      new("web.comune", "Schermo comune", 1366, 768, 72, MaterialIconKind.Laptop),
      new("web.fullhd", "Web Full HD", 1920, 1080, 72, MaterialIconKind.Monitor),
      new("web.qhd", "Schermo QHD", 2560, 1440, 72, MaterialIconKind.Monitor),
      new("web.telefono", "Telefono", 1080, 2400, 72, MaterialIconKind.Cellphone),
      new("web.tablet", "Tablet", 1620, 2160, 72, MaterialIconKind.Tablet),
      new("web.icona", "Icona di un'app", 1024, 1024, 72, MaterialIconKind.Apps),
      new("web.iconaPiccola", "Icona piccola", 256, 256, 72, MaterialIconKind.StarOutline)
   ];

   public static IReadOnlyList<PredefinitoDocumento> ArteDigitale { get; } =
   [
      new("arte.poster", "Poster", 18, 24, UnitaMisura.Pollici, 300, MaterialIconKind.ImageFrame),
      new("arte.cartolinaPiccola", "Cartolina piccola", 4, 6, UnitaMisura.Pollici, 300, MaterialIconKind.CardOutline),
      new("arte.cartolinaGrande", "Cartolina grande", 6, 9, UnitaMisura.Pollici, 300, MaterialIconKind.CardOutline),
      new("arte.griglia1000", "Griglia di 1000 pixel", 1000, 1000, 72, MaterialIconKind.Grid),
      new("arte.griglia2000", "Griglia di 2000 pixel", 2000, 2000, 72, MaterialIconKind.Grid),
      new("arte.1080p", "Tela 1080p", 1920, 1080, 72, MaterialIconKind.Palette),
      new("arte.720p", "Tela 720p", 1280, 720, 72, MaterialIconKind.Palette)
   ];

   public static IReadOnlyList<PredefinitoDocumento> Video { get; } =
   [
      new("video.hd", "HD 720p", 1280, 720, 72, MaterialIconKind.VideoOutline),
      new("video.fullhd", "Full HD 1080p", 1920, 1080, 72, MaterialIconKind.VideoOutline),
      new("video.4k", "Ultra HD 4K", 3840, 2160, 72, MaterialIconKind.Television),
      new("video.cinema4k", "4K cinema", 4096, 2160, 72, MaterialIconKind.Filmstrip),
      new("video.8k", "Ultra HD 8K", 7680, 4320, 72, MaterialIconKind.Television),
      new("video.verticale", "Video verticale 9:16", 1080, 1920, 72, MaterialIconKind.Cellphone),
      new("video.sd", "SD 576p", 720, 576, 72, MaterialIconKind.VideoOutline)
   ];
}
