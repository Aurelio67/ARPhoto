using System.Globalization;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// La densità o la sfumatura delle maschere dei livelli selezionati, nel pannello Proprietà
/// </summary>
/// <param name="pannello">Il pannello che dà il documento e mostra la prova</param>
/// <param name="sfumatura">È la sfumatura, in pixel; altrimenti la densità, in percentuale</param>
public sealed class CampoMaschera(ProprietaViewModel pannello, bool sfumatura) : CampoNumerico
{
   //Il cursore della sfumatura cresce sempre più in fretta: metà corsa sono circa 30 pixel, e i valori piccoli si scelgono con precisione
   private static readonly double _crescita = Math.Log(ProprietaMaschera.SfumaturaMassima + 1);

   private readonly string _chiave = sfumatura ? "proprieta.sfumatura." : "proprieta.densita.";

   /// <summary>Dà il valore alle maschere dei livelli selezionati di un documento, in una sola operazione</summary>
   public Action<DocumentoViewModel, double>? Imposta { get; set; }

   private StatoDocumento? Stato => pannello.Documento?.Documento.Stato;

   private IReadOnlyList<MascheraLivello> Maschere => Stato is StatoDocumento s ? [.. ProprietaMaschera.Mostrate(s).Select(i => s.Livelli[i].Maschera!)] : [];

   public override string Etichetta => Lingua.Istanza.T(_chiave + "etichetta");

   public override bool Possibile => Stato is StatoDocumento s && ProprietaMaschera.Modificabili(s).Count > 0;

   public override string Suggerimento => Stato is StatoDocumento s && !Possibile ? MainWindowViewModel.MotivoNoTogliMaschera(s, applica: false) : Lingua.Istanza.T(_chiave + "suggerimento");

   public override bool CursoreInVista => true;

   public override double Larghezza => 74;

   public override double Massimo => sfumatura ? ProprietaMaschera.SfumaturaMassima : 100;

   public override string Segni => sfumatura ? ",.- pxPX" : base.Segni;

   public override double PassoFreccia => sfumatura ? 0.1 : 1;

   protected override double? DelDocumento => Maschere is { Count: > 0 } maschere ? Di(maschere[^1]) : null;

   protected override bool Uguali => Maschere.Select(Di).Distinct().Count() == 1;

   protected override double Predefinito => sfumatura ? 0 : 100;

   protected override string TestoSpento => string.Empty;

   private double Di(MascheraLivello maschera) => sfumatura ? maschera.Sfumatura : maschera.Densita;

   public override void InTrascinamento(bool si) => pannello.InTrascinamento = si;

   public override void Esegui(string idFunzione) => pannello.Comando?.Invoke(idFunzione);

   protected override double DaCursore(double posto) => sfumatura ? Math.Exp(posto / 100 * _crescita) - 1 : posto;

   protected override double InCursore(double valore) => sfumatura ? Math.Log(valore + 1) / _crescita * 100 : valore;

   protected override string Scritto(double valore) => sfumatura ? valore.ToString("0.0", CultureInfo.CurrentCulture) + " px" : $"{valore:0}%";

   protected override double Arrotonda(double valore) => sfumatura ? ProprietaMaschera.Arrotonda(valore) : Math.Round(valore, MidpointRounding.AwayFromZero);

   protected override double? Leggi(string testo) => ProprietaMaschera.Leggi(testo) is double valore ? Math.Round(valore, sfumatura ? 1 : 0, MidpointRounding.AwayFromZero) : null;

   protected override void MostraProva(double valore) =>
      pannello.Anteprima(s => sfumatura ? ProprietaMaschera.Sfumatura(s, valore) : ProprietaMaschera.Densita(s, (int)valore));

   protected override void FermaProva() => pannello.Anteprima(null);

   protected override void Applica(double valore)
   {
      if (pannello.Documento is DocumentoViewModel documento)
      {
         Imposta?.Invoke(documento, valore);
      }
   }

   protected override void AvvisaValore(double? limite) =>
      pannello.Avvisa?.Invoke(limite is double valore ? Lingua.Istanza.F(_chiave + "limite", Scritto(valore)) : Lingua.Istanza.T(_chiave + "nonValida"));
}
