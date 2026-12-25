using Avalonia.Media;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.Servizi;
using SkiaSharp;

namespace ARPhoto.ViewModels;

/// <summary>
/// Gli effetti nella finestra Stile livello: le caselle dell'elenco e le pagine. Spegnere una casella tiene i valori finché la finestra è aperta;
/// alla conferma un effetto spento da qui se ne va, uno che era già spento nel pannello resta
/// </summary>
public sealed partial class StileLivelloViewModel
{
   private const int ColoriRecentiMassimi = 10;

   //I valori dell'ultima Sovrapposizione colore: il prossimo livello parte da qui, finché l'app è aperta
   private static SovrapposizioneColore? _ultima;

   /// <summary>Le scelte come valgono per il livello, premendo OK: senza gli effetti spenti da qui. I valori nuovi si ricordano per il prossimo effetto</summary>
   public OpzioniFusione Conferma()
   {
      EffettoLivello[] restano = [.. _opzioni.Effetti.Elenco.Where(e => e.Acceso || _iniziali.Effetti.Elenco.Contains(e))];
      if (_opzioni.Effetti.Di(TipoEffetto.SovrapposizioneColore) is SovrapposizioneColore { Acceso: true } colore && colore != _iniziali.Effetti.Di(TipoEffetto.SovrapposizioneColore))
      {
         _ultima = colore;
      }

      return _opzioni with { Effetti = restano.Length == 0 ? EffettiLivello.Nessuno : _opzioni.Effetti with { Elenco = restano } };
   }

   /// <summary>I metodi di un effetto: tutti, tranne Attraversa che è dei gruppi</summary>
   public IReadOnlyList<MetodoFusione> MetodiEffetto { get; } = AspettoLivelli.Metodi;

   /// <summary>La Sovrapposizione colore del livello, o i valori che avrebbe accendendola</summary>
   public SovrapposizioneColore Colore
   {
      get => _opzioni.Effetti.Di(TipoEffetto.SovrapposizioneColore) as SovrapposizioneColore ?? _ultima ?? Predefinita;
      private set => Opzioni = _opzioni with { Effetti = _opzioni.Effetti.Con(value) };
   }

   public MetodoFusione MetodoColore
   {
      get => Colore.Metodo;
      set => Colore = Colore with { Metodo = value };
   }

   public double OpacitaColore
   {
      get => Math.Round(Colore.Opacita * 100);
      set => Colore = Colore with { Opacita = Math.Round(Math.Clamp(value, 0, 100)) / 100 };
   }

   public IBrush Tinta => new SolidColorBrush(TintaScelta);

   /// <summary>Il colore dell'effetto, come lo vuole la finestra di scelta</summary>
   public Color TintaScelta
   {
      get => Color.FromRgb(Colore.Colore.Red, Colore.Colore.Green, Colore.Colore.Blue);
      set => Colore = Colore with { Colore = new SKColor(value.R, value.G, value.B) };
   }

   public string CodiceTinta => Codice(Colore.Colore);

   /// <summary>Gli ultimi colori scelti per un effetto</summary>
   public IReadOnlyList<ColoreRecente> Recenti => [.. _impostazioni.ColoriRecenti.Where(c => Color.TryParse(c, out _)).Select(c => new ColoreRecente(c, Color.Parse(c)))];

   public bool ConRecenti => Recenti.Count > 0;

   public string? SuggerimentoContagocce { get; } = OpzioneElenco.NonRealizzata("tool.eyedropper");

   public string? SuggerimentoCampioni { get; } = OpzioneElenco.NonRealizzata("window.panel.campioni");

   private SovrapposizioneColore Predefinita => _impostazioni.SovrapposizioneColore is { } v && SKColor.TryParse(v.Colore, out SKColor colore)
      ? new SovrapposizioneColore { Metodo = v.Metodo, Colore = colore.WithAlpha(255), Opacita = Math.Clamp(v.Opacita, 0, 100) / 100.0 }
      : SovrapposizioneColore.Iniziale;

   /// <summary>Un colore confermato entra fra i recenti, per primo</summary>
   public void Ricorda(Color colore)
   {
      string codice = Codice(new SKColor(colore.R, colore.G, colore.B));
      _impostazioni.ColoriRecenti = [codice, .. _impostazioni.ColoriRecenti.Where(c => !c.Equals(codice, StringComparison.OrdinalIgnoreCase)).Take(ColoriRecentiMassimi - 1)];
      _salva?.Invoke();
      OnPropertyChanged(nameof(Recenti));
      OnPropertyChanged(nameof(ConRecenti));
   }

   [RelayCommand]
   private void UsaRecente(ColoreRecente recente) => TintaScelta = recente.Colore;

   /// <summary>I valori di adesso sono quelli con cui nascono le prossime Sovrapposizioni colore, anche nelle prossime sessioni</summary>
   [RelayCommand]
   private void ImpostaPredefinito()
   {
      SovrapposizioneColore adesso = Colore;
      _impostazioni.SovrapposizioneColore = new ValoriSovrapposizioneColore { Metodo = adesso.Metodo, Colore = Codice(adesso.Colore), Opacita = (int)Math.Round(adesso.Opacita * 100) };
      _ultima = null;
      _salva?.Invoke();
      Messaggio = Lingua.Istanza.T("effetti.predefinitoSalvato", "Predefinito salvato");
   }

   /// <summary>I valori predefiniti; con <paramref name="originali"/> quelli dell'app, e il predefinito personale si dimentica</summary>
   public void RipristinaPredefinito(bool originali)
   {
      bool personale = originali && _impostazioni.SovrapposizioneColore is not null;
      if (personale)
      {
         _impostazioni.SovrapposizioneColore = null;
         _salva?.Invoke();
      }

      Colore = Predefinita with { Acceso = Colore.Acceso };
      Messaggio = personale ? Lingua.Istanza.T("effetti.originaliRimessi", "Valori originali rimessi") : null;
   }

   /// <summary>Che cosa è successo premendo i pulsanti dei valori predefiniti; al primo cambio sparisce</summary>
   [ObservableProperty]
   public partial string? Messaggio { get; private set; }

   private void Accendi(TipoEffetto tipo, bool acceso)
   {
      EffettoLivello? effetto = _opzioni.Effetti.Di(tipo) ?? (tipo == TipoEffetto.SovrapposizioneColore && acceso ? Colore : null);
      if (effetto is not null)
      {
         //Accendere un effetto quando sono tutti nascosti li mostra: altrimenti non si vedrebbe niente
         Opzioni = _opzioni with { Effetti = _opzioni.Effetti.Con(effetto with { Acceso = acceso }) with { Visibili = acceso || _opzioni.Effetti.Visibili } };
      }
   }

   private void AggiornaCaselle()
   {
      _aggiornaCaselle = true;
      foreach (VoceStile voce in Voci)
      {
         voce.Accesa = voce.Tipo is TipoEffetto tipo && _opzioni.Effetti.Di(tipo) is { Acceso: true } && _opzioni.Effetti.Visibili;
      }

      _aggiornaCaselle = false;
   }

   private static string Codice(SKColor colore) => $"#{colore.Red:X2}{colore.Green:X2}{colore.Blue:X2}";
}

/// <summary>Un colore scelto da poco, da riprendere con un clic</summary>
public sealed record ColoreRecente(string Codice, Color Colore)
{
   public IBrush Pennello { get; } = new SolidColorBrush(Colore);
}
