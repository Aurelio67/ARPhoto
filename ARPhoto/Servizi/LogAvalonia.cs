using Avalonia.Logging;

namespace ARPhoto.Servizi;

/// <summary>
/// Porta nel log di Serilog gli avvisi e gli errori interni di Avalonia (binding, viste, rendering),
/// che altrimenti si vedono solo nel debugger
/// </summary>
public sealed class LogAvalonia : ILogSink
{
   public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Warning;

   public void Log(LogEventLevel level, string area, object? source, string messageTemplate) =>
      Scrivi(level, area, source, messageTemplate, []);

   public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues) =>
      Scrivi(level, area, source, messageTemplate, propertyValues);

   private static void Scrivi(LogEventLevel level, string area, object? source, string messageTemplate, object?[] propertyValues)
   {
      string modello = $"[Avalonia {area}] {messageTemplate} (origine {{Origine}})";
      object?[] valori = [.. propertyValues, source?.GetType().Name];
      if (level >= LogEventLevel.Error)
      {
         Serilog.Log.Error(modello, valori);
      }
      else
      {
         Serilog.Log.Warning(modello, valori);
      }
   }
}
