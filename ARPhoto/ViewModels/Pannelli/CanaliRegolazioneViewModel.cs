using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Threading;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;
using SkiaSharp;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// Quello che le Proprietà hanno in comune per le regolazioni che cambiano i toni un canale alla volta (livelli tonali e curve), oltre ai valori pronti e ai contagocce
/// (<see cref="ParteRegolazioneViewModel"/>): il canale, l'istogramma e il colore a cui porta ogni contagocce
/// </summary>
public abstract partial class CanaliRegolazioneViewModel : ParteRegolazioneViewModel
{
   private readonly ProprietaRegolazioneViewModel _regolazione;
   private readonly Func<DocumentoViewModel?> _documento;

   //I toni di quello che c'è sotto il livello, e lo stato in cui sono stati misurati
   private (StatoDocumento Stato, int Indice, ToniSotto Toni)? _misurati;
   private bool _misuraInCoda;

   /// <param name="regolazione">Da dove si leggono i livelli e chi li cambia</param>
   /// <param name="documento">Il documento del pannello</param>
   protected CanaliRegolazioneViewModel(ProprietaRegolazioneViewModel regolazione, Func<DocumentoViewModel?> documento) : base(regolazione, documento)
   {
      _regolazione = regolazione;
      _documento = documento;
      Canali = [.. Enum.GetValues<CanaleToni>().Select(c => new VoceCanaleToni(c, Pennello(c), ScegliCanale, DescriviCanale))];
   }

   #region Che cosa cambia da una regolazione all'altra

   protected abstract bool Modificato(RegolazioneLivello valori, CanaleToni canale);

   /// <summary>Quello che diventa ogni tono del rosso, del verde e del blu, prima di quello che fanno tutti insieme</summary>
   protected abstract IReadOnlyList<byte[]> Tabelle(RegolazioneLivello valori);

   protected abstract RegolazioneLivello DalColore(RegolazioneLivello valori, PuntoToni punto, SKColor colore, OpzioniToni opzioni);

   /// <summary>Gli stessi valori, con quelli di un canale come all'inizio</summary>
   protected abstract RegolazioneLivello SenzaCanale(RegolazioneLivello valori, CanaleToni canale);

   #endregion

   /// <summary>Come si scelgono i valori automatici e dove portano i contagocce; lo sa chi ha le impostazioni</summary>
   public Func<OpzioniToni> Opzioni { get; set; } = () => new OpzioniToni();

   /// <summary>Muovendo il nero o il bianco si vedono sempre i punti tagliati, senza tenere Alt</summary>
   public Func<bool>? MostraTaglio { get; set; }

   /// <summary>Doppio clic su un contagocce: si sceglie il colore a cui porta</summary>
   public Action<PuntoToni>? CambiaDestinazione { get; set; }

   #region Valori

   /// <summary>Il canale di cui si vedono i valori</summary>
   public CanaleToni Canale { get; private set; }

   public override IReadOnlyList<VoceCanaleToni> Canali { get; }

   /// <summary>Il canale che si vede non ha più i valori di partenza</summary>
   public bool CanaleModificato => Attuali is RegolazioneLivello valori && Modificato(valori, Canale);

   public IBrush TintaCanale => Pennello(Canale);

   /// <summary>Finché si trascina una maniglia con Alt, o sempre con l'opzione del menu: sul quadro si vedono i punti tagliati</summary>
   public bool Taglio { get; set; }

   public bool TaglioSempre => MostraTaglio?.Invoke() == true;

   internal void AggiornaTaglio() => OnPropertyChanged(nameof(TaglioSempre));

   /// <summary>Passa a un altro canale: quello che si stava scrivendo vale per quello di prima</summary>
   public void ScegliCanale(CanaleToni canale)
   {
      if (canale != Canale)
      {
         _regolazione.ConfermaInSospeso();
         Canale = canale;
         _regolazione.AltroValore();
         AltriValori();
         _regolazione.Aggiorna();
      }
   }

   /// <summary>I valori del canale che si vede tornano quelli di partenza; gli altri restano</summary>
   public void RipristinaCanale()
   {
      _regolazione.ConfermaInSospeso();
      _regolazione.Cambia(r => Sua(r) ? SenzaCanale(r, Canale) : r);
   }

   private static string DescriviCanale(CanaleToni canale) => Lingua.Istanza.F("regolazione.livelli.canale.suggerimento",
      canale == CanaleToni.Rgb ? Lingua.Istanza.T("regolazione.livelli.canale.tutti", "Tutti i canali insieme") : NomiRegolazioni.Canale(canale), "Alt+" + (2 + (int)canale));

   internal static IBrush Pennello(CanaleToni canale) => canale switch
   {
      CanaleToni.Rosso => _rosso,
      CanaleToni.Verde => _verde,
      CanaleToni.Blu => _blu,
      _ => _grigio
   };

   private static readonly IBrush _rosso = new ImmutableSolidColorBrush(Color.FromRgb(226, 72, 72)), _verde = new ImmutableSolidColorBrush(Color.FromRgb(58, 168, 82)),
      _blu = new ImmutableSolidColorBrush(Color.FromRgb(72, 124, 236)), _grigio = new ImmutableSolidColorBrush(Color.FromRgb(140, 140, 140));

   #endregion

   #region Istogramma

   /// <summary>Quanti punti ci sono per ogni tono del canale, prima della regolazione; con tutti i canali, dopo che ognuno è cambiato da solo. null finché non si è misurato</summary>
   public IReadOnlyList<double>? Istogramma
   {
      get
      {
         if (Attuali is not RegolazioneLivello valori || _documento()?.Documento.Stato is not StatoDocumento stato || Posto(stato) is not int indice)
         {
            return null;
         }

         if (Misurati(stato, indice) is not ToniSotto toni)
         {
            Misura();
            return null;
         }

         return Canale == CanaleToni.Rgb ? toni.Dopo(Tabelle(valori)) : toni.Canali[(int)Canale - 1];
      }
   }

   private ToniSotto? Misurati(StatoDocumento stato, int indice)
   {
      if (_misurati is not (StatoDocumento prima, int posto, ToniSotto toni) || posto != indice || !RegolazioneLivelli.StessiToni(prima, stato, indice))
      {
         return null;
      }

      _misurati = (stato, indice, toni);
      return toni;
   }

   //Comporre un'immagine grande richiede tempo: prima si aggiorna il pannello
   private void Misura()
   {
      if (_misuraInCoda)
      {
         return;
      }

      _misuraInCoda = true;
      Dispatcher.UIThread.Post(() =>
      {
         _misuraInCoda = false;
         if (Ha && _documento()?.Documento.Stato is StatoDocumento stato && Posto(stato) is int indice)
         {
            _ = Toni(stato, indice);
            OnPropertyChanged(nameof(Istogramma));
         }
      }, DispatcherPriority.Background);
   }

   /// <summary>I toni sotto quel livello: quelli già misurati, se sotto non è cambiato niente</summary>
   internal ToniSotto Toni(StatoDocumento stato, int indice)
   {
      ToniSotto toni = Misurati(stato, indice) ?? RegolazioneLivelli.Toni(stato, indice);
      _misurati = (stato, indice, toni);
      return toni;
   }

   #endregion

   #region Contagocce

   protected override RegolazioneLivello DalColore(RegolazioneLivello valori, PuntoToni punto, SKColor colore) => DalColore(valori, punto, colore, Opzioni());

   protected override string Descrivi(PuntoToni punto) => punto switch
   {
      PuntoToni.Nero => Lingua.Istanza.T("regolazione.livelli.contagocce.nero", "Contagocce del nero: il punto che clicchi sull'immagine diventa il più scuro\nDoppio clic: sceglie il colore a cui portarlo"),
      PuntoToni.Bianco => Lingua.Istanza.T("regolazione.livelli.contagocce.bianco", "Contagocce del bianco: il punto che clicchi sull'immagine diventa il più chiaro\nDoppio clic: sceglie il colore a cui portarlo"),
      _ => Lingua.Istanza.T("regolazione.livelli.contagocce.grigio", "Contagocce del grigio: il punto che clicchi sull'immagine diventa grigio, e la dominante se ne va\nDoppio clic: sceglie il colore a cui portarlo")
   };

   protected override IBrush TintaDi(PuntoToni punto) => Opzioni().Destinazione(punto) is SKColor c ? new ImmutableSolidColorBrush(Color.FromRgb(c.Red, c.Green, c.Blue)) : Brushes.Transparent;

   #endregion

   #region Dal pannello

   //Con altri livelli si riparte da tutti i canali
   protected override void AltriLivelli() => Canale = CanaleToni.Rgb;

   protected override void AggiornaParte()
   {
      if (!Ha)
      {
         _misurati = null;
      }

      foreach (VoceCanaleToni voce in Canali)
      {
         voce.Acceso = voce.Canale == Canale;
         voce.Modificato = Attuali is RegolazioneLivello valori && Modificato(valori, voce.Canale);
      }
   }

   #endregion
}
