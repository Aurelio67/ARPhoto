using ARPhoto.Enums;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using SkiaSharp;

namespace ARPhoto.ViewModels;

/// <summary>
/// La pagina della Finitura lucida. Il contorno e l'anti-alias sono quelli delle ombre e dei bagliori; l'angolo è suo, e non segue la luce globale.
/// Con la finestra aperta si può trascinare sul quadro: cambiano angolo e distanza
/// </summary>
public sealed partial class StileLivelloViewModel
{
   /// <summary>La Finitura lucida del livello, o i valori che avrebbe accendendola</summary>
   public Finitura Finitura
   {
      get => (Finitura)Valori(TipoEffetto.Finitura);
      private set => Cambia(value);
   }

   public MetodoFusione MetodoFinitura
   {
      get => Finitura.Metodo;
      set => Finitura = Finitura with { Metodo = value };
   }

   public double OpacitaFinitura
   {
      get => Math.Round(Finitura.Opacita * 100);
      set => Finitura = Finitura with { Opacita = Frazione(value) };
   }

   /// <summary>Fuori dal giro torna fra -179 e 180</summary>
   public int AngoloFinitura
   {
      get => Finitura.Angolo;
      set => Finitura = Finitura with { Angolo = LuceGlobale.Giro(value) };
   }

   public double DistanzaFinitura
   {
      get => Finitura.Distanza;
      set => Finitura = Finitura with { Distanza = Lontana(value) };
   }

   public double DimensioneFinitura
   {
      get => Finitura.Dimensione;
      set => Finitura = Finitura with { Dimensione = Intero(value, EffettoSfumato.DimensioneMassima) };
   }

   public bool InvertiFinitura
   {
      get => Finitura.Inverti;
      set => Finitura = Finitura with { Inverti = value };
   }

   private void InizioFinitura()
   {
      double radianti = Finitura.Angolo * Math.PI / 180;
      (_daX, _daY) = (-Finitura.Distanza * Math.Cos(radianti), Finitura.Distanza * Math.Sin(radianti));
   }

   private void TrascinaFinitura(double x, double y)
   {
      (int angolo, int distanza) = LuceGlobale.DaSpostamento(_daX + x, _daY + y);
      //Sul livello l'angolo non si può calcolare: resta quello di prima
      Finitura = Finitura with { Angolo = distanza == 0 ? Finitura.Angolo : angolo, Distanza = Lontana(distanza) };
   }

   private static int Lontana(double distanza) => Math.Max(Finitura.DistanzaMinima, Intero(distanza, Finitura.DistanzaMassima));

   private static Finitura FinituraPredefinita(ValoriFinitura? v) => v is null || !SKColor.TryParse(v.Colore, out SKColor colore)
      ? Finitura.Iniziale
      : new Finitura
      {
         Metodo = v.Metodo, Colore = colore.WithAlpha(255), Opacita = Frazione(v.Opacita), Angolo = LuceGlobale.Giro(v.Angolo), Distanza = Lontana(v.Distanza),
         Dimensione = Intero(v.Dimensione, EffettoSfumato.DimensioneMassima), Contorno = v.Contorno ?? Contorno.Lineare, AntiAlias = v.AntiAlias, Inverti = v.Inverti
      };
}
