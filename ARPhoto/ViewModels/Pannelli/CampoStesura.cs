using ARPhoto.Localizzazione;
using ARPhoto.Modello;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// L'angolo o la scala del contenuto dei livelli di riempimento selezionati, nel pannello Proprietà
/// </summary>
/// <param name="contenuto">Da dove si leggono i livelli e chi li cambia</param>
/// <param name="scala">È la scala, in percento; altrimenti l'angolo, in gradi</param>
/// <param name="predefinito">Il valore di un riempimento nuovo</param>
/// <param name="suggerimento">La chiave del testo che dice che cosa cambia</param>
public sealed class CampoStesura(ProprietaRiempimentoViewModel contenuto, bool scala, double predefinito, string suggerimento) : CampoNumerico
{
   private const double Giro = 360;

   private readonly string _chiave = scala ? "proprieta.scala." : "proprieta.angolo.";

   private IReadOnlyList<int> Valori => contenuto.Valori(scala);

   public override string Etichetta => Lingua.Istanza.T(scala ? "effetti.scala" : "effetti.angolo");

   public override bool Possibile => contenuto.Puo;

   public override string Suggerimento => contenuto.Puo ? Lingua.Istanza.T(suggerimento) : contenuto.Motivo;

   public override bool CursoreInVista => true;

   public override double Larghezza => 62;

   public override double Minimo => scala ? StesuraSfumatura.ScalaMinimaRiempimento : -Giro / 2;

   public override double Massimo => scala ? StesuraSfumatura.ScalaMassimaRiempimento : Giro / 2;

   public override string Segni => scala ? base.Segni : ",.-°";

   protected override double? DelDocumento => Valori is { Count: > 0 } valori ? valori[^1] : null;

   protected override bool Uguali => Valori.Distinct().Count() == 1;

   protected override double Predefinito => predefinito;

   protected override string TestoSpento => string.Empty;

   /// <summary>L'angolo cambia di un grado per pixel, e gira</summary>
   public override double Trascinato(double valore, double pixel) => scala ? base.Trascinato(valore, pixel) : Limita(valore + pixel);

   public override void InTrascinamento(bool si) => contenuto.InTrascinamento(si);

   public override void Esegui(string idFunzione) => contenuto.Esegui(idFunzione);

   protected override double DaCursore(double posto) => scala ? SceltaSfumaturaViewModel.DaCursore(posto * 2) : (posto / 100 * Giro) - (Giro / 2);

   protected override double InCursore(double valore) => scala ? SceltaSfumaturaViewModel.InCursore(valore) / 2 : (valore + (Giro / 2)) / Giro * 100;

   //Oltre i 180 gradi si ricomincia dall'altra parte
   protected override double Limita(double valore) => scala || Math.Abs(valore) <= Giro / 2 ? base.Limita(valore) : LuceGlobale.Giro((int)Arrotonda(valore));

   protected override string Scritto(double valore) => scala ? $"{valore:0}%" : $"{valore:0}°";

   protected override double Arrotonda(double valore) => Math.Round(valore, MidpointRounding.AwayFromZero);

   protected override double? Leggi(string testo) =>
      ProprietaMaschera.Leggi(testo.Replace("°", string.Empty)) is double valore ? scala ? Arrotonda(valore) : Limita(Arrotonda(valore)) : null;

   protected override void MostraProva(double valore) => contenuto.Prova(c => contenuto.Con(c, scala, (int)valore));

   protected override void FermaProva() => contenuto.Prova(null);

   protected override void Applica(double valore) => contenuto.Cambia(c => contenuto.Con(c, scala, (int)valore));

   protected override void AvvisaValore(double? limite) =>
      contenuto.Avvisa(limite is double valore ? Lingua.Istanza.F(_chiave + "limite", Scritto(valore)) : Lingua.Istanza.T(_chiave + "nonValida"));
}
