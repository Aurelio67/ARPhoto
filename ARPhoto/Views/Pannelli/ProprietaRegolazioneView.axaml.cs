using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Views.Pannelli;

/// <summary>I valori di un livello di regolazione nel pannello Proprietà, e i pulsanti che valgono per ogni regolazione. Lo stato precedente si vede finché si tiene premuto il suo pulsante</summary>
public partial class ProprietaRegolazioneView : UserControl
{
   public ProprietaRegolazioneView()
   {
      InitializeComponent();
      Luminosita.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      Contrasto.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      Vividezza.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      Saturazione.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      foreach (CampoNumericoView campo in new[] { LuceEsposizione, LuceContrasto, LuceLuci, LuceOmbre, LuceBianchi, LuceNeri })
      {
         campo.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      }

      Gradini.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      Morbidezza.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      Soglia.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      Toni.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      Toni.Pronti += pulsante => Pronti?.Invoke(pulsante);
      Curve.Pronti += pulsante => Pronti?.Invoke(pulsante);
      Esposizione.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      Esposizione.Pronti += pulsante => Pronti?.Invoke(pulsante);
      Tonalita.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      Tonalita.Pronti += pulsante => Pronti?.Invoke(pulsante);
      Bilanciamento.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      Bilanciamento.Pronti += pulsante => Pronti?.Invoke(pulsante);
      BiancoENero.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      BiancoENero.Pronti += pulsante => Pronti?.Invoke(pulsante);
      Filtro.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      Filtro.Pronti += pulsante => Pronti?.Invoke(pulsante);
      Miscelatore.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      Miscelatore.Pronti += pulsante => Pronti?.Invoke(pulsante);
      Selettivo.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      Selettivo.Pronti += pulsante => Pronti?.Invoke(pulsante);
      Colore.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      Colore.Pronti += pulsante => Pronti?.Invoke(pulsante);
      Chiarezza.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      Chiarezza.Pronti += pulsante => Pronti?.Invoke(pulsante);
      Grana.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      Grana.Pronti += pulsante => Pronti?.Invoke(pulsante);
      Ocio.Finito += (_, _) => Finito?.Invoke(this, EventArgs.Empty);
      Ocio.Pronti += pulsante => Pronti?.Invoke(pulsante);
      Ocio.Scelta += (pulsante, voci) => Scelta?.Invoke(pulsante, voci);
      Ricerca.Pronti += pulsante => Pronti?.Invoke(pulsante);
      //Il clic non dice i tasti: si guardano quando si preme e quando si lascia
      Auto.AddHandler(PointerReleasedEvent, (_, e) => _alt = e.KeyModifiers.HasFlag(KeyModifiers.Alt), RoutingStrategies.Tunnel);
      //Il pulsante si prende i clic: si ascolta prima di lui
      Precedente.AddHandler(PointerPressedEvent, (_, e) => Mostra(e.GetCurrentPoint(this).Properties.IsLeftButtonPressed), RoutingStrategies.Tunnel);
      Precedente.AddHandler(PointerReleasedEvent, (_, _) => Mostra(false), RoutingStrategies.Tunnel);
      Precedente.PointerCaptureLost += (_, _) => Mostra(false);
      //Anche da tastiera
      Precedente.AddHandler(KeyDownEvent, (_, e) => { if (e.Key == Key.Space) { Mostra(true); } }, RoutingStrategies.Tunnel);
      Precedente.AddHandler(KeyUpEvent, (_, e) => { if (e.Key == Key.Space) { Mostra(false); } }, RoutingStrategies.Tunnel);
      Precedente.LostFocus += (_, _) => Mostra(false);
   }

   /// <summary>Finito di scrivere in un campo: il fuoco va reso al pannello</summary>
   public event EventHandler? Finito;

   /// <summary>Si è premuto ☰: il menu lo apre il pannello</summary>
   public event Action<Control>? Menu;

   /// <summary>Si è premuto l'elenco dei valori pronti: il menu lo apre il pannello</summary>
   public event Action<Control>? Pronti;

   /// <summary>Si è premuta una scelta con un menu suo: lo apre il pannello</summary>
   public event Action<Control, IReadOnlyList<ARPhoto.ViewModels.VoceMenu>>? Scelta;

   private bool _alt;

   /// <summary>Con Alt, prima come si scelgono i valori</summary>
   private void Auto_Click(object? sender, RoutedEventArgs e)
   {
      (DataContext as ProprietaRegolazioneViewModel)?.Auto(conOpzioni: _alt);
      _alt = false;
   }

   private bool _mostrato;

   private void Mostra(bool si)
   {
      if (si != _mostrato && DataContext is ProprietaRegolazioneViewModel vm)
      {
         _mostrato = si;
         vm.MostraPrecedente(si);
      }
   }

   private void Menu_Click(object? sender, RoutedEventArgs e)
   {
      if (sender is Control pulsante)
      {
         Menu?.Invoke(pulsante);
      }
   }
}
