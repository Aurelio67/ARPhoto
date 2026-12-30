using System.Text.Json.Serialization;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>Come si scelgono i valori automatici dei livelli tonali, e i colori a cui portano anche i contagocce</summary>
/// <param name="MezziToniNeutri">Il colore medio dell'immagine diventa quello dei mezzi toni: toglie una dominante</param>
/// <param name="TaglioOmbre">Quanti punti si possono perdere nel nero, in percentuale</param>
/// <param name="TaglioLuci">Quanti punti si possono perdere nel bianco, in percentuale</param>
public sealed record OpzioniToni(AlgoritmoToni Algoritmo = AlgoritmoToni.LuminositaContrasto, bool MezziToniNeutri = false, double TaglioOmbre = 0.1, double TaglioLuci = 0.1)
{
   public const double TaglioMassimo = 9.99;

   [JsonConverter(typeof(ColoreJson))]
   public SKColor Ombre { get; init; } = SKColors.Black;

   [JsonConverter(typeof(ColoreJson))]
   public SKColor MezziToni { get; init; } = new(128, 128, 128);

   [JsonConverter(typeof(ColoreJson))]
   public SKColor Luci { get; init; } = SKColors.White;

   /// <summary>I valori dentro i limiti: possono venire da un file scritto a mano</summary>
   public OpzioniToni NeiLimiti() => this with
   {
      Algoritmo = Enum.IsDefined(Algoritmo) ? Algoritmo : AlgoritmoToni.LuminositaContrasto, TaglioOmbre = ConTaglio(TaglioOmbre), TaglioLuci = ConTaglio(TaglioLuci)
   };

   /// <summary>Il colore a cui porta un contagocce</summary>
   public SKColor Destinazione(PuntoToni punto) => punto switch { PuntoToni.Nero => Ombre, PuntoToni.Bianco => Luci, _ => MezziToni };

   public OpzioniToni ConDestinazione(PuntoToni punto, SKColor colore) => punto switch
   {
      PuntoToni.Nero => this with { Ombre = colore },
      PuntoToni.Bianco => this with { Luci = colore },
      _ => this with { MezziToni = colore }
   };

   private static double ConTaglio(double taglio) => double.IsNaN(taglio) ? 0 : Math.Round(Math.Clamp(taglio, 0, TaglioMassimo), 2);
}

/// <summary>I valori dei livelli tonali che si ricavano dall'immagine: quelli automatici e quelli dei contagocce</summary>
public static class ToniAutomatici
{
   #region Automatici

   /// <summary>I valori per un'immagine con quei toni. Se non ne ha, o ne ha uno solo, restano neutri</summary>
   public static LivelliTonali Di(ToniSotto toni, OpzioniToni opzioni)
   {
      double[] insieme = toni.Insieme;
      if (insieme.Count(p => p > 0) < 2)
      {
         return LivelliTonali.Neutri;
      }

      if (opzioni.Algoritmo == AlgoritmoToni.LuminositaContrasto)
      {
         return LivelliTonali.Neutri with { Rgb = Equilibrati(insieme, opzioni) };
      }

      (double Nero, double Bianco)[] tagli = opzioni.Algoritmo switch
      {
         AlgoritmoToni.Monocromatico => [.. Enumerable.Repeat(Tagli(insieme, opzioni), 3)],
         AlgoritmoToni.PerCanale => [.. toni.Canali.Select(c => Tagli(c, opzioni))],
         _ => Estremi(toni, opzioni)
      };
      ToniCanale[] canali = [.. tagli.Select((t, i) => new ToniCanale((int)Math.Round(t.Nero), 1, (int)Math.Round(t.Bianco), Parte(opzioni.Ombre, i), Parte(opzioni.Luci, i)).NeiLimiti())];
      if (opzioni.MezziToniNeutri)
      {
         double[] medie = [.. toni.Canali.Select((c, i) => Media(c, v => Relativo(v, canali[i])))];
         canali = ConMezzi(canali, medie, opzioni.MezziToni);
      }

      return new(ToniCanale.Neutro, canali[0], canali[1], canali[2]);
   }

   //I toni oltre i quali, da una parte e dall'altra, sta la percentuale di punti che si possono perdere
   private static (double Nero, double Bianco) Tagli(double[] istogramma, OpzioniToni opzioni)
   {
      double tutti = istogramma.Sum();
      if (tutti <= 0)
      {
         return (0, ToniCanale.Massimo);
      }

      int nero = 0, bianco = ToniCanale.Massimo;
      for (double persi = istogramma[nero]; persi <= tutti * opzioni.TaglioOmbre / 100 && nero < ToniCanale.Massimo; persi += istogramma[nero])
      {
         nero++;
      }

      for (double persi = istogramma[bianco]; persi <= tutti * opzioni.TaglioLuci / 100 && bianco > 0; persi += istogramma[bianco])
      {
         bianco--;
      }

      //Un canale di un tono solo non si può allargare
      return nero >= bianco ? (0, ToniCanale.Massimo) : (nero, bianco);
   }

   //Il colore medio della parte più scura e di quella più chiara dell'immagine
   private static (double Nero, double Bianco)[] Estremi(ToniSotto toni, OpzioniToni opzioni)
   {
      double tutti = toni.Grigi.Sum();
      double[] scuro = Medio(Enumerable.Range(0, ToniCanale.Toni), opzioni.TaglioOmbre), chiaro = Medio(Enumerable.Range(0, ToniCanale.Toni).Reverse(), opzioni.TaglioLuci);
      return [.. scuro.Zip(chiaro, (s, c) => s < c ? (s, c) : (0, ToniCanale.Massimo))];

      double[] Medio(IEnumerable<int> ordine, double percento)
      {
         double peso = 0;
         double[] somma = new double[3];
         foreach (int v in ordine.Where(v => toni.Grigi[v] > 0))
         {
            peso += toni.Grigi[v];
            for (int c = 0; c < somma.Length; c++)
            {
               somma[c] += toni.Somme[c][v];
            }

            if (peso > tutti * percento / 100)
            {
               break;
            }
         }

         return [.. somma.Select(s => s / peso)];
      }
   }

   //Allarga i toni senza esagerare, e avvicina la media a metà: di più se l'immagine è scura
   private static ToniCanale Equilibrati(double[] insieme, OpzioniToni opzioni)
   {
      const int NeroMassimo = 25, BiancoMinimo = 229;
      const double SeScura = 0.6, SeChiara = 0.25;
      (double nero, double bianco) = Tagli(insieme, opzioni);
      ToniCanale taglio = new((int)Math.Min(nero, NeroMassimo), 1, (int)Math.Max(bianco, BiancoMinimo));
      double lontana = Math.Log(Media(insieme, v => Relativo(v, taglio))) / Math.Log(0.5);
      return (taglio with { Gamma = Math.Pow(lontana, lontana > 1 ? SeScura : SeChiara) }).NeiLimiti();
   }

   private static double Media(double[] istogramma, Func<double, double> come)
   {
      double tutti = istogramma.Sum();
      return tutti <= 0 ? 0.5 : istogramma.Select((peso, v) => peso * come(v)).Sum() / tutti;
   }

   #endregion

   #region Contagocce

   /// <summary>I livelli con cui quel colore, com'è senza la regolazione, diventa quello di destinazione del contagocce. I valori di tutti i canali insieme non cambiano</summary>
   public static LivelliTonali DalColore(LivelliTonali livelli, PuntoToni punto, SKColor colore, OpzioniToni opzioni)
   {
      ToniCanale[] canali = [.. livelli.Canali.Skip(1)];
      SKColor destinazione = opzioni.Destinazione(punto);
      canali = punto switch
      {
         PuntoToni.Nero => [.. canali.Select((c, i) => (c with { Nero = Math.Min(Parte(colore, i), c.Bianco - ToniCanale.Distanza), UscitaNero = Parte(destinazione, i) }).NeiLimiti())],
         PuntoToni.Bianco => [.. canali.Select((c, i) => (c with { Bianco = Math.Max(Parte(colore, i), c.Nero + ToniCanale.Distanza), UscitaBianco = Parte(destinazione, i) }).NeiLimiti())],
         _ => ConMezzi(canali, [.. canali.Select((c, i) => Relativo(Parte(colore, i), c))], destinazione)
      };
      return new(livelli.Rgb, canali[0], canali[1], canali[2]);
   }

   //Le gamma che portano i tre toni, fra 0 e 1, alla stessa tinta della destinazione. Il tono comune sta in mezzo ai tre: l'immagine non diventa più chiara né più scura
   private static ToniCanale[] ConMezzi(ToniCanale[] canali, double[] toni, SKColor destinazione)
   {
      double[] distanze = [.. toni.Select(t => -Math.Log(t))];
      double comune = Math.Exp(-Math.Exp(distanze.Average(Math.Log))), media = Enumerable.Range(0, 3).Average(i => (double)Parte(destinazione, i));
      return [.. canali.Select((c, i) => (c with
      {
         Gamma = distanze[i] / -Math.Log(media > 0 ? Dentro(comune * Parte(destinazione, i) / media) : comune)
      }).NeiLimiti())];
   }

   #endregion

   //Dove sta un tono fra il nero e il bianco del canale, mai proprio agli estremi: lì la gamma non lo sposta
   private static double Relativo(double tono, ToniCanale canale) => Dentro((tono - canale.Nero) / (canale.Bianco - canale.Nero));

   private static double Dentro(double v) => Math.Clamp(v, 0.5 / ToniCanale.Massimo, 1 - (0.5 / ToniCanale.Massimo));

   private static byte Parte(SKColor colore, int canale) => canale switch { 0 => colore.Red, 1 => colore.Green, _ => colore.Blue };
}
