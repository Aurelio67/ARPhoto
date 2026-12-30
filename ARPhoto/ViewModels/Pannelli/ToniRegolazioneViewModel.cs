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
/// La parte delle Proprietà che si vede con i livelli tonali: il canale, l'istogramma con le sue maniglie, i valori, quelli pronti e i tre contagocce, che prendono i colori dal quadro
/// </summary>
public sealed partial class ToniRegolazioneViewModel : ObservableObject, IScelteSulQuadro
{
   private readonly ProprietaRegolazioneViewModel _regolazione;
   private readonly Func<DocumentoViewModel?> _documento;

   //I toni di quello che c'è sotto il livello, e lo stato in cui sono stati misurati
   private (StatoDocumento Stato, int Indice, ToniSotto Toni)? _misurati;
   private bool _misuraInCoda;
   private IReadOnlyList<(long, int)> _livelli = [];

   public ToniRegolazioneViewModel(ProprietaRegolazioneViewModel regolazione, Func<DocumentoViewModel?> documento)
   {
      _regolazione = regolazione;
      _documento = documento;
      Nero = Campo("nero", t => t.Nero, (t, v) => t with { Nero = Math.Min((int)v, t.Bianco - ToniCanale.Distanza) }, t => (0, t.Bianco - ToniCanale.Distanza), taglia: PuntoToni.Nero);
      Gamma = Campo("gamma", t => t.Gamma, (t, v) => t with { Gamma = v }, _ => (ToniCanale.GammaMinima, ToniCanale.GammaMassima), 1, decimali: 2);
      Bianco = Campo("bianco", t => t.Bianco, (t, v) => t with { Bianco = Math.Max((int)v, t.Nero + ToniCanale.Distanza) }, t => (t.Nero + ToniCanale.Distanza, ToniCanale.Massimo), ToniCanale.Massimo, taglia: PuntoToni.Bianco);
      UscitaNero = Campo("uscitaNero", t => t.UscitaNero, (t, v) => t with { UscitaNero = (int)v }, _ => (0, ToniCanale.Massimo));
      UscitaBianco = Campo("uscitaBianco", t => t.UscitaBianco, (t, v) => t with { UscitaBianco = (int)v }, _ => (0, ToniCanale.Massimo), ToniCanale.Massimo);
      Canali = [.. Enum.GetValues<CanaleToni>().Select(c => new VoceCanaleToni(c, Pennello(c), ScegliCanale, DescriviCanale))];
      Contagocce = [.. Enum.GetValues<PuntoToni>().Select(p => new VoceContagocce(p, UsaContagocce, Descrivi, TintaDi))];
   }

   /// <summary>Come si scelgono i valori automatici e dove portano i contagocce; lo sa chi ha le impostazioni</summary>
   public Func<OpzioniToni> Opzioni { get; set; } = () => new OpzioniToni();

   /// <summary>I valori salvati dall'utente</summary>
   public Func<IReadOnlyList<PredefinitoToni>> Salvati { get; set; } = () => [];

   /// <summary>Muovendo il nero o il bianco si vedono sempre i punti tagliati, senza tenere Alt</summary>
   public Func<bool>? MostraTaglio { get; set; }

   /// <summary>Doppio clic su un contagocce: si sceglie il colore a cui porta</summary>
   public Action<PuntoToni>? CambiaDestinazione { get; set; }

   #region Valori

   public CampoRegolazione Nero { get; }

   public CampoRegolazione Gamma { get; }

   public CampoRegolazione Bianco { get; }

   public CampoRegolazione UscitaNero { get; }

   public CampoRegolazione UscitaBianco { get; }

   internal IReadOnlyList<CampoRegolazione> Campi => [Nero, Gamma, Bianco, UscitaNero, UscitaBianco];

   /// <summary>I valori del più alto dei livelli selezionati; null se non sono livelli tonali</summary>
   public LivelliTonali? Valori => _regolazione.Regolazioni is { Count: > 0 } r ? r[^1] as LivelliTonali : null;

   public bool Ha => Valori is not null;

   public bool Puo => Ha && _regolazione.Puo;

   /// <summary>Il canale di cui si vedono i valori</summary>
   public CanaleToni Canale { get; private set; }

   public IReadOnlyList<VoceCanaleToni> Canali { get; }

   public IBrush TintaCanale => Pennello(Canale);

   /// <summary>Finché si trascina una maniglia con Alt, o sempre con l'opzione del menu: sul quadro si vedono i punti tagliati</summary>
   public bool Taglio { get; set; }

   public bool TaglioSempre => MostraTaglio?.Invoke() == true;

   internal void AggiornaTaglio() => OnPropertyChanged(nameof(TaglioSempre));

   private CampoRegolazione Campo(string chiave, Func<ToniCanale, double> valore, Func<ToniCanale, double, ToniCanale> con, Func<ToniCanale, (double, double)> limiti, double neutro = 0,
      int decimali = 0, PuntoToni? taglia = null) =>
      new(_regolazione, "regolazione.livelli." + chiave, r => r is LivelliTonali l ? valore(l.Di(Canale)) : null, (r, v) => r is LivelliTonali l ? l.Con(Canale, t => con(t, v)) : r,
         r => limiti(((LivelliTonali)r).Di(Canale)))
      {
         ConCursore = false, Decimali = decimali, Neutro = neutro,
         InProva = taglia is PuntoToni punto ? r => Taglio && r is LivelliTonali l ? l with { Taglio = (Canale, punto) } : r : null
      };

   /// <summary>Passa a un altro canale: quello che si stava scrivendo vale per quello di prima</summary>
   public void ScegliCanale(CanaleToni canale)
   {
      if (canale != Canale)
      {
         _regolazione.ConfermaInSospeso();
         Canale = canale;
         _regolazione.AltroValore();
         _regolazione.Aggiorna();
      }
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
         if (Valori is not LivelliTonali valori || _documento()?.Documento.Stato is not StatoDocumento stato || Posto(stato) is not int indice)
         {
            return null;
         }

         if (Misurati(stato, indice) is not ToniSotto toni)
         {
            Misura();
            return null;
         }

         return Canale == CanaleToni.Rgb ? toni.Dopo(valori) : toni.Canali[(int)Canale - 1];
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
   public string Predefinito => Valori is not LivelliTonali valori ? string.Empty
      : valori.Neutra ? Lingua.Istanza.T("regolazione.livelli.pronti.predefinito", "Predefinito")
      : LivelliTonali.Predefiniti.FirstOrDefault(p => p.Valori == valori) is { Chiave: string chiave } ? NomePronto(chiave)
      : Salvato?.Nome ?? Lingua.Istanza.T("regolazione.livelli.pronti.personale", "Personale");

   /// <summary>I valori salvati dall'utente che sono quelli di adesso</summary>
   internal PredefinitoToni? Salvato => Valori is LivelliTonali valori ? Salvati().FirstOrDefault(p => p.Valori() == valori) : null;

   private static string NomePronto(string chiave) => Lingua.Istanza.T("regolazione.livelli.pronti." + chiave);

   /// <summary>Il menu dei valori pronti, con quelli salvati e come se ne aggiungono altri</summary>
   public IReadOnlyList<VoceMenu> VociPredefiniti(Func<string, bool, VoceMenu> voce)
   {
      LivelliTonali? adesso = Valori;
      IReadOnlyList<PredefinitoToni> salvati = [.. Salvati().Where(p => p.Valori() is not null)];
      return
      [
         Uno(Lingua.Istanza.T("regolazione.livelli.pronti.predefinito", "Predefinito"), LivelliTonali.Neutri),
         VoceMenu.Separatore,
         .. LivelliTonali.Predefiniti.Select(p => Uno(NomePronto(p.Chiave), p.Valori)),
         .. salvati.Count > 0 ? [VoceMenu.Separatore, .. salvati.Select(p => Uno(p.Nome, p.Valori()!))] : Array.Empty<VoceMenu>(),
         VoceMenu.Separatore,
         voce("layer.adjustment.preset.save", Ha), voce("layer.adjustment.preset.delete", Salvato is not null),
         VoceMenu.Separatore,
         voce("layer.adjustment.preset.load", Puo), voce("layer.adjustment.preset.export", Ha)
      ];

      VoceMenu Uno(string nome, LivelliTonali valori) => new()
      {
         Titolo = nome, Spuntata = valori == adesso, Attiva = Puo, Comando = new RelayCommand(() => Usa(valori))
      };
   }

   /// <summary>I livelli selezionati prendono tutti quei valori</summary>
   internal void Usa(LivelliTonali valori)
   {
      _regolazione.ConfermaInSospeso();
      _regolazione.Cambia(r => r is LivelliTonali ? valori : r);
   }

   #endregion

   #region Contagocce

   private SKBitmap? _sotto;
   private StatoDocumento? _sottoDi;
   private DocumentoViewModel? _conContagocce;
   private SKColor? _preso;
   private bool _premuto;

   public IReadOnlyList<VoceContagocce> Contagocce { get; }

   /// <summary>Il contagocce acceso; null = nessuno</summary>
   public PuntoToni? ContagocceAcceso => Contagocce.FirstOrDefault(c => c.Acceso)?.Punto;

   StandardCursorType? IScelteSulQuadro.Puntatore => StandardCursorType.Cross;

   /// <summary>Accende un contagocce, o lo spegne se è già acceso</summary>
   public void UsaContagocce(PuntoToni punto)
   {
      bool accende = Puo && ContagocceAcceso != punto;
      LasciaContagocce();
      if (accende && _documento() is DocumentoViewModel documento)
      {
         _conContagocce = documento;
         documento.Scelte = this;
         Contagocce[(int)punto].Acceso = true;
         _regolazione.Avvisa(Suggerimento);
      }
   }

   private static string Suggerimento => Lingua.Istanza.T("regolazione.livelli.contagocce.acceso", "Clicca sull'immagine il punto da usare: trascinando si prova · Esc: spegne il contagocce");

   /// <summary>Un contagocce si è spento: il suo suggerimento, passato qui, non vale più</summary>
   public Action<string>? ContagocceSpento { get; set; }

   /// <summary>Spegne il contagocce</summary>
   public void LasciaContagocce()
   {
      FermaPresa();
      if (_conContagocce is not null)
      {
         ContagocceSpento?.Invoke(Suggerimento);
      }

      _conContagocce?.Scelte = null;
      _conContagocce = null;
      foreach (VoceContagocce voce in Contagocce)
      {
         voce.Acceso = false;
      }

      _sotto?.Dispose();
      _sotto = null;
      _sottoDi = null;
   }

   /// <summary>Esc: annulla il colore che si sta provando o, se non ce n'è uno, spegne il contagocce. Falso se era già spento</summary>
   public bool AnnullaContagocce()
   {
      if (ContagocceAcceso is null)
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

   bool IScelteSulQuadro.PremiQuadro(Point punto)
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
      _premuto = true;
      _preso = null;
      Prendi(punto);
      return true;
   }

   void IScelteSulQuadro.TrascinaQuadro(Point punto, Vector spostamento) => Prendi(punto);

   void IScelteSulQuadro.RilasciaQuadro()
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
         _regolazione.Cambia(r => r is LivelliTonali l ? ToniAutomatici.DalColore(l, punto, colore, opzioni) : r);
         _regolazione.Avvisa(Lingua.Istanza.F("regolazione.livelli.contagocce.preso", colore.Red, colore.Green, colore.Blue));
      }

      //Dopo l'operazione: così il quadro non torna un attimo com'era
      _regolazione.Prova(null);
   }

   //Fuori dall'immagine, o dove è trasparente, non c'è un colore: resta quello di prima
   private void Prendi(Point dove)
   {
      int x = (int)Math.Floor(dove.X), y = (int)Math.Floor(dove.Y);
      if (_premuto && ContagocceAcceso is PuntoToni punto && _sotto is SKBitmap immagine && x >= 0 && y >= 0 && x < immagine.Width && y < immagine.Height
          && immagine.GetPixel(x, y) is { Alpha: > 0 } colore && colore.WithAlpha(byte.MaxValue) != _preso)
      {
         SKColor preso = colore.WithAlpha(byte.MaxValue);
         _preso = preso;
         OpzioniToni opzioni = Opzioni();
         _regolazione.Prova(r => r is LivelliTonali l ? ToniAutomatici.DalColore(l, punto, preso, opzioni) : r);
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

   internal void Aggiorna()
   {
      //Con altri livelli si riparte da tutti i canali, e il contagocce non è più per loro
      IReadOnlyList<(long, int)> adesso = Ha ? _regolazione.Chiavi : [];
      if (!adesso.SequenceEqual(_livelli))
      {
         _livelli = adesso;
         Canale = CanaleToni.Rgb;
         LasciaContagocce();
      }

      if (!Puo || (_conContagocce is not null && _conContagocce != _documento()))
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
         voce.Modificato = Valori?.Di(voce.Canale) is ToniCanale toni && toni != ToniCanale.Neutro;
      }

      foreach (CampoRegolazione campo in Campi)
      {
         campo.Aggiorna();
      }

      OnPropertyChanged(string.Empty);
   }

   internal void AggiornaTesti()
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
