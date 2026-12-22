using Avalonia.Data;
using Avalonia.Markup.Xaml;

namespace ARPhoto.Localizzazione;

/// <summary>
/// Testo tradotto nello XAML: Text="{loc:T home.nuovo}". Si aggiorna da solo quando cambia la lingua.
/// </summary>
public sealed class TExtension(string chiave) : MarkupExtension
{
   public string Chiave { get; set; } = chiave;

   public override object ProvideValue(IServiceProvider serviceProvider) =>
      new ReflectionBinding($"[{Chiave}]") { Source = Lingua.Istanza, Mode = BindingMode.OneWay };
}
