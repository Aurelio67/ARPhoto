using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;
using SkiaSharp;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// Quello che le Proprietà hanno in comune per le regolazioni con valori pronti e contagocce (livelli tonali, curve, esposizione, tonalità/saturazione, bilanciamento colore, bianco e nero, filtro fotografico, miscelatore canale, ricerca colore, colore selettivo, colore e vividezza, chiarezza e rimozione foschia, grana, trasformazione OpenColorIO): i valori pronti e salvati, i loro file
/// e i contagocce, che prendono i colori dal quadro
/// </summary>
public abstract partial class ParteRegolazioneViewModel : ObservableObject, IScelteSulQuadro
{
   private readonly ProprietaRegolazioneViewModel _regolazione;
   private readonly Func<DocumentoViewModel?> _documento;
   private IReadOnlyList<(long, int)> _livelli = [];

   /// <param name="regolazione">Da dove si leggono i livelli e chi li cambia</param>
   /// <param name="documento">Il documento del pannello</param>
   /// <param name="contagocce">I contagocce che ha; null = quelli del nero, del grigio e del bianco</param>
   protected ParteRegolazioneViewModel(ProprietaRegolazioneViewModel regolazione, Func<DocumentoViewModel?> documento, IReadOnlyList<PuntoToni>? contagocce = null)
   {
      _regolazione = regolazione;
      _documento = documento;
      Contagocce = [.. (contagocce ?? Enum.GetValues<PuntoToni>()).Select(p => new VoceContagocce(p, UsaContagocce, Descrivi, TintaDi))];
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

   /// <summary>I valori con cui un contagocce porta quel colore dove deve</summary>
   protected abstract RegolazioneLivello DalColore(RegolazioneLivello valori, PuntoToni punto, SKColor colore);

   /// <summary>L'estensione del file per i valori di adesso</summary>
   public abstract string Estensione { get; }

   /// <summary>Le estensioni dei file che si possono leggere</summary>
   public abstract IReadOnlyList<string> Estensioni { get; }

   /// <summary>I tipi di file fra cui scegliere quando se ne legge uno; prima quello che li ha tutti</summary>
   public virtual IReadOnlyList<(string Testo, IReadOnlyList<string> Estensioni)> TipiDaLeggere => [(Lingua.Istanza.T(Chiave + ".file"), Estensioni)];

   public abstract RegolazioneLivello Leggi(string percorso);

   public abstract void Scrivi(string percorso, RegolazioneLivello valori);

   internal abstract IReadOnlyList<CampoRegolazione> Campi { get; }

   #endregion

   /// <summary>I valori salvati dall'utente, con il loro nome</summary>
   public Func<IEnumerable<(string Nome, RegolazioneLivello? Valori)>> Salvati { get; set; } = () => [];

   /// <summary>I valori del più alto dei livelli selezionati; null se la regolazione è un'altra</summary>
   public RegolazioneLivello? Attuali => _regolazione.Regolazioni is { Count: > 0 } r && Sua(r[^1]) ? r[^1] : null;

   public bool Ha => Attuali is not null;

   public bool Puo => Ha && _regolazione.Puo;

   /// <summary>I canali fra cui scegliere; nessuno se la regolazione li cambia sempre insieme</summary>
   public virtual IReadOnlyList<VoceCanaleToni> Canali => [];

   /// <summary>Il più alto dei livelli che si regolano o, se sono tutti bloccati, di quelli selezionati</summary>
   internal static int? Posto(StatoDocumento stato) => RegolazioneLivelli.Modificabili(stato) is { Count: > 0 } liberi ? liberi[^1] : RegolazioneLivelli.Selezionate(stato) is { Count: > 0 } tutti ? tutti[^1] : null;

   /// <summary>Si passa a un altro canale o a un altro livello: quello che si era scelto prima non vale più</summary>
   protected virtual void AltriValori()
   {
   }

   #region Valori pronti

   /// <summary>I valori di partenza hanno un nome loro, in cima all'elenco</summary>
   protected virtual bool ConPredefinito => true;

   /// <summary>Il nome dei valori di partenza nell'elenco</summary>
   protected virtual string NomePredefinito => Lingua.Istanza.T("regolazione.livelli.pronti.predefinito", "Predefinito");

   /// <summary>Il nome dei valori che non sono nell'elenco</summary>
   protected virtual string NomePersonale => Lingua.Istanza.T("regolazione.livelli.pronti.personale", "Personale");

   /// <summary>Il nome da proporre salvando i valori di adesso</summary>
   internal virtual string NomeProposto => Lingua.Istanza.F(Chiave + ".nome", Salvati().Count() + 1);

   /// <summary>Il colore da mostrare accanto a dei valori pronti; null = nessuno</summary>
   protected virtual IBrush? CampioneDi(RegolazioneLivello valori) => null;

   /// <summary>Due regolazioni hanno gli stessi valori, per l'elenco di quelli pronti</summary>
   protected virtual bool Stessi(RegolazioneLivello uno, RegolazioneLivello altro) => uno.Equals(altro);

   /// <summary>Una regolazione ha quei valori pronti, anche se il resto è diverso</summary>
   protected virtual bool StessiPronti(RegolazioneLivello pronto, RegolazioneLivello altro) => Stessi(pronto, altro);

   /// <summary>Che cosa diventa una regolazione con quei valori pronti</summary>
   protected virtual RegolazioneLivello DaPronto(RegolazioneLivello adesso, RegolazioneLivello pronto) => pronto;

   /// <summary>Che cosa diventa una regolazione con dei valori salvati o letti da un file</summary>
   protected virtual RegolazioneLivello DaSalvato(RegolazioneLivello adesso, RegolazioneLivello salvato) => salvato;

   //Il nome dei valori di partenza o di quelli pronti che sono gli stessi; null se non ce ne sono
   private string? NomeTra(Func<RegolazioneLivello, RegolazioneLivello, bool> stessi, RegolazioneLivello valori) =>
      ConPredefinito && stessi(valori.Ripristinata, valori) ? NomePredefinito
      : Pronti.FirstOrDefault(p => stessi(p.Valori, valori)) is { Chiave: string chiave } ? NomePronto(chiave) : null;

   /// <summary>Il nome dei valori di adesso, se sono fra quelli pronti o salvati</summary>
   public string Predefinito => Attuali is not RegolazioneLivello valori ? string.Empty
      : NomeTra(Stessi, valori) ?? Salvato ?? NomeTra(StessiPronti, valori) ?? NomePersonale;

   /// <summary>Il nome dei valori salvati dall'utente che sono quelli di adesso</summary>
   internal string? Salvato => Attuali is RegolazioneLivello valori ? Salvati().FirstOrDefault(p => p.Valori is not null && Stessi(p.Valori, valori)).Nome : null;

   private string NomePronto(string chiave) => Lingua.Istanza.T(Chiave + ".pronti." + chiave);

   /// <summary>Il menu dei valori pronti, con quelli salvati e come se ne aggiungono altri</summary>
   public IReadOnlyList<VoceMenu> VociPredefiniti(Func<string, bool, VoceMenu> voce)
   {
      RegolazioneLivello? adesso = Attuali;
      IReadOnlyList<(string Nome, RegolazioneLivello? Valori)> salvati = [.. Salvati().Where(p => p.Valori is not null)];
      return
      [
         .. ConPredefinito ? [Uno(NomePredefinito, Neutri, pronti: true), VoceMenu.Separatore] : Array.Empty<VoceMenu>(),
         .. Pronti.Select(p => Uno(NomePronto(p.Chiave), p.Valori, pronti: true)),
         .. salvati.Count > 0 ? [VoceMenu.Separatore, .. salvati.Select(p => Uno(p.Nome, p.Valori!, pronti: false))] : Array.Empty<VoceMenu>(),
         VoceMenu.Separatore,
         voce("layer.adjustment.preset.save", Ha), voce("layer.adjustment.preset.delete", Salvato is not null),
         VoceMenu.Separatore,
         voce("layer.adjustment.preset.load", Puo), voce("layer.adjustment.preset.export", Ha)
      ];

      VoceMenu Uno(string nome, RegolazioneLivello valori, bool pronti) => new()
      {
         Titolo = VoceMenu.Letterale(nome), Tinta = CampioneDi(valori), Attiva = Puo, Comando = new RelayCommand(() => Usa(r => pronti ? DaPronto(r, valori) : DaSalvato(r, valori))),
         Spuntata = adesso is not null && (Stessi(valori, adesso) || (pronti && Salvato is null && StessiPronti(valori, adesso)))
      };
   }

   /// <summary>I livelli selezionati prendono tutti quei valori</summary>
   internal void Usa(RegolazioneLivello valori) => Usa(r => DaSalvato(r, valori));

   private void Usa(Func<RegolazioneLivello, RegolazioneLivello> come)
   {
      _regolazione.ConfermaInSospeso();
      _regolazione.Cambia(r => Sua(r) ? come(r) : r);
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

   /// <summary>I contagocce hanno una riga loro; uno solo di solito sta accanto al valore che cambia</summary>
   public virtual bool ContagocceInRiga => Contagocce.Count != 1;

   /// <summary>Il contagocce acceso; null = nessuno</summary>
   public PuntoToni? ContagocceAcceso => Contagocce.FirstOrDefault(c => c.Acceso)?.Punto;

   /// <summary>Il quadro è di un contagocce o di un altro strumento di questa parte del pannello</summary>
   protected bool PrendeIlQuadro => _quadro is not null;

   public virtual StandardCursorType? Puntatore => StandardCursorType.Cross;

   /// <summary>Accende un contagocce, o lo spegne se è già acceso</summary>
   public virtual void UsaContagocce(PuntoToni punto)
   {
      bool accende = Puo && ContagocceAcceso != punto;
      LasciaContagocce();
      if (accende && Prende(Lingua.Istanza.T("regolazione.livelli.contagocce.acceso", "Clicca sull'immagine il punto da usare: trascinando si prova · Esc: spegne il contagocce")))
      {
         Contagocce.First(c => c.Punto == punto).Acceso = true;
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
         string? rifiuto = Rifiuta(punto, colore);
         if (rifiuto is null)
         {
            _regolazione.Cambia(r => Sua(r) ? DalColore(r, punto, colore) : r);
         }

         _regolazione.Avvisa(rifiuto ?? Lingua.Istanza.F(Chiave + ".contagocce.preso", colore.Red, colore.Green, colore.Blue));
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
         _regolazione.Prova(r => Sua(r) ? DalColore(r, punto, preso) : r);
      }
   }

   /// <summary>Che cosa fa un contagocce</summary>
   protected abstract string Descrivi(PuntoToni punto);

   /// <summary>Il colore a cui porta un contagocce</summary>
   protected abstract IBrush TintaDi(PuntoToni punto);

   /// <summary>Perché da quel colore il contagocce non può prendere un valore; null se può</summary>
   protected virtual string? Rifiuta(PuntoToni punto, SKColor colore) => null;

   #endregion

   #region Dal pannello

   internal virtual void Aggiorna()
   {
      //Con altri livelli il contagocce non è più per loro
      IReadOnlyList<(long, int)> adesso = Ha ? _regolazione.Chiavi : [];
      if (!adesso.SequenceEqual(_livelli))
      {
         _livelli = adesso;
         AltriLivelli();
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

      AggiornaParte();
      foreach (CampoRegolazione campo in Campi)
      {
         campo.Aggiorna();
      }

      OnPropertyChanged(string.Empty);
   }

   /// <summary>I livelli selezionati sono altri, o nessuno</summary>
   protected virtual void AltriLivelli()
   {
   }

   /// <summary>Quello che si aggiorna prima dei campi</summary>
   protected virtual void AggiornaParte()
   {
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
