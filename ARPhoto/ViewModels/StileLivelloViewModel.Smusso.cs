using Avalonia.Media;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using SkiaSharp;

namespace ARPhoto.ViewModels;

/// <summary>
/// La pagina di Smusso ed effetto rilievo. Con la luce globale angolo e altezza sono quelli del documento, e cambiandoli si muovono anche gli altri effetti che la seguono.
/// Il contorno e l'anti-alias sono quelli delle altre pagine: qui dicono quanto è lucida la superficie
/// </summary>
public sealed partial class StileLivelloViewModel
{
   public bool PaginaSmusso => Pagina?.Tipo == TipoEffetto.SmussoRilievo;

   /// <summary>Lo smusso del livello, o i valori che avrebbe accendendolo</summary>
   public SmussoRilievo Smusso
   {
      get => (SmussoRilievo)Valori(TipoEffetto.SmussoRilievo);
      private set => Cambia(value);
   }

   /// <summary>Gli stili, nell'ordine dell'enum; l'ultimo lavora sulla traccia del livello</summary>
   public IReadOnlyList<string> StiliSmusso { get; } =
   [
      Lingua.Istanza.T("effetti.smusso.esterno", "Smusso esterno"),
      Lingua.Istanza.T("effetti.smusso.interno", "Smusso interno"),
      Lingua.Istanza.T("effetti.smusso.rilievo", "Rilievo"),
      Lingua.Istanza.T("effetti.smusso.cuscinetto", "Rilievo a cuscinetto"),
      Lingua.Istanza.T("effetti.smusso.traccia", "Rilievo traccia")
   ];

   /// <summary>Il rilievo della traccia, senza una traccia accesa, non ha dove stare: si dice, invece di lasciare un quadro che non cambia</summary>
   private string? NotaSmusso => PaginaEffetto == TipoEffetto.SmussoRilievo && Smusso is { Acceso: true, Stile: StileSmusso.Traccia } && !ConTraccia
      ? Lingua.Istanza.T("effetti.smusso.senzaTraccia", "Per vedere il rilievo accendi la Traccia nell'elenco a sinistra")
      : null;

   private bool ConTraccia => _opzioni.Effetti.Di(TipoEffetto.Traccia) is { Acceso: true };

   /// <summary>Accende lo smusso con lo stile Rilievo traccia, come scegliendolo dall'elenco</summary>
   public void ScegliRilievoTraccia()
   {
      Pagina = Voci.First(v => v.Tipo == TipoEffetto.SmussoRilievo);
      Smusso = Smusso with { Stile = StileSmusso.Traccia };
   }

   public int StileSmussoScelto
   {
      get => (int)Smusso.Stile;
      set
      {
         //L'elenco manda -1 mentre si chiude
         if (value >= 0)
         {
            Smusso = Smusso with { Stile = (StileSmusso)value };
         }
      }
   }

   /// <summary>Le tecniche, nell'ordine dell'enum</summary>
   public IReadOnlyList<string> TecnicheSmusso { get; } =
   [
      Lingua.Istanza.T("effetti.smusso.morbida", "Morbida"),
      Lingua.Istanza.T("effetti.smusso.scalpelloNetto", "Scalpello netto"),
      Lingua.Istanza.T("effetti.smusso.scalpelloMorbido", "Scalpello morbido")
   ];

   public int TecnicaSmussoScelta
   {
      get => (int)Smusso.Tecnica;
      set
      {
         if (value >= 0)
         {
            Smusso = Smusso with { Tecnica = (TecnicaSmusso)value };
         }
      }
   }

   public double ProfonditaSmusso
   {
      get => Smusso.Profondita;
      set => Smusso = Smusso with { Profondita = Profonda(value) };
   }

   /// <summary>La corsa del cursore, da 0 a 100: metà arriva al 100%, dove si lavora di solito, l'altra metà ai valori forti</summary>
   public double CursoreProfondita
   {
      get => Smusso.Profondita <= 100 ? Smusso.Profondita / 2.0 : 50 + ((Smusso.Profondita - 100) / 18.0);
      set
      {
         int nuova = Profonda(value <= 50 ? value * 2 : 100 + ((value - 50) * 18));
         //Il cursore ha meno posti dei valori: se è già al suo posto il numero scritto resta
         if (Math.Abs(value - CursoreProfondita) > 0.02)
         {
            ProfonditaSmusso = nuova;
         }
      }
   }

   /// <summary>Dei due pulsanti conta quello che si accende</summary>
   public bool SmussoSu
   {
      get => !Smusso.Giu;
      set
      {
         if (value)
         {
            Smusso = Smusso with { Giu = false };
         }
      }
   }

   public bool SmussoGiu
   {
      get => Smusso.Giu;
      set
      {
         if (value)
         {
            Smusso = Smusso with { Giu = true };
         }
      }
   }

   public double DimensioneSmusso
   {
      get => Smusso.Dimensione;
      set => Smusso = Smusso with { Dimensione = Intero(value, SmussoRilievo.DimensioneMassima) };
   }

   public double AttenuaSmusso
   {
      get => Smusso.Attenua;
      set => Smusso = Smusso with { Attenua = Intero(value, SmussoRilievo.AttenuaMassima) };
   }

   /// <summary>Quello che si vede: della luce globale, se lo smusso la segue, o il suo. Fuori dal giro torna fra -179 e 180</summary>
   public int AngoloSmusso
   {
      get => Smusso.LuceVista.Angolo;
      set => ConLuce(Smusso.LuceVista with { Angolo = LuceGlobale.Giro(value) });
   }

   /// <summary>Quanto è alta la luce, da 0 a 90</summary>
   public int AltezzaSmusso
   {
      get => Smusso.LuceVista.Altezza;
      set => ConLuce(Smusso.LuceVista with { Altezza = Math.Clamp(value, 0, LuceGlobale.AltezzaMassima) });
   }

   public bool LuceSmusso
   {
      get => Smusso.UsaLuceGlobale;
      set => Smusso = Smusso with { UsaLuceGlobale = value };
   }

   public MetodoFusione MetodoLuci
   {
      get => Smusso.Metodo;
      set => Smusso = Smusso with { Metodo = value };
   }

   public double OpacitaLuci
   {
      get => Math.Round(Smusso.Opacita * 100);
      set => Smusso = Smusso with { Opacita = Frazione(value) };
   }

   public MetodoFusione MetodoOmbre
   {
      get => Smusso.MetodoOmbre;
      set => Smusso = Smusso with { MetodoOmbre = value };
   }

   public double OpacitaOmbre
   {
      get => Math.Round(Smusso.OpacitaOmbre * 100);
      set => Smusso = Smusso with { OpacitaOmbre = Frazione(value) };
   }

   public IBrush TintaLuci => new SolidColorBrush(DiSkia(Smusso.ColoreLuci));

   public IBrush TintaOmbre => new SolidColorBrush(DiSkia(Smusso.ColoreOmbre));

   /// <summary>Il colore delle luci o delle ombre, come lo vuole la finestra di scelta</summary>
   public Color ColoreSmusso(bool ombre) => DiSkia(ombre ? Smusso.ColoreOmbre : Smusso.ColoreLuci);

   public void CambiaColoreSmusso(bool ombre, Color colore)
   {
      SKColor nuovo = new(colore.R, colore.G, colore.B);
      Smusso = ombre ? Smusso with { ColoreOmbre = nuovo } : Smusso with { ColoreLuci = nuovo };
   }

   private static Color DiSkia(SKColor colore) => Color.FromRgb(colore.Red, colore.Green, colore.Blue);

   private static int Profonda(double valore) => Math.Max(SmussoRilievo.ProfonditaMinima, Intero(valore, SmussoRilievo.ProfonditaMassima));

   private void ConLuce(LuceGlobale luce)
   {
      if (!PaginaSmusso)
      {
         return;
      }

      if (!Smusso.UsaLuceGlobale)
      {
         Smusso = Smusso with { Luce = luce };
         return;
      }

      //La luce è una sola: la seguono anche le ombre di questo livello
      EffettiLivello effetti = _opzioni.Effetti.Con(Smusso);
      Opzioni = _opzioni with { Luce = luce, Effetti = effetti with { Elenco = [.. effetti.Elenco.Select(luce.Su)] } };
   }

   private ValoriSmusso SmussoDaRicordare() => new()
   {
      Stile = Smusso.Stile, Tecnica = Smusso.Tecnica, Profondita = Smusso.Profondita, Giu = Smusso.Giu, Dimensione = Smusso.Dimensione, Attenua = Smusso.Attenua,
      Angolo = Smusso.Luce.Angolo, Altezza = Smusso.Luce.Altezza, UsaLuceGlobale = Smusso.UsaLuceGlobale, Contorno = Smusso.Contorno.SenzaCambiamenti ? null : Smusso.Contorno, AntiAlias = Smusso.AntiAlias,
      Profilo = Smusso.Profilo == ProfiloRilievo.Nessuno ? null : Smusso.Profilo,
      Trama = Smusso.Trama == TramaRilievo.Nessuna ? null : Smusso.Trama with { Stesura = Smusso.Trama.Stesura.DaCapo() },
      MetodoLuci = Smusso.Metodo, ColoreLuci = Codice(Smusso.ColoreLuci), OpacitaLuci = (int)OpacitaLuci,
      MetodoOmbre = Smusso.MetodoOmbre, ColoreOmbre = Codice(Smusso.ColoreOmbre), OpacitaOmbre = (int)OpacitaOmbre
   };

   private static SmussoRilievo SmussoPredefinito(ValoriSmusso? v) => v is null || !SKColor.TryParse(v.ColoreLuci, out SKColor luci) || !SKColor.TryParse(v.ColoreOmbre, out SKColor ombre)
      ? SmussoRilievo.Iniziale
      : new SmussoRilievo
      {
         Stile = v.Stile, Tecnica = v.Tecnica, Profondita = Profonda(v.Profondita), Giu = v.Giu, Dimensione = Intero(v.Dimensione, SmussoRilievo.DimensioneMassima), Attenua = Intero(v.Attenua, SmussoRilievo.AttenuaMassima),
         Luce = new(LuceGlobale.Giro(v.Angolo), Intero(v.Altezza, LuceGlobale.AltezzaMassima)), UsaLuceGlobale = v.UsaLuceGlobale, Contorno = v.Contorno ?? Contorno.Lineare, AntiAlias = v.AntiAlias,
         Profilo = v.Profilo is { } p ? p with { Contorno = p.Contorno ?? Contorno.Lineare, Intervallo = Intero(p.Intervallo, ProfiloRilievo.IntervalloMassimo) } : ProfiloRilievo.Nessuno,
         Trama = TramaPredefinita(v.Trama),
         Metodo = v.MetodoLuci, ColoreLuci = luci.WithAlpha(255), Opacita = Frazione(v.OpacitaLuci),
         MetodoOmbre = v.MetodoOmbre, ColoreOmbre = ombre.WithAlpha(255), OpacitaOmbre = Frazione(v.OpacitaOmbre)
      };
}
