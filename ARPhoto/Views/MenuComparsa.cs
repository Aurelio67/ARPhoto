using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace ARPhoto.Views;

/// <summary>
/// Un menu aperto da una tendina dentro una finestra: Esc chiude solo lui, non anche la finestra, e le voci ci stanno sempre tutte
/// </summary>
public sealed class MenuComparsa : MenuFlyout
{
   protected override Control CreatePresenter() => new Presentatore(this) { ItemsSource = Items };

   //I tasti tornano a chi l'ha aperto: altrimenti andrebbero alla finestra, e un altro Esc chiuderebbe lei invece della tendina
   protected override void OnClosed()
   {
      Control? daDove = Target;
      base.OnClosed();
      if (daDove is { IsEffectivelyVisible: true } && TopLevel.GetTopLevel(daDove) is not null)
      {
         _ = daDove.Focus();
      }
   }

   private sealed class Presentatore(MenuComparsa menu) : MenuFlyoutPresenter
   {
      protected override Type StyleKeyOverride => typeof(MenuFlyoutPresenter);

      //L'altezza delle voci ha i decimali e la finestra del menu li perde: per meno di un punto comparirebbero le frecce per scorrere
      protected override Size MeasureOverride(Size availableSize)
      {
         Size misura = base.MeasureOverride(availableSize);
         return new Size(Math.Ceiling(misura.Width) + 1, Math.Ceiling(misura.Height) + 1);
      }

      protected override void OnKeyDown(KeyEventArgs e)
      {
         if (e.Key == Key.Escape)
         {
            menu.Hide();
            e.Handled = true;
            return;
         }

         base.OnKeyDown(e);
      }
   }
}
