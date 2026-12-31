using System.Buffers.Binary;
using System.Text;
using ARPhoto.Enums;
using ARPhoto.Modello;
using SkiaSharp;

namespace ARPhoto.Servizi.Salvataggio;

/// <summary>
/// Gli effetti di livello nel PSD: un descrittore, cioè un elenco di voci con una chiave, un tipo e un valore. Le chiavi di quattro lettere si scrivono
/// così come sono, le altre con la loro lunghezza davanti
/// </summary>
internal static partial class FormatoPsd
{
   private static void Effetti(Scrittore e, Livello livello)
   {
      EffettiLivello effetti = livello.Effetti;
      if (effetti.Vuoto)
      {
         return;
      }

      using MemoryStream dati = new();
      Scrittore s = new(dati);
      s.U32(0);
      s.U32(16);
      Descrittore d = new(s);
      //Con più copie di un effetto il blocco ha un altro nome, e i tipi che le ammettono diventano elenchi
      bool conCopie = effetti.ConCopie;
      d.Inizio("null", 3 + (conCopie ? effetti.Elenco.Select(x => x.Tipo).Distinct().Count() : effetti.Elenco.Count));
      d.Percento("Scl ", 100);
      d.Vero("masterFXSwitch", effetti.Visibili);
      Voci(d, effetti, conCopie);

      //Quanti effetti dello stesso tipo cambiano il livello: più di uno solo con le copie
      d.Intero("numModifyingFX", effetti.Elenco.Count(x => x.Acceso));
      while (dati.Length % 4 != 0)
      {
         dati.WriteByte(0);
      }

      e.Byte(conCopie ? "8BIMlmfx"u8 : "8BIMlfx2"u8);
      e.U32((uint)dati.Length);
      e.Byte(dati.ToArray());
   }

   /// <summary>Gli effetti di uno stile nei file di stili: le stesse voci, senza quello che riguarda il livello</summary>
   /// <param name="scala">In percento, quanti punti per pollice aveva il documento in cui sono nati rispetto a 72</param>
   internal static void EffettiDiStile(Stream uscita, EffettiLivello effetti, double scala)
   {
      Descrittore d = new(new Scrittore(uscita));
      bool conCopie = effetti.ConCopie;
      d.Oggetto("Lefx", "Lefx", 1 + (conCopie ? effetti.Elenco.Select(x => x.Tipo).Distinct().Count() : effetti.Elenco.Count));
      d.Percento("Scl ", scala);
      Voci(d, effetti, conCopie);
   }

   private static void Voci(Descrittore d, EffettiLivello effetti, bool conCopie)
   {
      TipoEffetto? aperto = null;
      foreach (EffettoLivello effetto in conCopie ? [.. effetti.Elenco.OrderBy(x => x.Tipo)] : effetti.Elenco)
      {
         switch (effetto)
         {
            case SovrapposizioneColore colore:
               Comune("SoFi", 6);
               d.Scelta("Md  ", "BlnM", NomeMetodo(colore.Metodo));
               d.Colore("Clr ", colore.Colore);
               d.Percento("Opct", colore.Opacita * 100);
               break;
            case SovrapposizioneSfumatura sfumatura:
               Comune("GrFl", 14);
               d.Scelta("Md  ", "BlnM", NomeMetodo(sfumatura.Metodo));
               d.Percento("Opct", sfumatura.Opacita * 100);
               d.Stesura(sfumatura.Stesura, "gs99");
               break;
            case SovrapposizionePattern ripetuto:
               Comune("patternFill", 10);
               d.Scelta("Md  ", "BlnM", NomeMetodo(ripetuto.Metodo));
               d.Percento("Opct", ripetuto.Opacita * 100);
               d.Pattern(ripetuto.Stesura.Pattern);
               d.Gradi("Angl", ripetuto.Stesura.Angolo);
               d.Percento("Scl ", ripetuto.Stesura.Scala);
               d.Vero("Algn", ripetuto.Stesura.Collegato);
               d.Punto("phase", ripetuto.Stesura.InizioX, ripetuto.Stesura.InizioY, percento: false);
               break;
            case Traccia traccia:
               bool conSfumatura = traccia.Riempimento == RiempimentoTraccia.Sfumatura, conPattern = traccia.Riempimento == RiempimentoTraccia.Pattern;
               Comune("FrFX", conSfumatura ? 19 : conPattern ? 15 : 10);
               d.Scelta("Styl", "FStl", traccia.Posizione switch { PosizioneTraccia.Interna => "InsF", PosizioneTraccia.Centrata => "CtrF", _ => "OutF" });
               d.Scelta("PntT", "FrFl", conSfumatura ? "GrFl" : conPattern ? "Ptrn" : "SClr");
               d.Scelta("Md  ", "BlnM", NomeMetodo(traccia.Metodo));
               d.Percento("Opct", traccia.Opacita * 100);
               d.Pixel("Sz  ", traccia.Dimensione);
               d.Colore("Clr ", traccia.Colore);
               if (conSfumatura)
               {
                  d.Stesura(traccia.Stesura, "gradientsInterpolationMethod");
               }
               else if (conPattern)
               {
                  d.Pattern(traccia.Disegno.Pattern);
                  d.Percento("Scl ", traccia.Disegno.Scala);
                  d.Vero("Lnkd", traccia.Disegno.Collegato);
                  d.Gradi("Angl", traccia.Disegno.Angolo);
                  d.Punto("phase", traccia.Disegno.InizioX, traccia.Disegno.InizioY, percento: true);
               }

               d.Vero("overprint", traccia.Sovrastampa);
               break;
            case Ombra ombra:
               bool esterna = ombra is OmbraEsterna;
               Comune(esterna ? "DrSh" : "IrSh", esterna ? 15 : 14);
               d.Scelta("Md  ", "BlnM", NomeMetodo(ombra.Metodo));
               d.Colore("Clr ", ombra.Colore);
               d.Percento("Opct", ombra.Opacita * 100);
               d.Vero("uglg", ombra.UsaLuceGlobale);
               d.Gradi("lagl", ombra.Angolo);
               d.Pixel("Dstn", ombra.Distanza);
               d.Pixel("Ckmt", ombra.Estensione);
               d.Pixel("blur", ombra.Dimensione);
               d.Percento("Nose", ombra.Disturbo);
               d.Vero("AntA", ombra.AntiAlias);
               d.Contorno("TrnS", ombra.Contorno);
               if (ombra is OmbraEsterna { Fora: bool fora })
               {
                  d.Vero("layerConceals", fora);
               }

               break;
            case SmussoRilievo smusso:
               Comune("ebbl", 22 + (smusso.Profilo.Acceso ? 3 : 0) + (smusso.Trama.Accesa ? 6 : 0));
               d.Scelta("hglM", "BlnM", NomeMetodo(smusso.Metodo));
               d.Colore("hglC", smusso.ColoreLuci);
               d.Percento("hglO", smusso.Opacita * 100);
               d.Scelta("sdwM", "BlnM", NomeMetodo(smusso.MetodoOmbre));
               d.Colore("sdwC", smusso.ColoreOmbre);
               d.Percento("sdwO", smusso.OpacitaOmbre * 100);
               d.Scelta("bvlT", "bvlT", smusso.Tecnica switch { TecnicaSmusso.ScalpelloNetto => "PrBL", TecnicaSmusso.ScalpelloMorbido => "Slmt", _ => "SfBL" });
               d.Scelta("bvlS", "BESl", smusso.Stile switch { StileSmusso.Esterno => "OtrB", StileSmusso.Rilievo => "Embs", StileSmusso.Cuscinetto => "PlEb", StileSmusso.Traccia => "strokeEmboss", _ => "InrB" });
               d.Vero("uglg", smusso.UsaLuceGlobale);
               d.Gradi("lagl", smusso.Luce.Angolo);
               d.Gradi("Lald", smusso.Luce.Altezza);
               d.Percento("srgR", smusso.Profondita);
               d.Pixel("blur", smusso.Dimensione);
               d.Scelta("bvlD", "BESs", smusso.Giu ? "Out " : "In  ");
               d.Contorno("TrnS", smusso.Contorno);
               d.Vero("antialiasGloss", smusso.AntiAlias);
               d.Pixel("Sftn", smusso.Attenua);
               d.Vero("useShape", smusso.Profilo.Acceso);
               if (smusso.Profilo.Acceso)
               {
                  d.Contorno("MpgS", smusso.Profilo.Contorno);
                  d.Vero("AntA", smusso.Profilo.AntiAlias);
                  d.Percento("Inpr", smusso.Profilo.Intervallo);
               }

               d.Vero("useTexture", smusso.Trama.Accesa);
               if (smusso.Trama.Accesa)
               {
                  StesuraPattern trama = smusso.Trama.Stesura;
                  d.Vero("invertTexture", smusso.Trama.Inverti);
                  d.Vero("Algn", trama.Collegato);
                  d.Percento("Scl ", trama.Scala);
                  d.Percento("textureDepth", smusso.Trama.Profondita);
                  d.Pattern(trama.Pattern);
                  d.Punto("phase", trama.InizioX, trama.InizioY, percento: false);
               }

               break;
            case Finitura finitura:
               Comune("ChFX", 12);
               d.Scelta("Md  ", "BlnM", NomeMetodo(finitura.Metodo));
               d.Colore("Clr ", finitura.Colore);
               d.Vero("AntA", finitura.AntiAlias);
               d.Vero("Invr", finitura.Inverti);
               d.Percento("Opct", finitura.Opacita * 100);
               d.Gradi("lagl", finitura.Angolo);
               d.Pixel("Dstn", finitura.Distanza);
               d.Pixel("blur", finitura.Dimensione);
               d.Contorno("MpgS", finitura.Contorno);
               break;
            case Bagliore bagliore:
               BaglioreInterno? interno = bagliore as BaglioreInterno;
               Comune(interno is null ? "OrGl" : "IrGl", (interno is null ? 14 : 15) + (bagliore.ConSfumatura ? 1 : 0));
               d.Scelta("Md  ", "BlnM", NomeMetodo(bagliore.Metodo));
               if (bagliore.ConSfumatura)
               {
                  d.Sfumatura(bagliore.Gradiente);
                  d.Scelta("gradientsInterpolationMethod", "gradientInterpolationMethodType", NomeMetodo(bagliore.MetodoColori));
               }
               else
               {
                  d.Colore("Clr ", bagliore.Colore);
               }

               d.Percento("Opct", bagliore.Opacita * 100);
               d.Scelta("GlwT", "BETE", bagliore.Tecnica == TecnicaBagliore.Preciso ? "PrBL" : "SfBL");
               d.Pixel("Ckmt", bagliore.Estensione);
               d.Pixel("blur", bagliore.Dimensione);
               d.Percento("Nose", bagliore.Disturbo);
               d.Percento("ShdN", bagliore.Variazione);
               d.Vero("AntA", bagliore.AntiAlias);
               if (interno is not null)
               {
                  d.Scelta("glwS", "IGSr", interno.Origine == OrigineBagliore.Centro ? "SrcC" : "SrcE");
               }

               d.Contorno("TrnS", bagliore.Contorno);
               d.Percento("Inpr", bagliore.Intervallo);
               break;
         }

         void Comune(string chiave, int voci)
         {
            if (conCopie && EffettiLivello.AmmetteCopie(effetto.Tipo))
            {
               if (aperto != effetto.Tipo)
               {
                  aperto = effetto.Tipo;
                  d.Elenco(ChiaveCopie(effetto.Tipo), effetti.Elenco.Count(x => x.Tipo == effetto.Tipo));
               }

               d.Copia(chiave, voci);
            }
            else
            {
               d.Oggetto(chiave, chiave, voci);
            }

            d.Vero("enab", effetto.Acceso);
            d.Vero("present", true);
            d.Vero("showInDialog", true);
         }
      }
   }

   private static string ChiaveCopie(TipoEffetto tipo) => tipo switch
   {
      TipoEffetto.Traccia => "frameFXMulti",
      TipoEffetto.OmbraInterna => "innerShadowMulti",
      TipoEffetto.SovrapposizioneColore => "solidFillMulti",
      TipoEffetto.SovrapposizioneSfumatura => "gradientFillMulti",
      _ => "dropShadowMulti"
   };

   private static string NomeScritto(Gradiente gradiente) => GradientiInclusi.Testo(gradiente.Nome)?.Italiano ?? (gradiente.Nome.Length == 0 ? "ARPhoto" : gradiente.Nome);

   private static string NomeScritto(Pattern pattern) => PatternInclusi.Testo(pattern.Nome)?.Italiano ?? (pattern.Nome.Length == 0 ? "ARPhoto" : pattern.Nome);

   //I pattern usati dagli effetti e dai livelli di riempimento, ognuno una volta sola; niente se non ce ne sono
   private static byte[] Pattern(IReadOnlyList<Livello> livelli)
   {
      List<Pattern> usati = [.. livelli.SelectMany(l => l.Effetti.Elenco.Select(StilePronto.PatternDi).Append((l.Contenuto as RiempimentoPattern)?.Stesura.Pattern)).OfType<Pattern>().Distinct()];
      if (usati.Count == 0)
      {
         return [];
      }

      using MemoryStream blocco = new(), tutto = new();
      Scrittore b = new(blocco), s = new(tutto);
      foreach (Pattern pattern in usati)
      {
         using MemoryStream uno = new();
         FilePattern.Scrivi(uno, pattern, NomeScritto(pattern));
         b.U32((uint)uno.Length);
         uno.WriteTo(blocco);
         while (blocco.Length % 4 != 0)
         {
            blocco.WriteByte(0);
         }
      }

      s.Byte("8BIMPatt"u8);
      s.U32((uint)blocco.Length);
      blocco.WriteTo(tutto);
      return tutto.ToArray();
   }

   //Le voci di un descrittore
   private sealed class Descrittore(Scrittore s)
   {
      /// <summary>La tinta di Colore e vividezza: ha quattro lettere, ma è un nome intero e non un codice</summary>
      public const string Tinta = "tint";

      public void Inizio(string classe, int voci)
      {
         s.Unicode("\0");
         Chiave(classe);
         s.U32((uint)voci);
      }

      public void Oggetto(string chiave, string classe, int voci)
      {
         Voce(chiave, "Objc"u8);
         Inizio(classe, voci);
      }

      /// <summary>Un elenco: seguono <paramref name="quante"/> <see cref="Copia"/></summary>
      public void Elenco(string chiave, int quante)
      {
         Voce(chiave, "VlLs"u8);
         s.U32((uint)quante);
      }

      /// <summary>Un oggetto di un elenco: non ha una chiave</summary>
      public void Copia(string classe, int voci)
      {
         s.Byte("Objc"u8);
         Inizio(classe, voci);
      }

      public void Vero(string chiave, bool valore)
      {
         Voce(chiave, "bool"u8);
         s.Byte([valore ? (byte)1 : (byte)0]);
      }

      public void Testo(string chiave, string testo)
      {
         Voce(chiave, "TEXT"u8);
         s.Unicode(testo + "\0");
      }

      /// <summary>Un file intero dentro il descrittore</summary>
      public void Dati(string chiave, byte[] dati)
      {
         Voce(chiave, "tdta"u8);
         s.U32((uint)dati.Length);
         s.Byte(dati);
      }

      public void Intero(string chiave, int valore)
      {
         Voce(chiave, "long"u8);
         s.U32((uint)valore);
      }

      public void Numero(string chiave, double valore)
      {
         Voce(chiave, "doub"u8);
         Virgola(valore);
      }

      public void Percento(string chiave, double valore) => ConUnita(chiave, "#Prc"u8, valore);

      public void Pixel(string chiave, double valore) => ConUnita(chiave, "#Pxl"u8, valore);

      public void Gradi(string chiave, double valore) => ConUnita(chiave, "#Ang"u8, valore);

      /// <summary>La curva di un contorno. Un punto dice se è un angolo solo quando la curva ne ha</summary>
      public void Contorno(string chiave, Contorno contorno)
      {
         Oggetto(chiave, "ShpC", 2);
         Voce("Nm  ", "TEXT"u8);
         s.Unicode((contorno.SenzaCambiamenti ? "Linear" : ContorniInclusi.Testo(contorno.Nome)?.Italiano ?? (contorno.Nome.Length == 0 ? "ARPhoto" : contorno.Nome)) + "\0");
         Voce("Crv ", "VlLs"u8);
         s.U32((uint)contorno.Punti.Count);
         bool conAngoli = !contorno.SenzaCambiamenti && contorno.Punti.Any(p => p.Angolo);
         foreach (PuntoContorno punto in contorno.Punti)
         {
            s.Byte("Objc"u8);
            Inizio("CrPt", conAngoli ? 3 : 2);
            foreach ((string asse, int valore) in new[] { ("Hrzn", punto.Ingresso), ("Vrtc", punto.Uscita) })
            {
               Voce(asse, "doub"u8);
               Virgola(valore);
            }

            if (conAngoli)
            {
               Vero("Cnty", !punto.Angolo);
            }
         }
      }

      /// <summary>Le nove voci di una sfumatura e di come si stende</summary>
      public void Stesura(StesuraSfumatura stesura, string metodo)
      {
         Sfumatura(stesura.Gradiente);
         Gradi("Angl", stesura.Angolo);
         Scelta("Type", "GrdT", stesura.Stile switch
         {
            StileSfumatura.Radiale => "Rdl ",
            StileSfumatura.Angolo => "Angl",
            StileSfumatura.Riflessa => "Rflc",
            StileSfumatura.Rombo => "Dmnd",
            StileSfumatura.EsplosioneForma => "shapeburst",
            _ => "Lnr "
         });
         Vero("Rvrs", stesura.Inverti);
         Vero("Dthr", stesura.Dithering);
         Scelta(metodo, "gradientInterpolationMethodType", NomeMetodo(stesura.Metodo));
         Vero("Algn", stesura.AllineaLivello);
         Percento("Scl ", stesura.Scala);
         Punto("Ofst", stesura.SpostamentoX, stesura.SpostamentoY, percento: true);
      }

      /// <summary>Quale pattern: i suoi pixel stanno in fondo ai livelli, con la stessa identità</summary>
      public void Pattern(Pattern pattern)
      {
         Oggetto("Ptrn", "Ptrn", 2);
         Voce("Nm  ", "TEXT"u8);
         s.Unicode(NomeScritto(pattern) + "\0");
         Voce("Idnt", "TEXT"u8);
         s.Unicode(pattern.Id + "\0");
      }

      public void Punto(string chiave, double x, double y, bool percento)
      {
         Oggetto(chiave, "Pnt ", 2);
         foreach ((string asse, double valore) in new[] { ("Hrzn", x), ("Vrtc", y) })
         {
            if (percento)
            {
               Percento(asse, valore);
            }
            else
            {
               Voce(asse, "doub"u8);
               Virgola(valore);
            }
         }
      }

      //Con più colori, o più opacità, il file si apre ma l'effetto o il riempimento si perde
      private const int PuntiSfumatura = 100;

      /// <summary>I punti di una sfumatura. Una a disturbo si scrive con i colori che si vedono: il suo caso è solo di questo programma</summary>
      public void Sfumatura(Gradiente gradiente)
      {
         string nome = NomeScritto(gradiente);
         gradiente = RampaSfumatura.ConMenoPunti(RampaSfumatura.ConPunti(gradiente), PuntiSfumatura);
         Oggetto("Grad", "Grdn", 5);
         Voce("Nm  ", "TEXT"u8);
         s.Unicode(nome + "\0");
         Scelta("GrdF", "GrdF", "CstS");
         Voce("Intr", "doub"u8);
         Virgola(gradiente.Morbidezza * Gradiente.Lunghezza / 100.0);
         Voce("Clrs", "VlLs"u8);
         s.U32((uint)gradiente.Colori.Count);
         foreach (PuntoColore punto in gradiente.Colori)
         {
            s.Byte("Objc"u8);
            Inizio("Clrt", 4);
            Colore("Clr ", punto.Colore);
            Scelta("Type", "Clry", punto.Origine switch { OrigineColore.PrimoPiano => "FrgC", OrigineColore.Sfondo => "BckC", _ => "UsrS" });
            Intero("Lctn", punto.Posto);
            Intero("Mdpn", punto.Medio);
         }

         Voce("Trns", "VlLs"u8);
         s.U32((uint)gradiente.Opacita.Count);
         foreach (PuntoOpacita punto in gradiente.Opacita)
         {
            s.Byte("Objc"u8);
            Inizio("TrnS", 3);
            Percento("Opct", punto.Opacita);
            Intero("Lctn", punto.Posto);
            Intero("Mdpn", punto.Medio);
         }
      }

      private void ConUnita(string chiave, ReadOnlySpan<byte> unita, double valore)
      {
         Voce(chiave, "UntF"u8);
         s.Byte(unita);
         Virgola(valore);
      }

      public void Scelta(string chiave, string tipo, string valore)
      {
         Voce(chiave, "enum"u8);
         Chiave(tipo);
         Chiave(valore);
      }

      public void Colore(string chiave, SKColor colore)
      {
         Oggetto(chiave, "RGBC", 3);
         foreach ((string canale, byte valore) in new[] { ("Rd  ", colore.Red), ("Grn ", colore.Green), ("Bl  ", colore.Blue) })
         {
            Voce(canale, "doub"u8);
            Virgola(valore);
         }
      }

      private void Voce(string chiave, ReadOnlySpan<byte> tipo)
      {
         Chiave(chiave);
         s.Byte(tipo);
      }

      //Un codice di quattro lettere non ha la lunghezza davanti; un nome intero che ne ha quattro sì, altrimenti chi legge non lo riconosce
      private void Chiave(string testo)
      {
         s.U32(testo.Length == 4 && testo != Tinta ? 0 : (uint)testo.Length);
         s.Byte(Encoding.ASCII.GetBytes(testo));
      }

      private void Virgola(double valore)
      {
         Span<byte> b = stackalloc byte[8];
         BinaryPrimitives.WriteDoubleBigEndian(b, valore);
         s.Byte(b);
      }
   }

   internal static string NomeMetodo(MetodoSfumatura metodo) => metodo switch
   {
      MetodoSfumatura.Percettivo => "perceptual",
      MetodoSfumatura.Lineare => "linear",
      MetodoSfumatura.Uniforme => "smooth",
      MetodoSfumatura.Strisce => "stripes",
      _ => "classic"
   };

   //Il metodo di fusione di un effetto: qui ha un nome intero, non un codice di quattro lettere
   internal static string NomeMetodo(MetodoFusione metodo) => metodo switch
   {
      MetodoFusione.Dissolvi => "dissolve",
      MetodoFusione.Scurisci => "darken",
      MetodoFusione.Moltiplica => "multiply",
      MetodoFusione.ColoreBrucia => "colorBurn",
      MetodoFusione.LineareBrucia => "linearBurn",
      MetodoFusione.ColorePiuScuro => "darkerColor",
      MetodoFusione.Schiarisci => "lighten",
      MetodoFusione.Scolora => "screen",
      MetodoFusione.ColoreScherma => "colorDodge",
      MetodoFusione.LineareScherma => "linearDodge",
      MetodoFusione.ColorePiuChiaro => "lighterColor",
      MetodoFusione.Sovrapponi => "overlay",
      MetodoFusione.LuceSoffusa => "softLight",
      MetodoFusione.LuceIntensa => "hardLight",
      MetodoFusione.LuceVivida => "vividLight",
      MetodoFusione.LuceLineare => "linearLight",
      MetodoFusione.LucePuntiforme => "pinLight",
      MetodoFusione.MiscelaDura => "hardMix",
      MetodoFusione.Differenza => "difference",
      MetodoFusione.Esclusione => "exclusion",
      MetodoFusione.Sottrai => "blendSubtraction",
      MetodoFusione.Dividi => "blendDivide",
      MetodoFusione.Tonalita => "hue",
      MetodoFusione.Saturazione => "saturation",
      MetodoFusione.Colore => "color",
      MetodoFusione.Luminosita => "luminosity",
      _ => "normal"
   };
}
