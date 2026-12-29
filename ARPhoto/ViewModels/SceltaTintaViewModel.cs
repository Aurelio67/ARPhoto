using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using SkiaSharp;

namespace ARPhoto.ViewModels;

/// <summary>
/// La scelta del colore di un livello di riempimento: ogni colore passa da <paramref name="prova"/>, che lo mostra sul quadro.
/// Un clic sul quadro è il contagocce: prende il colore dell'immagine senza il riempimento, che altrimenti coprirebbe quello che si vuole prendere
/// </summary>
/// <param name="iniziale">Il colore da cui si parte</param>
/// <param name="impostazioni">Gli ultimi colori scelti</param>
/// <param name="prova">Mostra il colore sul quadro</param>
/// <param name="sotto">L'immagine senza il riempimento: si chiede solo se il contagocce serve, e la libera questa classe</param>
/// <param name="scopri">Vero = il quadro mostra l'immagine senza il riempimento, falso = torna il riempimento</param>
public sealed partial class SceltaTintaViewModel(SKColor iniziale, Impostazioni impostazioni, Action<SKColor> prova, Func<SKBitmap> sotto, Action<bool> scopri) : ObservableObject, IScelteSulQuadro, IDisposable
{
   private SKBitmap? _sotto;
   private SKColor _colore = iniziale;

   public string Titolo { get; init; } = Lingua.Istanza.T("colore.titolo", "Scegli un colore");

   public SKColor Scelto => _colore;

   public Color Iniziale { get; } = Schermo(iniziale);

   /// <summary>Il colore che si sta scegliendo</summary>
   public Color Colore
   {
      get => Schermo(_colore);
      set
      {
         SKColor nuovo = new(value.R, value.G, value.B);
         if (nuovo != _colore)
         {
            _colore = nuovo;
            OnPropertyChanged();
            prova(nuovo);
         }
      }
   }

   public IReadOnlyList<ColoreRecente> Recenti => ColoreRecente.Elenco(impostazioni);

   public bool ConRecenti => Recenti.Count > 0;

   public string? SuggerimentoCampioni { get; } = OpzioneElenco.NonRealizzata("window.panel.campioni");

   [RelayCommand]
   private void UsaRecente(ColoreRecente recente) => Colore = recente.Colore;

   #region Contagocce

   public StandardCursorType? Puntatore => StandardCursorType.Cross;

   public bool PremiQuadro(Point punto)
   {
      _sotto ??= sotto();
      scopri(true);
      Prendi(punto);
      return true;
   }

   public void TrascinaQuadro(Point punto, Vector spostamento) => Prendi(punto);

   public void RilasciaQuadro() => scopri(false);

   //Fuori dall'immagine, o dove è trasparente, non c'è un colore: resta quello di prima
   private void Prendi(Point punto)
   {
      int x = (int)Math.Floor(punto.X), y = (int)Math.Floor(punto.Y);
      if (_sotto is SKBitmap immagine && x >= 0 && y >= 0 && x < immagine.Width && y < immagine.Height && immagine.GetPixel(x, y) is { Alpha: > 0 } preso)
      {
         Colore = Schermo(preso);
      }
   }

   #endregion

   private static Color Schermo(SKColor c) => Color.FromRgb(c.Red, c.Green, c.Blue);

   public void Dispose()
   {
      _sotto?.Dispose();
      _sotto = null;
   }
}
