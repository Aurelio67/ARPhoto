using System.Runtime.InteropServices;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Che cosa contiene un livello di riempimento: copre tutto il quadro e si può cambiare quando si vuole. I pixel del livello sono il suo disegno,
/// grande quanto il documento: chi compone, salva o mostra il livello legge quelli, come per ogni altro
/// </summary>
public abstract record RiempimentoLivello
{
   /// <summary>I pixel di un livello con quella maschera, in un documento di quella grandezza</summary>
   public SKBitmap Dipingi(int larghezza, int altezza, MascheraLivello? maschera) => Dipingi(larghezza, altezza, Misurato(larghezza, altezza, maschera));

   /// <summary>I pixel del livello, misurati su quel riquadro</summary>
   public abstract SKBitmap Dipingi(int larghezza, int altezza, SKRectI su);

   /// <summary>Su che cosa si misura il contenuto: tutto il documento, se non dipende dalla maschera. Due maschere con lo stesso riquadro danno gli stessi pixel</summary>
   public virtual SKRectI Misurato(int larghezza, int altezza, MascheraLivello? maschera) => SKRectI.Create(larghezza, altezza);

   /// <summary>Lascia vedere quello che c'è sotto, in tutto o in parte: chi compone il livello allora lo tratta come se fosse pieno, e velato da un riempimento che cambia da un punto all'altro</summary>
   public virtual bool ConTrasparenza => false;

   /// <summary>Lo stesso contenuto dopo una rotazione o un riflesso di tutto il quadro</summary>
   public virtual RiempimentoLivello Girato(TipoRotazione tipo) => this;
}

/// <summary>Un colore solo, pieno</summary>
public sealed record TintaUnita(SKColor Colore) : RiempimentoLivello
{
   public override SKBitmap Dipingi(int larghezza, int altezza, SKRectI su)
   {
      SKBitmap pixel = StatoDocumento.NuovaBitmap(larghezza, altezza);
      pixel.Erase(Colore.WithAlpha(255));
      return pixel;
   }
}

/// <summary>Una sfumatura, stesa come quelle degli effetti ma con una scala più ampia (<see cref="StesuraSfumatura.ScalaMassimaRiempimento"/>)</summary>
public sealed record RiempimentoSfumatura(StesuraSfumatura Stesura) : RiempimentoLivello
{
   /// <summary>Allineata al livello, la parte che la maschera lascia vedere (<see cref="MascheraLivelli.Visibile"/>); altrimenti, o se non ha un bordo, tutto il documento</summary>
   public override SKRectI Misurato(int larghezza, int altezza, MascheraLivello? maschera) =>
      Stesura.AllineaLivello && MascheraLivelli.Visibile(maschera) is SKRectI visibile ? visibile : base.Misurato(larghezza, altezza, maschera);

   public override SKBitmap Dipingi(int larghezza, int altezza, SKRectI su)
   {
      SKBitmap pixel = StatoDocumento.NuovaBitmap(larghezza, altezza);
      StesaSfumatura stesa = new(Stesura, su);
      _ = Parallel.For(0, altezza, y => stesa.Riga(0, y, MemoryMarshal.Cast<byte, uint>(pixel.GetPixelSpan().Slice(y * pixel.RowBytes, larghezza * 4))));
      return pixel;
   }

   public override bool ConTrasparenza => RampaSfumatura.Di(Stesura.Gradiente, Stesura.Metodo).ConTrasparenza;

   public override RiempimentoLivello Girato(TipoRotazione tipo) => this with { Stesura = Stesura.Girata(tipo) };
}
