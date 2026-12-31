using System.Runtime.InteropServices;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Una tabella di colori, che non cambia mai: per ogni colore dice quale prende il suo posto. Si riconosce dall'identità, che viene dai byte del file, e i numeri si leggono solo quando servono
/// </summary>
/// <param name="nome">Il nome da mostrare</param>
/// <param name="formato">Da che file viene</param>
/// <param name="id">L'impronta dei byte del file o, per quelle incluse, il loro nome</param>
/// <param name="contenuto">I numeri</param>
/// <param name="file">I byte del file da cui viene</param>
public sealed class TabellaColori(string nome, FormatoTabella formato, string id, Func<ContenutoTabella> contenuto, Func<byte[]> file) : IEquatable<TabellaColori>
{
   private readonly Lazy<ContenutoTabella> _contenuto = new(contenuto);
   private readonly Lazy<byte[]> _file = new(file);
   private SKImage? _nodi, _curve;

   public string Nome => nome;

   public FormatoTabella Formato => formato;

   public string Id => id;

   public ContenutoTabella Contenuto => _contenuto.Value;

   /// <summary>I byte del file, com'era</summary>
   public byte[] File => _file.Value;

   /// <summary>Viene da un profilo colore</summary>
   public bool Profilo => formato is FormatoTabella.DeviceLink or FormatoTabella.Astratto;

   /// <summary>L'ordine dei colori si può cambiare: solo in un file cube i programmi non sono d'accordo su come si scrive</summary>
   public bool ConOrdine => formato == FormatoTabella.Cube && Contenuto.Lato > 0;

   /// <summary>Quanti punti per riga ha l'immagine dei nodi: una potenza di due, così il posto di un nodo si trova senza errori</summary>
   internal int Largo
   {
      get
      {
         int largo = 1;
         while (largo * (long)largo < Contenuto.Nodi.Length / ContenutoTabella.Canali)
         {
            largo *= 2;
         }

         return largo;
      }
   }

   /// <summary>I nodi uno dopo l'altro, a virgola mobile: un'immagine normale perderebbe i valori fuori da 0–1 e la precisione</summary>
   internal SKImage ImmagineNodi
   {
      get
      {
         lock (_contenuto)
         {
            if (_nodi is null)
            {
               float[] nodi = Contenuto.Nodi;
               int quanti = nodi.Length / ContenutoTabella.Canali, largo = Largo;
               _nodi = Immagine(largo, ((quanti - 1) / largo) + 1, i => i < quanti ? (nodi[i * 3], nodi[(i * 3) + 1], nodi[(i * 3) + 2]) : default);
            }

            return _nodi;
         }
      }
   }

   /// <summary>Le curve d'ingresso nella prima riga, quelle d'uscita nella seconda</summary>
   internal SKImage ImmagineCurve
   {
      get
      {
         lock (_contenuto)
         {
            const int Largo = ContenutoTabella.Passi + 1;
            float[][]?[] righe = [Contenuto.Ingresso, Contenuto.Uscita];
            return _curve ??= Immagine(Largo, righe.Length, i => righe[i / Largo] is float[][] c ? (c[0][i % Largo], c[1][i % Largo], c[2][i % Largo]) : default);
         }
      }
   }

   private static SKImage Immagine(int larga, int alta, Func<int, (float R, float G, float B)> colore)
   {
      float[] punti = new float[larga * alta * 4];
      _ = Parallel.For(0, alta, y =>
      {
         for (int i = y * larga; i < (y + 1) * larga; i++)
         {
            (punti[i * 4], punti[(i * 4) + 1], punti[(i * 4) + 2]) = colore(i);
            punti[(i * 4) + 3] = 1;
         }
      });
      SKImageInfo misure = new(larga, alta, SKColorType.RgbaF32, SKAlphaType.Opaque);
      GCHandle fermo = GCHandle.Alloc(punti, GCHandleType.Pinned);
      try
      {
         return SKImage.FromPixelCopy(misure, fermo.AddrOfPinnedObject(), misure.RowBytes);
      }
      finally
      {
         fermo.Free();
      }
   }

   public bool Equals(TabellaColori? altra) => altra is not null && altra.Id == Id;

   public override bool Equals(object? obj) => Equals(obj as TabellaColori);

   public override int GetHashCode() => Id.GetHashCode();

   public override string ToString() => Nome;
}
