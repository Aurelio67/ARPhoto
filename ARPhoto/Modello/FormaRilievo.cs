using System.Numerics;
using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>
/// Il rilievo di uno smusso. Prima si calcolano le altezze intorno al bordo del livello, poi quanta luce prende ogni punto secondo la pendenza che ha lì:
/// cambiando la luce, la profondità o il contorno le altezze non si rifanno
/// </summary>
/// <param name="LuciDentro">Quanto sono in luce i pixel del livello; gli altri tre allo stesso modo. Sono grandi come il quadro</param>
internal sealed record FormaRilievo(FormaOmbra LuciDentro, FormaOmbra OmbreDentro, FormaOmbra LuciFuori, FormaOmbra OmbreFuori)
{
   private const int Uno = 65535;
   private const int Limite = 65280;

   //Le altezze continuano un poco fuori dal quadro: servono alla pendenza, e a quanto si sfumano le luci
   private const int Margine = SmussoRilievo.AttenuaMassima + 2;

   /// <summary>Quello che, insieme alle altezze, decide luci e ombre</summary>
   /// <param name="Pendenza">Di quanto si moltiplica la differenza fra le altezze di due punti; negativa se il rilievo scende</param>
   /// <param name="Attenua">Su quanti pixel si sfumano, 0 se restano nette</param>
   /// <param name="Rovescio">Fuori dal livello il rilievo è al contrario</param>
   /// <param name="ConForma">Le luci e le ombre dentro il livello sono già limitate alla sua forma</param>
   /// <param name="SuTraccia">Il rilievo si vede solo sulla traccia, e la copre tutta: anche dove è già finito</param>
   internal sealed record Luce(LuceGlobale Da, double Pendenza, Contorno Contorno, bool AntiAlias, int Attenua, bool Rovescio, bool ConForma, bool SuTraccia);

   /// <summary>Su quanti pixel sale il rilievo: tutti da una parte del bordo, o metà per parte</summary>
   internal static int Raggio(SmussoRilievo smusso, double scala) =>
      Intero(smusso.Dimensione * scala / (smusso.Stile is StileSmusso.Interno or StileSmusso.Esterno ? 1 : 2));

   /// <summary>Le scelte di uno smusso, con le altezze larghe <paramref name="raggio"/></summary>
   internal static Luce Di(SmussoRilievo smusso, int raggio, double scala, bool conForma, bool suTraccia)
   {
      //Con poca profondità il rilievo resta alto almeno un pixel
      double alto = smusso.Tecnica == TecnicaSmusso.Morbida && raggio > 0 ? Math.Max(2, raggio) : Math.Max(1, raggio);
      return new(smusso.LuceVista, Math.Max(1, alto * smusso.Profondita / 100) * (smusso.Giu ? -1 : 1), smusso.Contorno, smusso.AntiAlias && !smusso.Contorno.SenzaCambiamenti,
         Math.Min(SmussoRilievo.AttenuaMassima, Intero(smusso.Attenua * scala)), smusso.Stile == StileSmusso.Cuscinetto, conForma, suTraccia);
   }

   private static int Intero(double valore) => (int)Math.Round(valore, MidpointRounding.AwayFromZero);

   /// <summary>Il contorno del rilievo cambia qualcosa</summary>
   internal static bool ConProfilo(SmussoRilievo smusso) => smusso.Profilo is { Acceso: true } profilo && !(profilo.Contorno.SenzaCambiamenti && !profilo.AntiAlias && (profilo.Intervallo >= ProfiloRilievo.IntervalloMassimo || UnaParte(smusso.Stile) == 0));

   //Da che parte del bordo sta un rilievo che ne ha una sola: 1 dentro, -1 fuori
   private static int UnaParte(StileSmusso stile) => stile switch { StileSmusso.Interno => 1, StileSmusso.Esterno => -1, _ => 0 };

   /// <summary>
   /// Le altezze passate dal contorno del rilievo. L'intervallo si misura da dove il rilievo comincia fuori dal livello, o da dove finisce dentro; con un rilievo da tutte e due le parti non conta
   /// </summary>
   internal static Contornate Contorna(FormaOmbra.Fine altezze, StileSmusso stile, ProfiloRilievo profilo)
   {
      int parte = UnaParte(stile);
      //L'intervallo conta in 255 parti, e ne resta sempre almeno una
      double volte = parte == 0 ? 1 : 255.0 / Math.Max(1, ((profilo.Intervallo * 255) + 50) / 100);
      float[] nuove = new float[Uno + 1];
      //Sotto lo zero la curva continua dritta com'è partita: la pendenza non si ferma
      Contorno contorno = profilo.Contorno;
      double inizio = contorno.Tabella[1] - contorno.Tabella[0];
      //Un contorno che parte da zero ci resta fino al primo passo
      bool soglia = contorno.Tabella[0] <= 0 && ((parte != 0 && profilo.Intervallo < ProfiloRilievo.IntervalloMassimo) || (profilo.AntiAlias && !contorno.SenzaCambiamenti));
      for (int v = 0; v <= Uno; v++)
      {
         double x = (parte > 0 ? Uno - ((Uno - v) * volte) : v * volte) / 257;
         nuove[v] = (float)(soglia && x is >= 0 and < 1 ? 0 : x < 0 ? contorno.Tabella[0] + (x * inizio) : contorno.Uscita(x)) * 257;
      }

      if (profilo.AntiAlias)
      {
         return new(nuove, null, contorno.Tabella[0] > 0);
      }

      float[] valori = GC.AllocateUninitializedArray<float>(altezze.Valori.Length);
      _ = Parallel.For(0, altezze.Altezza, y =>
      {
         ReadOnlySpan<ushort> qui = altezze.Riga(y);
         Span<float> a = valori.AsSpan(y * qui.Length, qui.Length);
         for (int x = 0; x < a.Length; x++)
         {
            a[x] = nuove[qui[x]];
         }
      });
      return new(nuove, valori, contorno.Tabella[0] > 0);
   }

   /// <summary>Quanto è chiaro in ogni punto il pattern di una texture, da 0 a 255: tanti punti quante le altezze</summary>
   internal static byte[] Chiari(FormaOmbra.Fine altezze, StesuraPattern stesura, double scala)
   {
      StesaPattern stesa = new(stesura with { Pattern = stesura.Pattern.Grigio }, scala, aPassi: true);
      byte[] chiari = GC.AllocateUninitializedArray<byte>(altezze.Valori.Length);
      _ = Parallel.For(0, altezze.Altezza, () => new uint[altezze.Larghezza], (y, _, riga) =>
      {
         stesa.Riga(-Margine, y - Margine, riga);
         Span<byte> a = chiari.AsSpan(y * riga.Length, riga.Length);
         for (int x = 0; x < a.Length; x++)
         {
            a[x] = (byte)riga[x];
         }

         return riga;
      }, _ => { });
      return chiari;
   }

   /// <summary>Le altezze, già passate dal contorno se c'è, con una texture sopra</summary>
   /// <param name="forza">Di quanto si moltiplica il chiaro del pattern, che qui va da 0 a 1</param>
   internal static Contornate ConTrama(FormaOmbra.Fine altezze, Contornate? contornate, byte[] chiari, double forza)
   {
      float volte = (float)(forza * Uno / 255);
      if (contornate is { Valori: null })
      {
         return contornate with { Trama = (chiari, volte), NonDaZero = true };
      }

      float[] valori = GC.AllocateUninitializedArray<float>(altezze.Valori.Length);
      int larghezza = altezze.Larghezza;
      _ = Parallel.For(0, altezze.Altezza, y =>
      {
         ReadOnlySpan<ushort> interi = altezze.Riga(y);
         ReadOnlySpan<float> curve = contornate is null ? default : contornate.Valori.AsSpan(y * larghezza, larghezza);
         ReadOnlySpan<byte> t = chiari.AsSpan(y * larghezza, larghezza);
         Span<float> a = valori.AsSpan(y * larghezza, larghezza);
         for (int x = 0; x < a.Length; x++)
         {
            a[x] = (curve.IsEmpty ? interi[x] : curve[x]) + (t[x] * volte);
         }
      });
      return new(contornate?.Uscite ?? [], valori, true);
   }

   /// <summary>Le altezze passate dal contorno del rilievo</summary>
   /// <param name="Uscite">Quella che prende ognuna delle 65536 di prima</param>
   /// <param name="Valori">Tutte, una per punto; null con l'anti-alias, che ne guarda nove per punto (<see cref="Media"/>)</param>
   /// <param name="NonDaZero">Dove il rilievo comincia il contorno è già alto, o c'è una texture</param>
   internal sealed record Contornate(float[] Uscite, float[]? Valori, bool NonDaZero)
   {
      /// <summary>La texture da aggiungere, quando <see cref="Valori"/> non c'è: quanto è chiara, e di quanto si moltiplica</summary>
      public (byte[] Chiari, float Volte)? Trama { get; init; }
   }

   //Con l'anti-alias la luce di un punto è la media di nove, prese fra lui e i vicini a destra e sotto: ognuna con le pendenze che il contorno ha lì
   private static float[] Media(FormaOmbra.Fine altezze, Contornate contornate, Vector3 verso, float pendenza)
   {
      float[] uscite = contornate.Uscite;
      const int Alte = 32;
      int larghezza = altezze.Larghezza, altezza = altezze.Altezza;
      float[] luce = new float[larghezza * altezza];
      _ = Parallel.For(0, (altezza + Alte - 1) / Alte, () => (Righe: new Righe(larghezza), Zona: new float[larghezza * (Alte + 2)]), (n, _, memoria) =>
      {
         (Righe righe, float[] zona) = memoria;
         int primo = n * Alte, quante = Math.Min(Alte, altezza - primo);
         for (int posto = 0; posto < 9; posto++)
         {
            float a = posto % 3 / 3f, b = posto / 3 / 3f, k1 = (1 - a) * (1 - b), k2 = a * (1 - b), k3 = (1 - a) * b, k4 = a * b;
            for (int r = 0; r < quante + 2; r++)
            {
               int y = Math.Clamp(primo + r - 1, 0, altezza - 1);
               ReadOnlySpan<ushort> qui = altezze.Riga(y), sotto = altezze.Riga(Math.Min(y + 1, altezza - 1));
               Span<float> uscita = zona.AsSpan(r * larghezza, larghezza);
               for (int x = 0; x < larghezza; x++)
               {
                  int dopo = Math.Min(x + 1, larghezza - 1);
                  uscita[x] = uscite[(int)((qui[x] * k1) + (qui[dopo] * k2) + (sotto[x] * k3) + (sotto[dopo] * k4) + 0.5f)];
               }

               if (contornate.Trama is not { } trama)
               {
                  continue;
               }

               //La texture non passa dal contorno: resta quella del punto
               ReadOnlySpan<byte> t = trama.Chiari.AsSpan(y * larghezza, larghezza);
               for (int x = 0; x < larghezza; x++)
               {
                  uscita[x] += t[x] * trama.Volte;
               }
            }

            for (int r = 0; r < quante; r++)
            {
               SommeContornate(zona, larghezza, quante + 2, r + 1, righe);
               Inclina(larghezza, verso, pendenza, righe);
               Span<float> somma = luce.AsSpan((primo + r) * larghezza, larghezza);
               for (int x = 0; x < larghezza; x++)
               {
                  somma[x] += righe.Luce[x] / 9;
               }
            }
         }

         return memoria;
      }, _ => { });
      return luce;
   }

   /// <summary>Le altezze, da 0 (fuori) a 65535 (dentro)</summary>
   /// <param name="intorno">Quanto la forma è coperta fuori dal quadro</param>
   /// <param name="conProfilo">Un contorno allarga anche le differenze più piccole: lo scalpello netto tiene conto di quello che la divisione in pixel interi lascia</param>
   internal static FormaOmbra.Fine Altezze(Copertura forma, int raggio, TecnicaSmusso tecnica, byte intorno, bool conProfilo)
   {
      Copertura larga = Estesa(forma, intorno);
      ushort[] altezze = GC.AllocateUninitializedArray<ushort>(larga.Valori.Length);
      if (tecnica != TecnicaSmusso.Morbida)
      {
         Scolpisci(larga, raggio, tecnica == TecnicaSmusso.ScalpelloMorbido, intorno, conProfilo, altezze);
      }
      else if (raggio > 0)
      {
         _ = FormaOmbra.Sfuma(larga, Math.Max(2, raggio), intorno, altezze);
      }
      else
      {
         _ = Parallel.For(0, larga.Altezza, y =>
         {
            ReadOnlySpan<byte> da = larga.Riga(y);
            Span<ushort> a = altezze.AsSpan(y * da.Length, da.Length);
            for (int x = 0; x < a.Length; x++)
            {
               a[x] = (ushort)(da[x] * 257);
            }
         });
      }

      return new(altezze, larga.Larghezza, larga.Altezza, Margine);
   }

   private static Copertura Estesa(Copertura forma, byte intorno)
   {
      Copertura larga = new(forma.Larghezza + (Margine * 2), forma.Altezza + (Margine * 2));
      _ = Parallel.For(0, larga.Altezza, y =>
      {
         Span<byte> a = larga.Riga(y);
         a.Fill(intorno);
         if (y >= Margine && y < Margine + forma.Altezza)
         {
            forma.Riga(y - Margine).CopyTo(a[Margine..]);
         }
      });
      return larga;
   }

   //L'altezza sale in linea retta con la distanza dal bordo, da "raggio" pixel fuori a "raggio" pixel dentro.
   //Con lo scalpello morbido un pixel semitrasparente è già per strada, dalla parte in cui pende; con quello netto conta come una frazione di pixel
   private static void Scolpisci(Copertura forma, int raggio, bool morbido, byte intorno, bool conProfilo, ushort[] altezze)
   {
      ushort[] uguali = [.. Enumerable.Range(0, Uno + 1).Select(d => (ushort)d)], fuori = GC.AllocateUninitializedArray<ushort>(forma.Valori.Length);
      //Lo scalpello netto misura un pixel più in là: il primo pixel fuori è ancora sul bordo
      int dimensione = morbido ? raggio : raggio + 1, pixel = Limite / (dimensione + 1);
      FormaTraccia.Distanze(forma, dimensione, dentro: true, intorno, uguali, altezze, morbido ? Partenze(v => (2 * v) - 255) : null);
      FormaTraccia.Distanze(forma, dimensione, dentro: false, intorno, uguali, fuori, morbido ? Partenze(v => 255 - (2 * v)) : null);
      float piena = morbido ? Limite : pixel * (raggio + 1f);
      int primo = morbido ? 0 : pixel;
      bool esatto = conProfilo && !morbido;
      float passo = Limite / (raggio + 1) / (float)pixel;
      _ = Parallel.For(0, forma.Altezza, y =>
      {
         ReadOnlySpan<ushort> f = fuori.AsSpan(y * forma.Larghezza, forma.Larghezza);
         Span<ushort> a = altezze.AsSpan(y * forma.Larghezza, forma.Larghezza);
         for (int x = 0; x < a.Length; x++)
         {
            if (esatto)
            {
               float sopra = (a[x] >= Limite ? Limite : Math.Min(a[x] * passo, Limite)) - (f[x] >= Limite ? Limite : Math.Min(Math.Max(0, f[x] - primo) * passo, Limite));
               a[x] = (ushort)(((sopra / Limite) + 1) * (Uno / 2f));
               continue;
            }

            float alto = Math.Min(a[x], piena) - Math.Min(Math.Max(0, f[x] - primo), piena);
            a[x] = (ushort)(((alto / piena) + 1) * (Uno / 2f));
         }
      });

      static ushort[] Partenze(Func<int, int> quanto) => [.. Enumerable.Range(0, 256).Select(v => (ushort)(Math.Max(0, quanto(v)) * Limite / 255))];
   }

   /// <summary>Le luci e le ombre di un rilievo. Un punto piano non ha né le une né le altre</summary>
   /// <param name="contornate">Le altezze passate dal contorno del rilievo, se ne ha uno: quelle di prima dicono ancora dove finisce</param>
   internal static FormaRilievo Illumina(FormaOmbra.Fine altezze, Copertura forma, Luce luce, Contornate? contornate)
   {
      double angolo = luce.Da.Angolo * Math.PI / 180, alto = luce.Da.Altezza * Math.PI / 180;
      Vector3 verso = new((float)(Math.Cos(alto) * Math.Cos(angolo)), (float)(-Math.Cos(alto) * Math.Sin(angolo)), (float)Math.Sin(alto));
      //Dal piano alla luce più forte si contano solo i passi interi, di 255
      float pendenza = (float)(luce.Pendenza / (6.0 * Uno)), piano = verso.Z, inLuce = MathF.Floor(255 * (1 - piano)), perLuci = inLuce > 0 ? 255 * 255 / inLuce : 0, perOmbre = piano > 0 ? 255 / piano : 0;
      //Con l'altezza di sempre e nessun contorno fuori dal livello non c'è limite: le due parti sono la stessa
      bool curvo = !luce.Contorno.SenzaCambiamenti, limitato = !luce.SuTraccia && (curvo || contornate is { NonDaZero: true } || luce.Da.Altezza != LuceGlobale.Predefinita.Altezza);
      Copertura Nuova() => new(forma.Larghezza, forma.Altezza);
      Copertura luciDentro = Nuova(), ombreDentro = Nuova();
      bool diverse = luce.Rovescio || luce.ConForma || limitato;
      Copertura luciFuori = diverse ? Nuova() : luciDentro, ombreFuori = diverse ? Nuova() : ombreDentro;
      float[]? pronta = contornate is { Valori: null } ? Media(altezze, contornate, verso, pendenza) : null, rovesciata = pronta is not null && luce.Rovescio ? Media(altezze, contornate!, verso, -pendenza) : null;
      if (!curvo && luce.Attenua == 0)
      {
         _ = Parallel.For(0, forma.Altezza, () => new Righe(altezze.Larghezza), (y, _, righe) =>
         {
            Riga(altezze, contornate, pronta, y + Margine, verso, pendenza, righe);
            Dividi(righe.Luce.AsSpan(Margine), y, fuori: false);
            if (diverse)
            {
               if (luce.Rovescio)
               {
                  Riga(altezze, contornate, rovesciata, y + Margine, verso, -pendenza, righe);
               }

               Dividi(righe.Luce.AsSpan(Margine), y, fuori: true);
            }

            return righe;
         }, _ => { });
      }
      else
      {
         float[]? uscite = curvo ? Uscite(luce.Contorno) : null;
         Stendi(Lavorata(pendenza, pronta), dentro: true, fuori: !luce.Rovescio);
         if (luce.Rovescio)
         {
            Stendi(Lavorata(-pendenza, rovesciata), dentro: false, fuori: true);
         }

         ushort[] Lavorata(float pendenza, float[]? pronta)
         {
            ushort[] valori = Tutta(altezze, contornate, pronta, verso, pendenza);
            if (uscite is not null)
            {
               valori = Curva(valori, altezze.Larghezza, altezze.Altezza, uscite, luce.AntiAlias);
            }

            return luce.Attenua > 0 ? Sfuma(valori, altezze.Larghezza, altezze.Altezza, Math.Max(2, luce.Attenua)) : valori;
         }

         void Stendi(ushort[] valori, bool dentro, bool fuori) => Parallel.For(0, forma.Altezza, () => new float[forma.Larghezza], (y, _, riga) =>
         {
            ReadOnlySpan<ushort> da = valori.AsSpan(((y + Margine) * altezze.Larghezza) + Margine, forma.Larghezza);
            for (int x = 0; x < riga.Length; x++)
            {
               riga[x] = da[x] / (float)Uno;
            }

            if (dentro)
            {
               Dividi(riga, y, fuori: false);
            }

            if (fuori && diverse)
            {
               Dividi(riga, y, fuori: true);
            }

            return riga;
         }, _ => { });
      }

      return new(new(luciDentro, 0), new(ombreDentro, 0), new(luciFuori, 0), new(ombreFuori, 0));

      //Più luce del piano da una parte, meno dall'altra
      void Dividi(ReadOnlySpan<float> riga, int y, bool fuori)
      {
         Span<byte> l = (fuori ? luciFuori : luciDentro).Riga(y), o = (fuori ? ombreFuori : ombreDentro).Riga(y);
         ReadOnlySpan<byte> f = forma.Riga(y);
         ReadOnlySpan<ushort> h = altezze.Riga(y + Margine)[Margine..];
         bool limite = fuori && limitato;
         if (!limite && !luce.ConForma)
         {
            int fine = 0, blocco = Vector<float>.Count;
            Vector<float> medio = new(piano), kl = new(perLuci), ko = new(-perOmbre), mezzo = new(0.5f), tutto = new(255f);
            Span<int> quattro = stackalloc int[blocco];
            for (; fine <= l.Length - blocco; fine += blocco)
            {
               Vector<float> scarto = new Vector<float>(riga[fine..]) - medio;
               Vector<int> chiaro = Vector.ConvertToInt32(Vector.Min(tutto, Vector.Max(Vector<float>.Zero, scarto * kl)) + mezzo), scuro = Vector.ConvertToInt32(Vector.Min(tutto, Vector.Max(Vector<float>.Zero, scarto * ko)) + mezzo);
               (chiaro | (scuro << 8)).CopyTo(quattro);
               for (int i = 0; i < blocco; i++)
               {
                  l[fine + i] = (byte)quattro[i];
                  o[fine + i] = (byte)(quattro[i] >> 8);
               }
            }

            for (; fine < l.Length; fine++)
            {
               float scarto = riga[fine] - piano;
               l[fine] = (byte)(Math.Clamp(scarto * perLuci, 0, 255) + 0.5f);
               o[fine] = (byte)(Math.Clamp(-scarto * perOmbre, 0, 255) + 0.5f);
            }

            return;
         }

         for (int x = 0; x < l.Length; x++)
         {
            //Dove il rilievo finisce un contorno che non parte da zero lascerebbe un gradino
            float scarto = riga[x] - piano, massimo = limite ? Math.Min(255, FormaOmbra.Rampa * h[x] / 257) : 255, parte = luce.ConForma && !fuori ? f[x] / 255f : 1;
            l[x] = (byte)((Math.Clamp(scarto * perLuci, 0, massimo) * parte) + 0.5f);
            o[x] = (byte)((Math.Clamp(-scarto * perOmbre, 0, massimo) * parte) + 0.5f);
         }
      }
   }

   private sealed class Righe(int larghezza)
   {
      public float[] Somme { get; } = new float[larghezza + 2];

      public float[] Salti { get; } = new float[larghezza + 2];

      public float[] Luce { get; } = new float[larghezza];
   }

   //La luce di una riga, da 0 a 1: la pendenza di un punto è la media delle differenze fra le tre righe, e le tre colonne, intorno a lui
   private static void Riga(FormaOmbra.Fine altezze, Contornate? contornate, float[]? pronta, int y, Vector3 verso, float pendenza, Righe righe)
   {
      if (pronta is not null)
      {
         pronta.AsSpan(y * altezze.Larghezza, altezze.Larghezza).CopyTo(righe.Luce);
         return;
      }

      if (contornate?.Valori is float[] valori)
      {
         SommeContornate(valori, altezze.Larghezza, altezze.Altezza, y, righe);
         Inclina(altezze.Larghezza, verso, pendenza, righe);
         return;
      }

      ReadOnlySpan<ushort> su = altezze.Riga(Math.Max(0, y - 1)), qui = altezze.Riga(y), giu = altezze.Riga(Math.Min(altezze.Altezza - 1, y + 1));
      Span<float> somme = righe.Somme, salti = righe.Salti;
      int n = qui.Length, x = 0, blocco = Vector<ushort>.Count, quanti = Vector<float>.Count;
      for (; x <= n - blocco; x += blocco)
      {
         Vector.Widen(new Vector<ushort>(su[x..]), out Vector<uint> a1, out Vector<uint> a2);
         Vector.Widen(new Vector<ushort>(qui[x..]), out Vector<uint> b1, out Vector<uint> b2);
         Vector.Widen(new Vector<ushort>(giu[x..]), out Vector<uint> c1, out Vector<uint> c2);
         Vector.ConvertToSingle(Vector.AsVectorInt32(a1 + b1 + c1)).CopyTo(somme[(x + 1)..]);
         Vector.ConvertToSingle(Vector.AsVectorInt32(a2 + b2 + c2)).CopyTo(somme[(x + 1 + quanti)..]);
         Vector.ConvertToSingle(Vector.AsVectorInt32(c1 - a1)).CopyTo(salti[(x + 1)..]);
         Vector.ConvertToSingle(Vector.AsVectorInt32(c2 - a2)).CopyTo(salti[(x + 1 + quanti)..]);
      }

      for (; x < n; x++)
      {
         somme[x + 1] = su[x] + qui[x] + giu[x];
         salti[x + 1] = giu[x] - su[x];
      }

      Inclina(n, verso, pendenza, righe);
   }

   private static void SommeContornate(float[] altezze, int larghezza, int altezza, int y, Righe righe)
   {
      ReadOnlySpan<float> su = altezze.AsSpan(Math.Max(0, y - 1) * larghezza, larghezza), qui = altezze.AsSpan(y * larghezza, larghezza), giu = altezze.AsSpan(Math.Min(altezza - 1, y + 1) * larghezza, larghezza);
      Span<float> somme = righe.Somme.AsSpan(1), salti = righe.Salti.AsSpan(1);
      int x = 0, quanti = Vector<float>.Count;
      for (; x <= larghezza - quanti; x += quanti)
      {
         Vector<float> a = new(su[x..]), c = new(giu[x..]);
         (a + new Vector<float>(qui[x..]) + c).CopyTo(somme[x..]);
         (c - a).CopyTo(salti[x..]);
      }

      for (; x < larghezza; x++)
      {
         somme[x] = su[x] + qui[x] + giu[x];
         salti[x] = giu[x] - su[x];
      }
   }

   private static void Inclina(int n, Vector3 verso, float pendenza, Righe righe)
   {
      Span<float> somme = righe.Somme, salti = righe.Salti, luce = righe.Luce;
      int x, quanti = Vector<float>.Count;
      (somme[0], somme[n + 1], salti[0], salti[n + 1]) = (somme[1], somme[n], salti[1], salti[n]);
      Vector<float> k = new(pendenza), lx = new(verso.X), ly = new(verso.Y), lz = new(verso.Z), uno = Vector<float>.One;
      for (x = 0; x <= n - quanti; x += quanti)
      {
         Vector<float> gx = (new Vector<float>(somme[(x + 2)..]) - new Vector<float>(somme[x..])) * k;
         Vector<float> gy = (new Vector<float>(salti[x..]) + new Vector<float>(salti[(x + 1)..]) + new Vector<float>(salti[(x + 2)..])) * k;
         Vector<float> v = (lz - (gx * lx) - (gy * ly)) / Vector.SquareRoot(uno + (gx * gx) + (gy * gy));
         Vector.Min(uno, Vector.Max(Vector<float>.Zero, v)).CopyTo(luce[x..]);
      }

      for (; x < n; x++)
      {
         float gx = (somme[x + 2] - somme[x]) * pendenza, gy = (salti[x] + salti[x + 1] + salti[x + 2]) * pendenza;
         luce[x] = Math.Clamp((verso.Z - (gx * verso.X) - (gy * verso.Y)) / MathF.Sqrt(1 + (gx * gx) + (gy * gy)), 0, 1);
      }
   }

   //Tutta la luce, con 16 bit per punto, per chi la deve ancora cambiare
   private static ushort[] Tutta(FormaOmbra.Fine altezze, Contornate? contornate, float[]? pronta, Vector3 verso, float pendenza)
   {
      ushort[] valori = GC.AllocateUninitializedArray<ushort>(altezze.Valori.Length);
      _ = Parallel.For(0, altezze.Altezza, () => new Righe(altezze.Larghezza), (y, _, righe) =>
      {
         Riga(altezze, contornate, pronta, y, verso, pendenza, righe);
         Span<ushort> a = valori.AsSpan(y * altezze.Larghezza, altezze.Larghezza);
         for (int x = 0; x < a.Length; x++)
         {
            a[x] = (ushort)((righe.Luce[x] * Uno) + 0.5f);
         }

         return righe;
      }, _ => { });
      return valori;
   }

   //Quello che il contorno dà per ognuno dei 65536 valori della luce: l'intervallo è diviso in 256 passi, e l'ultimo vale come il penultimo.
   //Dei valori del contorno conta solo la parte intera
   private static float[] Uscite(Contorno contorno)
   {
      float[] uscite = new float[Uno + 1], tabella = [.. contorno.Tabella.Select(MathF.Floor)];
      for (int v = 0; v <= Uno; v++)
      {
         float x = Math.Min(255, v * 256f / Uno);
         int i = Math.Min(254, (int)x);
         uscite[v] = (tabella[i] + ((tabella[i + 1] - tabella[i]) * (x - i))) * Uno / 255;
      }

      return uscite;
   }

   private static ushort[] Curva(ushort[] luce, int larghezza, int altezza, float[] uscite, bool antiAlias)
   {
      ushort[] valori = GC.AllocateUninitializedArray<ushort>(luce.Length);
      _ = Parallel.For(0, altezza, y =>
      {
         ReadOnlySpan<ushort> qui = luce.AsSpan(y * larghezza, larghezza), sotto = luce.AsSpan(Math.Min(y + 1, altezza - 1) * larghezza, larghezza);
         Span<ushort> a = valori.AsSpan(y * larghezza, larghezza);
         for (int x = 0; x < a.Length; x++)
         {
            int dopo = Math.Min(x + 1, larghezza - 1);
            a[x] = (ushort)((antiAlias && !(qui[x] == qui[dopo] && qui[x] == sotto[x] && qui[x] == sotto[dopo]) ? FormaOmbra.Nove(uscite, qui[x], qui[dopo], sotto[x], sotto[dopo]) : uscite[qui[x]]) + 0.5f);
         }
      });
      return valori;
   }

   //Ogni punto diventa la media di quelli intorno, con un peso che cala in linea retta fino a "lato" pixel; oltre il margine vale quanto sul bordo
   private static ushort[] Sfuma(ushort[] luce, int larghezza, int altezza, int lato)
   {
      float[] pesi = [.. Enumerable.Range(1 - lato, (2 * lato) - 1).Select(i => (lato - Math.Abs(i)) / (float)(lato * lato))];
      ushort[] mezzo = GC.AllocateUninitializedArray<ushort>(luce.Length), risultato = GC.AllocateUninitializedArray<ushort>(luce.Length);
      _ = Parallel.For(0, altezza, () => (new ushort[larghezza + (2 * lato)], new float[larghezza]), (y, _, righe) =>
      {
         (ushort[] lunga, float[] somma) = righe;
         ReadOnlySpan<ushort> da = luce.AsSpan(y * larghezza, larghezza);
         lunga.AsSpan(0, lato).Fill(da[0]);
         da.CopyTo(lunga.AsSpan(lato));
         lunga.AsSpan(lato + larghezza).Fill(da[^1]);
         Array.Clear(somma);
         for (int i = 0; i < pesi.Length; i++)
         {
            Aggiungi(somma, lunga.AsSpan(i + 1, larghezza), pesi[i]);
         }

         Arrotonda(somma, mezzo.AsSpan(y * larghezza, larghezza));
         return righe;
      }, _ => { });
      _ = Parallel.For(0, altezza, () => new float[larghezza], (y, _, somma) =>
      {
         Array.Clear(somma);
         for (int i = 0; i < pesi.Length; i++)
         {
            Aggiungi(somma, mezzo.AsSpan(Math.Clamp(y + i + 1 - lato, 0, altezza - 1) * larghezza, larghezza), pesi[i]);
         }

         Arrotonda(somma, risultato.AsSpan(y * larghezza, larghezza));
         return somma;
      }, _ => { });
      return risultato;
   }

   private static void Aggiungi(Span<float> somma, ReadOnlySpan<ushort> riga, float peso)
   {
      int x = 0, quanti = Vector<float>.Count, blocco = Vector<ushort>.Count;
      Vector<float> p = new(peso);
      for (; x <= somma.Length - blocco; x += blocco)
      {
         Vector.Widen(new Vector<ushort>(riga[x..]), out Vector<uint> a, out Vector<uint> b);
         (new Vector<float>(somma[x..]) + (Vector.ConvertToSingle(Vector.AsVectorInt32(a)) * p)).CopyTo(somma[x..]);
         (new Vector<float>(somma[(x + quanti)..]) + (Vector.ConvertToSingle(Vector.AsVectorInt32(b)) * p)).CopyTo(somma[(x + quanti)..]);
      }

      for (; x < somma.Length; x++)
      {
         somma[x] += riga[x] * peso;
      }
   }

   private static void Arrotonda(ReadOnlySpan<float> somma, Span<ushort> uscita)
   {
      for (int x = 0; x < uscita.Length; x++)
      {
         uscita[x] = (ushort)Math.Min(Uno, somma[x] + 0.5f);
      }
   }
}
