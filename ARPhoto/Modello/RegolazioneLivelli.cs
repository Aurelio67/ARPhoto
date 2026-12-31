using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>I livelli di regolazione selezionati: quali si possono cambiare, e i valori automatici presi da quello che hanno sotto</summary>
public static class RegolazioneLivelli
{
   //Quanto basta per un istogramma: oltre si riduce
   private const int LatoIstogramma = 1024;

   //Sotto questo tono un colore non si riconosce
   private const int Buio = 25;

   //Fino a questa differenza fra i canali un punto può essere un grigio con una dominante: più è colorato e meno conta. I toni agli estremi sono tagliati e non dicono niente
   private const int QuasiGrigio = 64, Estremo = 8;

   //Una fascia con meno di questa parte dei punti non basta per dire che c'è una dominante
   private const double PocoGrigio = 0.05;

   /// <summary>Posti dei livelli selezionati con una regolazione dello stesso tipo della più alta, anche se bloccati</summary>
   public static IReadOnlyList<int> Selezionate(StatoDocumento stato)
   {
      int[] posti = [.. stato.Selezionati.Where(i => stato.Livelli[i].Contenuto is RegolazioneLivello)];
      return posti.Length == 0 ? [] : [.. posti.Where(i => stato.Livelli[i].Contenuto!.GetType() == stato.Livelli[posti[^1]].Contenuto!.GetType())];
   }

   /// <summary>Riconosce il livello mentre cambia, anche fra le sue copie, che hanno lo stesso numero: conta quante ne ha sotto</summary>
   public static (long Id, int Copia) Chiave(StatoDocumento stato, int indice) => (stato.Livelli[indice].Id, stato.Livelli.Take(indice).Count(l => l.Id == stato.Livelli[indice].Id));

   /// <summary>Fra queste, quelle che non sono bloccate del tutto</summary>
   public static IReadOnlyList<int> Modificabili(StatoDocumento stato) => [.. Selezionate(stato).Where(i => !BlocchiLivelli.Vale(stato, i, BlocchiLivello.Tutto))];

   /// <summary>Le regolazioni selezionate che non sono bloccate del tutto, di ogni tipo: si possono sostituire con un'altra</summary>
   public static IReadOnlyList<int> Sostituibili(StatoDocumento stato) =>
      [.. stato.Selezionati.Where(i => stato.Livelli[i].Contenuto is RegolazioneLivello && !BlocchiLivelli.Vale(stato, i, BlocchiLivello.Tutto))];

   /// <summary>
   /// Le regolazioni indicate diventano di un altro tipo, con i valori di partenza; quelle che lo sono già restano come sono. Del livello non cambia altro: maschera, fusione,
   /// effetti, ritaglio, posto. Un nome dato da ARPhoto prende quello della regolazione nuova, uno scritto dall'utente resta
   /// </summary>
   /// <param name="automatico">Dice se il nome del livello è quello dato da ARPhoto a quella regolazione</param>
   /// <param name="modelloNome">Il nome di una regolazione nuova, con {0} al posto del numero</param>
   public static StatoDocumento Sostituisci(StatoDocumento stato, IReadOnlyCollection<int> indici, RegolazioneLivello nuova, Func<RegolazioneLivello, string, bool> automatico, string modelloNome) =>
      Converti(stato, indici, vecchia => vecchia.GetType() == nuova.GetType() ? vecchia : nuova, automatico, _ => modelloNome);

   /// <summary>Come <see cref="Sostituisci"/>, ma la regolazione nuova può prendere qualcosa da quella che c'era</summary>
   /// <param name="come">Che cosa diventa ognuna</param>
   public static StatoDocumento Converti(StatoDocumento stato, IReadOnlyCollection<int> indici, Func<RegolazioneLivello, RegolazioneLivello> come, Func<RegolazioneLivello, string, bool> automatico,
      Func<RegolazioneLivello, string> modelloNome)
   {
      //Dal basso, come se fossero nate in quest'ordine: i numeri dei nomi salgono con la pila
      foreach (int indice in indici.Order())
      {
         Livello prima = stato.Livelli[indice];
         if (prima.Contenuto is RegolazioneLivello vecchia && come(vecchia) is RegolazioneLivello nuova && nuova != vecchia)
         {
            string nome = vecchia.GetType() != nuova.GetType() && automatico(vecchia, prima.Nome) ? NuovoLivello.NomeProposto(stato, modelloNome(nuova)) : prima.Nome;
            stato = RiempimentoLivelli.Cambia(stato, [indice], nuova);
            stato = stato.ConLivelli([.. stato.Livelli.Select((l, i) => i == indice ? l with { Nome = nome } : l)]);
         }
      }

      return stato;
   }

   /// <summary>Ogni livello indicato prende i valori automatici per quello che ha sotto</summary>
   /// <param name="opzioni">Come si scelgono quelli dei livelli tonali e delle curve</param>
   /// <param name="toniDi">Da dove si prendono i toni sotto un livello, se qualcuno li ha già misurati</param>
   public static StatoDocumento Automatiche(StatoDocumento stato, IReadOnlyCollection<int> indici, OpzioniToni opzioni, Func<StatoDocumento, int, ToniSotto>? toniDi = null)
   {
      //Dal basso: una regolazione più alta guarda anche quello che ha fatto la più bassa
      foreach (int indice in indici.Order())
      {
         if (stato.Livelli[indice].Contenuto is LuminositaContrasto or LivelliTonali or CurveTonali or EsposizioneLuce or VividezzaColori or TonalitaColori { Colora: false } or BilanciamentoColore or BiancoENero or FiltroFotografico or MiscelatoreCanale or SogliaColori or MappaSfumatura or ColoreSelettivo or LuceImmagine or ColoreVividezza or ChiarezzaFoschia)
         {
            ToniSotto toni = (toniDi ?? Toni)(stato, indice);
            stato = RiempimentoLivelli.Cambia(stato, [indice], c => c switch
            {
               LuminositaContrasto valori => LuminositaContrasto.Automatica(toni.Grigi, valori.ModoPrecedente),
               LivelliTonali => ToniAutomatici.Di(toni, opzioni),
               CurveTonali => CurveTonali.Automatiche(toni, opzioni),
               EsposizioneLuce => EsposizioneLuce.Automatica(toni),
               VividezzaColori => VividezzaColori.Automatica(toni.Intensita),
               TonalitaColori => TonalitaColori.Automatica(toni.Intensita),
               BilanciamentoColore valori => BilanciamentoColore.Automatica(toni.QuasiGrigi, valori.MantieniLuminosita),
               BiancoENero valori => BiancoENero.Automatica(toni.Colori, valori),
               FiltroFotografico valori => FiltroFotografico.Automatica(toni.QuasiGrigi, valori),
               MiscelatoreCanale valori => MiscelatoreCanale.Automatica(toni, valori),
               SogliaColori valori => SogliaColori.Automatica(toni.Grigi) ?? valori,
               MappaSfumatura valori => valori.Automatica(toni.Grigi),
               ColoreSelettivo valori => ColoreSelettivo.Automatica(toni.QuasiGrigi, valori),
               LuceImmagine => LuceImmagine.Automatica(toni.Grigi),
               ColoreVividezza valori => ColoreVividezza.Automatica(toni.QuasiGrigi, toni.Intensita, valori),
               ChiarezzaFoschia => ChiarezzaFoschia.Automatica(toni.Grigi),
               _ => c
            });
         }
      }

      return stato;
   }

   /// <summary>I toni di quello che il livello ha sotto, dove la sua maschera lascia vedere</summary>
   public static ToniSotto Toni(StatoDocumento stato, int indice)
   {
      const int Quanti = ToniCanale.Toni;
      double scala = Math.Min(1, (double)LatoIstogramma / Math.Max(stato.Larghezza, stato.Altezza));
      using SKBitmap sotto = StatoDocumento.NuovaBitmap(Math.Max(1, (int)(stato.Larghezza * scala)), Math.Max(1, (int)(stato.Altezza * scala)));
      if (scala < 1)
      {
         Fusione.Riduci(Sotto(stato, indice), sotto);
      }
      else
      {
         Fusione.Componi(Sotto(stato, indice), sotto);
      }

      MascheraLivello? maschera = MascheraLivelli.Attiva(stato.Livelli[indice]);
      SKBitmap? grigi = maschera?.Visti;
      double[] istogramma = new double[Quanti], intensita = new double[Quanti];
      double[][] canali = [new double[Quanti], new double[Quanti], new double[Quanti]], somme = [new double[Quanti], new double[Quanti], new double[Quanti]];
      double[] grigiastri = new double[3 * 4], colore = new double[3], colori = new double[ToniSotto.QuantiColori];
      double visti = 0;
      ReadOnlySpan<byte> pixel = sotto.GetPixelSpan(), velo = grigi is null ? default : grigi.GetPixelSpan();
      for (int y = 0; y < sotto.Height; y++)
      {
         for (int x = 0; x < sotto.Width; x++)
         {
            ReadOnlySpan<byte> punto = pixel.Slice((y * sotto.RowBytes) + (x * 4), 4);
            if (punto[3] == 0)
            {
               continue;
            }

            double peso = punto[3];
            if (grigi is not null)
            {
               byte grigio = velo[(y * grigi.Height / sotto.Height * grigi.RowBytes) + (x * grigi.Width / sotto.Width)];
               peso *= maschera!.Densi is byte[] densi ? densi[grigio] : grigio;
            }

            //I colori sono premoltiplicati
            double tono = ((0.3 * punto[2]) + (0.59 * punto[1]) + (0.11 * punto[0])) * (Quanti - 1) / punto[3];
            int grigioTondo = (int)Math.Clamp(Math.Round(tono), 0, Quanti - 1);
            istogramma[grigioTondo] += peso;
            int alto = Math.Max(punto[0], Math.Max(punto[1], punto[2])), basso = Math.Min(punto[0], Math.Min(punto[1], punto[2]));
            if (alto * (Quanti - 1) > Buio * punto[3])
            {
               intensita[(int)Math.Round((1 - Math.Pow(basso / (double)alto, EsposizioneLuce.Curva)) * (Quanti - 1))] += peso;
            }

            for (int c = 0; c < canali.Length; c++)
            {
               int valore = Math.Min(((punto[2 - c] * (Quanti - 1)) + (punto[3] / 2)) / punto[3], Quanti - 1);
               canali[c][valore] += peso;
               somme[c][grigioTondo] += peso * valore;
               colore[c] = valore;
            }

            visti += peso;
            colori[ToniSotto.PostoDi((int)colore[0], (int)colore[1], (int)colore[2])] += peso;
            double scarto = Math.Max(colore[0], Math.Max(colore[1], colore[2])) - Math.Min(colore[0], Math.Min(colore[1], colore[2]));
            if (scarto < QuasiGrigio && grigioTondo is >= Estremo and < Quanti - Estremo)
            {
               int fascia = grigioTondo * 3 / Quanti * 4;
               double conta = peso * (1 - (scarto / QuasiGrigio));
               for (int c = 0; c < colore.Length; c++)
               {
                  grigiastri[fascia + c] += conta * colore[c];
               }

               grigiastri[fascia + 3] += conta;
            }
         }
      }

      return new(istogramma, canali, somme) { Intensita = intensita, Colori = colori, QuasiGrigi = [.. Enumerable.Range(0, 3).Select(f => Medio(grigiastri.AsSpan(f * 4, 4), visti))] };

      static SKColor? Medio(ReadOnlySpan<double> s, double tutti) =>
         s[3] > tutti * PocoGrigio ? new SKColor((byte)Math.Round(s[0] / s[3]), (byte)Math.Round(s[1] / s[3]), (byte)Math.Round(s[2] / s[3])) : null;
   }

   /// <summary>L'immagine sotto il livello, a grandezza piena: da qui i contagocce prendono i colori, com'erano prima della regolazione. La libera chi la chiede</summary>
   public static SKBitmap ImmagineSotto(StatoDocumento stato, int indice)
   {
      SKBitmap immagine = StatoDocumento.NuovaBitmap(stato.Larghezza, stato.Altezza);
      Fusione.Componi(Sotto(stato, indice), immagine);
      return immagine;
   }

   /// <summary>Due stati in cui il livello, che può avere valori diversi, ha sotto le stesse cose: i toni non cambiano</summary>
   public static bool StessiToni(StatoDocumento uno, StatoDocumento altro, int indice)
   {
      if (uno == altro)
      {
         return true;
      }

      if (uno.Livelli.Count != altro.Livelli.Count || uno.Larghezza != altro.Larghezza || uno.Altezza != altro.Altezza || indice >= uno.Livelli.Count)
      {
         return false;
      }

      Livello qui = uno.Livelli[indice], la = altro.Livelli[indice];
      return qui.Id == la.Id && qui.Maschera == la.Maschera && qui.Ritaglio == la.Ritaglio && qui.Profondita == la.Profondita
         && Enumerable.Range(0, uno.Livelli.Count).All(i => i == indice || ReferenceEquals(uno.Livelli[i], altro.Livelli[i]));
   }

   private static IReadOnlyList<Livello> Sotto(StatoDocumento stato, int indice) => Sotto(stato.Livelli, indice);

   /// <summary>La pila com'è appena sotto un livello, con i gruppi che lo contengono. Dentro un gruppo che si unisce da solo conta solo il suo contenuto, e di un livello ritagliato solo il suo fondo con i ritagliati più bassi, a meno che il fondo sia una regolazione</summary>
   internal static IReadOnlyList<Livello> Sotto(IReadOnlyList<Livello> livelli, int indice)
   {
      //Il gruppo sta sopra il suo contenuto, ed è meno profondo
      List<int> contenitori = [];
      for (int i = indice + 1, profondita = livelli[indice].Profondita; i < livelli.Count && profondita > 0; i++)
      {
         if (livelli[i].Profondita < profondita)
         {
            contenitori.Add(i);
            profondita = livelli[i].Profondita;
         }
      }

      int da = 0, fondo = indice;
      if (livelli[indice].Ritaglio)
      {
         while (fondo > 0 && (livelli[fondo].Ritaglio || livelli[fondo].Profondita != livelli[indice].Profondita))
         {
            fondo--;
         }
      }

      //Una regolazione che fa da fondo non ha pixel suoi: il ritaglio non toglie niente a quello che c'è sotto
      if (fondo != indice && livelli[fondo].Contenuto is not RegolazioneLivello)
      {
         da = GruppiLivelli.Inizio(livelli, fondo);
      }
      else if (contenitori.FindIndex(i => livelli[i].Metodo != MetodoFusione.Attraversa) is >= 0 and int chiuso)
      {
         da = GruppiLivelli.Inizio(livelli, contenitori[chiuso]);
      }

      return [.. livelli.Take(indice).Skip(da), .. contenitori.Select(i =>
         livelli[i] with { Visibile = true, Opacita = 1, Riempimento = 1, Maschera = null, Effetti = EffettiLivello.Nessuno, Avanzata = FusioneAvanzata.Predefinita })];
   }
}
