using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>Un effetto, o una sua parte, diventato pixel (<see cref="CreaLivelli"/>)</summary>
/// <param name="Copia">Il posto fra gli effetti dello stesso tipo, dal più alto, contando anche quelli spenti</param>
/// <param name="Opacita">Quella del livello da cui viene, se il livello creato non si ritaglia su di lui</param>
/// <param name="Riempimento">L'opacità dell'effetto</param>
/// <param name="Forma">I pixel danno la forma al livello; altrimenti la loro trasparenza agisce come il riempimento, come in un'ombra</param>
/// <param name="Fora">Prende il posto del livello invece di coprirlo: è una traccia interna che lascia vedere quello che c'è sotto di lui</param>
/// <param name="SuTraccia">Si ritaglia sulla traccia esterna, che sta subito sotto</param>
/// <param name="Maschera">La forma di una traccia che fora e ha colori trasparenti: il livello si toglie anche dove loro non si vedono</param>
internal sealed record EffettoDipinto(ParteEffetto Parte, int Copia, SKBitmap Pixel, MetodoFusione Metodo, double Opacita, double Riempimento, bool Forma = false, bool Fora = false, bool SuTraccia = false, MascheraLivello? Maschera = null);

/// <summary>Gli effetti di un livello come pixel, dal più alto al più basso</summary>
/// <param name="Sopra">Il rilievo che copre insieme il livello e quello che ha intorno</param>
/// <param name="Dentro">Quelli che si vedono sui pixel del livello</param>
/// <param name="Fuori">Quelli che stanno sotto di lui</param>
internal sealed record EffettiDipinti(List<EffettoDipinto> Sopra, List<EffettoDipinto> Dentro, List<EffettoDipinto> Fuori) : IDisposable
{
   public void Dispose()
   {
      foreach (EffettoDipinto dipinto in Sopra.Concat(Dentro).Concat(Fuori))
      {
         dipinto.Pixel.Dispose();
         dipinto.Maschera?.Pixel.Dispose();
      }
   }
}

/// <summary>
/// Gli effetti disegnati ognuno per conto suo, per farne dei livelli. Le forme sono le stesse di quando si compone; cambia che un livello sotto un altro si vede attraverso di lui:
/// quelli esterni si alleggeriscono dove il livello, o l'effetto sopra di loro, prenderebbe il loro posto
/// </summary>
public static partial class Fusione
{
   //Un effetto esterno mentre si calcola quanto ne resta. "Doppia" è un'ombra che sotto il livello si vede due volte (ConOmbraDoppia). "Tratto" è la traccia, che senza sovrastampa toglie quelli sotto di lei
   private sealed record Strato(SKBitmap? Pixel, float Opacita, bool InNormale, Tratto? Tratto = null, bool Attraverso = false, bool Doppia = false);

   /// <summary>Gli effetti del livello al posto indicato, come se si vedessero anche se lui o i suoi effetti sono nascosti. OutOfMemoryException se non c'è memoria</summary>
   internal static EffettiDipinti Dipingi(IReadOnlyList<Livello> livelli, int posto, SKSizeI grandezza)
   {
      livelli = ConFormaIntera(livelli);
      Livello livello = livelli[posto] with { Effetti = livelli[posto].Effetti with { Visibili = true, NascostiOvunque = false } };
      EffettiDipinti dipinti = new([], [], []);
      if (!livello.Effetti.SiVedono)
      {
         return dipinti;
      }

      List<Livello> pila = [.. livelli];
      pila[posto] = livello;
      int inizio = GruppiLivelli.Inizio(livelli, posto);
      Contenuto contenuto = ContenutoDi(pila, inizio, posto, posto + 1, conPixel: false, grandezza, inPiccolo: false);
      Sagome sagome = Forme(pila, inizio, posto, ombraPrima: false, grandezza, inPiccolo: false);
      Copertura forma = sagome.Bordo!.Forma;
      Copertura? velina = MascheraSopra(livello) ? Piena(forma.Larghezza, forma.Altezza, livello.Maschera, inPiccolo: false) : null;
      List<Tratto> tratti = Tratti(contenuto, forma, livello, grandezza, 1, livello.Avanzata.TrasparenzaForma ? (byte)0 : IntornoDi(livello));
      SmussoRilievo? smusso = EffettoDi<SmussoRilievo>(livello);
      bool diviso = smusso is { Stile: StileSmusso.Rilievo } && ((livello.Opacita < 1 && livello.Metodo is (MetodoFusione.Normale or MetodoFusione.Attraversa)) || velina is not null || livello.Avanzata.ConSoglieSotto);
      bool sovrastampa = tratti.Exists(t => t.Traccia.Sovrastampa), sulBordo = smusso is { Stile: StileSmusso.Traccia };
      //Un livello ritagliato non fa da fondo ad altri, e uno che si unisce ai suoi ritagliati non può farlo per gli effetti: quello che sta sui suoi pixel si limita da solo
      bool sciolti = CreaLivelli.Sciolti(livelli, posto);
      Copertura? limite = sciolti ? forma : null;
      //Se il livello buca già lui, una traccia che buca arriverebbe troppo in basso. Un ritagliato che buca arriva al fondo: fra lui e il livello non ce ne devono essere altri, e il gruppo di ritaglio deve mescolarsi insieme
      bool puoForare = !livello.Ritaglio ? !sciolti && livello.Avanzata.Foratura == Foratura.Nessuna : posto > 0 && livelli[posto - 1] is { Ritaglio: false, Avanzata.RitagliatiInsieme: true };
      double dentroOpacita = sciolti ? livello.Opacita : 1;
      try
      {
         List<SagomaOmbra> luciDentro = Rilievo(fuori: false), luciFuori = Rilievo(fuori: true);
         //Il rilievo che sta da tutte e due le parti è un livello solo sopra tutto; se il livello è trasparente si divide in due, perché ognuno si mescoli con quello che deve
         if (smusso is { Stile: StileSmusso.Rilievo } && !diviso)
         {
            for (int i = luciDentro.Count - 1; i >= 0; i--)
            {
               SKBitmap pixel = Dipinto(grandezza, luciDentro[i]);
               dipinti.Sopra.Add(Di(luciDentro[i], pixel, livello.Opacita));
               Unisci(pixel, luciFuori[i], forma);
            }

            (luciDentro, luciFuori) = ([], []);
         }

         AggiungiDentro(luciDentro, sulBordo ? RigaTracce(tratti, forma, dentro: true) : null);
         int larga = sovrastampa ? PiuLarga(tratti, ParteTraccia.Dentro) : -1;
         for (int i = tratti.Count - 1; i >= 0; i--)
         {
            //Anche trasparente, senza sovrastampa toglie i pixel del livello
            if (tratti[i].Traccia is { Posizione: not PosizioneTraccia.Esterna } traccia && (traccia.Opacita > 0 || !sovrastampa))
            {
               bool fora = !sovrastampa && !(traccia.Piena && traccia.Metodo == MetodoFusione.Normale) && puoForare, conMaschera = fora && tratti[i].Colori is { ConTrasparenza: true };
               SKBitmap pixel = Dipinto(tratti[i], forma, conMaschera ? null : true);
               EffettoDipinto dipinto = new(ParteEffetto.TracciaInterna, CopiaDi(traccia), pixel, traccia.Metodo, dentroOpacita * (i == larga ? livello.Opacita : 1), traccia.Opacita, Forma: !conMaschera, Fora: fora);
               dipinti.Dentro.Add(dipinto);
               if (conMaschera)
               {
                  MascheraLivello maschera = MascheraLivello.Uniforme(grandezza.Width, grandezza.Height, 255);
                  dipinti.Dentro[^1] = dipinto with { Maschera = maschera };
                  RigaDiForma riga = RigaTracce([tratti[i]], forma, dentro: true);
                  _ = Parallel.For(0, grandezza.Height, y => 
                  {
                     Span<byte> grigi = maschera.Pixel.GetPixelSpan()[(y * maschera.Pixel.RowBytes)..];
                     ReadOnlySpan<byte> parte = riga(y), dove = limite is null ? [] : limite.Riga(y);
                     for (int x = 0; x < parte.Length; x++)
                     {
                        grigi[x] = dove.IsEmpty ? parte[x] : (byte)(((parte[x] * dove[x]) + 127) / 255);
                     }
                  });
               }

               Limita(pixel, limite);
               Limita(pixel, sovrastampa || limite is not null ? velina : null);
            }
         }

         AggiungiDentro([.. sagome.OmbreInterne ?? []]);
         AggiungiDentro(sagome.BaglioreInterno is SagomaOmbra bagliore ? [bagliore] : []);
         AggiungiDentro(sagome.Finitura is SagomaOmbra finitura ? [finitura] : []);
         foreach (EffettoLivello effetto in livello.Effetti.DaDisegnare.Reverse().Where(e => e is SovrapposizioneColore or SovrapposizioneSfumatura or SovrapposizionePattern))
         {
            SKBitmap pixel = StatoDocumento.NuovaBitmap(grandezza.Width, grandezza.Height);
            dipinti.Dentro.Add(new(effetto.Tipo switch { TipoEffetto.SovrapposizioneColore => ParteEffetto.Colore, TipoEffetto.SovrapposizioneSfumatura => ParteEffetto.Sfumatura, _ => ParteEffetto.Pattern },
               CopiaDi(effetto), pixel, effetto.Metodo, dentroOpacita, effetto.Opacita));
            EffettoLivello pieno = Pieno(effetto);
            SuStrisce(pixel, f => DisegnaCopertura(f, pieno, [.. (sagome.Distese ?? []).Where(d => ReferenceEquals(d.Effetto, effetto)).Select(d => d with { Effetto = pieno })], ritaglio: false));
            LimitaDentro(pixel);
         }

         //Fuori dal livello: il rilievo, le tracce, i bagliori e le ombre
         List<Strato> strati = [];
         List<EffettoDipinto> suTraccia = [];
         bool unaSola = tratti.Count(t => t.Traccia.Posizione != PosizioneTraccia.Interna) == 1 && !livello.Ritaglio;
         for (int i = luciFuori.Count - 1; i >= 0; i--)
         {
            SKBitmap pixel = Dipinto(grandezza, luciFuori[i]);
            EffettoDipinto dipinto = Di(luciFuori[i], pixel, sulBordo && unaSola ? 1 : livello.Opacita) with { SuTraccia = sulBordo && unaSola };
            dipinti.Fuori.Add(dipinto);
            if (dipinto.SuTraccia)
            {
               continue;
            }

            Limita(pixel, sulBordo ? RigaTracce(tratti, forma, dentro: false) : null);
            strati.Add(new(pixel, (float)luciFuori[i].Effetto.Opacita, luciFuori[i].Effetto.Metodo == MetodoFusione.Normale));
         }

         larga = sovrastampa ? PiuLarga(tratti, ParteTraccia.Fuori) : -1;
         for (int i = tratti.Count - 1; i >= 0; i--)
         {
            if (tratti[i].Traccia is not { Posizione: not PosizioneTraccia.Interna } traccia)
            {
               continue;
            }

            if (traccia.Opacita <= 0)
            {
               strati.Add(new(null, 0, false, sovrastampa ? null : tratti[i]));
               continue;
            }

            SKBitmap pixel = Dipinto(tratti[i], forma, dentro: false);
            double segue = i == larga ? livello.Opacita : 1;
            dipinti.Fuori.Add(new(ParteEffetto.TracciaEsterna, CopiaDi(traccia), pixel, traccia.Metodo, livello.Opacita * segue, traccia.Opacita, Forma: true));
            Limita(pixel, sovrastampa ? velina : null);
            strati.Add(new(pixel, (float)(traccia.Opacita * segue), traccia.Metodo == MetodoFusione.Normale, sovrastampa ? null : tratti[i]));
         }

         bool doppia = Tracce(livello).Exists(t => t.Posizione != PosizioneTraccia.Interna) || sagome.Esterne.Any(e => e.Effetto.Forato && e.Effetto is not ParteSmusso { Smusso.Stile: StileSmusso.Rilievo });
         for (int i = sagome.Esterne.Count - 1; i >= 0; i--)
         {
            SagomaOmbra esterna = sagome.Esterne[i];
            if (esterna.Effetto is ParteSmusso)
            {
               continue;
            }

            SKBitmap pixel = Dipinto(grandezza, esterna);
            dipinti.Fuori.Add(Di(esterna, pixel, livello.Opacita));
            //Il contenuto di un gruppo che attraversa si mescola senza l'ombra del gruppo, anche se lui non la fora
            strati.Add(new(pixel, (float)esterna.Effetto.Opacita, esterna.Effetto.Metodo == MetodoFusione.Normale, Attraverso: !esterna.Effetto.Forato && livello.Metodo != MetodoFusione.Attraversa, Doppia: doppia));
         }

         Alleggerisci(strati, forma, velina, (float)livello.Opacita, Attraversato(livelli, inizio, posto, livello, contenuto.Forma!, forma, sovrastampa || livello.Ritaglio ? [] : tratti, dipinti.Dentro));
         return dipinti;
      }
      catch
      {
         dipinti.Dispose();
         throw;
      }

      int CopiaDi(EffettoLivello effetto)
      {
         List<EffettoLivello> uguali = [.. livello.Effetti.Elenco.Where(e => e.Tipo == effetto.Tipo)];
         return Math.Max(0, uguali.FindIndex(e => ReferenceEquals(e, effetto)));
      }

      List<SagomaOmbra> Rilievo(bool fuori) => [.. (fuori ? sagome.RilievoFuori ?? sagome.Esterne : sagome.Rilievo ?? []).Where(s => s.Effetto is ParteSmusso)];

      EffettoDipinto Di(SagomaOmbra sagoma, SKBitmap pixel, double opacita) =>
         new(ParteDi(sagoma.Effetto, diviso ? StileSmusso.Cuscinetto : smusso?.Stile), sagoma.Effetto is ParteSmusso ? 0 : CopiaDi(sagoma.Effetto), pixel, sagoma.Effetto.Metodo, opacita, sagoma.Effetto.Opacita);

      void AggiungiDentro(List<SagomaOmbra> loro, RigaDiForma? solo = null)
      {
         for (int i = loro.Count - 1; i >= 0; i--)
         {
            SKBitmap pixel = Dipinto(grandezza, loro[i]);
            dipinti.Dentro.Add(Di(loro[i], pixel, dentroOpacita));
            Limita(pixel, solo);
            LimitaDentro(pixel);
         }
      }

      void LimitaDentro(SKBitmap pixel)
      {
         if (limite is not null)
         {
            Limita(pixel, limite);
            Limita(pixel, velina);
         }
      }
   }

   private static byte IntornoDi(Livello livello)
   {
      MascheraLivello? maschera = MascheraSopra(livello) ? null : MascheraLivelli.Attiva(livello);
      return maschera is null ? (byte)255 : maschera.Densi?[maschera.Fuori] ?? maschera.Fuori;
   }

   private static ParteEffetto ParteDi(EffettoSfumato effetto, StileSmusso? stile) => effetto switch
   {
      ParteSmusso { Ombre: true } parte => stile switch
      {
         StileSmusso.Interno => ParteEffetto.OmbreSmussoInterno,
         StileSmusso.Esterno => ParteEffetto.OmbreSmussoEsterno,
         StileSmusso.Rilievo => ParteEffetto.OmbreRilievo,
         _ => parte.Fuori ? ParteEffetto.OmbreRilievoEsterno : ParteEffetto.OmbreRilievoInterno
      },
      //Le luci vengono subito dopo le loro ombre
      ParteSmusso parte => ParteDi(parte with { Ombre = true }, stile) + 1,
      OmbraInterna => ParteEffetto.OmbraInterna,
      BaglioreInterno => ParteEffetto.BaglioreInterno,
      Finitura => ParteEffetto.Finitura,
      BaglioreEsterno => ParteEffetto.BaglioreEsterno,
      _ => ParteEffetto.OmbraEsterna
   };

   private static EffettoLivello Pieno(EffettoLivello effetto) => effetto with { Metodo = MetodoFusione.Normale, Opacita = 1 };

   private static SKBitmap Dipinto(SKSizeI grandezza, SagomaOmbra sagoma)
   {
      SKBitmap pixel = StatoDocumento.NuovaBitmap(grandezza.Width, grandezza.Height);
      SuStrisce(pixel, f => DisegnaOmbra(f, sagoma with { Effetto = (EffettoSfumato)Pieno(sagoma.Effetto) }, ritaglio: false));
      return pixel;
   }

   private static void SuStrisce(SKBitmap pixel, Action<Foglio> disegna) => Parallel.For(0, (pixel.Height + RigheStriscia - 1) / RigheStriscia, n =>
   {
      int alto = n * RigheStriscia;
      using SKSurface striscia = SKSurface.Create(new SKImageInfo(pixel.Width, Math.Min(RigheStriscia, pixel.Height - alto), pixel.ColorType, pixel.AlphaType), pixel.GetPixels() + ((nint)alto * pixel.RowBytes), pixel.RowBytes);
      striscia.Canvas.Clear(SKColors.Transparent);
      striscia.Canvas.Translate(0, -alto);
      disegna(new Foglio(striscia, false, [], []));
   });

   //La parte di una traccia che sta sui pixel del livello, o quella fuori, come se ognuna coprisse il punto intero; null = i suoi colori dappertutto
   private static SKBitmap Dipinto(Tratto tratto, Copertura forma, bool? dentro)
   {
      SKBitmap pixel = StatoDocumento.NuovaBitmap(forma.Larghezza, forma.Altezza);
      SKColor tinta = tratto.Traccia.Colore;
      uint unita = 0xFF000000 | ((uint)tinta.Red << 16) | ((uint)tinta.Green << 8) | tinta.Blue;
      _ = Parallel.For(0, forma.Altezza, y =>
      {
         Span<uint> riga = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(pixel.GetPixelSpan().Slice(y * pixel.RowBytes, pixel.Width * 4));
         if (tratto.Colori is null)
         {
            riga.Fill(unita);
         }
         else
         {
            tratto.Colori.Riga(0, y, riga);
         }
      });
      Limita(pixel, dentro is bool parte ? RigaTracce([tratto], forma, parte) : null);
      return pixel;
   }

   //Il rilievo sui pixel del livello e quello fuori in un'immagine sola, divisi secondo la sua forma
   private static void Unisci(SKBitmap dentro, SagomaOmbra fuori, Copertura forma)
   {
      using SKBitmap altro = Dipinto(new(dentro.Width, dentro.Height), fuori);
      _ = Parallel.For(0, dentro.Height, y =>
      {
         ReadOnlySpan<byte> forme = forma.Riga(y), da = altro.GetPixelSpan().Slice(y * altro.RowBytes, altro.Width * 4);
         Span<byte> a = dentro.GetPixelSpan().Slice(y * dentro.RowBytes, dentro.Width * 4);
         for (int i = 0; i < a.Length; i++)
         {
            int f = forme[i / 4];
            a[i] = (byte)(((a[i] * f) + (da[i] * (255 - f)) + 127) / 255);
         }
      });
   }

   private delegate ReadOnlySpan<byte> RigaDiForma(int y);

   private static RigaDiForma RigaTracce(IReadOnlyList<Tratto> tratti, Copertura forma, bool dentro) => y =>
   {
      byte[] riga = new byte[forma.Larghezza];
      foreach (Tratto tratto in tratti)
      {
         for (int x = 0; x < riga.Length; x++)
         {
            riga[x] = Math.Max(riga[x], (byte)((Parte(tratto.Forma, (y * forma.Larghezza) + x, dentro) * 255) + 0.5f));
         }
      }

      return riga;
   };

   //Quanto una traccia prende dei pixel del livello, o di quello che c'è intorno, da 0 a 1. Dall'altra parte del bordo è piena: lì non si vede, e se poi il livello cambia non lascia un filo vuoto
   private static float Parte(FormaTraccia traccia, int posto, bool dentro)
   {
      float f = traccia.Forma.Valori[posto] / 255f, u = traccia.Unione.Valori[posto] / 255f;
      return dentro ? f > 0 ? 1 - Math.Min(Math.Min(traccia.Resto.Valori[posto] / 255f, u) / f, 1) : 1 : f < 1 ? Math.Clamp((u - f) / (1 - f), 0, 1) : 1;
   }

   private static void Limita(SKBitmap pixel, Copertura? forma) => Limita(pixel, forma is null ? null : y => forma.Riga(y));

   private static void Limita(SKBitmap pixel, RigaDiForma? forma)
   {
      if (forma is null)
      {
         return;
      }

      _ = Parallel.For(0, pixel.Height, y =>
      {
         ReadOnlySpan<byte> quanto = forma(y);
         Span<byte> riga = pixel.GetPixelSpan().Slice(y * pixel.RowBytes, pixel.Width * 4);
         for (int x = 0; x < quanto.Length; x++)
         {
            if (quanto[x] < 255)
            {
               Vela(riga.Slice(x * 4, 4), quanto[x] / 255f);
            }
         }
      });
   }

   private static void Vela(Span<byte> punto, float quanto)
   {
      for (int c = 0; c < 4; c++)
      {
         punto[c] = (byte)((punto[c] * quanto) + 0.5f);
      }
   }

   private delegate float Trasparenza(int posto);

   //Quanto si vede quello che c'è sotto attraverso il livello, dove c'è la sua forma, da 0 a 1. Con i metodi diversi da Normale conta sempre: lui cambia i colori che ha sotto, e lì gli effetti esterni non devono arrivare
   private static Trasparenza Attraversato(IReadOnlyList<Livello> livelli, int inizio, int posto, Livello livello, Copertura pixel, Copertura forma, List<Tratto> tratti, List<EffettoDipinto> dentro)
   {
      FusioneAvanzata avanzata = livello.Avanzata;
      bool normale = livello.Metodo == MetodoFusione.Normale || (livello.Metodo == MetodoFusione.Attraversa && livelli.Skip(inizio).Take(posto - inizio).All(l => !l.Visibile || l.Metodo is MetodoFusione.Normale or MetodoFusione.Attraversa));
      if (avanzata.Foratura != Foratura.Nessuna)
      {
         //Il livello buca anche i livelli creati sotto di lui
         return _ => 0;
      }

      if (avanzata.ConSoglie)
      {
         return _ => 1;
      }

      if (!normale)
      {
         return Cambiato(livello, avanzata.EffettiInsieme ? [] : dentro);
      }

      float pieno = (float)livello.Riempimento, resta = livello.Effetti.DaDisegnare.Where(e => e is SovrapposizioneColore { Metodo: MetodoFusione.Normale } && !avanzata.EffettiInsieme).Aggregate(1f, (resta, e) => resta * (1 - (float)e.Opacita));
      List<Tratto> interne = [.. tratti.Where(t => t.Traccia.Posizione != PosizioneTraccia.Esterna && !(t.Traccia.Piena && t.Traccia.Metodo == MetodoFusione.Normale))];
      return n =>
      {
         //Se la forma non la danno i pixel, dov'è trasparente il livello lascia vedere
         float passa = (1 - (ReferenceEquals(pixel, forma) ? pieno : forma.Valori[n] == 0 ? 0 : pieno * Math.Min(1, pixel.Valori[n] / (float)forma.Valori[n]))) * resta;
         foreach (Tratto tratto in interne)
         {
            passa += (1 - passa) * Parte(tratto.Forma, n, dentro: true) * (tratto.Traccia.Metodo == MetodoFusione.Normale && tratto.Colori is not { ConTrasparenza: true } ? 1 - (float)tratto.Traccia.Opacita : 1);
         }

         return passa;
      };
   }

   //Quanto il colore finale segue quello che c'è sotto, da 0 a 1: poco dove un livello in Moltiplica è scuro, o dove lo coprono i suoi effetti. Dove dipende anche dal colore di sotto, lo segue per intero
   private static Trasparenza Cambiato(Livello livello, List<EffettoDipinto> dentro)
   {
      float pieno = (float)livello.Riempimento;
      List<(SKBitmap Pixel, float Quanto)> coperte = [.. dentro.Where(d => d.Metodo == MetodoFusione.Normale).Select(d => (d.Pixel, (float)(d.Opacita * d.Riempimento)))];
      bool colora = !livello.Gruppo && livello.Metodo is (MetodoFusione.Moltiplica or MetodoFusione.Scolora or MetodoFusione.LuceIntensa);
      if (!colora && coperte.Count == 0)
      {
         return _ => 1;
      }

      int largo = colora ? livello.Pixel.Width : coperte[0].Pixel.Width, alto = colora ? livello.Pixel.Height : coperte[0].Pixel.Height;
      float[] passa = GC.AllocateUninitializedArray<float>(largo * alto);
      _ = Parallel.For(0, alto, y =>
      {
         Span<float> riga = passa.AsSpan(y * largo, largo);
         riga.Fill(1);
         if (colora)
         {
            ReadOnlySpan<byte> punti = Riga(livello.Pixel, y);
            for (int x = 0; x < largo; x++)
            {
               ReadOnlySpan<byte> punto = punti.Slice(x * 4, 4);
               if (punto[3] > 0)
               {
                  riga[x] = 1 - (pieno * (1 - ((Segue(punto[0], punto[3]) + Segue(punto[1], punto[3]) + Segue(punto[2], punto[3])) / 3)));
               }
            }
         }

         foreach ((SKBitmap pixel, float quanto) in coperte)
         {
            ReadOnlySpan<byte> punti = Riga(pixel, y);
            for (int x = 0; x < largo; x++)
            {
               riga[x] *= 1 - (punti[(x * 4) + 3] / 255f * quanto);
            }
         }
      });
      return n => passa[n];

      float Segue(byte colore, byte alfa)
      {
         float v = Math.Min(1, colore / (float)alfa);
         return livello.Metodo switch { MetodoFusione.Moltiplica => v, MetodoFusione.Scolora => 1 - v, _ => 2 * Math.Min(v, 1 - v) };
      }

      static ReadOnlySpan<byte> Riga(SKBitmap pixel, int y) => pixel.GetPixelSpan().Slice(y * pixel.RowBytes, pixel.Width * 4);
   }

   /// <summary>
   /// Quando si compone un livello, i suoi effetti esterni si vedono solo fuori dalla sua forma, e una traccia prende il posto di quelli sotto di lei. Fra livelli invece ognuno copre gli altri in proporzione alla sua opacità:
   /// qui si toglie a ciascuno quello che non si deve più vedere. "resta" è la parte del punto che spetta agli effetti più bassi, "passa" quanto se ne vede attraverso i livelli sopra
   /// </summary>
   private static void Alleggerisci(List<Strato> strati, Copertura forma, Copertura? velina, float opacita, Trasparenza attraversato)
   {
      if (strati.Count == 0)
      {
         return;
      }

      int largo = forma.Larghezza;
      _ = Parallel.For(0, forma.Altezza, () => (Resta: new float[largo], Passa: new float[largo], Sotto: new float[largo]), (y, _, righe) =>
      {
         (float[] resta, float[] passa, float[] sotto) = righe;
         ReadOnlySpan<byte> forme = forma.Riga(y), veli = velina is null ? [] : velina.Riga(y);
         for (int x = 0; x < largo; x++)
         {
            float f = forme[x] / 255f, attraverso = attraversato((y * largo) + x);
            sotto[x] = f * attraverso;
            resta[x] = 1 - f;
            passa[x] = 1 - (f * opacita * Velo(veli, x) * (1 - attraverso));
         }

         foreach (Strato strato in strati)
         {
            Span<byte> riga = strato.Pixel is SKBitmap pixel ? pixel.GetPixelSpan().Slice(y * pixel.RowBytes, largo * 4) : [];
            for (int x = 0; x < largo; x++)
            {
               float copre = 0;
               if (!riga.IsEmpty && riga[(x * 4) + 3] is > 0 and byte pieno)
               {
                  float velo = Velo(veli, x), quanto;
                  copre = pieno / 255f * strato.Opacita;
                  quanto = passa[x] <= 0.002f ? 1 : Math.Clamp((resta[x] + (strato.Attraverso ? sotto[x] * (strato.Doppia ? 2 - copre : 1) : 0)) / passa[x], 0, 1);
                  if (quanto * velo < 1)
                  {
                     Vela(riga.Slice(x * 4, 4), quanto * velo);
                  }

                  passa[x] *= strato.InNormale ? 1 - (copre * quanto * opacita * velo) : 1;
               }

               resta[x] *= strato.Tratto is Tratto tratto ? 1 - Parte(tratto.Forma, (y * largo) + x, dentro: false) : strato.InNormale ? 1 - copre : 1;
            }
         }

         return righe;
      }, _ => { });

      static float Velo(ReadOnlySpan<byte> veli, int x) => veli.IsEmpty ? 1 : veli[x] / 255f;
   }
}
