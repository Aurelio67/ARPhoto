namespace ARPhoto.Modello;

/// <summary>
/// I contorni con cui parte l'elenco. Il loro nome è una chiave che comincia con <see cref="Segno"/>: quello che si legge viene dai testi della lingua (<c>contorno.*</c>)
/// </summary>
public static class ContorniInclusi
{
   public const char Segno = '#';

   private static readonly Dictionary<string, string> _nomi = [];

   public static IReadOnlyList<Contorno> Tutti { get; } =
   [
      Nuovo("lineare", "Lineare", (0, 0), (255, 255)),
      Nuovo("cono", "Cono", (0, 0), (128, 255), (255, 0)),
      Nuovo("conoRovesciato", "Cono rovesciato", (0, 255), (128, 0), (255, 255)),
      Nuovo("conca", "Conca", (0, 0), (-8, 130), (90, 185), (150, 255)),
      Nuovo("concaProfonda", "Conca profonda", (0, 60), (-100, 70), (160, 120), (200, 255)),
      Nuovo("campana", "Campana", (0, 0), (64, 36), (128, 165), (192, 236), (255, 255)),
      Nuovo("mezzoTondo", "Mezzo tondo", (0, 0), (38, 134), (76, 182), (128, 221), (191, 247), (255, 255)),
      Nuovo("soglia", "Soglia", (0, 0), (-120, 0), (-136, 255), (255, 255)),
      Nuovo("anello", "Anello", (0, 0), (80, 255), (176, 0), (255, 255)),
      Nuovo("anelloDoppio", "Anello doppio", (0, 0), (52, 220), (116, 0), (176, 220), (224, 0), (255, 255)),
      Nuovo("anelloTriplo", "Anello triplo", (0, 0), (36, 230), (73, 0), (109, 230), (146, 0), (182, 230), (219, 0), (255, 255)),
      Nuovo("salitaOndulata", "Salita ondulata", (0, 0), (60, 130), (120, 110), (190, 190), (255, 255)),
      Nuovo("discesaOndulata", "Discesa ondulata", (0, 255), (60, 100), (110, 110), (180, 150), (255, 0)),
      Nuovo("valle", "Valle", (0, 0), (80, 200), (150, 60), (255, 255)),
      Nuovo("gradini", "Gradini", (0, 0), (-60, 0), (-68, 85), (-124, 85), (-132, 170), (-188, 170), (-196, 255), (255, 255)),
      Nuovo("gradiniMorbidi", "Gradini morbidi", (0, 0), (40, 70), (-72, 72), (110, 140), (-136, 142), (176, 212), (-204, 214), (255, 255)),
      Nuovo("dentiDiSega", "Denti di sega", (0, 0), (-64, 170), (-128, 0), (-192, 170), (255, 0))
   ];

   /// <summary>La chiave del testo e il nome italiano di un contorno incluso; null se il nome l'ha scelto l'utente</summary>
   public static (string Chiave, string Italiano)? Testo(string nome) => nome.StartsWith(Segno) && _nomi.TryGetValue(nome, out string? italiano) ? ("contorno." + nome[1..], italiano) : null;

   //Un ingresso negativo è un angolo
   private static Contorno Nuovo(string chiave, string italiano, params (int X, int Y)[] punti)
   {
      _nomi[Segno + chiave] = italiano;
      return new(Segno + chiave, [.. punti.Select(p => new PuntoContorno(Math.Abs(p.X), p.Y, p.X < 0))]);
   }
}
