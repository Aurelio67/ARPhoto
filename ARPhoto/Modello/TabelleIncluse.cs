using ARPhoto.Enums;
using ARPhoto.Servizi;

namespace ARPhoto.Modello;

/// <summary>Le tabelle di colori pronte: ognuna è un piccolo sviluppo, scritto qui e calcolato la prima volta che serve</summary>
public static class TabelleIncluse
{
   private const int Lato = 33;

   /// <summary>Tutte, nell'ordine in cui si mostrano</summary>
   public static IReadOnlyList<TabellaColori> Tutte { get; } =
   [
      Una("caldoFreddo", c => c.Contrasto(0.25).Toni(new(-0.05, 0.02, 0.07), new(0.07, 0.015, -0.07)).Satura(1.1)),
      Una("oraDoro", c => c.Luce(1.12, 1, 0.78).Contrasto(0.15).Toni(new(0.03, 0, -0.01), new(0.03, 0.02, -0.04)).Satura(1.12)),
      Una("candela", c => c.Gamma(1.15).Luce(1.2, 0.92, 0.55).Toni(new(0.03, 0.005, -0.01), new(0.02, 0.01, -0.03))),
      Una("lunaPiena", c => c.Satura(0.45).Gamma(1.75).Luce(0.62, 0.82, 1.18).Uscita(0.01, 0.82)),
      Una("inverno", c => c.Satura(0.72).Luce(0.92, 1, 1.12).Contrasto(0.1).Toni(new(-0.01, 0.01, 0.05), new(-0.01, 0.01, 0.02))),
      Una("acquaProfonda", c => c.Satura(0.8).Luce(0.45, 1, 1.1).Contrasto(0.15).Toni(new(-0.02, 0.04, 0.08), new(-0.06, 0.02, 0.02))),
      Una("autunno", c => c.GiraVerdi(-62).Contrasto(0.12).Toni(new(0.02, 0, 0), new(0.03, 0.01, -0.03))),
      Una("pellicolaCalda", c => c.Contrasto(0.35).Toni(new(0.03, 0.01, 0.02), new(0.03, 0.02, -0.03)).Satura(0.95).Uscita(0.035, 0.975)),
      Una("pellicolaFredda", c => c.Contrasto(0.3).Toni(new(-0.02, 0.015, 0.045), new(-0.01, 0.015, 0.01)).Satura(0.88).Uscita(0.03, 0.97)),
      Una("sbiadita", c => c.Contrasto(-0.2).Satura(0.68).Toni(new(0.02, 0.01, 0.05), new(0.02, 0.01, -0.03)).Uscita(0.11, 0.93)),
      Una("processoIncrociato", c => c.Canali(v => Curva(v, 0.55), v => Curva(v, 0.35), v => 0.16 + (0.66 * v)).Satura(1.08)),
      Una("argento", c => c.Satura(0.35).Contrasto(0.6)),
      Una("pastello", c => c.Gamma(0.78).Contrasto(-0.15).Satura(0.72).Uscita(0.1, 1)),
      Una("neon", c => c.Contrasto(0.45).Satura(1.55).Toni(new(0.05, -0.03, 0.12), new(0.04, -0.02, 0.05))),
      Una("seppiaAntico", c => c.Grigia(0.35, 0.55, 0.1).Contrasto(0.1).Viraggio(new(0.09, 0.05, 0.02), new(0.72, 0.55, 0.4), new(1, 0.94, 0.8))),
      Una("bluNotteOro", c => c.Grigia(0.3, 0.59, 0.11).Contrasto(0.2).Viraggio(new(0.05, 0.08, 0.24), new(0.55, 0.47, 0.42), new(1, 0.87, 0.55))),
      Una("grigioMorbido", c => c.Grigia(0.4, 0.5, 0.1).Contrasto(-0.1).Uscita(0.04, 0.97)),
      Una("grigioDeciso", c => c.Grigia(0.6, 0.35, 0.05).Contrasto(0.75))
   ];

   /// <summary>Quella con quel nome; null se non c'è</summary>
   public static TabellaColori? Trova(string? nome) => Tutte.FirstOrDefault(t => t.Nome == nome);

   private static TabellaColori Una(string nome, Func<Tinta, Tinta> sviluppo)
   {
      Lazy<ContenutoTabella> contenuto = new(() => ContenutoTabella.Di(Lato, (r, g, b) =>
      {
         Tinta t = sviluppo(new(r, g, b)).NeiLimiti();
         return (t.R, t.G, t.B);
      }));
      return new(nome, FormatoTabella.Cube, "inclusa:" + nome, () => contenuto.Value, () => FileTabelle.InCube(nome, contenuto.Value));
   }

   //Una S fra 0 e 1 che tiene fermi nero, bianco e metà: con un valore negativo il contrasto scende
   private static double Curva(double v, double quanto)
   {
      v = Math.Clamp(v, 0, 1);
      return v + (quanto * ((v * v * (3 - (2 * v))) - v));
   }

   //Un colore a metà dello sviluppo: può uscire da 0–1
   private readonly record struct Tinta(double R, double G, double B)
   {
      private double Grigio => (0.2126 * R) + (0.7152 * G) + (0.0722 * B);

      public Tinta Canali(Func<double, double> r, Func<double, double> g, Func<double, double> b) => new(r(R), g(G), b(B));

      private Tinta Tutti(Func<double, double> come) => Canali(come, come, come);

      public Tinta NeiLimiti() => Tutti(v => Math.Clamp(v, 0, 1));

      public Tinta Contrasto(double quanto) => Tutti(v => Curva(v, quanto));

      public Tinta Gamma(double gamma) => Tutti(v => Math.Pow(Math.Clamp(v, 0, 1), gamma));

      //Dal nero e dal bianco nuovi
      public Tinta Uscita(double nero, double bianco) => Tutti(v => nero + (Math.Clamp(v, 0, 1) * (bianco - nero)));

      //Una luce di un altro colore: si moltiplica in quantità di luce
      public Tinta Luce(double r, double g, double b)
      {
         return new(Per(R, r), Per(G, g), Per(B, b));

         static double Per(double v, double quanto) => Math.Pow(Math.Clamp(v, 0, 1), 2.2) * quanto is double luce && luce > 0 ? Math.Pow(luce, 1 / 2.2) : 0;
      }

      public Tinta Satura(double quanto)
      {
         double grigio = Grigio;
         return Tutti(v => grigio + ((v - grigio) * quanto));
      }

      public Tinta Grigia(double r, double g, double b)
      {
         double grigio = (R * r) + (G * g) + (B * b);
         return new(grigio, grigio, grigio);
      }

      //Un colore da sommare alle ombre e uno alle luci: nero e bianco pieni restano quasi fermi
      public Tinta Toni(Tinta ombre, Tinta luci)
      {
         double t = Math.Clamp(Grigio, 0, 1), scuro = (1 - t) * (1 - t) * Math.Min(1, 0.35 + (4 * t)), chiaro = t * t * Math.Min(1, 0.35 + (4 * (1 - t)));
         return new(R + (ombre.R * scuro) + (luci.R * chiaro), G + (ombre.G * scuro) + (luci.G * chiaro), B + (ombre.B * scuro) + (luci.B * chiaro));
      }

      //I grigi diventano una sfumatura fra tre colori
      public Tinta Viraggio(Tinta nero, Tinta medio, Tinta bianco)
      {
         double t = Math.Clamp(Grigio, 0, 1);
         (Tinta da, Tinta a, double f) = t < 0.5 ? (nero, medio, t * 2) : (medio, bianco, (t * 2) - 1);
         return new(da.R + ((a.R - da.R) * f), da.G + ((a.G - da.G) * f), da.B + ((a.B - da.B) * f));
      }

      //Le tinte intorno al verde girano di quei gradi, e quelle vicine un po' meno
      public Tinta GiraVerdi(double gradi)
      {
         const double Verde = 105, Raggio = 75;
         double alto = Math.Max(R, Math.Max(G, B)), basso = Math.Min(R, Math.Min(G, B)), largo = alto - basso;
         if (largo <= 0)
         {
            return this;
         }

         double tinta = 60 * (alto == R ? (G - B) / largo : alto == G ? 2 + ((B - R) / largo) : 4 + ((R - G) / largo));
         double vicino = Math.Max(0, 1 - (Math.Abs(tinta - Verde) / Raggio));
         tinta = (tinta + (gradi * vicino * vicino * (3 - (2 * vicino))) + 360) % 360;
         return new(Canale(5), Canale(3), Canale(1));

         double Canale(int n)
         {
            double k = (n + (tinta / 60)) % 6;
            return alto - (largo * Math.Clamp(Math.Min(k, 4 - k), 0, 1));
         }
      }
   }
}
