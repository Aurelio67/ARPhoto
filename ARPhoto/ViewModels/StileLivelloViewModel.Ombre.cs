using Avalonia;
using Avalonia.Input;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using SkiaSharp;

namespace ARPhoto.ViewModels;

/// <summary>
/// La pagina dell'Ombra esterna e quella dell'Ombra interna: hanno le stesse voci. Con la luce globale l'angolo è quello del documento, e cambiandolo si spostano
/// anche le ombre degli altri livelli; con la finestra aperta l'ombra si può anche trascinare sul quadro
/// </summary>
public sealed partial class StileLivelloViewModel
{
   private double _daX, _daY;

   /// <summary>L'ombra della pagina, o i valori che avrebbe accendendola</summary>
   public Ombra Ombra
   {
      get => (Ombra)Valori(PaginaEffetto == TipoEffetto.OmbraInterna ? TipoEffetto.OmbraInterna : TipoEffetto.OmbraEsterna);
      private set => Cambia(value);
   }

   public string TitoloOmbra => VoceStile.Nome(Ombra.Tipo);

   public MetodoFusione MetodoOmbra
   {
      get => Ombra.Metodo;
      set => Ombra = Ombra with { Metodo = value };
   }

   public double OpacitaOmbra
   {
      get => Math.Round(Ombra.Opacita * 100);
      set => Ombra = Ombra with { Opacita = Frazione(value) };
   }

   /// <summary>Quello che si vede: della luce globale, se l'ombra la segue, o il suo. Fuori dal giro torna fra -179 e 180</summary>
   public int AngoloOmbra
   {
      get => Ombra.AngoloVisto;
      set => ConAngolo(Ombra, LuceGlobale.Giro(value));
   }

   public bool LuceOmbra
   {
      get => Ombra.UsaLuceGlobale;
      set => Ombra = Ombra with { UsaLuceGlobale = value };
   }

   public double DistanzaOmbra
   {
      get => Ombra.Distanza;
      set => Ombra = Ombra with { Distanza = Intero(value, Ombra.DistanzaMassima) };
   }

   /// <summary>Il cursore arriva alle distanze che servono di solito; oltre si scrive il numero</summary>
   public double CursoreDistanza
   {
      get => Math.Min(Ombra.Distanza, CorsaDistanza);
      set
      {
         if (value < CorsaDistanza || Ombra.Distanza < CorsaDistanza)
         {
            DistanzaOmbra = value;
         }
      }
   }

   public double CorsaDistanza => 300;

   public double EstensioneOmbra
   {
      get => Ombra.Estensione;
      set => Ombra = Ombra with { Estensione = Intero(value, 100) };
   }

   public string EtichettaEstensione => PaginaOmbraEsterna ? Lingua.Istanza.T("effetti.estensione", "Estensione:") : Lingua.Istanza.T("effetti.riduzione", "Riduzione:");

   public string SuggerimentoEstensione => PaginaOmbraEsterna
      ? Lingua.Istanza.T("effetti.estensione.descrizione", "Quanta parte della dimensione allarga la forma, invece di sfumarla: a 100 il bordo è netto")
      : Lingua.Istanza.T("effetti.riduzione.descrizione", "Quanta parte della dimensione fa avanzare l'ombra, invece di sfumarla: a 100 il bordo è netto");

   public double DimensioneOmbra
   {
      get => Ombra.Dimensione;
      set => Ombra = Ombra with { Dimensione = Intero(value, Ombra.DimensioneMassima) };
   }

   public double DisturboOmbra
   {
      get => Ombra.Disturbo;
      set => Ombra = Ombra with { Disturbo = Intero(value, 100) };
   }

   /// <summary>Solo per l'ombra esterna</summary>
   public bool ForaOmbra
   {
      get => Ombra is not OmbraEsterna { Fora: false };
      set
      {
         if (Ombra is OmbraEsterna ombra)
         {
            Ombra = ombra with { Fora = value };
         }
      }
   }

   /// <summary>Si comincia a trascinare l'ombra, la finitura lucida, la sfumatura o il pattern sul quadro; falso se la pagina non ha niente da spostare</summary>
   public bool InizioTrascinamento()
   {
      if (SfumaturaTrascinabile)
      {
         InizioSfumatura();
         return true;
      }

      if (PatternTrascinabile)
      {
         (_daX, _daY) = (Disposto.InizioX, Disposto.InizioY);
         return true;
      }

      if (PaginaFinitura)
      {
         InizioFinitura();
         return true;
      }

      if (!PaginaOmbra)
      {
         return false;
      }

      double radianti = Ombra.AngoloVisto * Math.PI / 180;
      (_daX, _daY) = (-Ombra.Distanza * Math.Cos(radianti), Ombra.Distanza * Math.Sin(radianti));
      return true;
   }

   /// <summary>L'ombra, la finitura lucida, la sfumatura o il pattern si sposta quanto il puntatore, in pixel del documento, da dov'era quando si è cominciato</summary>
   public void Trascina(double x, double y)
   {
      if (SfumaturaTrascinabile)
      {
         TrascinaSfumatura(x, y);
         return;
      }

      if (PatternTrascinabile)
      {
         TrascinaPattern(x, y);
         return;
      }

      if (PaginaFinitura)
      {
         TrascinaFinitura(x, y);
         return;
      }

      (int angolo, int distanza) = LuceGlobale.DaSpostamento(_daX + x, _daY + y);
      //Sul livello l'angolo non si può calcolare: resta quello di prima
      ConAngolo(Ombra with { Distanza = distanza }, distanza == 0 ? Ombra.AngoloVisto : angolo);
   }

   StandardCursorType? IScelteSulQuadro.Puntatore => Trascinabile ? StandardCursorType.SizeAll : null;

   bool IScelteSulQuadro.PremiQuadro(Point punto) => InizioTrascinamento();

   void IScelteSulQuadro.TrascinaQuadro(Point punto, Vector spostamento) => Trascina(spostamento.X, spostamento.Y);

   void IScelteSulQuadro.RilasciaQuadro()
   {
   }

   private void ConAngolo(Ombra ombra, int angolo)
   {
      if (ombra.Tipo != PaginaEffetto)
      {
         return;
      }

      if (!ombra.UsaLuceGlobale)
      {
         Cambia(ombra with { Angolo = angolo });
         return;
      }

      //La luce è una sola: la seguono anche le altre ombre di questo livello
      LuceGlobale luce = _opzioni.Luce with { Angolo = angolo };
      EffettiLivello effetti = Con(ombra);
      Opzioni = _opzioni with { Luce = luce, Effetti = effetti with { Elenco = [.. effetti.Elenco.Select(luce.Su)] } };
   }

   private static int Intero(double valore, int massimo) => (int)Math.Round(Math.Clamp(valore, 0, massimo));

   private ValoriOmbra? OmbraPersonale(TipoEffetto tipo) => tipo == TipoEffetto.OmbraInterna ? _impostazioni.OmbraInterna : _impostazioni.OmbraEsterna;

   private void ImpostaOmbra(ValoriOmbra? valori)
   {
      if (PaginaOmbraEsterna)
      {
         _impostazioni.OmbraEsterna = valori;
      }
      else
      {
         _impostazioni.OmbraInterna = valori;
      }
   }

   private Ombra OmbraPredefinita(TipoEffetto tipo)
   {
      Ombra ombra = tipo == TipoEffetto.OmbraInterna ? OmbraInterna.Iniziale : OmbraEsterna.Iniziale;
      if (OmbraPersonale(tipo) is not { } v || !SKColor.TryParse(v.Colore, out SKColor colore))
      {
         return ombra;
      }

      ombra = ombra with
      {
         Metodo = v.Metodo, Colore = colore.WithAlpha(255), Opacita = Frazione(v.Opacita), Angolo = LuceGlobale.Giro(v.Angolo), UsaLuceGlobale = v.UsaLuceGlobale,
         Distanza = Intero(v.Distanza, Ombra.DistanzaMassima), Estensione = Intero(v.Estensione, 100), Dimensione = Intero(v.Dimensione, Ombra.DimensioneMassima), Disturbo = Intero(v.Disturbo, 100),
         Contorno = v.Contorno ?? Contorno.Lineare, AntiAlias = v.AntiAlias
      };
      return ombra is OmbraEsterna esterna ? esterna with { Fora = v.Fora } : ombra;
   }
}
