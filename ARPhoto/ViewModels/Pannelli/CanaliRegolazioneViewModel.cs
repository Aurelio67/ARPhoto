using Avalonia;
using Avalonia.Input;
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
/// Quello che le Proprietà hanno in comune per le regolazioni che cambiano i toni un canale alla volta (livelli tonali e curve): il canale, l'istogramma, i valori pronti e salvati, i loro file
/// e i tre contagocce, che prendono i colori dal quadro
/// </summary>
public abstract partial class CanaliRegolazioneViewModel : ObservableObject, IScelteSulQuadro
{
   private readonly ProprietaRegolazioneViewModel _regolazione;
   private readonly Func<DocumentoViewModel?> _documento;

   //I toni di quello che c'è sotto il livello, e lo stato in cui sono stati misurati
   private (StatoDocumento Stato, int Indice, ToniSotto Toni)? _misurati;
   private bool _misuraInCoda;
   private IReadOnlyList<(long, int)> _livelli = [];

   /// <param name="regolazione">Da dove si leggono i livelli e chi li cambia</param>
   /// <param name="documento">Il documento del pannello</param>
   protected CanaliRegolazioneViewModel(ProprietaRegolazioneViewModel regolazione, Func<DocumentoViewModel?> documento)
   {
      _regolazione = regolazione;
      _documento = documento;
      Canali = [.. Enum.GetValues<CanaleToni>().Select(c => new VoceCanaleToni(c, Pennello(c), ScegliCanale, DescriviCanale))];
      Contagocce = [.. Enum.GetValues<PuntoToni>().Select(p => new VoceContagocce(p, UsaContagocce, Descrivi, TintaDi))];
   }

   #region Che cosa cambia da una regolazione all'altra

   /// <summary>L'inizio delle chiavi dei suoi testi</summary>
   public abstract string Chiave { get; }

   /// <summary>I valori che non cambiano niente</summary>
   protected abstract RegolazioneLivello Neutri { get; }

   /// <summary>I valori pronti, con la chiave del loro nome</summary>
   protected abstract IEnumerable<(string Chiave, RegolazioneLivello Valori)> Pronti { get; }

   /// <summary>È una regolazione di questo tipo</summary>
   protected abstract bool Sua(RegolazioneLivello regolazione);

   protected abstract bool Modificato(RegolazioneLivello valori, CanaleToni canale);

   /// <summary>Quello che diventa ogni tono del rosso, del verde e del blu, prima di quello che fanno tutti insieme</summary>
   protected abstract IReadOnlyList<byte[]> Tabelle(RegolazioneLivello valori);

   protected abstract RegolazioneLivello DalColore(RegolazioneLivello valori, PuntoToni punto, SKColor colore, OpzioniToni opzioni);

   /// <summary>Gli stessi valori, con quelli di un canale come all'inizio</summary>
   protected abstract RegolazioneLivello SenzaCanale(RegolazioneLivello valori, CanaleToni canale);

   /// <summary>L'estensione del file per i valori di adesso</summary>
   public abstract string Estensione { get; }

   /// <summary>Le estensioni dei file che si possono leggere</summary>
   public abstract IReadOnlyList<string> Estensioni { get; }

   public abstract RegolazioneLivello Leggi(string percorso);

   public abstract void Scrivi(string percorso, RegolazioneLivello valori);

   internal abstract IReadOnlyList<CampoRegolazione> Campi { get; }

   #endregion

   /// <summary>Come si scelgono i valori automatici e dove portano i contagocce; lo sa chi ha le impostazioni</summary>
   public Func<OpzioniToni> Opzioni { get; set; } = () => new OpzioniToni();

   /// <summary>I valori salvati dall'utente, con il loro nome</summary>
   public Func<IEnumerable<(string Nome, RegolazioneLivello? Valori)>> Salvati { get; set; } = () => [];

   /// <summary>Muovendo il nero o il bianco si vedono sempre i punti tagliati, senza tenere Alt</summary>
   public Func<bool>? MostraTaglio { get; set; }

   /// <summary>Doppio clic su un contagocce: si sceglie il colore a cui porta</summary>
   public Action<PuntoToni>? CambiaDestinazione { get; set; }

   #region Valori

   /// <summary>I valori del più alto dei livelli selezionati; null se la regolazione è un'altra</summary>
   public RegolazioneLivello? Attuali => _regolazione.Regolazioni is { Count: > 0 } r && Sua(r[^1]) ? r[^1] : null;

   public bool Ha => Attuali is not null;

   public bool Puo => Ha && _regolazione.Puo;

   /// <summary>Il canale di cui si vedono i valori</summary>
   public CanaleToni Canale { get; private set; }

   public IReadOnlyList<VoceCanaleToni> Canali { get; }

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

   /// <summary>Si passa a un altro canale o a un altro livello: quello che si era scelto prima non vale più</summary>
   protected virtual void AltriValori()
   {
   }

   private static string DescriviCanale(CanaleToni canale) => Lingua.Istanza.F("regolazione.livelli.canale.suggerimento",
      canale == CanaleToni.Rgb ? Lingua.Istanza.T("regolazione.livelli.canale.tutti", "Tutti i canali insieme") : NomiRegolazioni.Canale(canale), "Alt+" + (2 + (int)canale));

   private static IBrush Pennello(CanaleToni canale) => canale switch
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

   private static int? Posto(StatoDocumento stato) => RegolazioneLivelli.Modificabili(stato) is { Count: > 0 } liberi ? liberi[^1] : RegolazioneLivelli.Selezionate(stato) is { Count: > 0 } tutti ? tutti[^1] : null;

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

   #region Valori pronti

   /// <summary>Il nome dei valori di adesso, se sono fra quelli pronti o salvati</summary>
   public string Predefinito => Attuali is not RegolazioneLivello valori ? string.Empty
      : valori.Neutra ? Lingua.Istanza.T("regolazione.livelli.pronti.predefinito", "Predefinito")
      : Pronti.FirstOrDefault(p => p.Valori.Equals(valori)) is { Chiave: string chiave } ? NomePronto(chiave)
      : Salvato ?? Lingua.Istanza.T("regolazione.livelli.pronti.personale", "Personale");

   /// <summary>Il nome dei valori salvati dall'utente che sono quelli di adesso</summary>
   internal string? Salvato => Attuali is RegolazioneLivello valori ? Salvati().FirstOrDefault(p => valori.Equals(p.Valori)).Nome : null;

   private string NomePronto(string chiave) => Lingua.Istanza.T(Chiave + ".pronti." + chiave);

   /// <summary>Il menu dei valori pronti, con quelli salvati e come se ne aggiungono altri</summary>
   public IReadOnlyList<VoceMenu> VociPredefiniti(Func<string, bool, VoceMenu> voce)
   {
      RegolazioneLivello? adesso = Attuali;
      IReadOnlyList<(string Nome, RegolazioneLivello? Valori)> salvati = [.. Salvati().Where(p => p.Valori is not null)];
      return
      [
         Uno(Lingua.Istanza.T("regolazione.livelli.pronti.predefinito", "Predefinito"), Neutri),
         VoceMenu.Separatore,
         .. Pronti.Select(p => Uno(NomePronto(p.Chiave), p.Valori)),
         .. salvati.Count > 0 ? [VoceMenu.Separatore, .. salvati.Select(p => Uno(p.Nome, p.Valori!))] : Array.Empty<VoceMenu>(),
         VoceMenu.Separatore,
         voce("layer.adjustment.preset.save", Ha), voce("layer.adjustment.preset.delete", Salvato is not null),
         VoceMenu.Separatore,
         voce("layer.adjustment.preset.load", Puo), voce("layer.adjustment.preset.export", Ha)
      ];

      VoceMenu Uno(string nome, RegolazioneLivello valori) => new()
      {
         Titolo = nome, Spuntata = valori.Equals(adesso), Attiva = Puo, Comando = new RelayCommand(() => Usa(valori))
      };
   }

   /// <summary>I livelli selezionati prendono tutti quei valori</summary>
   internal void Usa(RegolazioneLivello valori)
   {
      _regolazione.ConfermaInSospeso();
      _regolazione.Cambia(r => Sua(r) ? valori : r);
   }

   #endregion

   #region Contagocce

   private SKBitmap? _sotto;
   private StatoDocumento? _sottoDi;
   private DocumentoViewModel? _quadro;
   private string _suggerimento = string.Empty;
   private SKColor? _preso;
   private bool _premuto;

   public IReadOnlyList<VoceContagocce> Contagocce { get; }

   /// <summary>Il contagocce acceso; null = nessuno</summary>
   public PuntoToni? ContagocceAcceso => Contagocce.FirstOrDefault(c => c.Acceso)?.Punto;

   /// <summary>Il quadro è di un contagocce o di un altro strumento di questa parte del pannello</summary>
   protected bool PrendeIlQuadro => _quadro is not null;

   public virtual StandardCursorType? Puntatore => StandardCursorType.Cross;

   /// <summary>Accende un contagocce, o lo spegne se è già acceso</summary>
   public void UsaContagocce(PuntoToni punto)
   {
      bool accende = Puo && ContagocceAcceso != punto;
      LasciaContagocce();
      if (accende && Prende(Lingua.Istanza.T("regolazione.livelli.contagocce.acceso", "Clicca sull'immagine il punto da usare: trascinando si prova · Esc: spegne il contagocce")))
      {
         Contagocce[(int)punto].Acceso = true;
      }
   }

   /// <summary>Da adesso i clic sul quadro arrivano qui; falso se non c'è un documento</summary>
   protected bool Prende(string suggerimento)
   {
      if (_documento() is not DocumentoViewModel documento)
      {
         return false;
      }

      _quadro = documento;
      documento.Scelte = this;
      _suggerimento = suggerimento;
      _regolazione.Avvisa(suggerimento);
      return true;
   }

   /// <summary>Un contagocce si è spento: il suo suggerimento, passato qui, non vale più</summary>
   public Action<string>? ContagocceSpento { get; set; }

   /// <summary>Spegne il contagocce, o l'altro strumento che lavora sul quadro</summary>
   public virtual void LasciaContagocce()
   {
      FermaPresa();
      if (_quadro is not null)
      {
         ContagocceSpento?.Invoke(_suggerimento);
      }

      _quadro?.Scelte = null;
      _quadro = null;
      foreach (VoceContagocce voce in Contagocce)
      {
         voce.Acceso = false;
      }

      _sotto?.Dispose();
      _sotto = null;
      _sottoDi = null;
   }

   /// <summary>Esc: annulla il colore che si sta provando o, se non ce n'è uno, spegne il contagocce. Falso se era già spento</summary>
   public virtual bool AnnullaContagocce()
   {
      if (!PrendeIlQuadro)
      {
         return false;
      }

      if (_premuto)
      {
         FermaPresa();
      }
      else
      {
         LasciaContagocce();
      }

      return true;
   }

   private void FermaPresa()
   {
      if (_premuto)
      {
         _premuto = false;
         _preso = null;
         _regolazione.Prova(null);
      }
   }

   public virtual bool PremiQuadro(Point punto, KeyModifiers tasti) => PremiQuadro(punto);

   public bool PremiQuadro(Point punto)
   {
      if (!Guarda())
      {
         return false;
      }

      _premuto = true;
      _preso = null;
      Prendi(punto);
      return true;
   }

   /// <summary>Prepara l'immagine sotto il livello, com'è prima della regolazione: da lì si prendono i colori. Falso se non si può regolare</summary>
   protected bool Guarda()
   {
      if (!Puo || _documento()?.Documento.Stato is not StatoDocumento stato || Posto(stato) is not int indice)
      {
         return false;
      }

      //La stessa immagine finché sotto il livello non cambia niente
      if (_sotto is null || _sottoDi is null || !RegolazioneLivelli.StessiToni(_sottoDi, stato, indice))
      {
         _sotto?.Dispose();
         _sotto = RegolazioneLivelli.ImmagineSotto(stato, indice);
      }

      _sottoDi = stato;
      return true;
   }

   public virtual void TrascinaQuadro(Point punto, Vector spostamento) => Prendi(punto);

   public virtual void RilasciaQuadro()
   {
      if (!_premuto)
      {
         return;
      }

      _premuto = false;
      if (_preso is SKColor colore && ContagocceAcceso is PuntoToni punto)
      {
         _preso = null;
         OpzioniToni opzioni = Opzioni();
         _regolazione.Cambia(r => Sua(r) ? DalColore(r, punto, colore, opzioni) : r);
         _regolazione.Avvisa(Lingua.Istanza.F(Chiave + ".contagocce.preso", colore.Red, colore.Green, colore.Blue));
      }

      //Dopo l'operazione: così il quadro non torna un attimo com'era
      _regolazione.Prova(null);
   }

   /// <summary>Il colore dell'immagine sotto il livello in quel punto; null fuori dall'immagine, o dove è trasparente</summary>
   protected SKColor? ColoreIn(Point dove)
   {
      int x = (int)Math.Floor(dove.X), y = (int)Math.Floor(dove.Y);
      return _sotto is SKBitmap immagine && x >= 0 && y >= 0 && x < immagine.Width && y < immagine.Height && immagine.GetPixel(x, y) is { Alpha: > 0 } colore ? colore.WithAlpha(byte.MaxValue) : null;
   }

   //Dove non c'è un colore resta quello di prima
   private void Prendi(Point dove)
   {
      if (_premuto && ContagocceAcceso is PuntoToni punto && ColoreIn(dove) is SKColor preso && preso != _preso)
      {
         _preso = preso;
         OpzioniToni opzioni = Opzioni();
         _regolazione.Prova(r => Sua(r) ? DalColore(r, punto, preso, opzioni) : r);
      }
   }

   private string Descrivi(PuntoToni punto) => punto switch
   {
      PuntoToni.Nero => Lingua.Istanza.T("regolazione.livelli.contagocce.nero", "Contagocce del nero: il punto che clicchi sull'immagine diventa il più scuro\nDoppio clic: sceglie il colore a cui portarlo"),
      PuntoToni.Bianco => Lingua.Istanza.T("regolazione.livelli.contagocce.bianco", "Contagocce del bianco: il punto che clicchi sull'immagine diventa il più chiaro\nDoppio clic: sceglie il colore a cui portarlo"),
      _ => Lingua.Istanza.T("regolazione.livelli.contagocce.grigio", "Contagocce del grigio: il punto che clicchi sull'immagine diventa grigio, e la dominante se ne va\nDoppio clic: sceglie il colore a cui portarlo")
   };

   private IBrush TintaDi(PuntoToni punto) => Opzioni().Destinazione(punto) is SKColor c ? new ImmutableSolidColorBrush(Color.FromRgb(c.Red, c.Green, c.Blue)) : Brushes.Transparent;

   #endregion

   #region Dal pannello

   internal virtual void Aggiorna()
   {
      //Con altri livelli si riparte da tutti i canali, e il contagocce non è più per loro
      IReadOnlyList<(long, int)> adesso = Ha ? _regolazione.Chiavi : [];
      if (!adesso.SequenceEqual(_livelli))
      {
         _livelli = adesso;
         Canale = CanaleToni.Rgb;
         LasciaContagocce();
         AltriValori();
         if (Puo)
         {
            LivelloScelto();
         }
      }

      if (!Puo || (_quadro is not null && _quadro != _documento()))
      {
         LasciaContagocce();
      }

      if (!Ha)
      {
         _misurati = null;
      }

      foreach (VoceCanaleToni voce in Canali)
      {
         voce.Acceso = voce.Canale == Canale;
         voce.Modificato = Attuali is RegolazioneLivello valori && Modificato(valori, voce.Canale);
      }

      foreach (CampoRegolazione campo in Campi)
      {
         campo.Aggiorna();
      }

      OnPropertyChanged(string.Empty);
   }

   /// <summary>Si è appena selezionato un livello che si può regolare</summary>
   protected virtual void LivelloScelto()
   {
   }

   /// <summary>Quello che si stava scrivendo o provando vale</summary>
   internal virtual void ConfermaInSospeso()
   {
      foreach (CampoRegolazione campo in Campi)
      {
         campo.Conferma();
      }
   }

   /// <summary>Il documento è cambiato: quello che si provava non vale più</summary>
   internal virtual void Lascia()
   {
      foreach (CampoRegolazione campo in Campi)
      {
         campo.Lascia();
      }
   }

   internal virtual void Annulla()
   {
      foreach (CampoRegolazione campo in Campi)
      {
         campo.Annulla();
      }
   }

   internal virtual void AggiornaTesti()
   {
      foreach (CampoRegolazione campo in Campi)
      {
         campo.AggiornaTesti();
      }

      foreach (VoceCanaleToni voce in Canali)
      {
         voce.AggiornaTesti();
      }

      foreach (VoceContagocce voce in Contagocce)
      {
         voce.AggiornaTesti();
      }

      OnPropertyChanged(string.Empty);
   }

   #endregion
}
