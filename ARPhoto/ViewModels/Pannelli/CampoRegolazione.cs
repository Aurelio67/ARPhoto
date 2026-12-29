using ARPhoto.Localizzazione;
using ARPhoto.Modello;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Un valore dei livelli di regolazione selezionati, nel pannello Proprietà: un numero intero, con lo zero in mezzo al cursore</summary>
/// <param name="regolazione">Da dove si leggono i livelli e chi li cambia</param>
/// <param name="etichetta">La chiave del nome; con ".suggerimento", ".limite" e ".nonValida" in fondo, quelle degli altri testi</param>
/// <param name="valore">Il valore di una regolazione; null se non è di quelle che lo hanno</param>
/// <param name="con">La stessa regolazione con un altro valore</param>
/// <param name="limiti">I valori che può avere in quella regolazione</param>
public sealed class CampoRegolazione(ProprietaRegolazioneViewModel regolazione, string etichetta, Func<RegolazioneLivello, int?> valore, Func<RegolazioneLivello, int, RegolazioneLivello> con,
   Func<RegolazioneLivello, (int Minimo, int Massimo)> limiti) : CampoNumerico
{
   private const double MetaCursore = 50;

   private List<int> Valori => [.. regolazione.Regolazioni.Select(valore).OfType<int>()];

   private (int Minimo, int Massimo) Limiti => regolazione.Regolazioni is { Count: > 0 } r && valore(r[^1]) is not null ? limiti(r[^1]) : (-100, 100);

   public override string Etichetta => Lingua.Istanza.T(etichetta);

   public override bool Possibile => regolazione.Puo;

   public override string Suggerimento => regolazione.Puo ? Lingua.Istanza.F(etichetta + ".suggerimento", Minimo, Massimo) : regolazione.Motivo;

   public override bool CursoreInVista => true;

   public override double Larghezza => 52;

   public override double Minimo => Limiti.Minimo;

   public override double Massimo => Limiti.Massimo;

   public override string Segni => "-+";

   protected override double? DelDocumento => Valori is { Count: > 0 } valori ? valori[^1] : null;

   protected override bool Uguali => Valori.Distinct().Count() == 1;

   protected override double Predefinito => 0;

   protected override string TestoSpento => string.Empty;

   /// <summary>Un'unità per pixel</summary>
   public override double Trascinato(double valore, double pixel) => Limita(valore + pixel);

   public override void InTrascinamento(bool si) => regolazione.InTrascinamento(si);

   public override void Esegui(string idFunzione) => regolazione.Esegui(idFunzione);

   protected override double DaCursore(double posto) => posto < MetaCursore ? Minimo * (1 - (posto / MetaCursore)) : Massimo * ((posto / MetaCursore) - 1);

   protected override double InCursore(double valore) => MetaCursore * (1 + (valore < 0 ? -valore / Minimo : valore / Massimo));

   protected override string Scritto(double valore) => $"{valore:0}";

   protected override double Arrotonda(double valore) => Math.Round(valore, MidpointRounding.AwayFromZero);

   protected override double? Leggi(string testo) => ProprietaMaschera.Leggi(testo.TrimStart('+')) is double letto ? Arrotonda(letto) : null;

   protected override void MostraProva(double valore) => regolazione.Prova(r => con(r, (int)valore));

   protected override void FermaProva() => regolazione.Prova(null);

   protected override void Applica(double valore) => regolazione.Cambia(r => con(r, (int)valore), this);

   protected override void AvvisaValore(double? limite) =>
      regolazione.Avvisa(limite is double valore ? Lingua.Istanza.F(etichetta + ".limite", Scritto(Minimo), Scritto(Massimo), Scritto(valore)) : Lingua.Istanza.T(etichetta + ".nonValida"));
}
