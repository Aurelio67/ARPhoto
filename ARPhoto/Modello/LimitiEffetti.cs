using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>Riporta i valori di un effetto letto da un file dove possono stare: può essere vecchio, o cambiato a mano</summary>
public static class LimitiEffetti
{
   public static EffettoLivello Sano(EffettoLivello effetto)
   {
      effetto = effetto with { Metodo = Metodo(effetto.Metodo), Opacita = Parte(effetto.Opacita) };
      return effetto switch
      {
         SovrapposizioneSfumatura s => s with { Stesura = Sana(s.Stesura) },
         SovrapposizionePattern p => p with { Stesura = Sana(p.Stesura) },
         Traccia t => t with
         {
            Dimensione = Math.Clamp(t.Dimensione, 1, Traccia.DimensioneMassima), Posizione = Scelta(t.Posizione), Riempimento = Scelta(t.Riempimento), Stesura = Sana(t.Stesura), Disegno = Sana(t.Disegno)
         },
         EffettoSfumato e => Sfumato(e with
         {
            Estensione = Math.Clamp(e.Estensione, 0, 100), Dimensione = Math.Clamp(e.Dimensione, 0, EffettoSfumato.DimensioneMassima), Disturbo = Math.Clamp(e.Disturbo, 0, 100), Contorno = e.Contorno ?? Contorno.Lineare
         }),
         SmussoRilievo r => r with
         {
            Stile = Scelta(r.Stile), Tecnica = Scelta(r.Tecnica), Profondita = Math.Clamp(r.Profondita, SmussoRilievo.ProfonditaMinima, SmussoRilievo.ProfonditaMassima),
            Dimensione = Math.Clamp(r.Dimensione, 0, SmussoRilievo.DimensioneMassima), Attenua = Math.Clamp(r.Attenua, 0, SmussoRilievo.AttenuaMassima),
            Luce = new(LuceGlobale.Giro(r.Luce.Angolo), Math.Clamp(r.Luce.Altezza, 0, LuceGlobale.AltezzaMassima)), Contorno = r.Contorno ?? Contorno.Lineare,
            MetodoOmbre = Metodo(r.MetodoOmbre), OpacitaOmbre = Parte(r.OpacitaOmbre),
            Profilo = r.Profilo is { Contorno: not null } profilo ? profilo with { Intervallo = Math.Clamp(profilo.Intervallo, 1, ProfiloRilievo.IntervalloMassimo) } : ProfiloRilievo.Nessuno,
            Trama = r.Trama is { Stesura: not null } trama
               ? trama with { Stesura = Sana(trama.Stesura) with { Angolo = 0 }, Profondita = Math.Clamp(trama.Profondita, -TramaRilievo.ProfonditaMassima, TramaRilievo.ProfonditaMassima) }
               : TramaRilievo.Nessuna
         },
         _ => effetto
      };
   }

   /// <summary>Una parte del tutto, da 0 a 1</summary>
   public static double Parte(double valore) => double.IsFinite(valore) ? Math.Clamp(valore, 0, 1) : 1;

   private static EffettoSfumato Sfumato(EffettoSfumato effetto) => effetto switch
   {
      Ombra o => o with { Angolo = LuceGlobale.Giro(o.Angolo), Distanza = Math.Clamp(o.Distanza, 0, Ombra.DistanzaMassima) },
      Finitura f => f with { Angolo = LuceGlobale.Giro(f.Angolo), Distanza = Math.Clamp(f.Distanza, Finitura.DistanzaMinima, Finitura.DistanzaMassima) },
      BaglioreInterno b => Bagliore(b) with { Origine = Scelta(b.Origine) },
      BaglioreEsterno b => Bagliore(b),
      _ => effetto
   };

   private static T Bagliore<T>(T bagliore) where T : Bagliore => bagliore with
   {
      Tecnica = Scelta(bagliore.Tecnica), Intervallo = Math.Clamp(bagliore.Intervallo, Modello.Bagliore.IntervalloMinimo, 100), Variazione = Math.Clamp(bagliore.Variazione, 0, 100),
      Gradiente = bagliore.Gradiente ?? GradientiInclusi.DiBagliore, MetodoColori = Scelta(bagliore.MetodoColori)
   };

   //Il posto di partenza resta: fa parte del disegno
   private static StesuraSfumatura Sana(StesuraSfumatura? stesura) => stesura is null ? new() : stesura.Sana() with
   {
      Metodo = Scelta(stesura.Metodo), Stile = Scelta(stesura.Stile), SpostamentoX = Posto(stesura.SpostamentoX), SpostamentoY = Posto(stesura.SpostamentoY)
   };

   private static StesuraPattern Sana(StesuraPattern? stesura) => stesura is null ? new() : stesura.Sana() with { InizioX = Posto(stesura.InizioX), InizioY = Posto(stesura.InizioY) };

   private static double Posto(double valore) => double.IsFinite(valore) ? Math.Clamp(valore, -100000, 100000) : 0;

   private static MetodoFusione Metodo(MetodoFusione metodo) => metodo == MetodoFusione.Attraversa ? MetodoFusione.Normale : Scelta(metodo);

   private static T Scelta<T>(T valore) where T : struct, Enum => Enum.IsDefined(valore) ? valore : default;
}
