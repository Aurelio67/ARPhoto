using System.Globalization;
using Avalonia.Media;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Un valore dei livelli di regolazione selezionati, nel pannello Proprietà: un numero intero o con i decimali, con il valore che non cambia niente in mezzo al cursore</summary>
/// <param name="regolazione">Da dove si leggono i livelli e chi li cambia</param>
/// <param name="etichetta">La chiave del nome; con ".suggerimento", ".limite" e ".nonValida" in fondo, quelle degli altri testi</param>
/// <param name="valore">Il valore di una regolazione; null se non è di quelle che lo hanno</param>
/// <param name="con">La stessa regolazione con un altro valore</param>
/// <param name="limiti">I valori che può avere in quella regolazione</param>
public sealed class CampoRegolazione(ProprietaRegolazioneViewModel regolazione, string etichetta, Func<RegolazioneLivello, double?> valore, Func<RegolazioneLivello, double, RegolazioneLivello> con,
   Func<RegolazioneLivello, (double Minimo, double Massimo)> limiti) : CampoNumerico
{
   private const double MetaCursore = 50;

   /// <summary>Quanti decimali ha; con i decimali una freccia muove l'ultimo</summary>
   public int Decimali { get; init; }

   /// <summary>L'unità dopo il numero ("%" o "°"); si può anche non scrivere</summary>
   public string Unita { get; init; } = string.Empty;

   /// <summary>Ha il cursore sotto. Senza, lo muovono le maniglie di un'altra parte del pannello</summary>
   public bool ConCursore { get; init; } = true;

   /// <summary>Il valore della regolazione che non cambia niente: sta a metà del cursore</summary>
   public double Neutro
   {
      get => NeutroDi?.Invoke() ?? field;
      init;
   }

   /// <summary>Il valore a metà del cursore, se cambia con il resto della regolazione</summary>
   public Func<double>? NeutroDi { get; init; }

   /// <summary>I colori sotto il cursore, che dicono dove porta; null = nessuno</summary>
   public Func<IBrush?>? Striscia { get; init; }

   public override IBrush? Colori => Striscia?.Invoke();

   /// <summary>Come va il cursore: 1 sempre uguale, sopra 1 piano vicino a metà e più in fretta verso i limiti</summary>
   public double Curva { get; init; } = 1;

   /// <summary>Il cursore va in proporzione: a ogni passo il valore cresce della stessa parte di sé, così quelli piccoli hanno spazio anche con un massimo lontano. Vale solo con un minimo sopra zero</summary>
   public bool InProporzione { get; init; }

   /// <summary>La larghezza del campo</summary>
   public double Largo { get; init; } = 52;

   /// <summary>Che cosa si vede sul quadro mentre si prova, se non è la regolazione con quel valore</summary>
   public Func<RegolazioneLivello, RegolazioneLivello>? InProva { get; init; }

   /// <summary>Il valore c'è solo in certi momenti (un punto da scegliere): falso = il campo è spento, e <see cref="Spento"/> dice perché</summary>
   public Func<bool>? Attivo { get; init; }

   public Func<string>? Spento { get; init; }

   private List<double> Valori => [.. regolazione.Regolazioni.Select(valore).OfType<double>()];

   private (double Minimo, double Massimo) Limiti => regolazione.Regolazioni is { Count: > 0 } r && valore(r[^1]) is not null ? limiti(r[^1]) : (-100, 100);

   public override string Etichetta => Lingua.Istanza.T(etichetta);

   public override bool Possibile => regolazione.Puo && Attivo?.Invoke() != false;

   public override string Suggerimento => regolazione.Puo && !Possibile && Spento is not null ? Spento() : regolazione.Puo ? Lingua.Istanza.F(etichetta + ".suggerimento", Scritto(Minimo), Scritto(Massimo)) : regolazione.Motivo;

   public override bool CursoreInVista => ConCursore;

   public override bool ConFreccia => false;

   public override bool EtichettaSopra => !ConCursore;

   public override double Larghezza => Largo;

   public override double Minimo => Limiti.Minimo;

   public override double Massimo => Limiti.Massimo;

   public override double PassoFreccia => Math.Pow(10, -Decimali);

   //La virgola vale anche senza decimali: "7,6" si arrotonda, non diventa 76
   public override string Segni => (ConCursore ? "-+" : string.Empty) + ",." + Unita;

   protected override double? DelDocumento => Valori is { Count: > 0 } valori ? valori[^1] : null;

   protected override bool Uguali => Valori.Distinct().Count() == 1;

   protected override double Predefinito => Neutro;

   protected override string TestoSpento => string.Empty;

   /// <summary>Un'unità, o l'ultimo decimale, per pixel</summary>
   public override double Trascinato(double valore, double pixel) => Limita(valore + (pixel * PassoFreccia));

   public override void InTrascinamento(bool si) => regolazione.InTrascinamento(si);

   public override void Esegui(string idFunzione) => regolazione.Esegui(idFunzione);

   protected override double DaCursore(double posto) => !ConCursore ? Valore
      : InProporzione ? Minimo * Math.Pow(Massimo / Minimo, posto / 100)
      : posto < MetaCursore ? Neutro + ((Minimo - Neutro) * Math.Pow(1 - (posto / MetaCursore), Curva)) : Neutro + ((Massimo - Neutro) * Math.Pow((posto / MetaCursore) - 1, Curva));

   protected override double InCursore(double valore) => !ConCursore ? 0
      : InProporzione ? 100 * Math.Log(valore / Minimo) / Math.Log(Massimo / Minimo)
      : valore < Neutro ? MetaCursore * (1 - Math.Pow((valore - Neutro) / (Minimo - Neutro), 1 / Curva)) : MetaCursore * (1 + Math.Pow((valore - Neutro) / (Massimo - Neutro), 1 / Curva));

   protected override string Scritto(double valore) => valore.ToString("F" + Decimali, CultureInfo.CurrentCulture) + Unita;

   protected override double Arrotonda(double valore) => Math.Round(valore, Decimali, MidpointRounding.AwayFromZero) + 0.0;

   protected override double? Leggi(string testo) => ProprietaMaschera.Leggi((Unita.Length > 0 ? testo.Replace(Unita, string.Empty) : testo).TrimStart('+')) is double letto ? Arrotonda(letto) : null;

   protected override void MostraProva(double valore) => regolazione.Prova(r => InProva is null ? con(r, valore) : InProva(con(r, valore)));

   protected override void FermaProva() => regolazione.Prova(null);

   protected override void Applica(double valore) => regolazione.Cambia(r => con(r, valore), this);

   protected override void AvvisaValore(double? limite) =>
      regolazione.Avvisa(limite is double valore ? Lingua.Istanza.F(etichetta + ".limite", Scritto(Minimo), Scritto(Massimo), Scritto(valore)) : Lingua.Istanza.T(etichetta + ".nonValida"));
}
