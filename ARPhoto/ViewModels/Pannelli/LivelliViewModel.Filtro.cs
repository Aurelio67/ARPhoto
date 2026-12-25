using Avalonia.Threading;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// Il filtro in cima al pannello: un criterio, il suo valore e l'interruttore. Ogni documento ha il suo (<see cref="ViewModels.Documenti.DocumentoViewModel.Filtro"/>).
/// Un livello che non si vede più, per il filtro o perché è cambiato lui, smette di essere selezionato.
/// </summary>
public sealed partial class LivelliViewModel
{
   //Mentre gli elenchi si rifanno non c'è una voce scelta: quella nuova arriva al controllo solo se prima ha letto null.
   //E le scelte che il controllo azzera da solo non sono dell'utente
   private bool _aggiornaFiltro;

   private FiltroLivelli Filtro => Documento?.Filtro ?? new FiltroLivelli();

   /// <summary>Il comando Trova livelli: il fuoco va nel campo del nome</summary>
   public event Action? NomeDaScrivere;

   /// <summary>Mostra o toglie la riga del filtro: va nelle impostazioni</summary>
   public Action<bool>? ImpostaRigaFiltro { get; set; }

   /// <summary>La riga del filtro si vede (☰ › Opzioni filtro)</summary>
   public bool RigaFiltro => Opzioni.MostraFiltro;

   public IReadOnlyList<VoceFiltro> Criteri { get; private set; } = [];

   /// <summary>I cinque pulsanti del criterio Tipo</summary>
   public IReadOnlyList<VoceFiltro> Tipi { get; private set; } = [];

   /// <summary>Le voci del secondo elenco: metodi, attributi o colori</summary>
   public IReadOnlyList<VoceFiltro> Valori { get; private set; } = [];

   public VoceFiltro? CriterioScelto
   {
      get => _aggiornaFiltro ? null : Criteri.FirstOrDefault(v => v.Valore.Equals(Filtro.Criterio));
      set
      {
         if (!_aggiornaFiltro && value?.Valore is CriterioFiltro criterio && criterio != Filtro.Criterio)
         {
            ImpostaFiltro(criterio == CriterioFiltro.Selezionati && Stato is StatoDocumento stato ? Filtro.Isola(stato) : Filtro with { Criterio = criterio });
         }
      }
   }

   public VoceFiltro? ValoreScelto
   {
      get => _aggiornaFiltro ? null : Valori.FirstOrDefault(v => v.Valore.Equals(Filtro.Criterio switch
      {
         CriterioFiltro.Effetto => Filtro.Effetto,
         CriterioFiltro.Metodo => Filtro.Metodo,
         CriterioFiltro.Colore => Filtro.Colore,
         _ => (object)(Filtro.Attributo, Filtro.SenzaAttributo)
      }));
      set
      {
         if (_aggiornaFiltro || value is null || value == ValoreScelto)
         {
            return;
         }

         switch (value.Valore)
         {
            case TipoEffetto effetto:
               ImpostaFiltro(Filtro with { Effetto = effetto });
               break;
            case MetodoFusione metodo:
               ImpostaFiltro(Filtro with { Metodo = metodo });
               break;
            case ColoreLivello colore:
               ImpostaFiltro(Filtro with { Colore = colore });
               break;
            case (AttributoLivello attributo, bool senza):
               ImpostaFiltro(Filtro with { Attributo = attributo, SenzaAttributo = senza });
               break;
         }
      }
   }

   /// <summary>Il nome da cercare: le righe cambiano mentre si scrive</summary>
   public string NomeFiltro
   {
      get => Filtro.Nome;
      set
      {
         if (HaDocumento && value is not null && value != Filtro.Nome)
         {
            ImpostaFiltro(Filtro with { Nome = value });
         }
      }
   }

   public bool PerTipo => Filtro.Criterio == CriterioFiltro.Tipo;

   public bool PerNome => Filtro.Criterio == CriterioFiltro.Nome;

   public bool PerValore => Filtro.Criterio is CriterioFiltro.Effetto or CriterioFiltro.Metodo or CriterioFiltro.Attributo or CriterioFiltro.Colore;

   /// <summary>L'interruttore: spento, le scelte restano ma non valgono</summary>
   public bool FiltroAcceso => Filtro.Acceso;

   /// <summary>Il filtro sta lavorando: l'interruttore è colorato</summary>
   public bool FiltroAttivo => HaDocumento && Filtro.Attivo;

   public MaterialIconKind IconaFiltro => Filtro.Acceso ? MaterialIconKind.FilterOutline : MaterialIconKind.FilterOffOutline;

   public string SuggerimentoFiltro => !Filtro.Acceso ? Lingua.Istanza.T("filtro.spento", "Il filtro è spento: si vedono tutti i livelli · Clic: lo riaccende con le stesse scelte")
      : Filtro.Attivo ? Lingua.Istanza.F("filtro.acceso", Righe.Count, Stato?.Livelli.Count ?? 0)
      : Lingua.Istanza.T("filtro.vuoto", "Si vedono tutti i livelli: scegli un tipo, scrivi un nome o usa un altro criterio · Clic: spegne il filtro");

   public bool NessunRisultato => FiltroAttivo && Righe.Count == 0;

   public string TestoNessunRisultato => Lingua.Istanza.T("filtro.nessuno", "Nessun livello corrisponde al filtro.");

   public string TestoMostraTutti => Lingua.Istanza.T("filtro.mostraTutti", "Mostra tutti i livelli");

   public string TestoCercaNome => Lingua.Istanza.T("filtro.cerca", "Nome del livello");

   /// <summary>Si vedono solo i livelli scelti con Isola livelli</summary>
   public bool Isolati => FiltroAttivo && Filtro.Criterio == CriterioFiltro.Selezionati;

   /// <summary>C'è qualcosa da isolare, o un isolamento da togliere</summary>
   public bool PuoIsolare => Isolati || Selezionati.Count > 0;

   public void CommutaFiltro() => ImpostaFiltro(Filtro with { Acceso = !Filtro.Acceso });

   /// <summary>Isola livelli: si vedono solo quelli selezionati; la seconda volta tutti, senza filtro</summary>
   public void CommutaIsolamento()
   {
      if (Isolati)
      {
         ImpostaFiltro(new FiltroLivelli());
      }
      else if (Stato is StatoDocumento stato)
      {
         if (stato.Selezionati.Count == 0)
         {
            Avvisa?.Invoke(MainWindowViewModel.MotivoNoElimina(stato));
         }
         else
         {
            ImpostaFiltro(Filtro.Isola(stato));
         }
      }
   }

   /// <summary>Trova livelli: criterio Nome, campo vuoto e fuoco lì</summary>
   public void TrovaPerNome()
   {
      if (HaDocumento)
      {
         CambiaRigaFiltro(true);
         ImpostaFiltro(Filtro with { Acceso = true, Criterio = CriterioFiltro.Nome, Nome = string.Empty });
         NomeDaScrivere?.Invoke();
      }
   }

   /// <summary>Il comando Filtra livelli: mostra la riga del filtro e, se c'è una scelta, la accende o la spegne</summary>
   public void FiltraDaComando()
   {
      CambiaRigaFiltro(true);
      if (HaDocumento)
      {
         if ((Filtro with { Acceso = true }).Attivo)
         {
            CommutaFiltro();
         }

         Avvisa?.Invoke(SuggerimentoFiltro);
      }
   }

   private void CambiaRigaFiltro(bool mostra)
   {
      if (Opzioni.MostraFiltro != mostra)
      {
         Opzioni.MostraFiltro = mostra;
         ImpostaRigaFiltro?.Invoke(mostra);
         OnPropertyChanged(nameof(RigaFiltro));
      }
   }

   private void ImpostaFiltro(FiltroLivelli nuovo)
   {
      if (Documento is DocumentoViewModel documento)
      {
         //Il nome che si stava scrivendo nella riga vale: la riga può sparire
         ConfermaInSospeso();
         documento.Filtro = nuovo;
         Aggiorna();
      }
   }

   //I livelli nascosti dal filtro smettono di essere selezionati. Dopo il resto lo dice la barra di stato, dove il comando scrive il suo nome
   private void TogliNascosti()
   {
      if (Documento is not DocumentoViewModel documento || !documento.Filtro.Attivo)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      IReadOnlyList<int> restano = documento.Filtro.Selezione(stato);
      int tolti = stato.Selezionati.Count - restano.Count;
      if (tolti > 0)
      {
         documento.Documento.SelezionaLivelli(restano);
         Dispatcher.UIThread.Post(() => Avvisa?.Invoke(Lingua.Istanza.F("filtro.tolti", tolti)), DispatcherPriority.Background);
      }
   }

   /// <summary>Le voci degli elenchi, nella lingua in uso</summary>
   private void PreparaFiltro()
   {
      Lingua l = Lingua.Istanza;
      Criteri =
      [
         Criterio(CriterioFiltro.Tipo, null),
         Criterio(CriterioFiltro.Nome, null),
         Criterio(CriterioFiltro.Effetto, null),
         Criterio(CriterioFiltro.Metodo, null),
         Criterio(CriterioFiltro.Attributo, null),
         Criterio(CriterioFiltro.Colore, null),
         Criterio(CriterioFiltro.OggettoAvanzato, "layer.smartObjects.convertiInOggettoAvanzato"),
         Criterio(CriterioFiltro.Selezionati, null),
         Criterio(CriterioFiltro.Tavola, "layer.new.artboard"),
         Criterio(CriterioFiltro.Gruppo, "layer.new.group")
      ];
      Tipi =
      [
         Tipo(TipoLivello.Pixel, MaterialIconKind.ImageOutline, null),
         Tipo(TipoLivello.Regolazione, MaterialIconKind.CircleHalfFull, "layer.newAdjustmentLayer.curve"),
         Tipo(TipoLivello.Testo, MaterialIconKind.FormatText, "tool.typeHorizontal"),
         Tipo(TipoLivello.Forma, MaterialIconKind.VectorSquare, "tool.rectangle"),
         Tipo(TipoLivello.OggettoAvanzato, MaterialIconKind.FileLinkOutline, "layer.smartObjects.convertiInOggettoAvanzato")
      ];
      _valoriDi = null;

      VoceFiltro Criterio(CriterioFiltro criterio, string? id)
      {
         string chiave = "filtro." + Chiave(criterio);
         return new(criterio, l.T(chiave, criterio.ToString()), id) { Spiegazione = l.T(chiave + ".descrizione", criterio.ToString()) };
      }

      VoceFiltro Tipo(TipoLivello tipo, MaterialIconKind icona, string? id)
      {
         string testo = l.T("filtro.tipo." + Chiave(tipo), tipo.ToString());
         return new(tipo, testo, id) { Icona = icona, ConIcona = true, Spiegazione = testo, Comando = new RelayCommand(() => ImpostaFiltro(Filtro with { Tipi = Filtro.Tipi ^ tipo })) };
      }
   }

   //Il criterio a cui servono i Valori di adesso
   private CriterioFiltro? _valoriDi;

   private void PreparaValori()
   {
      if (!PerValore || _valoriDi == Filtro.Criterio)
      {
         return;
      }

      _valoriDi = Filtro.Criterio;
      Valori = Filtro.Criterio switch
      {
         //Gli effetti che arrivano con altre funzioni si vedono spenti
         CriterioFiltro.Effetto => [.. Enum.GetValues<TipoEffetto>().Select(e => new VoceFiltro(e, VoceStile.Nome(e), VoceStile.IdFunzione(e)))],
         CriterioFiltro.Metodo => [.. AspettoLivelli.MetodiGruppo.Select(m => new VoceFiltro(m, NomiLivelli.Metodo(m)) { InizioGruppo = NomiLivelli.Separato(m, conAttraversa: true) })],
         CriterioFiltro.Colore => [.. Enum.GetValues<ColoreLivello>().Select(c => new VoceFiltro(c, NomiLivelli.Colore(c))
            {
               Tinta = NomiLivelli.Pennello(c),
               Icona = MaterialIconKind.CloseBoxOutline,
               ConIcona = c == ColoreLivello.Nessuno,
               InizioGruppo = c == ColoreLivello.Nessuno + 1
            })],
         _ => [.. Attributi(senza: false), .. Attributi(senza: true)]
      };
      OnPropertyChanged(nameof(Valori));
   }

   private static IEnumerable<VoceFiltro> Attributi(bool senza) => Enum.GetValues<AttributoLivello>().Select(a =>
      new VoceFiltro((a, senza), Lingua.Istanza.T($"filtro.{(senza ? "senza" : "con")}.{Chiave(a)}", a.ToString()), a switch
      {
         AttributoLivello.Collegato => "layer.linkLayers",
         AttributoLivello.MascheraLivello => "layer.layerMask.mostraTutto",
         AttributoLivello.MascheraVettoriale => "layer.vectorMask.add",
         AttributoLivello.Effetti => "layer.layerStyle.opzioniDiFusione",
         AttributoLivello.FusioneAvanzata => "layer.layerStyle.opzioniDiFusione",
         _ => null
      }) { InizioGruppo = senza && a == AttributoLivello.Visibile });

   private static string Chiave(Enum valore) => char.ToLowerInvariant(valore.ToString()[0]) + valore.ToString()[1..];

   private void AggiornaFiltro()
   {
      _aggiornaFiltro = true;
      if (Criteri.Count == 0)
      {
         PreparaFiltro();
         OnPropertyChanged(nameof(Criteri));
         OnPropertyChanged(nameof(Tipi));
      }

      PreparaValori();
      _aggiornaFiltro = false;
      foreach (VoceFiltro tipo in Tipi)
      {
         tipo.Scelta = tipo.Valore is TipoLivello t && Filtro.Tipi.HasFlag(t);
      }

      foreach (string nome in (string[])
         [
            nameof(CriterioScelto), nameof(ValoreScelto), nameof(NomeFiltro), nameof(PerTipo), nameof(PerNome), nameof(PerValore), nameof(FiltroAcceso),
            nameof(FiltroAttivo), nameof(IconaFiltro), nameof(SuggerimentoFiltro), nameof(NessunRisultato), nameof(RigaFiltro)
         ])
      {
         OnPropertyChanged(nome);
      }
   }

   private VoceMenu VociOpzioniFiltro() => new()
   {
      Titolo = Lingua.Istanza.T("livelli.opzioniFiltro", "Opzioni filtro"),
      Icona = MaterialIconKind.FilterOutline,
      Voci =
      [
         new VoceMenu { Titolo = Lingua.Istanza.T("filtro.mostra", "Mostra"), Spuntata = RigaFiltro, Comando = new RelayCommand(() => CambiaRigaFiltro(true)) },
         new VoceMenu { Titolo = Lingua.Istanza.T("filtro.nascondi", "Nascondi"), Spuntata = !RigaFiltro, Comando = new RelayCommand(() => CambiaRigaFiltro(false)) }
      ]
   };
}
