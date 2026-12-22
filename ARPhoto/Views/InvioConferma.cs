using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace ARPhoto.Views;

/// <summary>
/// In ogni finestra con un pulsante predefinito, Invio lo preme anche con il fuoco su una casella o su una scelta, che altrimenti lo userebbero per cambiare.
/// Caselle e scelte si cambiano con la barra spaziatrice
/// </summary>
public static class InvioConferma
{
   /// <summary>Vale per tutta l'applicazione: si chiama una volta, all'avvio</summary>
   public static void Attiva()
   {
      InputElement.KeyDownEvent.AddClassHandler<CheckBox>(Premi, RoutingStrategies.Tunnel);
      InputElement.KeyDownEvent.AddClassHandler<RadioButton>(Premi, RoutingStrategies.Tunnel);
   }

   private static void Premi(Control controllo, KeyEventArgs e)
   {
      if (e is not { Key: Key.Enter, KeyModifiers: KeyModifiers.None } || TopLevel.GetTopLevel(controllo) is not Window finestra
         || !finestra.GetVisualDescendants().OfType<Button>().Any(b => b.IsDefault))
      {
         return;
      }

      e.Handled = true;

      //Lo stesso tasto, come se il fuoco fosse sulla finestra: il pulsante predefinito lo ascolta da lì, e da spento non fa niente
      finestra.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Source = finestra, Key = e.Key, PhysicalKey = e.PhysicalKey });
   }
}
