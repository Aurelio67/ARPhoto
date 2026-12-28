using System.Collections.ObjectModel;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;

namespace ARPhoto.ViewModels;

/// <summary>
/// L'elenco a sinistra della finestra Stile livello: una riga per ogni copia di un effetto, che si aggiunge, si sposta fra quelle dello stesso tipo e si toglie.
/// Le righe tengono gli effetti, accesi e spenti, e quelle che ci sono si ricordano per la prossima volta, con qualunque livello
/// </summary>
public sealed partial class StileLivelloViewModel
{
   private readonly VoceStile _voceFusione = new("layer.layerStyle.opzioniDiFusione", casella: false);

   //Una riga scelta dal programma non accende il suo effetto: lo fa solo l'utente
   private bool _senzaAccendere;

   /// <summary>Le pagine e gli effetti, nell'ordine in cui si disegnano: il primo sta sopra a tutti</summary>
   public ObservableCollection<VoceStile> Voci { get; } = [];

   private VoceStile VoceProfilo { get; } = new("layer.layerStyle.bevel.contour", Lingua.Istanza.T("stileLivello.contorno", "Contorno"), rientro: true, diChi: TipoEffetto.SmussoRilievo);

   private VoceStile VoceTrama { get; } = new("layer.layerStyle.bevel.texture", Lingua.Istanza.T("stileLivello.texture", "Texture"), rientro: true, diChi: TipoEffetto.SmussoRilievo);

   /// <summary>La riga scelta può salire: sopra di lei c'è un'altra copia dello stesso effetto</summary>
   public bool PuoSalire => Vicina(-1) is not null;

   public bool PuoScendere => Vicina(1) is not null;

   public bool PuoTogliere => Pagina?.Tipo is not null;

   /// <summary>Qualche effetto è stato tolto dall'elenco</summary>
   public bool PuoMostrareTutti => Mancanti.Any();

   /// <summary>Nell'elenco c'è almeno un effetto spento</summary>
   public bool PuoTogliereSpenti => Effetti.Any(v => v.Valore is not { Acceso: true });

   private IEnumerable<VoceStile> Effetti => Voci.Where(v => v.Tipo is not null);

   private IEnumerable<TipoEffetto> Mancanti => Enum.GetValues<TipoEffetto>().Where(t => Quante(t) == 0);

   /// <summary>L'effetto si può aggiungere: non c'è o, se ammette più copie, non sono ancora troppe</summary>
   public bool PuoAggiungere(TipoEffetto tipo) => Quante(tipo) < (EffettiLivello.AmmetteCopie(tipo) ? EffettiLivello.CopieMassime : 1);

   /// <summary>Il pulsante + di una riga: una copia sopra di lei, con gli stessi valori, accesa e scelta</summary>
   [RelayCommand]
   private void Duplica(VoceStile voce)
   {
      if (voce.Tipo is TipoEffetto tipo && PuoAggiungere(tipo))
      {
         Inserisci(Voci.IndexOf(voce), tipo, ValoriDi(voce, tipo));
      }
   }

   /// <summary>Dal menu: l'effetto con i valori predefiniti, sopra le altre copie, acceso e scelto</summary>
   public void Aggiungi(TipoEffetto tipo)
   {
      if (PuoAggiungere(tipo))
      {
         int posto = Voci.IndexOf(Effetti.FirstOrDefault(v => v.Tipo == tipo)!);
         Inserisci(posto < 0 ? PostoDi(tipo) : posto, tipo, Predefinito(tipo));
      }
   }

   /// <summary>Scambia la riga scelta con la copia che ha accanto: quella più in alto copre le altre</summary>
   [RelayCommand]
   private void Sposta(string verso)
   {
      if (Vicina(verso == "su" ? -1 : 1) is VoceStile altra)
      {
         //Le righe restano dove sono e si scambiano gli effetti: spostandole l'elenco perderebbe quella scelta
         VoceStile questa = Pagina!;
         (questa.Valore, altra.Valore) = (altra.Valore, questa.Valore);
         (questa.Iniziale, altra.Iniziale) = (altra.Iniziale, questa.Iniziale);
         Scegli(altra);
         ElencoCambiato();
      }
   }

   /// <summary>Toglie la riga scelta dall'elenco, e il suo effetto dal livello</summary>
   [RelayCommand]
   private void Togli()
   {
      if (Pagina is not { Tipo: TipoEffetto tipo } voce)
      {
         return;
      }

      int posto = Voci.IndexOf(voce);
      Rimuovi(voce);
      //La copia sopra, quella sotto o l'effetto che viene prima
      VoceStile dopo = Voci.Take(posto).LastOrDefault(v => v.Tipo == tipo) ?? Effetti.FirstOrDefault(v => v.Tipo == tipo) ?? Voci.Take(posto).LastOrDefault(v => v.Tipo is not null) ?? _voceFusione;
      Scegli(dopo);
      ElencoCambiato();
   }

   /// <summary>Rimette nell'elenco, spenti, gli effetti tolti</summary>
   public void MostraTutti()
   {
      foreach (TipoEffetto tipo in Mancanti.ToList())
      {
         _ = Rimetti(tipo);
      }

      ElencoCambiato();
   }

   /// <summary>Toglie dall'elenco tutti gli effetti spenti</summary>
   public void TogliSpenti()
   {
      foreach (VoceStile voce in Effetti.Where(v => v.Valore is not { Acceso: true }).ToList())
      {
         Rimuovi(voce);
      }

      ElencoCambiato();
   }

   /// <summary>Un effetto per tipo, tutti spenti: l'elenco di quando non si è ancora cambiato niente</summary>
   public void RipristinaElenco()
   {
      Disponi([], EffettiLivello.Nessuno);
      ElencoCambiato();
   }

   //Le righe: prima gli effetti del livello, poi quelle vuote che l'elenco ricordato ha in più
   private void Disponi(IReadOnlyList<TipoEffetto> tipi, EffettiLivello effetti)
   {
      if (!PaginaStili)
      {
         Scegli(_voceFusione);
      }

      if (Voci.Count == 0)
      {
         Voci.Add(VoceStili);
         Voci.Add(_voceFusione);
      }

      while (Voci.Count > 2)
      {
         Voci.RemoveAt(2);
      }

      foreach (TipoEffetto tipo in Enum.GetValues<TipoEffetto>())
      {
         List<EffettoLivello> suoi = [.. effetti.Elenco.Where(e => e.Tipo == tipo)];
         int quante = tipi.Count == 0 ? 1 : Math.Min(tipi.Count(t => t == tipo), EffettiLivello.AmmetteCopie(tipo) ? EffettiLivello.CopieMassime : 1);
         for (int i = 0; i < Math.Max(quante, suoi.Count); i++)
         {
            Metti(Voci.Count, tipo, i < suoi.Count ? suoi[i] : null).Iniziale = i < suoi.Count ? suoi[i] : null;
         }
      }
   }

   //Le righe che ci sono, da ricordare; niente se sono quelle di sempre
   private List<TipoEffetto>? DaRicordareElenco()
   {
      List<TipoEffetto> tipi = [.. Effetti.Select(v => v.Tipo!.Value)];
      return tipi.SequenceEqual(Enum.GetValues<TipoEffetto>()) ? null : tipi;
   }

   private VoceStile Metti(int posto, TipoEffetto tipo, EffettoLivello? valore)
   {
      VoceStile voce = VoceStile.Di(tipo);
      voce.Valore = valore;
      voce.PropertyChanged += (_, e) =>
      {
         if (e.PropertyName == nameof(VoceStile.Accesa) && !_aggiornaCaselle)
         {
            Accendi(voce, voce.Accesa);
         }
      };
      Voci.Insert(posto, voce);
      if (tipo == TipoEffetto.SmussoRilievo)
      {
         Voci.Insert(posto + 1, VoceProfilo);
         Voci.Insert(posto + 2, VoceTrama);
      }

      return voce;
   }

   private void Rimuovi(VoceStile voce)
   {
      if (voce == Pagina || (voce.Tipo == TipoEffetto.SmussoRilievo && Pagina?.Cambia == voce.Tipo))
      {
         Scegli(_voceFusione);
      }

      _ = Voci.Remove(voce);
      if (voce.Tipo == TipoEffetto.SmussoRilievo)
      {
         _ = Voci.Remove(VoceProfilo);
         _ = Voci.Remove(VoceTrama);
      }
   }

   private void Inserisci(int posto, TipoEffetto tipo, EffettoLivello valori)
   {
      VoceStile voce = Metti(posto, tipo, _opzioni.Luce.Su(valori) with { Acceso = true });
      Scegli(voce);
      ElencoCambiato(mostra: true);
   }

   //La riga di un effetto che si sta per cambiare: torna al suo posto, se era stata tolta
   private VoceStile Rimetti(TipoEffetto tipo) => Effetti.FirstOrDefault(v => v.Tipo == tipo) ?? Metti(PostoDi(tipo), tipo, null);

   private int PostoDi(TipoEffetto tipo) => Effetti.FirstOrDefault(v => v.Tipo > tipo) is VoceStile dopo ? Voci.IndexOf(dopo) : Voci.Count;

   private void Scegli(VoceStile voce)
   {
      _senzaAccendere = true;
      Pagina = voce;
      _senzaAccendere = false;
   }

   private int Quante(TipoEffetto tipo) => Effetti.Count(v => v.Tipo == tipo);

   private VoceStile? Vicina(int passo) =>
      Pagina is { Tipo: TipoEffetto tipo } voce && Voci.ElementAtOrDefault(Voci.IndexOf(voce) + passo) is VoceStile altra && altra.Tipo == tipo ? altra : null;

   //Le righe sono cambiate: gli effetti del livello sono quelli che ci sono adesso. Anche se restano gli stessi, i pulsanti cambiano
   private void ElencoCambiato(bool mostra = false)
   {
      Opzioni = _opzioni with { Effetti = DalleRighe(_opzioni.Effetti.Visibili || mostra) };
      AggiornaCaselle();
      OnPropertyChanged(string.Empty);
   }

   private EffettiLivello DalleRighe(bool visibili)
   {
      EffettoLivello[] elenco = [.. Voci.Select(v => v.Valore).OfType<EffettoLivello>()];
      return elenco.Length == 0 && visibili ? EffettiLivello.Nessuno : _opzioni.Effetti with { Elenco = elenco, Visibili = visibili };
   }

   //La riga che cambia chi lavora su un tipo di effetto: quella della pagina o, se ne mostra un altro, la prima
   private VoceStile? RigaDi(TipoEffetto tipo) => Pagina?.Tipo == tipo ? Pagina : Effetti.FirstOrDefault(v => v.Tipo == tipo);

   /// <summary>Gli effetti del livello con questo al posto di quello della sua riga</summary>
   private EffettiLivello Con(EffettoLivello effetto)
   {
      (RigaDi(effetto.Tipo) ?? Rimetti(effetto.Tipo)).Valore = effetto;
      return DalleRighe(_opzioni.Effetti.Visibili);
   }

   //Le scelte possono cambiare più effetti insieme, come la luce globale: le righe li riprendono nello stesso ordine
   private void RiprendiRighe()
   {
      foreach ((VoceStile voce, EffettoLivello effetto) in Voci.Where(v => v.Valore is not null).ToList().Zip(_opzioni.Effetti.Elenco))
      {
         voce.Valore = effetto;
      }
   }
}
