using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Livello › Maschera di livello. I comandi lavorano su tutti i livelli selezionati che possono; anche un gruppo ha la sua maschera, che vale per tutto quello che contiene.
/// Chi è bloccato del tutto tiene la maschera che ha: si può solo disattivare o scollegare
/// </summary>
public static class MascheraLivelli
{
   private static readonly ConditionalWeakTable<SKBitmap, object> _pieni = [];

   /// <summary>La maschera nasconde davvero qualcosa: c'è e non è disattivata</summary>
   public static MascheraLivello? Attiva(Livello livello) => livello.Maschera is { Disattivata: false } maschera ? maschera : null;

   /// <summary>
   /// Il riquadro di quello che la maschera lascia vedere almeno per metà, per chi si misura su di lei: conta com'è, senza densità e sfumatura.
   /// Null se non c'è un bordo: manca, è disattivata, nasconde tutto o lascia vedere quello che è oltre il quadro
   /// </summary>
   internal static SKRectI? Visibile(MascheraLivello? maschera) => maschera is { Disattivata: false, Fuori: 0 } ? StesaSfumatura.Riquadro(maschera.Pixel) : null;

   #region Aggiungere

   /// <summary>
   /// Posti dei livelli selezionati che possono avere una maschera nuova di quel tipo: non ne hanno già una e non sono bloccati del tutto.
   /// Da trasparenza serve un livello con parti trasparenti
   /// </summary>
   public static IReadOnlyList<int> Aggiungibili(StatoDocumento stato, TipoMaschera tipo) => [.. stato.Selezionati.Where(i =>
      stato.Livelli[i] is { Maschera: null } livello && !BlocchiLivelli.Vale(stato, i, BlocchiLivello.Tutto)
      && (tipo != TipoMaschera.DaTrasparenza || (livello is { Gruppo: false, Sfondo: false, Contenuto: null } && !Pieno(livello.Pixel))))];

   /// <summary>Aggiunge la maschera ai livelli selezionati. Lo Sfondo non può averne: diventa un livello con il nome indicato</summary>
   public static StatoDocumento Aggiungi(StatoDocumento stato, TipoMaschera tipo, string nomeSfondo) => Cambia(stato, Aggiungibili(stato, tipo), livello =>
   {
      if (tipo == TipoMaschera.DaTrasparenza)
      {
         (SKBitmap pixel, SKBitmap maschera) = Separa(livello.Pixel);
         return livello with { Pixel = pixel, Maschera = new MascheraLivello(maschera, 0) };
      }

      MascheraLivello nuova = MascheraLivello.Uniforme(stato.Larghezza, stato.Altezza, tipo == TipoMaschera.MostraTutto ? (byte)255 : (byte)0);
      return (livello.Sfondo ? DaSfondo(livello, nomeSfondo) : livello) with { Maschera = nuova };
   });

   private static Livello DaSfondo(Livello livello, string nome) => livello with { Nome = nome, Sfondo = false };

   #endregion

   #region Togliere e applicare

   /// <summary>Posti dei livelli selezionati che hanno una maschera</summary>
   public static IReadOnlyList<int> ConMaschera(StatoDocumento stato) => [.. stato.Selezionati.Where(i => stato.Livelli[i].Maschera is not null)];

   /// <summary>Fra questi, quelli a cui si può togliere: non sono bloccati del tutto</summary>
   public static IReadOnlyList<int> Eliminabili(StatoDocumento stato) => [.. ConMaschera(stato).Where(i => !BlocchiLivelli.Vale(stato, i, BlocchiLivello.Tutto))];

   /// <summary>Fra questi, quelli a cui si può applicare: un gruppo e un livello di riempimento non hanno pixel in cui metterla</summary>
   public static IReadOnlyList<int> Applicabili(StatoDocumento stato) => [.. Eliminabili(stato).Where(i => stato.Livelli[i] is { Gruppo: false, Contenuto: null })];

   /// <summary>Toglie la maschera: il livello torna a vedersi per intero</summary>
   public static StatoDocumento Elimina(StatoDocumento stato, IReadOnlyCollection<int> indici) => Cambia(stato, indici, l => l with { Maschera = null });

   /// <summary>Quello che la maschera nasconde, con la sua densità e la sua sfumatura, si cancella dai pixel, anche se era disattivata, e la maschera sparisce</summary>
   public static StatoDocumento Applica(StatoDocumento stato, IReadOnlyCollection<int> indici) => Cambia(stato, indici, Applicata);

   internal static Livello Applicata(Livello livello) => livello.Maschera is null ? livello : livello with { Pixel = Moltiplica(livello.Pixel, livello.Maschera), Maschera = null };

   #endregion

   #region Disattivare e scollegare

   /// <summary>Le maschere dei livelli selezionati si disattivano se ce n'è una attiva, altrimenti si attivano</summary>
   public static bool DaDisattivare(StatoDocumento stato) => stato.HaSelezionato(l => l.Maschera is { Disattivata: false });

   /// <summary>Le maschere dei livelli selezionati si scollegano se ce n'è una collegata, altrimenti si collegano</summary>
   public static bool DaScollegare(StatoDocumento stato) => stato.HaSelezionato(l => l.Maschera is { Scollegata: false });

   public static StatoDocumento Disattiva(StatoDocumento stato, IReadOnlyCollection<int> indici, bool disattivata) =>
      Cambia(stato, [.. indici.Where(i => stato.Livelli[i].Maschera?.Disattivata == !disattivata)], l => l with { Maschera = l.Maschera! with { Disattivata = disattivata } });

   public static StatoDocumento Scollega(StatoDocumento stato, IReadOnlyCollection<int> indici, bool scollegata) =>
      Cambia(stato, [.. indici.Where(i => stato.Livelli[i].Maschera?.Scollegata == !scollegata)], l => l with { Maschera = l.Maschera! with { Scollegata = scollegata } });

   #endregion

   #region Spostare fra i livelli

   /// <summary>La maschera di un livello può passare a un altro: chi la dà (se non è una copia) e chi la riceve non sono bloccati del tutto</summary>
   public static bool Spostabile(StatoDocumento stato, int da, int a, bool copia) => da != a && stato.Livelli[da].Maschera is not null
      && !BlocchiLivelli.Vale(stato, a, BlocchiLivello.Tutto) && (copia || !BlocchiLivelli.Vale(stato, da, BlocchiLivello.Tutto));

   /// <summary>
   /// La maschera passa a un altro livello, che diventa quello selezionato, al posto di quella che aveva; con <paramref name="copia"/> resta anche al primo,
   /// con <paramref name="inverti"/> arriva con i grigi rovesciati. Lo Sfondo che la riceve diventa un livello con il nome indicato
   /// </summary>
   public static StatoDocumento Sposta(StatoDocumento stato, int da, int a, bool copia, bool inverti, string nomeSfondo)
   {
      if (!Spostabile(stato, da, a, copia))
      {
         return stato;
      }

      MascheraLivello maschera = stato.Livelli[da].Maschera!;
      if (inverti)
      {
         maschera = Rovesciata(maschera);
      }

      return stato.ConLivelli([.. stato.Livelli.Select((l, i) => i == a ? RiempimentoLivelli.Rimisurato(stato, l, (l.Sfondo ? DaSfondo(l, nomeSfondo) : l) with { Maschera = maschera })
         : i == da && !copia ? RiempimentoLivelli.Rimisurato(stato, l, l with { Maschera = null }) : l)], a);
   }

   #endregion

   #region Pixel

   /// <summary>La maschera per l'altro documento: spostata come il livello, con il suo grigio dove prima non c'era il quadro</summary>
   internal static MascheraLivello? In(MascheraLivello? maschera, int larghezza, int altezza, int x, int y)
   {
      if (maschera is null)
      {
         return null;
      }

      SKBitmap pixel = MascheraLivello.NuovaBitmap(larghezza, altezza, maschera.Fuori);
      using SKCanvas tela = new(pixel);
      using SKPaint copia = new() { BlendMode = SKBlendMode.Src };
      tela.DrawBitmap(maschera.Pixel, x, y, copia);
      return maschera.ConPixel(pixel, maschera.Fuori);
   }

   /// <summary>Il livello è pieno: nemmeno un pixel trasparente o semitrasparente. La risposta si ricorda per ogni bitmap, che non cambia mai</summary>
   internal static bool Pieno(SKBitmap bitmap) => (bool)_pieni.GetValue(bitmap, b => Parallel.For(0, b.Height, (y, giro) =>
   {
      foreach (uint valore in Riga<uint>(b, y))
      {
         if (valore < 0xFF000000)
         {
            giro.Stop();
            return;
         }
      }
   }).IsCompleted);

   /// <summary>
   /// La maschera sul quadro: da sola, in grigio al posto dell'immagine, o con un colore che copre l'immagine già composta dove la maschera nasconde
   /// (l'alfa del colore è quanto copre dov'è nera)
   /// </summary>
   public static void Mostra(SKBitmap quadro, MascheraLivello maschera, SKColor? sopra)
   {
      byte[]? densi = maschera.Densi;
      _ = Parallel.For(0, Math.Min(quadro.Height, maschera.Visti.Height), y =>
      {
         Span<byte> a = Riga<byte>(quadro, y), grigi = Riga<byte>(maschera.Visti, y);
         for (int x = 0; x < Math.Min(grigi.Length, a.Length / 4); x++)
         {
            Span<byte> punto = a.Slice(x * 4, 4);
            byte grigio = densi?[grigi[x]] ?? grigi[x];
            if (sopra is not SKColor colore)
            {
               punto[..3].Fill(grigio);
               punto[3] = 255;
               continue;
            }

            int copre = Per(255 - grigio, colore.Alpha), resta = 255 - copre;
            punto[0] = (byte)Math.Min(255, Per(punto[0], resta) + Per(colore.Blue, copre));
            punto[1] = (byte)Math.Min(255, Per(punto[1], resta) + Per(colore.Green, copre));
            punto[2] = (byte)Math.Min(255, Per(punto[2], resta) + Per(colore.Red, copre));
            punto[3] = (byte)Math.Min(255, Per(punto[3], resta) + copre);
         }
      });
   }

   /// <summary>I livelli indicati cambiano; un riempimento che si misura sulla maschera la segue</summary>
   internal static StatoDocumento Cambia(StatoDocumento stato, IReadOnlyCollection<int> indici, Func<Livello, Livello> come) =>
      indici.Count == 0 ? stato : stato.ConLivelli([.. stato.Livelli.Select((l, i) => indici.Contains(i) ? RiempimentoLivelli.Rimisurato(stato, l, come(l)) : l)]);

   private static Span<T> Riga<T>(SKBitmap bitmap, int y) where T : struct =>
      MemoryMarshal.Cast<byte, T>(bitmap.GetPixelSpan().Slice(y * bitmap.RowBytes, bitmap.Width * bitmap.BytesPerPixel));

   private static byte Per(int valore, int per) => (byte)(((valore * per) + 127) / 255);

   //Con l'alfa premoltiplicato il grigio riduce allo stesso modo colori e alfa
   private static SKBitmap Moltiplica(SKBitmap pixel, MascheraLivello maschera)
   {
      byte[]? densi = maschera.Densi;
      SKBitmap risultato = StatoDocumento.NuovaBitmap(pixel.Width, pixel.Height);
      _ = Parallel.For(0, pixel.Height, y =>
      {
         Span<byte> da = Riga<byte>(pixel, y), a = Riga<byte>(risultato, y), grigi = Riga<byte>(maschera.Visti, y);
         for (int x = 0; x < grigi.Length; x++)
         {
            byte grigio = densi?[grigi[x]] ?? grigi[x];
            for (int c = x * 4; c < (x * 4) + 4; c++)
            {
               a[c] = Per(da[c], grigio);
            }
         }
      });
      return risultato;
   }

   //I pixel tornano pieni con il loro colore; dove non c'era niente il colore non si sa, e diventano bianchi
   private static (SKBitmap Pixel, SKBitmap Maschera) Separa(SKBitmap pixel)
   {
      SKBitmap maschera = MascheraLivello.NuovaBitmap(pixel.Width, pixel.Height, 0), pieni = StatoDocumento.NuovaBitmap(pixel.Width, pixel.Height);
      _ = Parallel.For(0, pixel.Height, y =>
      {
         Span<byte> da = Riga<byte>(pixel, y), a = Riga<byte>(pieni, y), grigi = Riga<byte>(maschera, y);
         for (int x = 0; x < grigi.Length; x++)
         {
            int p = x * 4, alfa = da[p + 3];
            grigi[x] = (byte)alfa;
            for (int c = p; c < p + 3; c++)
            {
               a[c] = alfa == 0 ? (byte)255 : (byte)Math.Min(255, ((da[c] * 255) + (alfa / 2)) / alfa);
            }

            a[p + 3] = 255;
         }
      });
      return (pieni, maschera);
   }

   /// <summary>I grigi rovesciati, anche quello oltre il quadro; densità e sfumatura restano</summary>
   internal static MascheraLivello Rovesciata(MascheraLivello maschera) => maschera.ConPixel(Rovescia(maschera.Pixel), (byte)(255 - maschera.Fuori));

   private static SKBitmap Rovescia(SKBitmap maschera)
   {
      SKBitmap rovescia = MascheraLivello.NuovaBitmap(maschera.Width, maschera.Height, 0);
      _ = Parallel.For(0, maschera.Height, y =>
      {
         Span<byte> da = Riga<byte>(maschera, y), a = Riga<byte>(rovescia, y);
         for (int x = 0; x < da.Length; x++)
         {
            a[x] = (byte)(255 - da[x]);
         }
      });
      return rovescia;
   }

   #endregion
}
