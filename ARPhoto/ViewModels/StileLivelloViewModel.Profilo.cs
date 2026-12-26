using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;

namespace ARPhoto.ViewModels;

/// <summary>
/// La pagina Contorno, sotto Smusso ed effetto rilievo: la forma dello spigolo. È una parte dello smusso, e senza di lui non fa niente;
/// la curva e l'anti-alias si scelgono con i controlli delle altre pagine
/// </summary>
public sealed partial class StileLivelloViewModel
{
   public bool PaginaProfilo => Pagina == VoceProfilo;

   /// <summary>Con lo smusso o il contorno spenti le scelte della pagina non si vedrebbero</summary>
   public bool ProfiloAcceso => Smusso is { Acceso: true, Profilo.Acceso: true } && _opzioni.Effetti.Visibili;

   /// <summary>I pulsanti dei valori predefiniti: il contorno e la texture del rilievo si ricordano insieme allo smusso, dalla sua pagina</summary>
   public bool ConPredefiniti => !PaginaProfilo && !PaginaTrama;

   private ProfiloRilievo Profilo
   {
      get => Smusso.Profilo;
      set => Smusso = Smusso with { Profilo = value };
   }

   public double IntervalloProfilo
   {
      get => Profilo.Intervallo;
      set => Profilo = Profilo with { Intervallo = Intero(value, ProfiloRilievo.IntervalloMassimo) };
   }

   /// <summary>Quando il rilievo sta metà dentro e metà fuori la curva lo copre sempre tutto, e l'intervallo non cambia niente</summary>
   public bool IntervalloConta => Smusso.Stile switch
   {
      StileSmusso.Rilievo or StileSmusso.Cuscinetto => false,
      StileSmusso.Traccia => _opzioni.Effetti.DaDisegnare.OfType<Traccia>().Select(t => t.Posizione).Distinct().ToList() is [] or [not PosizioneTraccia.Centrata],
      _ => true
   };

   public string SuggerimentoIntervallo => IntervalloConta
      ? Lingua.Istanza.T("effetti.smusso.intervallo.descrizione", "La parte del rilievo su cui si stende il contorno, da 0 a 100: più è piccola, più la curva si raccoglie vicino al bordo · Nel campo: ↑ e ↓ cambiano di 1, con Shift di 10")
      : Lingua.Istanza.T("effetti.smusso.intervallo.nonConta", "Il rilievo sta metà dentro e metà fuori dal bordo: il contorno lo copre sempre tutto, e l'intervallo non cambia niente");

   /// <summary>Apre la pagina, che accende il contorno e lo smusso</summary>
   public void MostraProfilo()
   {
      _ = Rimetti(TipoEffetto.SmussoRilievo);
      Pagina = VoceProfilo;
   }

   //Il contorno sta sullo smusso: accendendolo si accende anche lui
   private void AccendiProfilo(bool acceso)
   {
      if (acceso || _opzioni.Effetti.Di(TipoEffetto.SmussoRilievo) is not null)
      {
         SmussoRilievo smusso = Smusso;
         Opzioni = _opzioni with
         {
            Effetti = Con(smusso with { Acceso = acceso || smusso.Acceso, Profilo = smusso.Profilo with { Acceso = acceso } }) with { Visibili = acceso || _opzioni.Effetti.Visibili }
         };
      }
   }
}
