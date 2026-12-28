using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>
/// Scala effetti: le misure in pixel degli effetti e la scala dei loro pattern si moltiplicano per una percentuale, per esempio dopo aver ingrandito l'immagine.
/// Opacità, angoli, estensioni, contorni e sfumature restano uguali
/// </summary>
public static class ScalaEffetti
{
   public const int Minima = 1;
   public const int Massima = 1000;

   /// <summary>Fra i livelli selezionati ce n'è uno che si può cambiare, con un effetto acceso</summary>
   public static bool Possibile(StatoDocumento stato) => stato.Selezionati.Any(i => Scalabile(stato, i));

   private static bool Scalabile(StatoDocumento stato, int indice) => GestioneStile.Modificabile(stato, indice) && stato.Livelli[indice].Effetti.Elenco.Any(e => e.Acceso);

   /// <summary>Gli effetti dei livelli selezionati, anche quelli spenti, scalati di <paramref name="percento"/></summary>
   public static StatoDocumento Applica(StatoDocumento stato, int percento) => percento == 100 ? stato
      : stato.Selezionati.Where(i => Scalabile(stato, i)).Aggregate(stato, (s, i) =>
         StileLivello.ImpostaEffetti(s, i, s.Livelli[i].Effetti with { Elenco = [.. s.Livelli[i].Effetti.Elenco.Select(e => Scala(e, percento).Effetto)] }));

   /// <summary>Quante misure, con questa percentuale, si fermano al limite del loro effetto invece di seguirla</summary>
   public static int AlLimite(StatoDocumento stato, int percento) =>
      stato.Selezionati.Where(i => Scalabile(stato, i)).Sum(i => stato.Livelli[i].Effetti.Elenco.Sum(e => Scala(e, percento).Ferme));

   /// <summary>L'effetto scalato, e quante sue misure si sono fermate al limite</summary>
   public static (EffettoLivello Effetto, int Ferme) Scala(EffettoLivello effetto, double percento)
   {
      int ferme = 0;
      EffettoLivello scalato = effetto switch
      {
         Traccia t => t with { Dimensione = Misura(t.Dimensione, 1, Traccia.DimensioneMassima), Disegno = t.Riempimento == RiempimentoTraccia.Pattern ? Disegno(t.Disegno) : t.Disegno },
         Ombra o => o with { Distanza = Misura(o.Distanza, 0, Ombra.DistanzaMassima), Dimensione = Misura(o.Dimensione, 0, EffettoSfumato.DimensioneMassima) },
         Finitura f => f with { Distanza = Misura(f.Distanza, Finitura.DistanzaMinima, Finitura.DistanzaMassima), Dimensione = Misura(f.Dimensione, 0, EffettoSfumato.DimensioneMassima) },
         EffettoSfumato s => s with { Dimensione = Misura(s.Dimensione, 0, EffettoSfumato.DimensioneMassima) },
         SmussoRilievo r => r with { Dimensione = Misura(r.Dimensione, 0, SmussoRilievo.DimensioneMassima), Attenua = Misura(r.Attenua, 0, SmussoRilievo.AttenuaMassima), Trama = r.Trama.Accesa ? r.Trama with { Stesura = Disegno(r.Trama.Stesura) } : r.Trama },
         SovrapposizionePattern p => p with { Stesura = Disegno(p.Stesura) },
         _ => effetto
      };
      return (scalato, ferme);

      StesuraPattern Disegno(StesuraPattern stesura) => stesura with { Scala = Misura(stesura.Scala, StesuraPattern.ScalaMinima, StesuraPattern.ScalaMassima) };

      //Al pixel più vicino; a metà si va in su
      int Misura(int valore, int minimo, int massimo)
      {
         double nuovo = Math.Floor((valore * percento / 100) + 0.5);
         ferme += nuovo > massimo ? 1 : 0;
         return (int)Math.Clamp(nuovo, minimo, massimo);
      }
   }
}
