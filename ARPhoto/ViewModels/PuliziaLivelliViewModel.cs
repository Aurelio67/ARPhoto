using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using Avalonia.Media.Imaging;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using CommunityToolkit.Mvvm.ComponentModel;
using SkiaSharp;

namespace ARPhoto.ViewModels;

/// <summary>Una riga di "Che cosa cambia": un livello che si elimina o che prende un altro nome. Si può togliere dalla pulizia, e il nome si può correggere</summary>
public sealed partial class RigaPulizia(Livello livello, VocePulizia voce) : ObservableObject
{
   //Il doppio dei 32 punti della riga, per gli schermi ad alta densità
   private const int LatoMiniatura = 64;

   private static readonly ConditionalWeakTable<SKBitmap, Bitmap> _miniature = [];

   public int Indice { get; } = voce.Indice;

   public string NomeAttuale { get; } = livello.Nome;

   /// <summary>Il nome proposto; null se il livello si elimina</summary>
   public string? NomeProposto { get; } = voce.Nome;

   /// <summary>Un gruppo non ha miniatura: si vede la cartella</summary>
   public bool Gruppo { get; } = livello.Gruppo;

   public bool SiElimina => NomeProposto is null;

   public bool SiRinomina => !SiElimina;

   public bool VaVia => SiElimina && Scelta;

   /// <summary>È vuoto, ma la riga è stata tolta dalla pulizia</summary>
   public bool RestaVuoto => SiElimina && !Scelta;

   /// <summary>La riga fa parte della pulizia</summary>
   [ObservableProperty]
   [NotifyPropertyChangedFor(nameof(VaVia), nameof(RestaVuoto))]
   public partial bool Scelta { get; set; } = true;

   [ObservableProperty]
   public partial string NomeNuovo { get; set; } = voce.Nome ?? string.Empty;

   /// <summary>Solo la parte che contiene qualcosa: è quella che dà il nome (un livello vuoto si vede intero). Si crea quando la riga si vede</summary>
   public Bitmap? Miniatura
   {
      get
      {
         if (Gruppo)
         {
            return null;
         }

         try
         {
            return _miniature.GetValue(livello.Pixel, _ =>
            {
               using SKBitmap piccola = MiniaturaLivello.Crea(livello, LatoMiniatura, soloContenuto: true);
               using SKData png = piccola.Encode(SKEncodedImageFormat.Png, 100);
               using MemoryStream flusso = new(png.ToArray());
               return new Bitmap(flusso);
            });
         }
         catch (OutOfMemoryException ex)
         {
            Log.Warning(ex, "Miniatura del livello non creata");
            return null;
         }
      }
   }

   /// <summary>Quello che si farebbe adesso; con il nome cancellato vale quello proposto</summary>
   public VocePulizia Voce => new(Indice, SiElimina ? null : string.IsNullOrWhiteSpace(NomeNuovo) ? NomeProposto : NomeNuovo);
}

/// <summary>
/// Finestra Pulizia livelli: le scelte e l'elenco di quello che cambierebbe, rifatto a ogni scelta. Le righe tolte e i nomi corretti
/// si ricordano finché la finestra è aperta
/// </summary>
public sealed partial class PuliziaLivelliViewModel : ObservableObject
{
   private readonly StatoDocumento _stato;
   private readonly bool _volevaSelezionati;

   //Per posto e nome proposto: cambiando "Applica a" la proposta può essere un'altra
   private readonly Dictionary<(int Indice, string? Proposto), RigaPulizia> _righe = [];

   public PuliziaLivelliViewModel(StatoDocumento stato, OpzioniPulizia opzioni)
   {
      _stato = stato;
      _volevaSelezionati = opzioni.SoloSelezionati;
      EliminaVuoti = opzioni.EliminaVuoti;
      Rinomina = opzioni.Rinomina;
      ApplicaA = opzioni.SoloSelezionati && PuoSelezionati ? 1 : 0;
      Aggiorna();
   }

   [ObservableProperty]
   public partial bool EliminaVuoti { get; set; }

   [ObservableProperty]
   public partial bool Rinomina { get; set; }

   /// <summary>0 = intero documento, 1 = livelli selezionati</summary>
   [ObservableProperty]
   public partial int ApplicaA { get; set; }

   public bool PuoSelezionati => _stato.Selezionati.Any(i => !_stato.Livelli[i].Sfondo);

   public string VoceSelezionati => PuoSelezionati
      ? Lingua.Istanza.F("pulizia.selezionati.quanti", _stato.Selezionati.Count)
      : Lingua.Istanza.T("pulizia.selezionati", "Livelli selezionati");

   /// <summary>I nomi secondo il soggetto servono un modello che lo riconosca: arriva con la selezione del soggetto</summary>
   public string? MotivoSoggetto { get; } = OpzioneElenco.NonRealizzata("select.subject");

   public ObservableCollection<RigaPulizia> Righe { get; } = [];

   public bool HaRighe => Righe.Count > 0;

   /// <summary>Al posto dell'elenco, se non c'è niente da fare</summary>
   public string TestoVuoto => !EliminaVuoti && !Rinomina ? Lingua.Istanza.T("pulizia.nessunaScelta", "Scegli che cosa fare: eliminare i vuoti, rinominare o tutti e due")
      : _piano is { VuotoRimasto: true } ? Lingua.Istanza.T("pulizia.soloVuoto", "C'è solo un livello vuoto: resta, perché un documento ha sempre un livello")
      : !Rinomina ? Lingua.Istanza.T("pulizia.nienteVuoti", "Nessun livello vuoto da eliminare")
      : !EliminaVuoti ? Lingua.Istanza.T("pulizia.nienteNomi", "Nessun livello da rinominare")
      : Lingua.Istanza.T("pulizia.niente", "Niente da pulire: non ci sono livelli vuoti né nomi da cambiare");

   /// <summary>Quanti livelli si eliminano e quanti si rinominano, contando le righe scelte</summary>
   public string Riepilogo => HaRighe ? Conta(Voci) : string.Empty;

   /// <summary>I livelli che restano com'erano e perché, e quelli che cambiano aspetto</summary>
   [ObservableProperty]
   public partial string Note { get; set; } = string.Empty;

   public bool PuoApplicare => Righe.Any(r => r.Scelta);

   public IReadOnlyList<VocePulizia> Voci => [.. Righe.Where(r => r.Scelta).Select(r => r.Voce)];

   /// <summary>Le scelte da ricordare. Senza una selezione "Livelli selezionati" non si poteva scegliere: resta quella di prima</summary>
   public OpzioniPulizia Opzioni => new() { EliminaVuoti = EliminaVuoti, Rinomina = Rinomina, SoloSelezionati = PuoSelezionati ? ApplicaA == 1 : _volevaSelezionati };

   /// <summary>"2 da eliminare · 3 da rinominare"</summary>
   private static string Conta(IReadOnlyList<VocePulizia> voci)
   {
      int eliminati = voci.Count(v => v.Nome is null);
      return Lingua.Istanza.F("pulizia.riepilogo", eliminati, voci.Count - eliminati);
   }

   partial void OnEliminaVuotiChanged(bool value) => Aggiorna();

   partial void OnRinominaChanged(bool value) => Aggiorna();

   partial void OnApplicaAChanged(int value) => Aggiorna();

   private PianoPulizia? _piano;

   private void Aggiorna()
   {
      _piano = PulisciLivelli.Prepara(_stato, new OpzioniPulizia { EliminaVuoti = EliminaVuoti, Rinomina = Rinomina, SoloSelezionati = ApplicaA == 1 },
         NomiLivelli.Automatico, NomiLivelli.Contenuto);
      Righe.Clear();
      foreach (VocePulizia voce in _piano.Voci)
      {
         if (!_righe.TryGetValue((voce.Indice, voce.Nome), out RigaPulizia? riga))
         {
            riga = new RigaPulizia(_stato.Livelli[voce.Indice], voce);
            riga.PropertyChanged += (_, e) =>
            {
               if (e.PropertyName == nameof(RigaPulizia.Scelta))
               {
                  AggiornaTesti();
               }
            };
            _righe[(voce.Indice, voce.Nome)] = riga;
         }

         Righe.Add(riga);
      }

      AggiornaTesti();
   }

   private void AggiornaTesti()
   {
      List<string> note = [];
      if (HaRighe && _piano is { VuotoRimasto: true })
      {
         note.Add(Lingua.Istanza.T("pulizia.nota.tuttiVuoti", "Sono tutti vuoti: ne resta uno, perché un documento ha sempre un livello."));
      }

      if (PulisciLivelli.Liberati(_stato, [.. Voci.Where(v => v.Nome is null).Select(v => v.Indice)]) is > 0 and int liberati)
      {
         note.Add(Lingua.Istanza.F("pulizia.nota.liberati", liberati));
      }

      if (_piano is { Bloccati: > 0 } b)
      {
         note.Add(Lingua.Istanza.F("pulizia.nota.bloccati", b.Bloccati));
      }

      if (_piano is { NomiPropri: > 0 } p)
      {
         note.Add(Lingua.Istanza.F("pulizia.nota.nomiPropri", p.NomiPropri));
      }

      Note = string.Join(Environment.NewLine, note);
      OnPropertyChanged(nameof(HaRighe));
      OnPropertyChanged(nameof(TestoVuoto));
      OnPropertyChanged(nameof(Riepilogo));
      OnPropertyChanged(nameof(PuoApplicare));
   }
}
