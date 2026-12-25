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
      foreach (SovrapposizioneColore effetto in effetti.Elenco.OfType<SovrapposizioneColore>())
      {
         d.Oggetto("SoFi", "SoFi", 6);
         d.Vero("enab", effetto.Acceso);
         d.Vero("present", true);
         d.Vero("showInDialog", true);
         d.Scelta("Md  ", "BlnM", NomeMetodo(effetto.Metodo));
         d.Colore("Clr ", effetto.Colore);
         d.Percento("Opct", effetto.Opacita * 100);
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

      public void Percento(string chiave, double valore)
      {
         Voce(chiave, "UntF"u8);
         s.Byte("#Prc"u8);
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
