using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>Una cartella dell'elenco delle sfumature. Il nome è quello scelto dall'utente o la chiave di una di quelle incluse</summary>
public sealed record GruppoGradienti(string Nome, IReadOnlyList<Gradiente> Gradienti);

/// <summary>
/// Le sfumature con cui parte l'elenco, divise in gruppi. Il loro nome è una chiave che comincia con <see cref="Segno"/>: quello che si legge viene dai testi
/// della lingua (<c>sfumatura.*</c> e <c>sfumature.gruppo.*</c>)
/// </summary>
public static class GradientiInclusi
{
   public const char Segno = '#';

   private static readonly Dictionary<string, (string Chiave, string Italiano)> _nomi = [];

   public static IReadOnlyList<GruppoGradienti> Tutti { get; } =
   [
      Gruppo("base", "Di base",
         new("#primoPianoSfondo", [new(0, SKColors.Black, 50, OrigineColore.PrimoPiano), new(Gradiente.Lunghezza, SKColors.White, 50, OrigineColore.Sfondo)]),
         new("#primoPianoTrasparente", [new(0, SKColors.Black, 50, OrigineColore.PrimoPiano), new(Gradiente.Lunghezza, SKColors.Black, 50, OrigineColore.PrimoPiano)], [new(0, 100), new(Gradiente.Lunghezza, 0)]),
         Nuovo("neroBianco", "000000 FFFFFF"), Nuovo("grigi", "3C3F44 8B9098 E9EBEE"), Nuovo("velo", "000000 000000", 0, 80),
         Nuovo("neroRossoBianco", "101010 C8102E FFF4EA")),
      Gruppo("caldi", "Caldi",
         Nuovo("tramonto", "3A1C71 D76D77 FFAF7B"), Nuovo("brace", "2B0A0A A3210F F46B1B FFD56B"), Nuovo("agrumi", "F7971E FFD200"), Nuovo("pesca", "FFECD2 FCB69F"),
         Nuovo("corallo", "FF5F6D FFC371"), Nuovo("vino", "2D0B16 7B1734 D8627A"), Nuovo("deserto", "8A4B2A D9A066 F7E2B7")),
      Gruppo("freddi", "Freddi",
         Nuovo("oceano", "03263F 0B6E8E 7FD8D4"), Nuovo("ghiaccio", "E3F4FB 9CCFE8 4E8FC0"), Nuovo("cielo", "2F80ED BFE4FF"), Nuovo("notteBlu", "050A24 1D2F6F 5B7BD5"),
         Nuovo("lavanda", "5B4B8A A594D6 EDE7FB"), Nuovo("aurora", "0B1D3A 0F7C78 7CE0A3 D9F7C6"), Nuovo("ametista", "24103F 7A3FB0 E3A8F0")),
      Gruppo("natura", "Natura",
         Nuovo("bosco", "0D2B1D 2F6B3C A6C76A"), Nuovo("prato", "56AB2F D8F08C"), Nuovo("menta", "0BAB8C C9F7E1"), Nuovo("terra", "3B2A1E 8B6241 D9C2A0"),
         Nuovo("autunno", "5A2A0C C2571A E9A23B 8C8A2E"), Nuovo("alba", "24324F 8D6B94 F2A07B FCE7B2"), Nuovo("laguna", "134E5E 71B280")),
      Gruppo("pastello", "Pastello",
         Nuovo("confetto", "FBC2EB A6C1EE"), Nuovo("vaniglia", "FFF6D6 FFD9B8"), Nuovo("acquamarina", "D4FC79 96E6A1"), Nuovo("nuvola", "FDFBFB D8DEE8"), Nuovo("rosaCipria", "FFE6E9 F3B0BE"),
         Nuovo("glicine", "E0C3FC 8EC5FC")),
      Gruppo("metalli", "Metalli",
         Nuovo("oro", "6B4A12 E7C35A FFF6C9 B98422 F5DB86"), Nuovo("argento", "5D6269 DFE3E8 9197A0 FFFFFF A9AFB8"), Nuovo("rame", "4A2114 C9744B FFD9C0 9A4B2C E7A27E"),
         Nuovo("acciaio", "2A3340 8FA1B3 E8EEF4 5B6B7C B9C6D3"), Nuovo("cromo", "2B7FD6 DDF0FF FFFFFF 5A3E22 D9B889 FFFFFF")),
      Gruppo("vivaci", "Vivaci",
         Nuovo("arcobaleno", "E8202A F58A1F F9E11B 2FB457 1F7FE0 7A35C8"), Nuovo("neon", "FF00A8 7A00FF 00E5FF"), Nuovo("tropicale", "FF3D7F FF9E3D 3DE8C2"),
         Nuovo("discoteca", "FF2E63 FFD31D 08D9D6 6A2C70"), Nuovo("lampone", "8E0E5A FF4F8B FFC1D8"),
         new("#strisceTrasparenti", [new(0, new(32, 32, 32)), new(Gradiente.Lunghezza, new(32, 32, 32))], Righe()),
         new("#disturboColorato", null, null, 100, Rumore.Iniziale with { Seme = 7, Rugosita = 40 }), new("#fibre", null, null, 100, new(21, 85, ModelloColoreRumore.Hsb, [6, 20, 30], [12, 55, 90])))
   ];

   /// <summary>Quella di una mappa sfumatura appena creata</summary>
   public static Gradiente NeroBianco { get; } = Tutti.SelectMany(g => g.Gradienti).First(g => g.Nome == Segno + "neroBianco");

   /// <summary>Quella di un effetto appena creato</summary>
   public static Gradiente Iniziale { get; } = new(string.Empty, [new(0, SKColors.Black), new(Gradiente.Lunghezza, SKColors.White)]);

   /// <summary>Quella di un bagliore appena creato: dal suo colore fino a sparire</summary>
   public static Gradiente DiBagliore { get; } = new(string.Empty, [new(0, new(255, 244, 190)), new(Gradiente.Lunghezza, new(255, 190, 90))], [new(0, 100), new(Gradiente.Lunghezza, 0)]);

   /// <summary>La chiave del testo e il nome italiano di una sfumatura inclusa, o di un gruppo incluso; null se il nome l'ha scelto l'utente</summary>
   public static (string Chiave, string Italiano)? Testo(string nome) => nome.StartsWith(Segno) && _nomi.TryGetValue(nome, out (string, string) testo) ? testo : null;

   private static GruppoGradienti Gruppo(string chiave, string italiano, params Gradiente[] gradienti)
   {
      _nomi[Segno + "gruppo." + chiave] = ("sfumature.gruppo." + chiave, italiano);
      foreach (Gradiente gradiente in gradienti)
      {
         string nome = gradiente.Nome[1..];
         _nomi[gradiente.Nome] = ("sfumatura." + nome, Italiano(nome));
      }

      return new(Segno + "gruppo." + chiave, gradienti);
   }

   //I colori, scritti in esadecimale, alla stessa distanza l'uno dall'altro
   private static Gradiente Nuovo(string chiave, string colori, int primaOpacita = 100, int ultimaOpacita = 100)
   {
      string[] codici = colori.Split(' ');
      return new(Segno + chiave, [.. codici.Select((c, i) => new PuntoColore((int)Math.Round((double)i * Gradiente.Lunghezza / (codici.Length - 1)), SKColor.Parse("#" + c)))],
         [new(0, primaOpacita), new(Gradiente.Lunghezza, ultimaOpacita)]);
   }

   private static List<PuntoOpacita> Righe()
   {
      const int Quante = 6;
      List<PuntoOpacita> punti = [];
      for (int i = 0; i < Quante * 2; i++)
      {
         int opacita = i % 2 == 0 ? 100 : 0;
         punti.Add(new((i * Gradiente.Lunghezza / (Quante * 2)) + (i > 0 ? 1 : 0), opacita));
         punti.Add(new((i + 1) * Gradiente.Lunghezza / (Quante * 2), opacita));
      }

      return punti;
   }

   private static string Italiano(string chiave) => chiave switch
   {
      "primoPianoSfondo" => "Dal primo piano allo sfondo",
      "primoPianoTrasparente" => "Dal primo piano a trasparente",
      "neroBianco" => "Nero, bianco",
      "grigi" => "Grigi",
      "velo" => "Velo nero",
      "neroRossoBianco" => "Nero, rosso, bianco",
      "tramonto" => "Tramonto",
      "brace" => "Brace",
      "agrumi" => "Agrumi",
      "pesca" => "Pesca",
      "corallo" => "Corallo",
      "vino" => "Vino",
      "deserto" => "Deserto",
      "oceano" => "Oceano",
      "ghiaccio" => "Ghiaccio",
      "cielo" => "Cielo",
      "notteBlu" => "Notte blu",
      "lavanda" => "Lavanda",
      "aurora" => "Aurora",
      "ametista" => "Ametista",
      "bosco" => "Bosco",
      "prato" => "Prato",
      "menta" => "Menta",
      "terra" => "Terra",
      "autunno" => "Autunno",
      "alba" => "Alba",
      "laguna" => "Laguna",
      "confetto" => "Confetto",
      "vaniglia" => "Vaniglia",
      "acquamarina" => "Acquamarina",
      "nuvola" => "Nuvola",
      "rosaCipria" => "Rosa cipria",
      "glicine" => "Glicine",
      "oro" => "Oro",
      "argento" => "Argento",
      "rame" => "Rame",
      "acciaio" => "Acciaio",
      "cromo" => "Cromo",
      "arcobaleno" => "Arcobaleno",
      "neon" => "Neon",
      "tropicale" => "Tropicale",
      "discoteca" => "Discoteca",
      "lampone" => "Lampone",
      "strisceTrasparenti" => "Strisce trasparenti",
      "disturboColorato" => "Disturbo colorato",
      "fibre" => "Fibre",
      _ => chiave
   };
}
