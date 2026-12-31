using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Chiarezza e rimozione foschia. La <paramref name="Chiarezza"/> dà o toglie contrasto fra ogni punto e quelli che ha intorno, senza toccare le tinte uniformi; la <paramref name="Foschia"/> toglie
/// il velo che l'aria mette sulle cose lontane, o sotto zero ne aggiunge. Tutti e due guardano l'immagine intera: lo stesso valore fa più o meno, secondo la scena. I conti sono in <see cref="ProgrammaChiarezza"/>
/// </summary>
/// <param name="Foschia">Quanta se ne toglie; sotto zero, quanta se ne aggiunge</param>
public sealed record ChiarezzaFoschia(int Chiarezza = 0, int Foschia = 0) : RegolazioneLivello
{
   /// <summary>Fin dove arriva ogni valore, verso il basso e verso l'alto</summary>
   public const int Massimo = 100;

   private static readonly byte[] _uguali = [.. Enumerable.Range(0, 256).Select(v => (byte)v)];
   private static readonly byte[] _piena = [.. Enumerable.Repeat(byte.MaxValue, 256)];

   /// <summary>Valori pronti, con la chiave del loro nome</summary>
   public static IReadOnlyList<(string Chiave, ChiarezzaFoschia Valori)> Predefiniti { get; } =
   [
      ("nitido", new(20, 0)),
      ("deciso", new(45, 10)),
      ("grafico", new(80, 25)),
      ("foschiaLeggera", new(5, 25)),
      ("foschiaForte", new(10, 55)),
      ("controluce", new(15, 40)),
      ("panorama", new(25, 30)),
      ("ritratto", new(-25, 0)),
      ("sogno", new(-60, -15)),
      ("nebbia", new(-20, -45))
   ];

   public static ChiarezzaFoschia Neutri { get; } = new();

   /// <summary>I conti pronti per l'immagine che c'è sotto. Li mette <see cref="Fusione"/> quando compone: nel documento non ci sono mai</summary>
   internal ProgrammaChiarezza? Pronta { get; init; }

   public override bool Neutra => (Chiarezza, Foschia) == (0, 0);

   public override RegolazioneLivello Ripristinata => Neutri;

   public ChiarezzaFoschia NeiLimiti() => new(Math.Clamp(Chiarezza, -Massimo, Massimo), Math.Clamp(Foschia, -Massimo, Massimo));

   //Un colore da solo non ha niente intorno: senza un'immagine resta com'è
   public override SKColorFilter Filtro() => SKColorFilter.CreateTable(_piena, _uguali, _uguali, _uguali);

   public override SKShader Applica(SKShader colori, SKRect quadro) => Neutra || Pronta is null ? base.Applica(colori, quadro) : Pronta.Applica(colori, quadro);

   /// <summary>
   /// Quanta foschia togliere, da quanto sono lontani dal nero i toni più scuri, e quanta chiarezza dare, da quanto sono vicini fra loro i toni di mezzo. Un'immagine di un tono solo resta com'è,
   /// e una che ha già un nero e tanti toni riceve poco o niente
   /// </summary>
   /// <param name="istogramma">Quanto pesa ogni tono di grigio, da 0 a 255</param>
   public static ChiarezzaFoschia Automatica(IReadOnlyList<double> istogramma)
   {
      const double Estremo = 0.005, Quarto = 0.25, CampoMinimo = 4, NeroGiusto = 12, ForzaFoschia = 0.55, CampoGiusto = 110, ForzaChiarezza = 0.4;
      const int FoschiaMassima = 60, ChiarezzaMassima = 30, Passo = 5;
      double somma = istogramma.Sum();
      if (somma <= 0)
      {
         return Neutri;
      }

      double nero = Posto(Estremo), bianco = Posto(1 - Estremo), campo = Posto(1 - Quarto) - Posto(Quarto);
      if (bianco - nero < CampoMinimo)
      {
         return Neutri;
      }

      return new(Tondo((CampoGiusto - campo) * ForzaChiarezza, ChiarezzaMassima), Tondo((nero - NeroGiusto) * ForzaFoschia, FoschiaMassima));

      static int Tondo(double v, int massimo) => (int)Math.Round(Math.Clamp(v, 0, massimo) / Passo) * Passo;

      double Posto(double parte)
      {
         double fin = 0;
         for (int i = 0; i < istogramma.Count; i++)
         {
            fin += istogramma[i];
            if (fin >= parte * somma)
            {
               return i;
            }
         }

         return istogramma.Count - 1;
      }
   }
}
