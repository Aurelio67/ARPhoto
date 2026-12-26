using ARPhoto.Enums;
using ARPhoto.Modello;

namespace ARPhoto.ViewModels;

/// <summary>
/// La pagina Texture, sotto Smusso ed effetto rilievo: un pattern che diventa altezza. È una parte dello smusso, e senza di lui non fa niente;
/// il pattern, la scala e l'origine si scelgono con i controlli delle altre pagine
/// </summary>
public sealed partial class StileLivelloViewModel
{
   //Il cursore della profondità: a metà strada da ogni parte c'è il 100%, dove si lavora di solito
   private const double MetaTrama = 100;

   private VoceStile VoceTrama => Voci[4];

   public bool PaginaTrama => Pagina == VoceTrama;

   /// <summary>Con lo smusso o la texture spenti le scelte della pagina non si vedrebbero</summary>
   public bool TramaAccesa => Smusso is { Acceso: true, Trama.Accesa: true } && _opzioni.Effetti.Visibili;

   private TramaRilievo Trama
   {
      get => Smusso.Trama;
      set => Smusso = Smusso with { Trama = value };
   }

   public double ProfonditaTrama
   {
      get => Trama.Profondita;
      set
      {
         if (PaginaTrama)
         {
            Trama = Trama with { Profondita = ProfonditaSana(value) };
         }
      }
   }

   /// <summary>Da -200 a 200: ±100 è il ±100%, il resto della corsa arriva al massimo</summary>
   public double CursoreTrama
   {
      get => Math.Abs(Trama.Profondita) <= 100 ? Trama.Profondita
         : Math.Sign(Trama.Profondita) * (MetaTrama + ((Math.Abs(Trama.Profondita) - 100) * MetaTrama / (TramaRilievo.ProfonditaMassima - 100)));
      set
      {
         //Il cursore che si adegua a un numero scritto nel campo non lo cambia
         if (Math.Abs(value - CursoreTrama) >= 0.5)
         {
            ProfonditaTrama = Math.Abs(value) <= MetaTrama ? value
               : Math.Sign(value) * (100 + ((Math.Abs(value) - MetaTrama) * (TramaRilievo.ProfonditaMassima - 100) / MetaTrama));
         }
      }
   }

   public bool InvertiTrama
   {
      get => Trama.Inverti;
      set
      {
         if (PaginaTrama)
         {
            Trama = Trama with { Inverti = value };
         }
      }
   }

   /// <summary>Apre la pagina, che accende la texture e lo smusso</summary>
   public void MostraTrama() => Pagina = VoceTrama;

   //La texture sta sullo smusso: accendendola si accende anche lui
   private void AccendiTrama(bool accesa)
   {
      if (accesa || _opzioni.Effetti.Di(TipoEffetto.SmussoRilievo) is not null)
      {
         SmussoRilievo smusso = Smusso;
         Opzioni = _opzioni with
         {
            Effetti = _opzioni.Effetti.Con(smusso with { Acceso = accesa || smusso.Acceso, Trama = smusso.Trama with { Accesa = accesa } }) with { Visibili = accesa || _opzioni.Effetti.Visibili }
         };
      }
   }

   private static int ProfonditaSana(double valore) => (int)Math.Round(Math.Clamp(valore, -TramaRilievo.ProfonditaMassima, TramaRilievo.ProfonditaMassima));

   //Letta da un file che può essere stato cambiato a mano
   private static TramaRilievo TramaPredefinita(TramaRilievo? t) => t is null
      ? TramaRilievo.Nessuna
      : t with { Stesura = (t.Stesura ?? new()).Sana() with { Angolo = 0 }, Profondita = ProfonditaSana(t.Profondita) };
}
