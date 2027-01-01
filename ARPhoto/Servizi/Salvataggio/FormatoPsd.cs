using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;
using ARPhoto.Enums;
using ARPhoto.Modello;
using SkiaSharp;
using static ARPhoto.Servizi.Salvataggio.Opz;

namespace ARPhoto.Servizi.Salvataggio;

/// <summary>
/// PSD e PSB (documento grande) a livelli: ogni livello con nome, opacità, visibilità, trasparenza, blocchi, maschera ed effetti, i gruppi, i collegamenti, il livello di sfondo,
/// la risoluzione e, per la massima compatibilità, l'immagine unita che leggono i programmi senza livelli
/// </summary>
internal static partial class FormatoPsd
{
   public static OpzioniFormato Opzioni(ImmagineDaSalvare immagine, string percorso, bool grande) => new(grande ? "PSB" : "PSD",
   [
      new(T("psd.opzioni", "Opzioni"),
         Casella("compatibilita", T("psd.compatibilita", "Massimizza la compatibilità (include l'immagine unita)"), true),
         Scelta("compressione", T("psd.compressione", "Compressione"), "rle",
            V("rle", "psd.rle", "RLE (file più piccolo)"),
            V("nessuna", "psd.nessuna", "Nessuna (salvataggio più veloce)")))
   ]);

   public static byte[] Scrivi(ImmagineDaSalvare immagine, OpzioniFormato? opzioni, bool grande)
   {
      int l = immagine.Larghezza;
      int a = immagine.Altezza;
      int limite = grande ? 300_000 : 30_000;
      if (l > limite || a > limite)
      {
         throw new ImmagineNonSalvataException(grande
            ? T("psb.troppoGrande", "un PSB non supera i 300.000 pixel per lato")
            : T("psd.troppoGrande", "un PSD non supera i 30.000 pixel per lato: usa il formato per documenti grandi (PSB)"));
      }

      bool rle = opzioni?.Scelta("compressione") != "nessuna";
      bool compatibile = opzioni is null || opzioni.Casella("compatibilita");
      Documento documento = immagine.Documento;
      bool trasparente = immagine.Trasparente || documento.Livelli.FirstOrDefault() is not { Sfondo: true };
      using MemoryStream file = new();
      Scrittore s = new(file);

      //Intestazione
      s.Byte("8BPS"u8);
      s.U16(grande ? (ushort)2 : (ushort)1);
      s.Byte(new byte[6]);
      s.U16(trasparente ? (ushort)4 : (ushort)3);
      s.U32((uint)a);
      s.U32((uint)l);
      s.U16(8);
      s.U16(3);

      //Dati del metodo colore: nessuno per l'RGB
      s.U32(0);

      //Risorse: risoluzione e informazioni sulla versione (c'è l'immagine unita vera?)
      using MemoryStream risorse = new();
      Scrittore r = new(risorse);
      byte[] risoluzione = new byte[16];
      uint fisso = (uint)Math.Round(immagine.Ppi * 65536);
      BinaryPrimitives.WriteUInt32BigEndian(risoluzione, fisso);
      BinaryPrimitives.WriteUInt16BigEndian(risoluzione.AsSpan(4), 1);
      BinaryPrimitives.WriteUInt16BigEndian(risoluzione.AsSpan(6), 1);
      BinaryPrimitives.WriteUInt32BigEndian(risoluzione.AsSpan(8), fisso);
      BinaryPrimitives.WriteUInt16BigEndian(risoluzione.AsSpan(12), 1);
      BinaryPrimitives.WriteUInt16BigEndian(risoluzione.AsSpan(14), 1);
      Risorsa(r, 0x03ED, risoluzione);
      Collegamenti(r, documento.Livelli);
      //La luce globale: angolo e altezza
      foreach ((ushort id, int gradi) in new[] { ((ushort)0x040D, documento.Stato.Luce.Angolo), ((ushort)0x0419, documento.Stato.Luce.Altezza) })
      {
         byte[] valore = new byte[4];
         BinaryPrimitives.WriteInt32BigEndian(valore, gradi);
         Risorsa(r, id, valore);
      }

      //Gli effetti nascosti in tutto il documento; senza questa risorsa si vedono
      if (documento.Stato.EffettiNascosti)
      {
         Risorsa(r, 0x0412, [0]);
      }

      using (MemoryStream versione = new())
      {
         Scrittore v = new(versione);
         v.U32(1);
         v.Byte([compatibile ? (byte)1 : (byte)0]);
         v.Unicode("ARPhoto");
         v.Unicode("ARPhoto");
         v.U32(1);
         Risorsa(r, 0x0421, versione.ToArray());
      }

      s.U32((uint)risorse.Length);
      s.Byte(risorse.ToArray());

      //Livelli
      using MemoryStream livelli = new();
      Scrittore lv = new(livelli);
      List<(Livello Livello, byte[][] Canali, short[] Id, int Sezione)> dati = [];
      //Le parti senza pixel di un gruppo: quattro canali vuoti (solo il tipo di compressione)
      byte[][] nessuno = [[0, 0], [0, 0], [0, 0], [0, 0]];
      Livello fineGruppo = new("</Layer group>", documento.Livelli[0].Pixel, Sfondo: false);
      ILookup<int, int> gruppi = Enumerable.Range(0, documento.Livelli.Count).Where(i => documento.Livelli[i].Gruppo).ToLookup(i => GruppiLivelli.Inizio(documento.Livelli, i));
      for (int n = 0; n < documento.Livelli.Count; n++)
      {
         Livello livello = documento.Livelli[n];
         //Un gruppo è una riga sopra il contenuto e una, nascosta, che lo chiude sotto
         foreach (int _ in gruppi[n])
         {
            dati.Add((fineGruppo, nessuno, [-1, 0, 1, 2], 3));
         }

         if (livello.Gruppo)
         {
            Aggiungi(livello, nessuno, [-1, 0, 1, 2], livello.Aperto ? 1 : 2);
            continue;
         }

         //Una regolazione non ha pixel: un riquadro vuoto, e quello che fa sta nei suoi blocchi
         if (livello.Contenuto is RegolazioneLivello)
         {
            Aggiungi(livello, nessuno, [-1, 0, 1, 2], 0);
            continue;
         }

         byte[] rgba = Rgba(livello.Pixel);
         bool sfondo = livello.Sfondo;
         short[] id = sfondo ? [0, 1, 2] : [-1, 0, 1, 2];
         byte[][] canali = [.. id.Select(c => Canale(y => Riga(rgba, l, y, c == -1 ? 3 : c), a, rle, grande))];
         Aggiungi(livello, canali, id, 0);
      }

      //La maschera è un canale in più
      void Aggiungi(Livello livello, byte[][] canali, short[] id, int sezione)
      {
         if (livello.Maschera is MascheraLivello maschera)
         {
            SKRectI zona = ZonaMaschera(maschera);
            canali = [.. canali, zona.IsEmpty ? [0, 0] : Canale(y => RigaMaschera(maschera, zona, y), zona.Height, rle, grande)];
            id = [.. id, -2];
         }

         dati.Add((livello, canali, id, sezione));
      }

      lv.U16(unchecked((ushort)(short)(trasparente ? -dati.Count : dati.Count)));
      foreach ((Livello livello, byte[][] canali, short[] id, int sezione) in dati)
      {
         lv.U32(0);
         lv.U32(0);
         bool conPixel = sezione == 0 && livello.Contenuto is not RegolazioneLivello;
         lv.U32(conPixel ? (uint)a : 0);
         lv.U32(conPixel ? (uint)l : 0);
         lv.U16((ushort)id.Length);
         for (int i = 0; i < id.Length; i++)
         {
            lv.U16(unchecked((ushort)id[i]));
            lv.Lunghezza(canali[i].Length, grande);
         }

         lv.Byte("8BIM"u8);
         //Attraversa si scrive solo nella sezione del gruppo: qui i programmi che non la leggono trovano Normale
         lv.Byte(Encoding.ASCII.GetBytes(Metodo(livello.Metodo)));
         lv.Byte([(byte)Math.Clamp(Math.Round(livello.Opacita * 255), 0, 255), (byte)(livello.Ritaglio ? 1 : 0),
            (byte)((BlocchiLivelli.Messo(livello, BlocchiLivello.Trasparenza) ? 0x01 : 0) | (livello.Visibile ? 0 : 0x02) | (livello.Contenuto is null ? 0 : SenzaPixelSuoi)), 0]);

         using MemoryStream extra = new();
         Scrittore e = new(extra);
         Maschera(e, livello.Maschera);
         Soglie(e, livello.Avanzata);
         byte[] nome = Encoding.Latin1.GetBytes(livello.Nome.Length > 255 ? livello.Nome[..255] : livello.Nome);
         int lunghezzaNome = (1 + nome.Length + 3) / 4 * 4;
         byte[] pascal = new byte[lunghezzaNome];
         pascal[0] = (byte)nome.Length;
         nome.CopyTo(pascal, 1);
         e.Byte(pascal);
         Contenuto(e, livello.Contenuto);
         using (MemoryStream unicode = new())
         {
            Scrittore u = new(unicode);
            u.Unicode(livello.Nome);
            while (unicode.Length % 4 != 0)
            {
               unicode.WriteByte(0);
            }

            e.Byte("8BIMluni"u8);
            e.U32((uint)unicode.Length);
            e.Byte(unicode.ToArray());
         }

         //Riempimento
         e.Byte("8BIMiOpa"u8);
         e.U32(4);
         e.Byte([(byte)Math.Clamp(Math.Round(livello.Riempimento * 255), 0, 255), 0, 0, 0]);

         Fusione(e, livello);
         Effetti(e, livello);

         //Gruppo: aperto, chiuso o la sua fine, con il metodo di fusione
         if (sezione != 0)
         {
            e.Byte("8BIMlsct"u8);
            e.U32(sezione == 3 ? 4u : 12u);
            e.U32((uint)sezione);
            if (sezione != 3)
            {
               e.Byte("8BIM"u8);
               e.Byte(Encoding.ASCII.GetBytes(livello.Metodo == MetodoFusione.Attraversa ? "pass" : Metodo(livello.Metodo)));
            }
         }

         //Colore dell'etichetta
         e.Byte("8BIMlclr"u8);
         e.U32(8);
         e.U16((ushort)Etichetta(livello.Colore));
         e.Byte(new byte[6]);

         //Blocchi: un bit per ognuno, quello di Tutto è il più alto
         BlocchiLivello blocchi = BlocchiLivelli.Di(livello);
         e.Byte("8BIMlspf"u8);
         e.U32(4);
         e.U32((uint)(blocchi & ~BlocchiLivello.Tutto) | (blocchi.HasFlag(BlocchiLivello.Tutto) ? 0x80000000 : 0));

         lv.U32((uint)extra.Length);
         lv.Byte(extra.ToArray());
      }

      foreach ((_, byte[][] canali, _, _) in dati)
      {
         foreach (byte[] canale in canali)
         {
            lv.Byte(canale);
         }
      }

      while (livelli.Length % 4 != 0)
      {
         livelli.WriteByte(0);
      }

      byte[] pattern = Pattern(documento.Livelli);
      long sezioneLivelli = (grande ? 8 : 4) + livelli.Length + 4 + pattern.Length;
      s.Lunghezza(sezioneLivelli, grande);
      s.Lunghezza(livelli.Length, grande);
      s.Byte(livelli.ToArray());
      s.U32(0);
      s.Byte(pattern);

      //Immagine unita (o bianca, senza la massima compatibilità)
      byte[] unita = compatibile ? immagine.Rgba : Bianca(l, a);
      int canaliUniti = trasparente ? 4 : 3;
      if (rle)
      {
         s.U16(1);
         List<byte[]> righe = [];
         for (int c = 0; c < canaliUniti; c++)
         {
            for (int y = 0; y < a; y++)
            {
               righe.Add(PackBits(Riga(unita, l, y, c)));
            }
         }

         foreach (byte[] riga in righe)
         {
            if (grande)
            {
               s.U32((uint)riga.Length);
            }
            else
            {
               s.U16((ushort)riga.Length);
            }
         }

         foreach (byte[] riga in righe)
         {
            s.Byte(riga);
         }
      }
      else
      {
         s.U16(0);
         for (int c = 0; c < canaliUniti; c++)
         {
            for (int y = 0; y < a; y++)
            {
               s.Byte(Riga(unita, l, y, c));
            }
         }
      }

      return file.ToArray();
   }

   //I pixel di un livello di riempimento ci sono, ma non sono loro il contenuto: chi sa leggerlo lo ridisegna
   private const int SenzaPixelSuoi = 0x18;

   //Che cosa fa un livello di regolazione. Luminosità e contrasto hanno un blocco per il modo precedente e, per quello attuale, un altro che vale al suo posto
   private static void Regolazione(Scrittore e, RegolazioneLivello regolazione)
   {
      const int Media = 127;
      if (regolazione is PosterizzaColori posterizza)
      {
         //Il blocco dice solo quanti toni restano: con i passaggi morbidi vale la curva che dà gli stessi colori
         if (posterizza.Morbidezza > 0)
         {
            regolazione = posterizza.InCurve();
         }
         else
         {
            e.Byte("8BIMpost"u8);
            e.U32(4);
            e.U16((ushort)posterizza.NeiLimiti().Gradini);
            e.U16(0);
            return;
         }
      }

      if (regolazione is SogliaColori soglia)
      {
         e.Byte("8BIMthrs"u8);
         e.U32(4);
         e.U16((ushort)soglia.NeiLimiti().Soglia);
         e.U16(0);
         return;
      }

      if (regolazione is MappaSfumatura mappa)
      {
         Mappa(e, mappa);
         return;
      }

      byte[]? dati = regolazione switch
      {
         LivelliTonali livelli => FileToni.InByte(livelli),
         CurveTonali curve => FileCurve.Blocco(curve),
         EsposizioneLuce esposizione => FileEsposizione.InByte(esposizione),
         TonalitaColori tonalita => FileTonalita.InByte(tonalita, conColori: true),
         BilanciamentoColore bilanciamento => FileBilanciamento.Blocco(bilanciamento),
         BiancoENero biancoENero => FileBiancoENero.InByte(biancoENero),
         FiltroFotografico filtro => FileFiltro.Blocco(filtro),
         MiscelatoreCanale miscelatore => FileMiscela.InByte(miscelatore),
         ColoreSelettivo selettivo => FileSelettivo.InByte(selettivo),
         _ => null
      };
      if (dati is not null)
      {
         int vuoti = (4 - (dati.Length % 4)) % 4;
         e.Byte(regolazione is CurveTonali ? "8BIMcurv"u8 : regolazione is EsposizioneLuce ? "8BIMexpA"u8 : regolazione is TonalitaColori ? "8BIMhue2"u8
            : regolazione is BilanciamentoColore ? "8BIMblnc"u8 : regolazione is BiancoENero ? "8BIMblwh"u8 : regolazione is FiltroFotografico ? "8BIMphfl"u8 : regolazione is MiscelatoreCanale ? "8BIMmixr"u8 : regolazione is ColoreSelettivo ? "8BIMselc"u8 : "8BIMlevl"u8);
         e.U32((uint)(dati.Length + vuoti));
         e.Byte(dati);
         e.Byte(new byte[vuoti]);
         return;
      }

      if (regolazione is RicercaColore ricerca)
      {
         Tabella(e, ricerca);
         return;
      }

      if (regolazione is InversioneColori inversione)
      {
         //Il blocco di un'inversione è vuoto e vale solo per quella intera: le altre due diventano la tabella che dà gli stessi colori
         if (inversione.Parte == ParteInvertita.Tutto)
         {
            e.Byte("8BIMnvrt"u8);
            e.U32(0);
         }
         else
         {
            Tabella(e, new RicercaColore(inversione.InTabella(ViewModels.Pannelli.NomiRegolazioni.Descrizione(inversione).Replace(":", " -")), Dithering: false));
         }

         return;
      }

      if (regolazione is VividezzaColori vividezza)
      {
         (string Chiave, int Valore)[] voci = [.. new[] { ("vibrance", vividezza.Vividezza), ("Strt", vividezza.Saturazione) }.Where(v => v.Item2 != 0)];
         Descritta(e, "8BIMvibA"u8, voci.Length, d =>
         {
            foreach ((string chiave, int valore) in voci)
            {
               d.Intero(chiave, valore);
            }
         });
         return;
      }

      if (regolazione is ColoreVividezza colore)
      {
         //Il blocco è quello di Vividezza: i valori a zero non ci sono, e senza la scritta del modo vale quello precedente
         (string Chiave, int Valore)[] prima = [.. new[] { ("temperature", colore.Temperatura), (Descrittore.Tinta, colore.Tinta) }.Where(v => v.Item2 != 0)],
            dopo = [.. new[] { ("vibrance", colore.Vividezza), ("Strt", colore.Saturazione) }.Where(v => v.Item2 != 0)];
         Descritta(e, "8BIMvibA"u8, prima.Length + dopo.Length + (colore.ModoPrecedente ? 0 : 1), d =>
         {
            Array.ForEach(prima, v => d.Intero(v.Chiave, v.Valore));
            if (!colore.ModoPrecedente)
            {
               d.Vero("useLegacy", false);
            }

            Array.ForEach(dopo, v => d.Intero(v.Chiave, v.Valore));
         });
         return;
      }

      if (regolazione is ChiarezzaFoschia chiarezza)
      {
         //I valori a zero non ci sono
         (string Chiave, int Valore)[] numeri = [.. new[] { ("clarity", chiarezza.Chiarezza), ("dehaze", chiarezza.Foschia) }.Where(v => v.Item2 != 0)];
         Descritta(e, "8BIMclrd"u8, numeri.Length, d => Array.ForEach(numeri, v => d.Intero(v.Chiave, v.Valore)));
         return;
      }

      if (regolazione is TrasformazioneOcio ocio)
      {
         //Solo i documenti gestiti con una configurazione hanno questa regolazione: negli altri ci sta la tabella dei suoi colori
         Tabella(e, ocio.Neutra ? RicercaColore.Neutri : new RicercaColore(ocio.InTabella(NomeTabella(ocio)), ocio.Dithering));
         return;
      }

      if (regolazione is GranaImmagine grana)
      {
         //I valori di partenza non ci sono. Il disegno c'è sempre: senza, chi riapre il file ne sceglierebbe uno
         (string Chiave, int Valore)[] numeri = [.. new[] { ("grainAmount", grana.Quantita, 0), ("grainSize", grana.Dimensione, GranaImmagine.DimensioneIniziale), ("grainRoughness", grana.Ruvidita, GranaImmagine.RuviditaIniziale), ("grainSeed", grana.Seme, 0) }
            .Where(v => v.Item2 != v.Item3).Select(v => (v.Item1, v.Item2))];
         Descritta(e, "8BIMgrnA"u8, numeri.Length, d => Array.ForEach(numeri, v => d.Intero(v.Chiave, v.Valore)));
         return;
      }

      if (regolazione is LuceImmagine luce)
      {
         //I valori sono solo nel descrittore: il blocco di una volta resta a zero
         e.Byte("8BIMbrit"u8);
         e.U32(8);
         e.Byte(new byte[8]);
         Descritta(e, "8BIMCgEd"u8, 13, d =>
         {
            d.Intero("Vrsn", 1);
            d.Numero("brightnessExposure", (float)luce.Esposizione);
            d.Intero("Brgh", 0);
            d.Intero("Cntr", luce.Contrasto);
            d.Intero("brightnessWhites", luce.Bianchi);
            d.Intero("brightnessBlacks", luce.Neri);
            d.Intero("brightnessHighlights", luce.Luci);
            d.Intero("brightnessShadows", luce.Ombre);
            d.Intero("means", Media);
            d.Vero("Lab ", false);
            d.Scelta("brightnessMode", "brightnessModeType", "brightnessModeLight");
            d.Vero("useLegacy", false);
            d.Vero("Auto", false);
         });
         return;
      }

      if (regolazione is not LuminositaContrasto valori)
      {
         throw new NotSupportedException(regolazione.GetType().Name);
      }

      LuminositaContrasto precedente = valori.ModoPrecedente ? valori : new(0, 0);
      e.Byte("8BIMbrit"u8);
      e.U32(8);
      e.U16(unchecked((ushort)(short)precedente.Luminosita));
      e.U16(unchecked((ushort)(short)precedente.Contrasto));
      e.U16((ushort)(valori.ModoPrecedente ? Media : 0));
      e.U16(0);
      if (valori.ModoPrecedente)
      {
         return;
      }

      Descritta(e, "8BIMCgEd"u8, 7, d =>
      {
         d.Intero("Vrsn", 1);
         d.Intero("Brgh", valori.Luminosita);
         d.Intero("Cntr", valori.Contrasto);
         d.Intero("means", Media);
         d.Vero("Lab ", false);
         d.Vero("useLegacy", false);
         d.Vero("Auto", false);
      });
   }

   //I colori di una mappa sfumatura. Quella a disturbo si scrive con i colori che si vedono, come negli effetti
   private static void Mappa(Scrittore e, MappaSfumatura mappa)
   {
      const int PuntiMassimi = 100;
      bool disturbo = mappa.Gradiente.Rumore is not null;
      Gradiente gradiente = RampaSfumatura.ConMenoPunti(RampaSfumatura.ConPunti(mappa.Gradiente), PuntiMassimi);
      using MemoryStream blocco = new();
      Scrittore s = new(blocco);
      s.U16(3);
      s.Byte([(byte)(mappa.Inverti ? 1 : 0), (byte)(mappa.Dithering ? 1 : 0)]);
      s.Byte((disturbo ? MetodoSfumatura.Classico : mappa.Metodo) switch
      {
         MetodoSfumatura.Percettivo => "Perc"u8,
         MetodoSfumatura.Lineare => "Lnr "u8,
         MetodoSfumatura.Classico => "Gcls"u8,
         MetodoSfumatura.Strisce => "GIMs"u8,
         _ => "Smoo"u8
      });
      s.Unicode(NomeScritto(gradiente) + "\0");
      s.U16((ushort)gradiente.Colori.Count);
      foreach (PuntoColore punto in gradiente.Colori)
      {
         s.U32((uint)punto.Posto);
         s.U32((uint)punto.Medio);
         s.U16(0);
         foreach (byte canale in new[] { punto.Colore.Red, punto.Colore.Green, punto.Colore.Blue })
         {
            s.U16((ushort)(canale * 257));
         }

         s.U16(0);
         s.U16(0);
      }

      s.U16((ushort)gradiente.Opacita.Count);
      foreach (PuntoOpacita punto in gradiente.Opacita)
      {
         s.U32((uint)punto.Posto);
         s.U32((uint)punto.Medio);
         s.U16((ushort)Math.Round(punto.Opacita * 2.55, MidpointRounding.AwayFromZero));
      }

      s.U16(2);
      s.U16((ushort)Math.Round(gradiente.Morbidezza * Gradiente.Lunghezza / 100.0));
      //Da qui i valori di un disturbo, che non si usano
      s.U16(32);
      s.U16(0);
      s.U32(0);
      s.U16(0);
      s.U16(0);
      s.U32(0x800);
      s.U16(3);
      s.Byte(new byte[8]);
      for (int i = 0; i < 4; i++)
      {
         s.U16(0x8000);
      }

      s.U16(0);
      s.Byte(new byte[(4 - ((int)blocco.Length % 4)) % 4]);
      e.Byte("8BIMgrdm"u8);
      e.U32((uint)blocco.Length);
      e.Byte(blocco.ToArray());
   }

   //Un blocco con un descrittore solo, riempito fino a un multiplo di quattro
   private static void Descritta(Scrittore e, ReadOnlySpan<byte> firma, int voci, Action<Descrittore> scrivi, int? versione = null)
   {
      using MemoryStream blocco = new();
      Scrittore s = new(blocco);
      if (versione is int davanti)
      {
         s.U16((ushort)davanti);
      }

      s.U32(16);
      Descrittore d = new(s);
      d.Inizio("null", voci);
      scrivi(d);
      while (blocco.Length % 4 != 0)
      {
         blocco.WriteByte(0);
      }

      e.Byte(firma);
      e.U32((uint)blocco.Length);
      e.Byte(blocco.ToArray());
   }

   //Un nome di file, perché così lo leggono
   private static string NomeTabella(RegolazioneLivello regolazione) => string.Concat(ViewModels.Pannelli.NomiRegolazioni.Descrizione(regolazione).Replace(" → ", " - ").Split(Path.GetInvalidFileNameChars()));

   //Una ricerca colore: il file da cui viene la tabella e il suo profilo, che è quello che si applica. I file che non tutti leggono si riscrivono come cube.
   //Del percorso resta solo il nome
   private static void Tabella(Scrittore e, RicercaColore ricerca)
   {
      const string Tipo = "colorLookupType", Ordine = "colorLookupOrder";
      if (ricerca.Tabella is not TabellaColori tabella)
      {
         Descritta(e, "8BIMclrL"u8, 2, d =>
         {
            d.Scelta("lookupType", Tipo, "3DLUT");
            d.Vero("Dthr", ricerca.Dithering);
         }, versione: 1);
         return;
      }

      if (tabella.Profilo)
      {
         Descritta(e, "8BIMclrL"u8, 4, d =>
         {
            d.Scelta("lookupType", Tipo, tabella.Formato == FormatoTabella.Astratto ? "abstractProfile" : "deviceLinkProfile");
            d.Testo("Nm  ", tabella.Nome + ".icc");
            d.Vero("Dthr", ricerca.Dithering);
            d.Dati("profile", tabella.File);
         }, versione: 1);
         return;
      }

      string? formato = tabella.Formato switch { FormatoTabella.Tridielle => "3DL", FormatoTabella.Csp => "CSP", FormatoTabella.Look => "LOOK", _ => null };
      bool cube = formato is null;
      string titolo = ViewModels.Pannelli.RicercaRegolazioneViewModel.NomeDi(tabella), nome = titolo + "." + (formato ?? "cube").ToLowerInvariant();
      byte[] profilo = ProfiloColore.Scrivi(titolo, FileTabelle.Ordinata(ricerca, tabella.Contenuto)), file = tabella.Formato is FormatoTabella.Curve or FormatoTabella.Testo ? FileTabelle.InCube(tabella.Nome, tabella.Contenuto) : tabella.File;
      Descritta(e, "8BIMclrL"u8, cube ? 9 : 7, d =>
      {
         d.Scelta("lookupType", Tipo, "3DLUT");
         d.Testo("Nm  ", nome);
         d.Vero("Dthr", ricerca.Dithering);
         d.Dati("profile", profilo);
         d.Scelta("LUTFormat", "LUTFormatType", "LUTFormat" + (formato ?? "CUBE"));
         if (cube)
         {
            d.Scelta("dataOrder", Ordine, ricerca.DatiBgr ? "bgrOrder" : "rgbOrder");
            d.Scelta("tableOrder", Ordine, ricerca.TabellaRgb ? "rgbOrder" : "bgrOrder");
         }

         d.Dati("LUT3DFileData", file);
         d.Testo("LUT3DFileName", nome);
      }, versione: 1);
   }

   //Il contenuto di un livello di riempimento: il suo colore, o la sfumatura o il pattern con tutto quello che dice come si stende
   private static void Contenuto(Scrittore e, RiempimentoLivello? contenuto)
   {
      if (contenuto is null)
      {
         return;
      }

      if (contenuto is RegolazioneLivello regolazione)
      {
         Regolazione(e, regolazione);
         return;
      }

      using MemoryStream blocco = new();
      Scrittore s = new(blocco);
      s.U32(16);
      Descrittore d = new(s);
      ReadOnlySpan<byte> chiave = "SoCo"u8;
      switch (contenuto)
      {
         case TintaUnita tinta:
            d.Inizio("null", 1);
            d.Colore("Clr ", tinta.Colore);
            break;
         case RiempimentoSfumatura sfumatura:
            chiave = "GdFl"u8;
            d.Inizio("null", 9);
            d.Stesura(sfumatura.Stesura, "gradientsInterpolationMethod");
            break;
         case RiempimentoPattern pattern:
            chiave = "PtFl"u8;
            d.Inizio("null", 5);
            d.Pattern(pattern.Stesura.Pattern);
            d.Gradi("Angl", pattern.Stesura.Angolo);
            d.Percento("Scl ", pattern.Stesura.Scala);
            d.Vero("Algn", pattern.Stesura.Collegato);
            d.Punto("phase", pattern.Stesura.InizioX, pattern.Stesura.InizioY, percento: false);
            break;
         default:
            throw new NotSupportedException(contenuto.GetType().Name);
      }

      while (blocco.Length % 4 != 0)
      {
         blocco.WriteByte(0);
      }

      e.Byte("8BIM"u8);
      e.Byte(chiave);
      e.U32((uint)blocco.Length);
      e.Byte(blocco.ToArray());
   }

   //Livelli collegati: per ognuno il numero del suo collegamento (0 = nessuno) e, a parte, se è attivo. Conta anche la riga che chiude un gruppo
   private static void Collegamenti(Scrittore r, IReadOnlyList<Livello> livelli)
   {
      if (livelli.All(l => l.Collegamento == 0))
      {
         return;
      }

      ILookup<int, int> gruppi = Enumerable.Range(0, livelli.Count).Where(i => livelli[i].Gruppo).ToLookup(i => GruppiLivelli.Inizio(livelli, i));
      List<long> numeri = [0];
      using MemoryStream collegati = new();
      using MemoryStream attivi = new();
      Scrittore c = new(collegati);
      for (int n = 0; n < livelli.Count; n++)
      {
         foreach (int _ in gruppi[n])
         {
            c.U16(0);
            attivi.WriteByte(1);
         }

         long numero = livelli[n].Collegamento;
         if (!numeri.Contains(numero))
         {
            numeri.Add(numero);
         }

         c.U16((ushort)numeri.IndexOf(numero));
         attivi.WriteByte(livelli[n].CollegamentoDisattivato ? (byte)0 : (byte)1);
      }

      Risorsa(r, 0x0402, collegati.ToArray());
      Risorsa(r, 0x0430, attivi.ToArray());
   }

   //Pixel del livello non premoltiplicati, RGBA
   private static byte[] Rgba(SKBitmap pixel)
   {
      SKImageInfo info = new(pixel.Width, pixel.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
      using SKBitmap diritta = new(info);
      using (SKPixmap origine = pixel.PeekPixels())
      using (SKPixmap destinazione = diritta.PeekPixels())
      {
         _ = origine.ReadPixels(destinazione);
      }

      byte[] rgba = new byte[info.BytesSize];
      Marshal.Copy(diritta.GetPixels(), rgba, 0, rgba.Length);
      return rgba;
   }

   private static byte[] Bianca(int l, int a)
   {
      byte[] bianca = new byte[l * a * 4];
      Array.Fill(bianca, (byte)255);
      return bianca;
   }

   private static byte[] Riga(byte[] rgba, int l, int y, int canale)
   {
      byte[] riga = new byte[l];
      int inizio = y * l * 4 + canale;
      for (int x = 0; x < l; x++)
      {
         riga[x] = rgba[inizio + x * 4];
      }

      return riga;
   }

   //Dove la maschera è diversa dal suo grigio esterno: il resto non si scrive
   private static SKRectI ZonaMaschera(MascheraLivello maschera)
   {
      int larghezza = maschera.Pixel.Width, altezza = maschera.Pixel.Height;
      int sinistra = larghezza, destra = -1, alto = -1, basso = -1;
      for (int y = 0; y < altezza; y++)
      {
         ReadOnlySpan<byte> riga = maschera.Pixel.GetPixelSpan().Slice(y * maschera.Pixel.RowBytes, larghezza);
         int primo = riga.IndexOfAnyExcept(maschera.Fuori);
         if (primo >= 0)
         {
            alto = alto < 0 ? y : alto;
            basso = y;
            sinistra = Math.Min(sinistra, primo);
            destra = Math.Max(destra, riga.LastIndexOfAnyExcept(maschera.Fuori));
         }
      }

      return alto < 0 ? SKRectI.Empty : new SKRectI(sinistra, alto, destra + 1, basso + 1);
   }

   private static byte[] RigaMaschera(MascheraLivello maschera, SKRectI zona, int y) =>
      maschera.Pixel.GetPixelSpan().Slice(((zona.Top + y) * maschera.Pixel.RowBytes) + zona.Left, zona.Width).ToArray();

   //Posto della maschera, grigio esterno e, a bit, scollegata, disattivata e con i valori di densità e sfumatura: i grigi del canale sono quelli originali
   private static void Maschera(Scrittore e, MascheraLivello? maschera)
   {
      if (maschera is null)
      {
         e.U32(0);
         return;
      }

      SKRectI zona = ZonaMaschera(maschera);
      bool densita = maschera.Densita < 100, sfumatura = maschera.Sfumatura > 0;
      int byteValori = densita || sfumatura ? 1 + (densita ? 1 : 0) + (sfumatura ? 8 : 0) : 0, lunghezza = (18 + byteValori + 3) / 4 * 4;
      e.U32((uint)lunghezza);
      e.U32((uint)zona.Top);
      e.U32((uint)zona.Left);
      e.U32((uint)zona.Bottom);
      e.U32((uint)zona.Right);
      e.Byte([maschera.Fuori, (byte)((maschera.Scollegata ? 1 : 0) | (maschera.Disattivata ? 2 : 0) | (byteValori > 0 ? 16 : 0))]);
      if (byteValori > 0)
      {
         e.Byte([(byte)((densita ? 1 : 0) | (sfumatura ? 2 : 0))]);
      }

      if (densita)
      {
         e.Byte([maschera.DensitaByte]);
      }

      if (sfumatura)
      {
         byte[] raggio = new byte[8];
         BinaryPrimitives.WriteDoubleBigEndian(raggio, maschera.Sfumatura);
         e.Byte(raggio);
      }

      e.Byte(new byte[lunghezza - 18 - byteValori]);
   }

   //Fondi se: per la luminosità, i tre canali e la trasparenza le quattro soglie del livello e le quattro di quello che c'è sotto
   private static void Soglie(Scrittore e, FusioneAvanzata avanzata)
   {
      if (!avanzata.ConSoglie)
      {
         e.U32(0);
         return;
      }

      e.U32(40);
      foreach (CanaleFondiSe canale in Enum.GetValues<CanaleFondiSe>())
      {
         foreach (SoglieFusione soglie in new[] { avanzata.Soglie(canale, sotto: false), avanzata.Soglie(canale, sotto: true) })
         {
            e.Byte([soglie.NeroDa, soglie.NeroA, soglie.BiancoDa, soglie.BiancoA]);
         }
      }

      e.Byte([0, 0, 255, 255, 0, 0, 255, 255]);
   }

   //Le altre opzioni di fusione, un blocco per ognuna; quelle rimaste come in un livello nuovo non servono
   private static void Fusione(Scrittore e, Livello livello)
   {
      FusioneAvanzata avanzata = livello.Avanzata;
      if (!avanzata.Cambiata)
      {
         return;
      }

      Blocco("clbl"u8, avanzata.RitagliatiInsieme ? (byte)1 : (byte)0);
      Blocco("infx"u8, avanzata.EffettiInsieme ? (byte)1 : (byte)0);
      Blocco("knko"u8, (byte)avanzata.Foratura);
      Blocco("tsly"u8, avanzata.TrasparenzaForma ? (byte)1 : (byte)0);
      Blocco("lmgm"u8, avanzata.MascheraNascondeEffetti ? (byte)1 : (byte)0);
      Blocco("vmgm"u8, avanzata.VettorialeNascondeEffetti ? (byte)1 : (byte)0);

      //I canali che il livello non cambia, ognuno con il suo numero
      uint[] esclusi = [.. new[] { CanaliFusione.Rosso, CanaliFusione.Verde, CanaliFusione.Blu }.Index().Where(c => !avanzata.Canali.HasFlag(c.Item)).Select(c => (uint)c.Index)];
      if (esclusi.Length > 0)
      {
         e.Byte("8BIMbrst"u8);
         e.U32((uint)esclusi.Length * 4);
         Array.ForEach(esclusi, e.U32);
      }

      void Blocco(ReadOnlySpan<byte> chiave, byte valore)
      {
         e.Byte("8BIM"u8);
         e.Byte(chiave);
         e.U32(4);
         e.Byte([valore, 0, 0, 0]);
      }
   }

   //Dati di un canale di un livello: compressione (2 byte), poi le righe (con la tabella delle lunghezze se RLE)
   private static byte[] Canale(Func<int, byte[]> leggi, int a, bool rle, bool grande)
   {
      using MemoryStream dati = new();
      Scrittore s = new(dati);
      s.U16(rle ? (ushort)1 : (ushort)0);
      if (!rle)
      {
         for (int y = 0; y < a; y++)
         {
            s.Byte(leggi(y));
         }

         return dati.ToArray();
      }

      byte[][] righe = new byte[a][];
      for (int y = 0; y < a; y++)
      {
         righe[y] = PackBits(leggi(y));
      }

      foreach (byte[] riga in righe)
      {
         if (grande)
         {
            s.U32((uint)riga.Length);
         }
         else
         {
            s.U16((ushort)riga.Length);
         }
      }

      foreach (byte[] riga in righe)
      {
         s.Byte(riga);
      }

      return dati.ToArray();
   }

   /// <summary>PackBits: n da 0 a 127 = n + 1 byte copiati; da -1 a -127 = il byte seguente ripetuto 1 - n volte</summary>
   public static byte[] PackBits(byte[] riga)
   {
      using MemoryStream file = new(riga.Length / 2 + 16);
      int x = 0;
      while (x < riga.Length)
      {
         int uguali = 1;
         while (x + uguali < riga.Length && uguali < 128 && riga[x + uguali] == riga[x])
         {
            uguali++;
         }

         if (uguali >= 2)
         {
            file.WriteByte((byte)(sbyte)(1 - uguali));
            file.WriteByte(riga[x]);
            x += uguali;
            continue;
         }

         int diversi = 1;
         while (x + diversi < riga.Length && diversi < 128 && !(x + diversi + 1 < riga.Length && riga[x + diversi] == riga[x + diversi + 1]))
         {
            diversi++;
         }

         file.WriteByte((byte)(diversi - 1));
         file.Write(riga, x, diversi);
         x += diversi;
      }

      return file.ToArray();
   }

   private static void Risorsa(Scrittore s, ushort id, byte[] dati)
   {
      s.Byte("8BIM"u8);
      s.U16(id);
      s.U16(0);
      s.U32((uint)dati.Length);
      s.Byte(dati);
      if (dati.Length % 2 != 0)
      {
         s.Byte([0]);
      }
   }

   //Scrittura big endian
   private sealed class Scrittore(Stream file)
   {
      public void Byte(ReadOnlySpan<byte> dati) => file.Write(dati);

      public void U16(ushort valore)
      {
         Span<byte> b = stackalloc byte[2];
         BinaryPrimitives.WriteUInt16BigEndian(b, valore);
         file.Write(b);
      }

      public void U32(uint valore)
      {
         Span<byte> b = stackalloc byte[4];
         BinaryPrimitives.WriteUInt32BigEndian(b, valore);
         file.Write(b);
      }

      //Lunghezza a 4 byte nel PSD, a 8 nel PSB
      public void Lunghezza(long valore, bool grande)
      {
         Span<byte> b = stackalloc byte[8];
         BinaryPrimitives.WriteUInt64BigEndian(b, (ulong)valore);
         file.Write(grande ? b : b[4..]);
      }

      //Stringa Unicode: numero di caratteri (4 byte) e UTF-16 big endian
      public void Unicode(string testo)
      {
         U32((uint)testo.Length);
         file.Write(Encoding.BigEndianUnicode.GetBytes(testo));
      }
   }

   //Codice di quattro lettere del metodo di fusione nel file
   private static string Metodo(MetodoFusione metodo) => metodo switch
   {
      MetodoFusione.Dissolvi => "diss",
      MetodoFusione.Scurisci => "dark",
      MetodoFusione.Moltiplica => "mul ",
      MetodoFusione.ColoreBrucia => "idiv",
      MetodoFusione.LineareBrucia => "lbrn",
      MetodoFusione.ColorePiuScuro => "dkCl",
      MetodoFusione.Schiarisci => "lite",
      MetodoFusione.Scolora => "scrn",
      MetodoFusione.ColoreScherma => "div ",
      MetodoFusione.LineareScherma => "lddg",
      MetodoFusione.ColorePiuChiaro => "lgCl",
      MetodoFusione.Sovrapponi => "over",
      MetodoFusione.LuceSoffusa => "sLit",
      MetodoFusione.LuceIntensa => "hLit",
      MetodoFusione.LuceVivida => "vLit",
      MetodoFusione.LuceLineare => "lLit",
      MetodoFusione.LucePuntiforme => "pLit",
      MetodoFusione.MiscelaDura => "hMix",
      MetodoFusione.Differenza => "diff",
      MetodoFusione.Esclusione => "smud",
      MetodoFusione.Sottrai => "fsub",
      MetodoFusione.Dividi => "fdiv",
      MetodoFusione.Tonalita => "hue ",
      MetodoFusione.Saturazione => "sat ",
      MetodoFusione.Colore => "colr",
      MetodoFusione.Luminosita => "lum ",
      _ => "norm"
   };

   private static int Etichetta(ColoreLivello colore) => colore switch
   {
      ColoreLivello.Rosso => 1,
      ColoreLivello.Arancione => 2,
      ColoreLivello.Giallo => 3,
      ColoreLivello.Verde => 4,
      ColoreLivello.Blu => 5,
      ColoreLivello.Viola => 6,
      ColoreLivello.Grigio => 7,
      ColoreLivello.VerdeAcqua => 8,
      ColoreLivello.Indaco => 9,
      ColoreLivello.Magenta => 10,
      ColoreLivello.Fucsia => 11,
      _ => 0
   };
}
