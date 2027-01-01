using ARPhoto.Modello.Ocio;
using ARPhoto.Servizi;

namespace ARPhoto.Modello;

/// <summary>Una correzione CDL: ogni canale si moltiplica per la pendenza, si somma, si eleva alla potenza; poi vale la saturazione, che è una per tutti</summary>
public sealed record ValoriCdl(Colore Pendenza, Colore Somma, Colore Potenza, double Saturazione)
{
   public const double PendenzaMassima = 4, SommaMassima = 0.2, PotenzaMassima = 4, SaturazioneMassima = 4;

   public const int Decimali = 3;

   /// <summary>Non cambia niente</summary>
   public static ValoriCdl Neutri { get; } = new(new(1, 1, 1), new(0, 0, 0), new(1, 1, 1), 1);

   /// <summary>I valori dentro i limiti del pannello, con tre decimali</summary>
   public ValoriCdl NeiLimiti() => new(Pendenza.Tutti(v => Fra(v, 0, PendenzaMassima, 1)), Somma.Tutti(v => Fra(v, -SommaMassima, SommaMassima, 0)), Potenza.Tutti(v => Fra(v, 0, PotenzaMassima, 1)), Fra(Saturazione, 0, SaturazioneMassima, 1));

   private static double Fra(double v, double minimo, double massimo, double neutro) => double.IsFinite(v) ? Math.Round(Math.Clamp(v, minimo, massimo), Decimali) + 0.0 : neutro;

   internal OperazioneColore Operazione => new OperazioneCdl([Pendenza.R, Pendenza.G, Pendenza.B], [Somma.R, Somma.G, Somma.B], [Potenza.R, Potenza.G, Potenza.B], Saturazione, taglia: false);

   public static ValoriCdl Di(CorrezioneCdl c) => new ValoriCdl(Tre(c.Pendenza), Tre(c.Somma), Tre(c.Potenza), c.Saturazione).NeiLimiti();

   public CorrezioneCdl InCorrezione(string nome) => new(nome, [Pendenza.R, Pendenza.G, Pendenza.B], [Somma.R, Somma.G, Somma.B], [Potenza.R, Potenza.G, Potenza.B], Saturazione, string.Empty);

   private static Colore Tre(double[] v) => new(v[0], v[1], v[2]);
}

/// <summary>Le correzioni di un file, fra cui scegliere. Non cambia mai</summary>
public sealed class RaccoltaCdl(string file, IReadOnlyList<CorrezioneCdl> correzioni)
{
   public string File => file;

   public IReadOnlyList<CorrezioneCdl> Correzioni => correzioni;
}
