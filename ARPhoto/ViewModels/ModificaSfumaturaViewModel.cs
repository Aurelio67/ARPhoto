using Avalonia.Media;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using SkiaSharp;

namespace ARPhoto.ViewModels;

/// <summary>Che cosa è scelto sulla barra di una sfumatura: un punto di colore o di opacità, o il punto medio che lo precede</summary>
/// <param name="Indice">Il posto fra i punti dello stesso tipo; -1 se niente è scelto</param>
public readonly record struct SceltaPunto(bool Opacita, int Indice, bool Medio = false)
{
   public static SceltaPunto Nessuna { get; } = new(false, -1);
}

/// <summary>
/// La finestra dove si modifica una sfumatura: l'elenco da cui partire, il nome, i punti con i loro valori o le scelte di una a disturbo. Ogni cambio si vede subito sul quadro
/// </summary>
public sealed partial class ModificaSfumaturaViewModel : ObservableObject
{
   private const int PercentoMedioMinimo = 5, PercentoMedioMassimo = 95;

   private readonly Action<Gradiente>? _prova;
   private Rumore _rumore = Rumore.Iniziale;
   private Gradiente _gradiente;

   public ModificaSfumaturaViewModel(Gradiente iniziale, MetodoSfumatura metodo, ElencoSfumatureViewModel elenco, Action<Gradiente>? prova = null)
   {
      Elenco = elenco;
      Metodo = metodo;
      _prova = prova;
      _gradiente = iniziale;
      _rumore = iniziale.Rumore ?? _rumore;
      Nome = NomeAttuale;
      elenco.Evidenzia(iniziale);
      elenco.Scelta += Usa;
   }

   public ElencoSfumatureViewModel Elenco { get; }

   /// <summary>Come si passa da un colore all'altro nell'effetto: la barra li mostra così</summary>
   public MetodoSfumatura Metodo { get; }

   /// <summary>La sfumatura di adesso; senza nome se non è una di quelle dell'elenco</summary>
   public Gradiente Gradiente
   {
      get => _gradiente;
      set
      {
         if (value is null || _gradiente.Equals(value))
         {
            return;
         }

         _gradiente = value.Con(Elenco.Trova(value)?.Gradiente.Nome ?? string.Empty);
         _rumore = value.Rumore ?? _rumore;
         Elenco.Evidenzia(_gradiente);
         Nome = NomeAttuale;
         OnPropertyChanged(string.Empty);
         _prova?.Invoke(_gradiente);
      }
   }

   /// <summary>Il nome con cui la sfumatura entrerebbe nell'elenco</summary>
   [ObservableProperty]
   public partial string Nome { get; set; }

   public SceltaPunto Scelto
   {
      get;
      set
      {
         if (SetProperty(ref field, value))
         {
            OnPropertyChanged(string.Empty);
         }
      }
   } = SceltaPunto.Nessuna;

   /// <summary>Non riceve più le scelte dell'elenco, che resta alla finestra dell'effetto</summary>
   public void Chiudi() => Elenco.Scelta -= Usa;

   #region Tipo

   /// <summary>I tipi: a punti o a disturbo</summary>
   public IReadOnlyList<string> Tipi { get; } = [Lingua.Istanza.T("sfumature.tipo.punti", "A punti"), Lingua.Istanza.T("sfumature.tipo.disturbo", "A disturbo")];

   public int Tipo
   {
      get => ConDisturbo ? 1 : 0;
      set
      {
         //L'elenco manda -1 mentre si chiude
         if (value >= 0 && value != Tipo)
         {
            Scelto = SceltaPunto.Nessuna;
            Gradiente = Con(rumore: value == 1 ? _rumore : null);
         }
      }
   }

   public bool ConDisturbo => _gradiente.Rumore is not null;

   public bool APunti => !ConDisturbo;

   public double Morbidezza
   {
      get => _gradiente.Morbidezza;
      set => Gradiente = new(string.Empty, _gradiente.Colori, _gradiente.Opacita, (int)Math.Round(value));
   }

   /// <summary>La morbidezza conta solo con i passaggi che la usano</summary>
   public bool MorbidezzaConta => Metodo is not (MetodoSfumatura.Uniforme or MetodoSfumatura.Strisce);

   public string SuggerimentoMorbidezza => MorbidezzaConta
      ? Lingua.Istanza.T("sfumature.morbidezza.descrizione", "Quanto si arrotondano i passaggi vicino ai punti: a 0 sono tutti dritti")
      : Lingua.Istanza.T("sfumature.morbidezza.spenta", "Con i passaggi Uniforme e Strisce la morbidezza non cambia niente: conta con Percettivo, Lineare e Classico");

   #endregion

   #region Punto scelto

   public bool HaPunto => Scelto.Indice >= 0 && Scelto.Indice < Quanti;

   public bool HaColore => HaPunto && !Scelto.Opacita && !Scelto.Medio;

   public bool HaOpacita => HaPunto && Scelto.Opacita && !Scelto.Medio;

   /// <summary>Due punti devono restare</summary>
   public bool PuoEliminare => HaPunto && !Scelto.Medio && Quanti > 2;

   public Color Colore
   {
      get => HaColore && _gradiente.Colori[Scelto.Indice].Colore is SKColor c ? Color.FromRgb(c.Red, c.Green, c.Blue) : Colors.Transparent;
      set
      {
         if (HaColore)
         {
            Cambia(_gradiente.Colori[Scelto.Indice] with { Colore = new SKColor(value.R, value.G, value.B), Origine = OrigineColore.Scelto });
         }
      }
   }

   public IBrush Tinta => new SolidColorBrush(Colore);

   public string CodiceColore => HaColore ? $"#{Colore.R:X2}{Colore.G:X2}{Colore.B:X2}" : string.Empty;

   /// <summary>Da dove viene il colore: primo piano e sfondo arrivano con i loro strumenti</summary>
   public IReadOnlyList<OpzioneElenco> Origini { get; } =
   [
      new(Lingua.Istanza.T("sfumature.origine.scelto", "Scelto")),
      new(Lingua.Istanza.T("sfumature.origine.primoPiano", "Primo piano"), "tools.defaultColors"),
      new(Lingua.Istanza.T("sfumature.origine.sfondo", "Sfondo"), "tools.defaultColors")
   ];

   public decimal? Opacita
   {
      get => HaOpacita ? _gradiente.Opacita[Scelto.Indice].Opacita : null;
      set
      {
         if (HaOpacita && value is decimal v)
         {
            Cambia(_gradiente.Opacita[Scelto.Indice] with { Opacita = (int)Math.Round(Math.Clamp(v, 0, 100)) });
         }
      }
   }

   public double CursoreOpacita
   {
      get => (double)(Opacita ?? 100);
      set
      {
         if (HaOpacita)
         {
            Opacita = (decimal)value;
         }
      }
   }

   /// <summary>In percento: di un punto lungo tutta la sfumatura, di un punto medio fra i suoi due vicini</summary>
   public decimal? Posto
   {
      get => !HaPunto ? null : Scelto.Medio ? MedioDi(Scelto) : (decimal)Math.Round(PostoDi(Scelto) * 100.0 / Gradiente.Lunghezza);
      set
      {
         if (HaPunto && value is decimal v && v != Posto)
         {
            if (Scelto.Medio)
            {
               SpostaMedio(Scelto, (int)Math.Round(v));
            }
            else
            {
               Sposta((int)Math.Round((double)v * Gradiente.Lunghezza / 100));
            }

            //Se si è fermato prima, il campo mostra dov'è
            OnPropertyChanged(nameof(Posto));
         }
      }
   }

   public decimal PostoMinimo => HaPunto && Scelto.Medio ? PercentoMedioMinimo : 0;

   public decimal PostoMassimo => HaPunto && Scelto.Medio ? PercentoMedioMassimo : 100;

   private int Quanti => Scelto.Opacita ? _gradiente.Opacita.Count : _gradiente.Colori.Count;

   public int PostoDi(SceltaPunto punto) => punto.Opacita ? _gradiente.Opacita[punto.Indice].Posto : _gradiente.Colori[punto.Indice].Posto;

   public int MedioDi(SceltaPunto punto) => punto.Opacita ? _gradiente.Opacita[punto.Indice].Medio : _gradiente.Colori[punto.Indice].Medio;

   /// <summary>Un punto nuovo, con il colore o l'opacità che la sfumatura ha già lì, e diventa quello scelto</summary>
   public void Aggiungi(bool opacita, int posto)
   {
      posto = Math.Clamp(posto, 0, Gradiente.Lunghezza);
      if ((opacita ? _gradiente.Opacita.Count : _gradiente.Colori.Count) >= Gradiente.PuntiMassimi)
      {
         return;
      }

      ReadOnlySpan<float> qui = RampaSfumatura.Di(_gradiente, Metodo).Valori.AsSpan(posto * 4, 4);
      if (opacita)
      {
         PuntoOpacita nuovo = new(posto, (int)Math.Round(qui[3] * 100));
         int indice = _gradiente.Opacita.Count(p => p.Posto <= posto);
         Gradiente = Con(opacita: [.. _gradiente.Opacita, nuovo]);
         Scelto = new(true, indice);
      }
      else
      {
         PuntoColore nuovo = new(posto, new SKColor(Byte(qui[0]), Byte(qui[1]), Byte(qui[2])));
         int indice = _gradiente.Colori.Count(p => p.Posto <= posto);
         Gradiente = Con(colori: [.. _gradiente.Colori, nuovo]);
         Scelto = new(false, indice);
      }

      static byte Byte(float valore) => (byte)Math.Round(valore * 255);
   }

   /// <summary>Il punto scelto cambia posto: può scavalcare gli altri</summary>
   public void Sposta(int posto)
   {
      if (!HaPunto || Scelto.Medio)
      {
         return;
      }

      posto = Math.Clamp(posto, 0, Gradiente.Lunghezza);
      int scelto = Scelto.Indice;
      bool avanti = posto > PostoDi(Scelto);
      //Fra due punti nello stesso posto resta dalla parte da cui arriva
      int nuovo = scelto;
      if (Scelto.Opacita)
      {
         List<PuntoOpacita> altri = [.. _gradiente.Opacita.Where((_, i) => i != scelto)];
         nuovo = altri.Count(p => avanti ? p.Posto < posto : p.Posto < posto || (p.Posto == posto && altri.IndexOf(p) < scelto));
         altri.Insert(nuovo, _gradiente.Opacita[scelto] with { Posto = posto });
         Gradiente = Con(opacita: altri);
      }
      else
      {
         List<PuntoColore> altri = [.. _gradiente.Colori.Where((_, i) => i != scelto)];
         nuovo = altri.Count(p => avanti ? p.Posto < posto : p.Posto < posto || (p.Posto == posto && altri.IndexOf(p) < scelto));
         altri.Insert(nuovo, _gradiente.Colori[scelto] with { Posto = posto });
         Gradiente = Con(colori: altri);
      }

      Scelto = Scelto with { Indice = nuovo };
   }

   public void SpostaMedio(SceltaPunto punto, int medio)
   {
      medio = Math.Clamp(medio, PercentoMedioMinimo, PercentoMedioMassimo);
      Gradiente = punto.Opacita
         ? Con(opacita: [.. _gradiente.Opacita.Select((p, i) => i == punto.Indice ? p with { Medio = medio } : p)])
         : Con(colori: [.. _gradiente.Colori.Select((p, i) => i == punto.Indice ? p with { Medio = medio } : p)]);
   }

   [RelayCommand]
   public void Elimina()
   {
      if (PuoEliminare)
      {
         SceltaPunto via = Scelto;
         Scelto = SceltaPunto.Nessuna;
         Gradiente = via.Opacita ? Con(opacita: [.. _gradiente.Opacita.Where((_, i) => i != via.Indice)]) : Con(colori: [.. _gradiente.Colori.Where((_, i) => i != via.Indice)]);
      }
   }

   /// <summary>I punti di colore alla stessa distanza l'uno dall'altro, con i punti medi a metà</summary>
   [RelayCommand]
   private void Distribuisci()
   {
      int tratti = _gradiente.Colori.Count - 1;
      if (tratti > 0)
      {
         Gradiente = Con(colori: [.. _gradiente.Colori.Select((p, i) => p with { Posto = (int)Math.Round((double)i * Gradiente.Lunghezza / tratti), Medio = 50 })]);
      }
   }

   /// <summary>La fine diventa l'inizio: colori, opacità e punti medi</summary>
   [RelayCommand]
   private void Capovolgi()
   {
      IReadOnlyList<PuntoColore> c = _gradiente.Colori;
      IReadOnlyList<PuntoOpacita> o = _gradiente.Opacita;
      //Il punto medio sta con il punto che lo segue: capovolgendo passa all'altro capo del suo tratto
      PuntoColore[] colori = [.. c.Select((p, i) => p with { Posto = Gradiente.Lunghezza - p.Posto, Medio = i + 1 < c.Count ? 100 - c[i + 1].Medio : 50 }).Reverse()];
      PuntoOpacita[] opacita = [.. o.Select((p, i) => p with { Posto = Gradiente.Lunghezza - p.Posto, Medio = i + 1 < o.Count ? 100 - o[i + 1].Medio : 50 }).Reverse()];
      Scelto = HaPunto && !Scelto.Medio ? Scelto with { Indice = Quanti - 1 - Scelto.Indice } : SceltaPunto.Nessuna;
      Gradiente = Con(colori, opacita);
   }

   private void Cambia(PuntoColore punto) => Gradiente = Con(colori: [.. _gradiente.Colori.Select((p, i) => i == Scelto.Indice ? punto : p)]);

   private void Cambia(PuntoOpacita punto) => Gradiente = Con(opacita: [.. _gradiente.Opacita.Select((p, i) => i == Scelto.Indice ? punto : p)]);

   private Gradiente Con(IReadOnlyList<PuntoColore>? colori = null, IReadOnlyList<PuntoOpacita>? opacita = null, Rumore? rumore = null) =>
      new(string.Empty, colori ?? _gradiente.Colori, opacita ?? _gradiente.Opacita, _gradiente.Morbidezza, rumore);

   #endregion

   #region Disturbo

   public double Rugosita
   {
      get => _rumore.Rugosita;
      set => ConRumore(_rumore with { Rugosita = Percento(value) });
   }

   /// <summary>I modelli di colore, nell'ordine dell'enum</summary>
   public IReadOnlyList<string> ModelliColore { get; } =
   [
      Lingua.Istanza.T("sfumature.modello.rgb", "RGB"), Lingua.Istanza.T("sfumature.modello.hsb", "HSB"), Lingua.Istanza.T("sfumature.modello.lab", "Lab")
   ];

   public int ModelloScelto
   {
      get => (int)_rumore.Modello;
      set
      {
         if (value >= 0 && value != ModelloScelto)
         {
            ConRumore(_rumore with { Modello = (ModelloColoreRumore)value, Minimi = Rumore.Iniziale.Minimi, Massimi = Rumore.Iniziale.Massimi });
         }
      }
   }

   public string Canale1 => NomeCanale(0);

   public string Canale2 => NomeCanale(1);

   public string Canale3 => NomeCanale(2);

   public double Minimo1
   {
      get => _rumore.Minimi[0];
      set => ConEstremo(0, value, minimo: true);
   }

   public double Minimo2
   {
      get => _rumore.Minimi[1];
      set => ConEstremo(1, value, minimo: true);
   }

   public double Minimo3
   {
      get => _rumore.Minimi[2];
      set => ConEstremo(2, value, minimo: true);
   }

   public double Massimo1
   {
      get => _rumore.Massimi[0];
      set => ConEstremo(0, value, minimo: false);
   }

   public double Massimo2
   {
      get => _rumore.Massimi[1];
      set => ConEstremo(1, value, minimo: false);
   }

   public double Massimo3
   {
      get => _rumore.Massimi[2];
      set => ConEstremo(2, value, minimo: false);
   }

   public bool LimitaColori
   {
      get => _rumore.LimitaColori;
      set => ConRumore(_rumore with { LimitaColori = value });
   }

   public bool AggiungiTrasparenza
   {
      get => _rumore.ConTrasparenza;
      set => ConRumore(_rumore with { ConTrasparenza = value });
   }

   /// <summary>Altri colori a caso, con le stesse scelte</summary>
   [RelayCommand]
   private void Casuale() => ConRumore(_rumore with { Seme = Random.Shared.Next(1, int.MaxValue) });

   private void ConRumore(Rumore rumore)
   {
      if (ConDisturbo)
      {
         Gradiente = Con(rumore: rumore);
      }
   }

   //Un estremo spinge l'altro, senza scavalcarlo
   private void ConEstremo(int canale, double valore, bool minimo)
   {
      int v = Percento(valore);
      int[] minimi = [.. _rumore.Minimi], massimi = [.. _rumore.Massimi];
      (minimo ? minimi : massimi)[canale] = v;
      if (minimo)
      {
         massimi[canale] = Math.Max(massimi[canale], v);
      }
      else
      {
         minimi[canale] = Math.Min(minimi[canale], v);
      }

      ConRumore(_rumore with { Minimi = minimi, Massimi = massimi });
   }

   private string NomeCanale(int canale) => (_rumore.Modello, canale) switch
   {
      (ModelloColoreRumore.Rgb, 0) => Lingua.Istanza.T("sfumature.canale.rosso", "Rosso:"),
      (ModelloColoreRumore.Rgb, 1) => Lingua.Istanza.T("sfumature.canale.verde", "Verde:"),
      (ModelloColoreRumore.Rgb, _) => Lingua.Istanza.T("sfumature.canale.blu", "Blu:"),
      (ModelloColoreRumore.Hsb, 0) => Lingua.Istanza.T("sfumature.canale.tonalita", "Tonalità:"),
      (ModelloColoreRumore.Hsb, 1) => Lingua.Istanza.T("sfumature.canale.saturazione", "Saturazione:"),
      (ModelloColoreRumore.Hsb, _) => Lingua.Istanza.T("sfumature.canale.luminosita", "Luminosità:"),
      (_, 0) => Lingua.Istanza.T("sfumature.canale.luminosita", "Luminosità:"),
      (_, 1) => Lingua.Istanza.T("sfumature.canale.a", "Verde-rosso:"),
      _ => Lingua.Istanza.T("sfumature.canale.b", "Blu-giallo:")
   };

   private static int Percento(double valore) => (int)Math.Round(Math.Clamp(valore, 0, 100));

   #endregion

   /// <summary>Riparte da un'altra sfumatura</summary>
   public void Usa(Gradiente gradiente)
   {
      Scelto = SceltaPunto.Nessuna;
      Gradiente = gradiente;
      //Scegliendone una uguale con un altro nome la curva non cambia: il nome sì
      _gradiente = _gradiente.Con(gradiente.Nome);
      Nome = VoceSfumatura.NomeDi(gradiente);
   }

   /// <summary>La sfumatura di adesso entra nell'elenco, nel gruppo di quella evidenziata, con il nome scritto</summary>
   [RelayCommand]
   private void Nuova()
   {
      VoceSfumatura voce = Elenco.Aggiungi(_gradiente, Nome);
      _gradiente = voce.Gradiente;
      Elenco.Evidenzia(_gradiente);
      Nome = voce.Nome;
   }

   private string NomeAttuale => Elenco.Trova(_gradiente)?.Nome ?? VoceSfumatura.NomeDi(_gradiente);
}
