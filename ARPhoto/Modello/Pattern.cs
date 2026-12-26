using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Un pattern: un disegno rettangolare che si ripete in tutte le direzioni. Non cambia mai, e due con gli stessi pixel sono uguali anche se hanno nomi diversi.
/// I colori non sono premoltiplicati: anche un punto trasparente ha il suo, che conta quando il disegno si ingrandisce o si riduce
/// </summary>
public sealed class Pattern : IEquatable<Pattern>
{
   /// <summary>Un disegno più grande non si accetta</summary>
   public const long PixelMassimi = 64L << 20;

   private readonly Lazy<Mattonella> _disegno;
   private readonly List<Mattonella> _ridotte = [];
   private string? _id;
   private Pattern? _grigio;

   /// <param name="colori">BGRA non premoltiplicati. I punti trasparenti prendono il colore di quelli vicini, così i bordi non hanno aloni</param>
   public Pattern(string nome, int larghezza, int altezza, uint[] colori) : this(nome, () => new(larghezza, altezza, colori))
   {
      if (larghezza < 1 || altezza < 1 || (long)larghezza * altezza != colori.Length)
      {
         throw new ArgumentException("I pixel non sono quelli delle misure", nameof(colori));
      }

      SenzaAloni(colori, larghezza, altezza);
   }

   /// <summary>Uno che si disegna, o si legge da un file, solo quando serve</summary>
   /// <param name="id">Se si conosce già</param>
   internal Pattern(string nome, Func<Mattonella> disegno, string? id = null)
   {
      Nome = nome;
      _disegno = new(disegno);
      _id = id;
   }

   private Pattern(string nome, Pattern stesso)
   {
      Nome = nome;
      _disegno = stesso._disegno;
      _ridotte = stesso._ridotte;
      _id = stesso._id;
   }

   /// <summary>Il nome che gli ha dato l'utente, o la chiave di uno di quelli inclusi (<see cref="PatternInclusi"/>); vuoto se non ne ha</summary>
   public string Nome { get; }

   public int Larghezza => Disegno.Larghezza;

   public int Altezza => Disegno.Altezza;

   public bool ConTrasparenza => Disegno.ConTrasparenza;

   /// <summary>Viene dai pixel: lo stesso disegno ha sempre lo stesso, in qualunque file finisca</summary>
   public string Id => _id ??= Identita(Disegno);

   internal Mattonella Disegno => _disegno.Value;

   public Pattern Con(string nome) => new(nome, this);

   /// <summary>Quanto è chiaro ogni punto, come un grigio senza trasparenza: un punto trasparente vale come bianco</summary>
   internal Pattern Grigio => _grigio ??= new(Nome, () => Disegno.Grigia());

   /// <summary>Il disegno dimezzato tante volte: ogni punto è la media di quattro. Una misura dispari prima si raddoppia, altrimenti la ripetizione avrebbe un salto</summary>
   internal Mattonella Ridotta(int volte)
   {
      if (volte == 0)
      {
         return Disegno;
      }

      lock (_ridotte)
      {
         while (_ridotte.Count < volte)
         {
            _ridotte.Add((_ridotte.Count == 0 ? Disegno : _ridotte[^1]).Dimezzata());
         }

         return _ridotte[volte - 1];
      }
   }

   /// <summary>Il disegno girato con tutto il quadro. Uno incluso non è più lui, e perde il nome</summary>
   public Pattern Girato(TipoRotazione tipo)
   {
      Mattonella da = Disegno;
      bool scambia = tipo is TipoRotazione.Orario90 or TipoRotazione.Antiorario90;
      int larghezza = scambia ? da.Altezza : da.Larghezza, altezza = scambia ? da.Larghezza : da.Altezza;
      uint[] colori = new uint[da.Colori.Length];
      for (int y = 0; y < altezza; y++)
      {
         for (int x = 0; x < larghezza; x++)
         {
            (int u, int v) = tipo switch
            {
               TipoRotazione.Ruota180 => (da.Larghezza - 1 - x, da.Altezza - 1 - y),
               TipoRotazione.Orario90 => (y, da.Altezza - 1 - x),
               TipoRotazione.Antiorario90 => (da.Larghezza - 1 - y, x),
               TipoRotazione.RiflettiOrizzontale => (da.Larghezza - 1 - x, y),
               _ => (x, da.Altezza - 1 - y)
            };
            colori[(y * larghezza) + x] = da.Colori[(v * da.Larghezza) + u];
         }
      }

      return new(PatternInclusi.Testo(Nome) is null ? Nome : string.Empty, larghezza, altezza, colori);
   }

   /// <summary>I pixel di un'immagine come pattern</summary>
   public static Pattern Da(string nome, SKBitmap immagine)
   {
      uint[] colori = new uint[immagine.Width * immagine.Height];
      GCHandle fermi = GCHandle.Alloc(colori, GCHandleType.Pinned);
      try
      {
         using SKPixmap pixel = immagine.PeekPixels();
         if (!pixel.ReadPixels(new SKImageInfo(immagine.Width, immagine.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul), fermi.AddrOfPinnedObject(), immagine.Width * 4))
         {
            throw new InvalidDataException("Pixel non leggibili");
         }
      }
      finally
      {
         fermi.Free();
      }

      return new(nome, immagine.Width, immagine.Height, colori);
   }

   public bool Equals(Pattern? altro) => altro is not null && (ReferenceEquals(this, altro) || ReferenceEquals(_disegno, altro._disegno) || Id == altro.Id);

   public override bool Equals(object? obj) => Equals(obj as Pattern);

   public override int GetHashCode() => Id.GetHashCode(StringComparison.Ordinal);

   private static string Identita(Mattonella disegno)
   {
      Span<byte> misure = stackalloc byte[8];
      BinaryPrimitives.WriteInt32LittleEndian(misure, disegno.Larghezza);
      BinaryPrimitives.WriteInt32LittleEndian(misure[4..], disegno.Altezza);
      using IncrementalHash impronta = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
      impronta.AppendData(misure);
      impronta.AppendData(MemoryMarshal.AsBytes(disegno.Colori.AsSpan()));
      return new Guid(impronta.GetHashAndReset().AsSpan(0, 16)).ToString();
   }

   //Dai punti che si vedono verso quelli trasparenti, un passo alla volta, passando anche da un bordo a quello opposto
   internal static void SenzaAloni(uint[] colori, int larghezza, int altezza)
   {
      Queue<int> bordo = new();
      bool[] fatto = new bool[colori.Length];
      for (int i = 0; i < colori.Length; i++)
      {
         if (colori[i] >> 24 > 0)
         {
            fatto[i] = true;
            bordo.Enqueue(i);
         }
      }

      if (bordo.Count == colori.Length)
      {
         return;
      }

      while (bordo.TryDequeue(out int i))
      {
         int x = i % larghezza, y = i / larghezza;
         ReadOnlySpan<int> vicini = [(y * larghezza) + ((x + 1) % larghezza), (y * larghezza) + ((x + larghezza - 1) % larghezza), ((y + 1) % altezza * larghezza) + x, ((y + altezza - 1) % altezza * larghezza) + x];
         foreach (int vicino in vicini)
         {
            if (!fatto[vicino])
            {
               fatto[vicino] = true;
               colori[vicino] = colori[i] & 0xFFFFFF;
               bordo.Enqueue(vicino);
            }
         }
      }
   }
}

/// <summary>I pixel di un pattern, BGRA non premoltiplicati, riga per riga</summary>
internal sealed class Mattonella(int larghezza, int altezza, uint[] colori)
{
   private uint[]? _premoltiplicati;
   private bool? _chiara;

   public int Larghezza { get; } = larghezza;

   public int Altezza { get; } = altezza;

   public uint[] Colori { get; } = colori;

   public bool ConTrasparenza { get; } = colori.AsSpan().ContainsAnyExceptInRange(0xFF000000, uint.MaxValue);

   /// <summary>Quello che si vede è quasi tutto chiaro: su un fondo chiaro sparirebbe</summary>
   public bool Chiara => _chiara ??= Colori.Sum(c => (double)(c >> 24) * ((((c >> 16) & 255) * 0.3) + (((c >> 8) & 255) * 0.59) + ((c & 255) * 0.11) - 190)) > 0;

   /// <summary>Gli stessi, come li vuole il disegno</summary>
   public uint[] Premoltiplicati => _premoltiplicati ??= ConTrasparenza ? [.. Colori.Select(Premoltiplica)] : Colori;

   public static uint Premoltiplica(uint colore)
   {
      int alfa = (int)(colore >> 24);
      return alfa == 255 ? colore : RampaSfumatura.Premoltiplica((int)((colore >> 16) & 255), (int)((colore >> 8) & 255), (int)(colore & 255), alfa);
   }

   public Mattonella Grigia() => new(Larghezza, Altezza, [.. Colori.Select(c =>
   {
      uint alfa = c >> 24;
      uint chiaro = (uint)((((c >> 16) & 255) * 0.3) + (((c >> 8) & 255) * 0.59) + ((c & 255) * 0.11) + 0.5);
      return 0xFF000000 | (((chiaro * alfa) + (255 * (255 - alfa)) + 127) / 255 * 0x010101);
   })]);

   public Mattonella Dimezzata()
   {
      int larghezza = Larghezza % 2 == 0 ? Larghezza / 2 : Larghezza, altezza = Altezza % 2 == 0 ? Altezza / 2 : Altezza;
      uint[] meta = new uint[larghezza * altezza];
      _ = Parallel.For(0, altezza, y =>
      {
         int sopra = y * 2 % Altezza * Larghezza, sotto = ((y * 2) + 1) % Altezza * Larghezza;
         for (int x = 0; x < larghezza; x++)
         {
            int prima = x * 2 % Larghezza, dopo = ((x * 2) + 1) % Larghezza;
            uint a = Colori[sopra + prima], b = Colori[sopra + dopo], c = Colori[sotto + prima], d = Colori[sotto + dopo], somma = 0;
            for (int canale = 0; canale < 32; canale += 8)
            {
               somma |= ((((a >> canale) & 255) + ((b >> canale) & 255) + ((c >> canale) & 255) + ((d >> canale) & 255) + 2) / 4) << canale;
            }

            meta[(y * larghezza) + x] = somma;
         }
      });
      return new(larghezza, altezza, meta);
   }
}
