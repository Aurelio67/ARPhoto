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
      d.Inizio("null", 3 + effetti.Elenco.Count);
      d.Percento("Scl ", 100);
      d.Vero("masterFXSwitch", effetti.Visibili);
      foreach (EffettoLivello effetto in effetti.Elenco)
      {
         switch (effetto)
         {
            case SovrapposizioneColore colore:
               Comune("SoFi", 6);
               d.Scelta("Md  ", "BlnM", NomeMetodo(colore.Metodo));
               d.Colore("Clr ", colore.Colore);
               d.Percento("Opct", colore.Opacita * 100);
               break;
            case Traccia traccia:
               Comune("FrFX", 10);
               d.Scelta("Styl", "FStl", traccia.Posizione switch { PosizioneTraccia.Interna => "InsF", PosizioneTraccia.Centrata => "CtrF", _ => "OutF" });
               d.Scelta("PntT", "FrFl", "SClr");
               d.Scelta("Md  ", "BlnM", NomeMetodo(traccia.Metodo));
               d.Percento("Opct", traccia.Opacita * 100);
               d.Pixel("Sz  ", traccia.Dimensione);
               d.Colore("Clr ", traccia.Colore);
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
               d.Vero("AntA", false);
               d.ContornoLineare("TrnS");
               if (ombra is OmbraEsterna { Fora: bool fora })
               {
                  d.Vero("layerConceals", fora);
               }

               break;
         }

         void Comune(string chiave, int voci)
         {
            d.Oggetto(chiave, chiave, voci);
            d.Vero("enab", effetto.Acceso);
            d.Vero("present", true);
            d.Vero("showInDialog", true);
         }
      }

      //Quanti effetti dello stesso tipo cambiano il livello: più di uno solo con le copie
      d.Intero("numModifyingFX", effetti.Elenco.Count(x => x.Acceso));
      while (dati.Length % 4 != 0)
      {
         dati.WriteByte(0);
      }

      e.Byte("8BIMlfx2"u8);
      e.U32((uint)dati.Length);
      e.Byte(dati.ToArray());
   }

   //Le voci di un descrittore
   private sealed class Descrittore(Scrittore s)
   {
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

      public void Vero(string chiave, bool valore)
      {
         Voce(chiave, "bool"u8);
         s.Byte([valore ? (byte)1 : (byte)0]);
      }

      public void Intero(string chiave, int valore)
      {
         Voce(chiave, "long"u8);
         s.U32((uint)valore);
      }

      public void Percento(string chiave, double valore) => ConUnita(chiave, "#Prc"u8, valore);

      public void Pixel(string chiave, double valore) => ConUnita(chiave, "#Pxl"u8, valore);

      public void Gradi(string chiave, double valore) => ConUnita(chiave, "#Ang"u8, valore);

      /// <summary>Il contorno di un'ombra senza cambiamenti: una curva con due soli punti</summary>
      public void ContornoLineare(string chiave)
      {
         Oggetto(chiave, "ShpC", 2);
         Voce("Nm  ", "TEXT"u8);
         s.Unicode("Linear\0");
         Voce("Crv ", "VlLs"u8);
         s.U32(2);
         foreach (double punto in new[] { 0.0, 255.0 })
         {
            s.Byte("Objc"u8);
            Inizio("CrPt", 2);
            foreach (string asse in new[] { "Hrzn", "Vrtc" })
            {
               Voce(asse, "doub"u8);
               Virgola(punto);
            }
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

      private void Chiave(string testo)
      {
         s.U32(testo.Length == 4 ? 0 : (uint)testo.Length);
         s.Byte(Encoding.ASCII.GetBytes(testo));
      }

      private void Virgola(double valore)
      {
         Span<byte> b = stackalloc byte[8];
         BinaryPrimitives.WriteDoubleBigEndian(b, valore);
         s.Byte(b);
      }
   }

   //Il metodo di fusione di un effetto: qui ha un nome intero, non un codice di quattro lettere
   private static string NomeMetodo(MetodoFusione metodo) => metodo switch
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
