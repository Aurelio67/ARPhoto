using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>Una cartella dell'elenco degli stili. Il nome è quello scelto dall'utente o la chiave di una di quelle incluse</summary>
public sealed record GruppoStili(string Nome, IReadOnlyList<StilePronto> Stili);

/// <summary>
/// Gli stili con cui parte l'elenco, divisi in gruppi. Il loro nome è una chiave che comincia con <see cref="Segno"/>: quello che si legge viene dai testi della lingua
/// (<c>stileIncluso.*</c> e <c>stili.gruppo.*</c>). Le misure sono pensate per 72 ppi, con luce globale dove serve
/// </summary>
public static class StiliInclusi
{
   public const char Segno = GradientiInclusi.Segno;

   private static readonly SKColor Nero = SKColors.Black, Bianco = SKColors.White;

   private static readonly Dictionary<string, (string Chiave, string Italiano)> _nomi = [];
   private static readonly Dictionary<string, StilePronto> _tutti = [];

   public static IReadOnlyList<GruppoStili> Tutti { get; } =
   [
      Gruppo("base", "Di base",
         Nuovo("nessuno", "Nessuno stile"),
         Nuovo("ombraMorbida", "Ombra morbida", Ombra(Nero, 0.4, 8, 18)),
         Nuovo("ombraNetta", "Ombra netta", Ombra(new(40, 44, 60), 1, 10, 0)),
         Nuovo("sollevato", "Sollevato", Ombra(new(20, 24, 40), 0.35, 14, 28), Ombra(new(20, 24, 40), 0.3, 3, 4)),
         Nuovo("incavato", "Incavato", new OmbraInterna { Metodo = MetodoFusione.Moltiplica, Opacita = 0.65, Distanza = 5, Dimensione = 8 },
            new OmbraEsterna { Metodo = MetodoFusione.Scolora, Colore = Bianco, Opacita = 0.7, Distanza = 1, Dimensione = 1 }),
         Nuovo("adesivo", "Adesivo", Traccia(Bianco, 6), Ombra(Nero, 0.45, 4, 9)),
         Nuovo("doppioBordo", "Doppio bordo", Traccia(new(250, 248, 240), 4), Traccia(new(38, 52, 74), 9)),
         Nuovo("soloContorno", "Solo contorno", 0, Traccia(new(38, 52, 74), 3, PosizioneTraccia.Interna))),
      Gruppo("vetro", "Vetro e acqua",
         Nuovo("vetroChiaro", "Vetro chiaro", 0.12, Smusso(12, 120, 0.85, 0.25) with { Attenua = 3, Contorno = Curva("anello"), AntiAlias = true },
            Interno(new(190, 224, 244), 0.6, 14, MetodoFusione.Normale), Ombra(new(28, 58, 84), 0.35, 5, 10)),
         Nuovo("goccia", "Goccia d'acqua", 0.05, Smusso(18, 160, 0.95, 0.3) with { Attenua = 5, Contorno = Curva("anelloDoppio"), AntiAlias = true },
            new OmbraInterna { Metodo = MetodoFusione.Moltiplica, Colore = new(20, 60, 90), Opacita = 0.45, Distanza = 6, Dimensione = 12 }, Ombra(new(10, 40, 64), 0.5, 5, 7)),
         Nuovo("caramella", "Caramella", Smusso(16, 140, 0.7, 0.3) with { Attenua = 4, Contorno = Curva("campana"), AntiAlias = true, ColoreOmbre = new(120, 0, 40) },
            Interno(new(255, 190, 210), 0.4, 18), Tinta(new(232, 44, 92)), Ombra(new(110, 10, 40), 0.45, 5, 9)),
         Nuovo("ghiacciato", "Ghiacciato", 0.4, Smusso(8, 200, 0.9, 0.35, TecnicaSmusso.ScalpelloMorbido) with { ColoreOmbre = new(40, 96, 140), Trama = Trama("cemento", 60, 40) },
            Interno(Bianco, 0.8, 16), Sfumatura("ghiaccio", 90, 0.85), Fuori(new(170, 220, 250), 0.6, 10))),
      Gruppo("metalli", "Metalli",
         Nuovo("oroLucido", "Oro lucido", Smusso(9, 180, 0.75, 0.45, TecnicaSmusso.ScalpelloNetto) with { ColoreLuci = new(255, 250, 214), ColoreOmbre = new(92, 52, 0), Attenua = 1 },
            Traccia(new(112, 74, 14), 1), Sfumatura("oro", 90), Ombra(new(50, 30, 0), 0.5, 5, 8)),
         Nuovo("argentoSatinato", "Argento satinato", Smusso(6, 130, 0.8, 0.5) with { ColoreOmbre = new(40, 48, 58) },
            new Finitura { Metodo = MetodoFusione.Moltiplica, Colore = new(70, 80, 94), Opacita = 0.35, Angolo = 20, Distanza = 14, Dimensione = 18, AntiAlias = true, Inverti = true },
            Sfumatura("argento", 60), Ombra(Nero, 0.4, 4, 7)),
         Nuovo("rameMartellato", "Rame martellato", Smusso(8, 150, 0.7, 0.55) with { ColoreLuci = new(255, 226, 200), ColoreOmbre = new(64, 20, 8), Trama = Trama("ghiaia", 50, 55) },
            Sfumatura("rame", 120), Ombra(new(40, 14, 4), 0.5, 4, 8)),
         Nuovo("lamiera", "Lamiera spazzolata", Smusso(4, 160, 0.85, 0.6, TecnicaSmusso.ScalpelloNetto), Motivo("metallo", 100), Ombra(Nero, 0.5, 4, 6)),
         Nuovo("cromato", "Cromato", Smusso(10, 220, 0.9, 0.4) with { Contorno = Curva("anelloDoppio"), AntiAlias = true, Attenua = 2 }, Traccia(new(48, 56, 68), 1), Sfumatura("cromo", 90),
            Ombra(Nero, 0.45, 5, 9))),
      Gruppo("materiali", "Materiali",
         Nuovo("legnoIntagliato", "Legno intagliato", Smusso(7, 140, 0.4, 0.6, TecnicaSmusso.ScalpelloMorbido) with { ColoreLuci = new(255, 224, 176), ColoreOmbre = new(40, 18, 4), Giu = true },
            new OmbraInterna { Metodo = MetodoFusione.Moltiplica, Colore = new(40, 18, 4), Opacita = 0.6, Distanza = 5, Dimensione = 9 }, Motivo("assi", 80)),
         Nuovo("cuoio", "Cuoio", Smusso(6, 120, 0.4, 0.6) with { Trama = Trama("pelle", 60, 60), ColoreOmbre = new(30, 12, 4) }, Cucita(2), Motivo("pelle", 60),
            Ombra(Nero, 0.45, 4, 7)),
         Nuovo("marmoLucido", "Marmo lucido", Smusso(5, 120, 0.9, 0.35) with { Contorno = Curva("campana"), AntiAlias = true }, Motivo("marmo", 100), Ombra(new(30, 34, 44), 0.4, 5, 10)),
         Nuovo("muratura", "Muratura", Smusso(3, 180, 0.45, 0.7) with { Trama = Trama("mattoni", 60, 120) }, Motivo("mattoni", 60), Ombra(Nero, 0.5, 5, 6)),
         Nuovo("cartaRitagliata", "Carta ritagliata", Motivo("carta", 100), Ombra(new(44, 38, 30), 0.3, 2, 2), Ombra(new(44, 38, 30), 0.3, 8, 14)),
         Nuovo("ceramica", "Ceramica", Smusso(14, 90, 0.9, 0.3) with { Attenua = 6, Contorno = Curva("campana"), AntiAlias = true, ColoreOmbre = new(20, 50, 90) }, Tinta(new(222, 230, 238)),
            Ombra(new(30, 40, 60), 0.4, 5, 10))),
      Gruppo("luci", "Luci",
         Nuovo("insegnaRosa", "Insegna rosa", 0, Traccia(new(255, 226, 244), 3), Interno(new(255, 60, 170), 0.8, 10), Fuori(new(255, 40, 160), 0.9, 26)),
         Nuovo("insegnaAzzurra", "Insegna azzurra", 0, Traccia(new(224, 250, 255), 3), Interno(new(40, 200, 255), 0.8, 10), Fuori(new(0, 170, 255), 0.9, 26)),
         Nuovo("tizzone", "Tizzone", Interno(new(255, 214, 90), 0.9, 12), Sfumatura("brace", 90),
            new BaglioreEsterno { Metodo = MetodoFusione.Scolora, Opacita = 0.85, Colore = new(255, 120, 30), Dimensione = 30, Disturbo = 12 }),
         Nuovo("aureola", "Aureola", new BaglioreEsterno { Metodo = MetodoFusione.Scolora, Opacita = 0.9, Colore = new(255, 236, 150), Dimensione = 34, Estensione = 12, Contorno = Curva("anello"), AntiAlias = true }),
         Nuovo("spettro", "Spettro", 0.25, Interno(new(200, 255, 236), 0.7, 24), Fuori(new(120, 240, 210), 0.55, 30))),
      Gruppo("grafici", "Titoli e pulsanti",
         Nuovo("fumetto", "Fumetto", Traccia(new(16, 16, 20), 4), Sfumatura("agrumi", 90), Ombra(new(16, 16, 20), 1, 9, 0)),
         Nuovo("tramontoPieno", "Tramonto", Traccia(Bianco, 2), Sfumatura("tramonto", 90), Ombra(new(58, 28, 113), 0.5, 4, 10)),
         Nuovo("pulsanteBlu", "Pulsante blu", Smusso(3, 100, 0.6, 0.35), Traccia(new(16, 60, 130), 1, PosizioneTraccia.Interna), Sfumatura("cielo", 90), Ombra(new(10, 30, 70), 0.4, 2, 4)),
         Nuovo("pulsanteVerde", "Pulsante verde", Smusso(3, 100, 0.6, 0.35), Traccia(new(38, 92, 26), 1, PosizioneTraccia.Interna), Sfumatura("prato", 90), Ombra(new(16, 48, 10), 0.4, 2, 4)),
         Nuovo("ricamo", "Ricamo", Smusso(5, 160, 0.5, 0.5) with { Trama = Trama("tela", 50, 120) }, Cucita(3), Tinta(new(176, 44, 60)), Ombra(new(40, 8, 14), 0.5, 3, 5)),
         Nuovo("gessetto", "Gessetto", 0, Traccia(new(246, 246, 240), 2, PosizioneTraccia.Interna) with { Opacita = 0.85 }, Interno(new(246, 246, 240), 0.9, 16, MetodoFusione.Normale) with { Disturbo = 100 },
            new SovrapposizioneColore { Colore = new(246, 246, 240), Opacita = 0.12 }))
   ];

   /// <summary>Quello incluso con questa chiave; null se non c'è</summary>
   public static StilePronto? Trova(string nome) => nome.StartsWith(Segno) ? _tutti.GetValueOrDefault(nome) : null;

   /// <summary>La chiave del testo e il nome italiano di uno stile incluso, o di un gruppo incluso; null se il nome l'ha scelto l'utente</summary>
   public static (string Chiave, string Italiano)? Testo(string nome) => nome.StartsWith(Segno) && _nomi.TryGetValue(nome, out (string, string) testo) ? testo : null;

   /// <summary>Il nome come si legge: quello che si scrive in un file</summary>
   public static string Scritto(string nome) => Testo(nome) is (string chiave, string italiano) ? Lingua.Istanza.T(chiave, italiano) : nome;

   private static GruppoStili Gruppo(string chiave, string italiano, params StilePronto[] stili)
   {
      _nomi[Segno + "gruppo." + chiave] = ("stili.gruppo." + chiave, italiano);
      return new(Segno + "gruppo." + chiave, stili);
   }

   private static StilePronto Nuovo(string chiave, string italiano, params EffettoLivello[] effetti) => Nuovo(chiave, italiano, null, effetti);

   //Con un riempimento i pixel del livello si vedono meno, o per niente, e gli effetti restano. L'elenco segue l'ordine del programma
   private static StilePronto Nuovo(string chiave, string italiano, double? riempimento, params EffettoLivello[] effetti)
   {
      _nomi[Segno + chiave] = ("stileIncluso." + chiave, italiano);
      StilePronto stile = new(Segno + chiave, effetti.Length == 0 ? null : new() { Elenco = [.. effetti.OrderBy(e => e.Tipo)] },
         riempimento is double r ? OpzioniStile.Predefinite with { Riempimento = r } : null);
      return _tutti[Segno + chiave] = stile;
   }

   private static OmbraEsterna Ombra(SKColor colore, double opacita, int distanza, int dimensione) =>
      new() { Metodo = MetodoFusione.Moltiplica, Colore = colore, Opacita = opacita, Distanza = distanza, Dimensione = dimensione };

   private static Traccia Traccia(SKColor colore, int dimensione, PosizioneTraccia posizione = PosizioneTraccia.Esterna) => new() { Colore = colore, Dimensione = dimensione, Posizione = posizione };

   private static SmussoRilievo Smusso(int dimensione, int profondita, double luci, double ombre, TecnicaSmusso tecnica = TecnicaSmusso.Morbida) =>
      new() { Metodo = MetodoFusione.Scolora, Opacita = luci, OpacitaOmbre = ombre, Dimensione = dimensione, Profondita = profondita, Tecnica = tecnica };

   private static BaglioreInterno Interno(SKColor colore, double opacita, int dimensione, MetodoFusione metodo = MetodoFusione.Scolora) =>
      new() { Metodo = metodo, Colore = colore, Opacita = opacita, Dimensione = dimensione };

   private static BaglioreEsterno Fuori(SKColor colore, double opacita, int dimensione) => new() { Colore = colore, Opacita = opacita, Dimensione = dimensione };

   private static SovrapposizioneColore Tinta(SKColor colore) => new() { Colore = colore };

   private static SovrapposizioneSfumatura Sfumatura(string chiave, int angolo, double opacita = 1) =>
      new() { Opacita = opacita, Stesura = new() { Gradiente = GradientiInclusi.Tutti.SelectMany(g => g.Gradienti).First(g => g.Nome == Segno + chiave), Angolo = angolo } };

   private static StesuraPattern Stesura(string chiave, int scala) => new() { Pattern = PatternInclusi.Trova(Segno + chiave)!, Scala = scala };

   private static SovrapposizionePattern Motivo(string chiave, int scala) => new() { Stesura = Stesura(chiave, scala) };

   private static TramaRilievo Trama(string chiave, int scala, int profondita) => new(true, Stesura(chiave, scala), profondita);

   //Una cucitura appena dentro il bordo
   private static Traccia Cucita(int dimensione) => Traccia(Nero, dimensione, PosizioneTraccia.Interna) with
   {
      Opacita = 0.8, Riempimento = RiempimentoTraccia.Pattern, Disegno = Stesura("righine", 200), Sovrastampa = true
   };

   private static Contorno Curva(string chiave) => ContorniInclusi.Tutti.First(c => c.Nome == Segno + chiave);
}
