using System.Buffers.Binary;
using System.Text;

namespace ARPhoto.Servizi;

/// <summary>Scrive un descrittore: voci con una chiave, un tipo e un valore</summary>
internal sealed class ScrittoreVoci(MemoryStream uscita)
{
   /// <summary>Il nome intero di una foratura, l'unico di quattro lettere</summary>
   public const string Profonda = "deep";

   public void U16(int valore) => uscita.Write([(byte)(valore >> 8), (byte)valore]);

   public void U32(int valore)
   {
      U16(valore >> 16);
      U16(valore & 0xFFFF);
   }

   public void Inizio(string classe, int voci, string nome = "")
   {
      Unicode(nome);
      Chiave(classe);
      U32(voci);
   }

   public void Oggetto(string chiave, string classe, int voci)
   {
      Tipo(chiave, "Objc"u8);
      Inizio(classe, voci);
   }

   /// <summary>Un oggetto dentro un elenco: non ha una chiave</summary>
   public void Voce(string classe, int voci, string nome = "")
   {
      uscita.Write("Objc"u8);
      Inizio(classe, voci, nome);
   }

   public void Elenco(string chiave, int quanti)
   {
      Tipo(chiave, "VlLs"u8);
      U32(quanti);
   }

   public void Interi(string chiave, int[] valori)
   {
      Elenco(chiave, valori.Length);
      foreach (int valore in valori)
      {
         uscita.Write("long"u8);
         U32(valore);
      }
   }

   public void Testo(string chiave, string testo)
   {
      Tipo(chiave, "TEXT"u8);
      Unicode(testo);
   }

   public void Scelta(string chiave, string tipo, string valore)
   {
      Tipo(chiave, "enum"u8);
      Chiave(tipo);
      Chiave(valore);
   }

   /// <summary>Le scelte di un elenco, tutte dello stesso tipo</summary>
   public void Scelte(string chiave, string tipo, IReadOnlyList<string> valori)
   {
      Elenco(chiave, valori.Count);
      foreach (string valore in valori)
      {
         uscita.Write("enum"u8);
         Chiave(tipo);
         Chiave(valore);
      }
   }

   /// <summary>Un riferimento a una scelta, per esempio a un canale</summary>
   public void Riferimento(string chiave, string tipo, string valore)
   {
      Tipo(chiave, "obj "u8);
      U32(1);
      uscita.Write("Enmr"u8);
      Unicode(string.Empty);
      Chiave(tipo);
      Chiave(tipo);
      Chiave(valore);
   }

   public void Vero(string chiave, bool valore)
   {
      Tipo(chiave, "bool"u8);
      uscita.WriteByte(valore ? (byte)1 : (byte)0);
   }

   public void Intero(string chiave, int valore)
   {
      Tipo(chiave, "long"u8);
      U32(valore);
   }

   public void Virgola(string chiave, double valore)
   {
      Tipo(chiave, "doub"u8);
      Doppio(valore);
   }

   public void Percento(string chiave, double valore)
   {
      Tipo(chiave, "UntF"u8);
      uscita.Write("#Prc"u8);
      Doppio(valore);
   }

   private void Tipo(string chiave, ReadOnlySpan<byte> tipo)
   {
      Chiave(chiave);
      uscita.Write(tipo);
   }

   //Un codice di quattro lettere non ha la lunghezza davanti; un nome intero che ne ha quattro sì, altrimenti chi legge non lo riconosce
   private void Chiave(string testo)
   {
      U32(testo.Length == 4 && testo != Profonda ? 0 : testo.Length);
      uscita.Write(Encoding.ASCII.GetBytes(testo));
   }

   public void Unicode(string testo)
   {
      U32(testo.Length + 1);
      uscita.Write(Encoding.BigEndianUnicode.GetBytes(testo + '\0'));
   }

   private void Doppio(double valore)
   {
      Span<byte> b = stackalloc byte[8];
      BinaryPrimitives.WriteDoubleBigEndian(b, valore);
      uscita.Write(b);
   }
}

/// <summary>Legge un descrittore, anche quello che non serve, per saltarlo. Se il file è rovinato: <see cref="InvalidDataException"/></summary>
internal ref struct LettoreVoci(ReadOnlySpan<byte> tutto)
{
   /// <summary>Quella dei descrittori che si conoscono</summary>
   public const int Versione = 16;

   /// <summary>Dove un oggetto letto tiene il nome della sua classe</summary>
   public const string Classe = "";

   private const int VociMassime = 10000;
   private const int ProfonditaMassima = 32;

   private ReadOnlySpan<byte> _resto = tutto;

   public ReadOnlySpan<byte> Prendi(int quanti)
   {
      if (quanti < 0 || quanti > _resto.Length)
      {
         throw new InvalidDataException("Il file finisce prima del previsto");
      }

      ReadOnlySpan<byte> presi = _resto[..quanti];
      _resto = _resto[quanti..];
      return presi;
   }

   public readonly int Restano => _resto.Length;

   public int U8() => Prendi(1)[0];

   public int U16() => BinaryPrimitives.ReadUInt16BigEndian(Prendi(2));

   public int U32() => BinaryPrimitives.ReadInt32BigEndian(Prendi(4));

   public Dictionary<string, object?> Oggetto(int profondita)
   {
      if (profondita > ProfonditaMassima)
      {
         throw new InvalidDataException("Troppi oggetti uno dentro l'altro");
      }

      _ = Unicode();
      string classe = Chiave();
      int voci = Quanti();
      Dictionary<string, object?> oggetto = new() { [Classe] = classe };
      for (int i = 0; i < voci; i++)
      {
         string chiave = Chiave();
         oggetto[chiave] = Valore(profondita + 1);
      }

      return oggetto;
   }

   //I numeri diventano tutti double, le scelte il loro nome; quello che non serve si legge e basta
   private object? Valore(int profondita)
   {
      string tipo = Encoding.ASCII.GetString(Prendi(4));
      switch (tipo)
      {
         case "Objc" or "GlbO":
            return Oggetto(profondita);
         case "VlLs":
            if (profondita > ProfonditaMassima)
            {
               throw new InvalidDataException("Troppi elenchi uno dentro l'altro");
            }

            int quanti = Quanti();
            List<object?> elenco = [];
            for (int i = 0; i < quanti; i++)
            {
               elenco.Add(Valore(profondita + 1));
            }

            return elenco;
         case "TEXT":
            return Unicode();
         case "enum":
            _ = Chiave();
            return Chiave();
         case "doub":
            return Doppio();
         case "UntF":
            _ = Prendi(4);
            return Doppio();
         case "long":
            return (double)U32();
         case "comp":
            return (double)BinaryPrimitives.ReadInt64BigEndian(Prendi(8));
         case "bool":
            return Prendi(1)[0] != 0;
         case "type" or "GlbC":
            _ = Unicode();
            return Chiave();
         case "obj ":
            return Riferimento();
         case "tdta" or "alis":
            _ = Prendi(U32());
            return null;
         default:
            throw new InvalidDataException("Voce sconosciuta: " + tipo);
      }
   }

   //A che cosa si riferisce una voce: basta l'ultima parte, per esempio quale canale
   private string Riferimento()
   {
      string ultimo = string.Empty;
      int parti = Quanti();
      for (int i = 0; i < parti; i++)
      {
         string forma = Encoding.ASCII.GetString(Prendi(4));
         if (forma is not ("Idnt" or "indx"))
         {
            _ = Unicode();
            ultimo = Chiave();
         }

         switch (forma)
         {
            case "Clss":
               break;
            case "Enmr":
               _ = Chiave();
               ultimo = Chiave();
               break;
            case "prop":
               ultimo = Chiave();
               break;
            case "name":
               ultimo = Unicode();
               break;
            case "Idnt" or "indx" or "rele":
               _ = U32();
               break;
            default:
               throw new InvalidDataException("Riferimento sconosciuto: " + forma);
         }
      }

      return ultimo;
   }

   private double Doppio() => BinaryPrimitives.ReadDoubleBigEndian(Prendi(8));

   private int Quanti()
   {
      int quanti = U32();
      return quanti is >= 0 and <= VociMassime ? quanti : throw new InvalidDataException("Troppe voci");
   }

   public string Unicode()
   {
      int caratteri = U32();
      return caratteri is >= 0 and <= 4096 ? Encoding.BigEndianUnicode.GetString(Prendi(caratteri * 2)).TrimEnd('\0') : throw new InvalidDataException("Testo troppo lungo");
   }

   private string Chiave()
   {
      int lunga = U32();
      return Encoding.ASCII.GetString(Prendi(lunga == 0 ? 4 : lunga));
   }
}
