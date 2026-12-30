using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>Al posto dell'immagine, i punti che il nero o il bianco di un canale tagliano: si vedono solo mentre si prova</summary>
internal static class PuntiTagliati
{
   private static readonly byte[] _piena = [.. Enumerable.Repeat(byte.MaxValue, ToniCanale.Toni)];

   /// <summary>Ogni canale è acceso dove resta qualcosa: con il nero i punti persi sono scuri, con il bianco sono chiari. Con un canale solo gli altri non dicono niente</summary>
   /// <param name="limite">Il nero o il bianco del canale</param>
   /// <param name="tabella">Che cosa fa ogni canale da solo: con tutti insieme il taglio viene dopo</param>
   public static SKColorFilter Filtro(CanaleToni canale, PuntoToni punto, int limite, Func<CanaleToni, byte[]> tabella)
   {
      bool nero = punto == PuntoToni.Nero;
      return SKColorFilter.CreateTable(_piena, Uno(CanaleToni.Rosso), Uno(CanaleToni.Verde), Uno(CanaleToni.Blu));

      byte[] Uno(CanaleToni questo)
      {
         if (canale != CanaleToni.Rgb && canale != questo)
         {
            return [.. Enumerable.Repeat(nero ? byte.MaxValue : byte.MinValue, ToniCanale.Toni)];
         }

         byte[]? prima = canale == CanaleToni.Rgb ? tabella(questo) : null;
         return [.. Enumerable.Range(0, ToniCanale.Toni).Select(v => prima?[v] ?? v).Select(v => (nero ? v > limite : v >= limite) ? byte.MaxValue : byte.MinValue)];
      }
   }
}
