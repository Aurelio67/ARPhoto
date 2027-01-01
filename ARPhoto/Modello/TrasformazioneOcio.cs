using ARPhoto.Enums;
using ARPhoto.Modello.Ocio;
using ARPhoto.Servizi;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Trasformazione OpenColorIO: cambia i colori come dice una configurazione, in uno dei modi di <see cref="TipoTrasformazione"/>. Ogni modo tiene le sue scelte anche mentre se ne usa un altro.
/// I conti sono in <see cref="CatenaColore"/>, e per le immagini in <see cref="ContoPronto"/>
/// </summary>
public sealed record TrasformazioneOcio(ConfigurazioneColore Configurazione) : RegolazioneLivello
{
   private const int Ricordate = 12;

   private static readonly byte[] _uguali = [.. Enumerable.Range(0, 256).Select(v => (byte)v)];
   private static readonly byte[] _piena = [.. Enumerable.Repeat(byte.MaxValue, 256)];

   private static readonly List<(TrasformazioneOcio Chiave, Lazy<(ContoPronto Conto, ErroreConfigurazione? Errore)> Pronto)> _pronte = [];
   private static readonly List<((TrasformazioneOcio, string) Chiave, TabellaColori Tabella)> _tabelle = [];

   /// <summary>I valori di partenza: da uno spazio a un altro, ancora da scegliere</summary>
   public static TrasformazioneOcio Nuova(ConfigurazioneColore configurazione) => new TrasformazioneOcio(configurazione).ConDiPartenza();

   public TipoTrasformazione Tipo { get; init; }

   /// <summary>Le trasformazioni pronte che quella configurazione sa fare, con la chiave del loro nome</summary>
   public static IReadOnlyList<(string Chiave, TrasformazioneOcio Valori)> Pronte(ConfigurazioneColore c)
   {
      TrasformazioneOcio base0 = Nuova(c);
      string documento = c.DelDocumento.Nome;
      SchermoColore? schermo = c.Schermo("sRGB - Display") ?? c.Schermi.FirstOrDefault();
      string? cinema = schermo?.Visioni.FirstOrDefault(v => v.Nome.StartsWith("ACES", StringComparison.Ordinal))?.Nome;
      return
      [
         .. Da("acescct", "ACEScct"), .. Da("acescg", "ACEScg"), .. Da("lineare", "Linear Rec.709 (sRGB)"),
         .. schermo is null || cinema is null ? [] : new[] { ("cinema", Mostra(false)), ("cinemaContraria", Mostra(true)) },
         ("caldo", Corregge(new(new(1.03, 1, 0.965), new(0, 0, 0), new(1, 1, 1), 1.03))), ("freddo", Corregge(new(new(0.965, 1, 1.03), new(0, 0, 0), new(1, 1, 1), 0.97))),
         ("contrasto", Corregge(new(new(1.18, 1.18, 1.18), new(-0.072, -0.072, -0.072), new(1.02, 1.02, 1.02), 1.08))), ("sbiadito", Corregge(new(new(0.86, 0.86, 0.86), new(0.055, 0.055, 0.06), new(1, 1, 1), 0.8)))
      ];

      IEnumerable<(string, TrasformazioneOcio)> Da(string chiave, string spazio) => c.Spazio(spazio) is SpazioColore da ? [(chiave, base0 with { Ingresso = da.Nome, Uscita = documento })] : [];

      TrasformazioneOcio Mostra(bool contraria) => base0 with { Tipo = TipoTrasformazione.Schermo, Schermo = schermo!.Nome, Visione = cinema!, SchermoContrario = contraria };

      TrasformazioneOcio Corregge(ValoriCdl valori) => base0 with { Tipo = TipoTrasformazione.Cdl, Cdl = valori };
   }

   /// <summary>Lo spazio da cui si parte; vuoto = da scegliere. Può essere anche un ruolo</summary>
   public string Ingresso { get; init; } = string.Empty;

   public string Uscita { get; init; } = string.Empty;

   /// <summary>Lo spazio dei colori da mostrare su uno schermo</summary>
   public string SpazioSchermo { get; init; } = string.Empty;

   public string Schermo { get; init; } = string.Empty;

   public string Visione { get; init; } = string.Empty;

   /// <summary>Dai colori dello schermo torna a quelli dello spazio</summary>
   public bool SchermoContrario { get; init; }

   /// <summary>Lo spazio in cui si fa la correzione CDL</summary>
   public string SpazioCdl { get; init; } = string.Empty;

   public ValoriCdl Cdl { get; init; } = ValoriCdl.Neutri;

   /// <summary>Le correzioni del file che si è caricato; null = nessuno. Non cambia i colori</summary>
   public RaccoltaCdl? Raccolta { get; init; }

   public string Nominata { get; init; } = string.Empty;

   public bool NominataContraria { get; init; }

   /// <summary>L'arrotondamento a 8 bit cambia da un punto all'altro: le sfumature lente non diventano a strisce</summary>
   public bool Dithering { get; init; }

   public override bool Neutra => Pronto.Conto.Passi.Count == 0;

   public override RegolazioneLivello Ripristinata => Nuova(Configurazione) with { Dithering = Dithering };

   /// <summary>Le scelte del suo tipo ci sono tutte</summary>
   public bool Completa => Tipo switch
   {
      TipoTrasformazione.Spazi => Ingresso.Length > 0 && Uscita.Length > 0,
      TipoTrasformazione.Schermo => Schermo.Length > 0 && Visione.Length > 0,
      TipoTrasformazione.Nominata => Nominata.Length > 0,
      _ => true
   };

   /// <summary>Perché non si può fare; null se si può. I colori intanto restano com'erano</summary>
   public ErroreConfigurazione? Errore => Pronto.Errore;

   /// <summary>La trasformazione che torna indietro; una correzione CDL non ha un verso, e resta com'è</summary>
   public TrasformazioneOcio Contraria => Tipo switch
   {
      TipoTrasformazione.Schermo => this with { SchermoContrario = !SchermoContrario },
      TipoTrasformazione.Nominata => this with { NominataContraria = !NominataContraria },
      TipoTrasformazione.Spazi => this with { Ingresso = Uscita, Uscita = Ingresso },
      _ => this
   };

   /// <summary>Le stesse scelte con un'altra configurazione: quello che non ha si toglie</summary>
   public TrasformazioneOcio Con(ConfigurazioneColore altra)
   {
      return (this with
      {
         Configurazione = altra, Ingresso = Tenuto(Ingresso), Uscita = Tenuto(Uscita), SpazioSchermo = Tenuto(SpazioSchermo), SpazioCdl = Tenuto(SpazioCdl),
         Schermo = altra.Schermo(Schermo)?.Nome ?? string.Empty, Visione = altra.Visione(Schermo, Visione)?.Nome ?? string.Empty, Nominata = altra.Nominata(Nominata)?.Nome ?? string.Empty
      }).ConDiPartenza();

      string Tenuto(string nome) => altra.Spazio(nome) is null ? string.Empty : nome;
   }

   private TrasformazioneOcio ConDiPartenza() => this with
   {
      SpazioSchermo = SpazioSchermo.Length > 0 ? SpazioSchermo : Configurazione.DelDocumento.Nome,
      SpazioCdl = SpazioCdl.Length > 0 ? SpazioCdl : (Configurazione.Spazio("color_timing") ?? Configurazione.DelDocumento).Nome
   };

   #region Colori

   private (ContoPronto Conto, ErroreConfigurazione? Errore) Pronto => Trova(_pronte, Chiave, chiave => new Lazy<(ContoPronto, ErroreConfigurazione?)>(chiave.Prepara)).Value;

   //Contano solo le scelte del suo tipo: le altre, cambiando, non fanno rifare i conti
   private TrasformazioneOcio Chiave => Tipo switch
   {
      TipoTrasformazione.Schermo => new(Configurazione) { Tipo = Tipo, SpazioSchermo = SpazioSchermo, Schermo = Schermo, Visione = Visione, SchermoContrario = SchermoContrario },
      TipoTrasformazione.Cdl => new(Configurazione) { Tipo = Tipo, SpazioCdl = SpazioCdl, Cdl = Cdl },
      TipoTrasformazione.Nominata => new(Configurazione) { Tipo = Tipo, Nominata = Nominata, NominataContraria = NominataContraria },
      _ => new(Configurazione) { Ingresso = Ingresso, Uscita = Uscita }
   };

   //Le ultime usate restano pronte: un documento si ricompone tante volte, e una griglia non si prepara in un attimo
   private static T Trova<TChiave, T>(List<(TChiave Chiave, T Pronta)> pronte, TChiave chiave, Func<TChiave, T> nuova) where TChiave : notnull
   {
      lock (pronte)
      {
         int posto = pronte.FindIndex(p => p.Chiave.Equals(chiave));
         (TChiave, T Pronta) trovata = posto >= 0 ? pronte[posto] : (chiave, nuova(chiave));
         if (posto >= 0)
         {
            pronte.RemoveAt(posto);
         }
         else if (pronte.Count == Ricordate)
         {
            pronte.RemoveAt(0);
         }

         pronte.Add(trovata);
         return trovata.Pronta;
      }
   }

   private (ContoPronto, ErroreConfigurazione?) Prepara()
   {
      if (!Completa || (Tipo == TipoTrasformazione.Cdl && Cdl == ValoriCdl.Neutri))
      {
         return (ContoPronto.Niente, null);
      }

      try
      {
         ConfigurazioneColore c = Configurazione;
         return (ContoPronto.Di(Tipo switch
         {
            TipoTrasformazione.Schermo => CatenaColore.Schermo(c, SpazioSchermo, Schermo, Visione, SchermoContrario),
            TipoTrasformazione.Cdl => CatenaColore.InSpazio(c, c.DelDocumento.Nome, SpazioCdl, Cdl.Operazione),
            TipoTrasformazione.Nominata => CatenaColore.Nominata(c, Nominata, NominataContraria),
            _ => CatenaColore.Spazi(c, Ingresso, Uscita)
         }), null);
      }
      catch (ErroreConfigurazione ex)
      {
         return (ContoPronto.Niente, ex);
      }
   }

   /// <summary>Che cosa diventa un colore da 0 a 1, senza dithering</summary>
   public (double R, double G, double B) Cambiato(double r, double g, double b)
   {
      Colore c = Pronto.Conto.Applica(new(r, g, b));
      return (c.R, c.G, c.B);
   }

   public override SKColorFilter Filtro() => Neutra ? SKColorFilter.CreateTable(_piena, _uguali, _uguali, _uguali) : ProgrammaOcio.Filtro(Pronto.Conto);

   public override SKShader Applica(SKShader colori) => Dithering && !Neutra ? ProgrammaOcio.Applica(Pronto.Conto, colori) : base.Applica(colori);

   /// <summary>Gli stessi colori in una tabella, per i file che non hanno questa regolazione</summary>
   /// <param name="nome">Il nome della tabella nel file</param>
   public TabellaColori InTabella(string nome)
   {
      const int Lato = 65;
      return Trova(_tabelle, (Chiave, nome), _ =>
      {
         ContenutoTabella contenuto = ContenutoTabella.Di(Lato, Cambiato);
         //Un profilo, e non un cube: dentro un PSD basta quello, e occupa un terzo
         return new(nome, FormatoTabella.DeviceLink, "ocio:" + Guid.NewGuid(), () => contenuto, () => ProfiloColore.Scrivi(nome, contenuto));
      });
   }

   #endregion
}
