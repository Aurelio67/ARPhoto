using ARPhoto.Localizzazione;
using ARPhoto.Modello;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// Un valore in percentuale dei livelli selezionati nel pannello Livelli, l'opacità o il riempimento
/// </summary>
/// <param name="pannello">Il pannello che dà il documento e mostra la prova</param>
/// <param name="regola">Quale valore è, e come si legge e si dà ai livelli</param>
/// <param name="chiave">Il gruppo dei suoi testi: livelli.(chiave)…</param>
public sealed class CampoPercento(LivelliViewModel pannello, PercentualeLivelli regola, string chiave) : CampoNumerico
{
   /// <summary>Dà il valore ai livelli selezionati di un documento, in una sola operazione</summary>
   public Action<Documenti.DocumentoViewModel, int>? Imposta { get; set; }

   private StatoDocumento? Stato => pannello.Documento?.Documento.Stato;

   public override string Etichetta => Testo("etichetta");

   public override bool Possibile => Stato is StatoDocumento s && AspettoLivelli.Possibile(s) && !pannello.SoloMaschera;

   public override string Suggerimento => Stato is StatoDocumento s && !Possibile ? pannello.SoloMaschera ? LivelliViewModel.MotivoSoloMaschera : MainWindowViewModel.MotivoNoAspetto(s, chiave) : Testo("suggerimento");

   //Con lo Sfondo o senza livelli selezionati il campo, spento, mostra 100%; con livelli bloccati, il loro
   protected override double? DelDocumento => Stato is StatoDocumento s ? regola.Valore(s) : null;

   protected override bool Uguali => Stato is StatoDocumento s && regola.Comune(s) is not null;

   public override void InTrascinamento(bool si) => pannello.InTrascinamento = si;

   public override void Esegui(string idFunzione) => pannello.Comando?.Invoke(idFunzione);

   protected override string Scritto(double valore) => $"{valore:0}%";

   protected override double Arrotonda(double valore) => Math.Round(valore, MidpointRounding.AwayFromZero);

   protected override double? Leggi(string testo) => PercentualeLivelli.Leggi(testo);

   protected override void MostraProva(double valore) => pannello.Anteprima(regola.Imposta(Stato!, (int)valore));

   protected override void FermaProva() => pannello.FermaAnteprima();

   protected override void Applica(double valore)
   {
      if (pannello.Documento is Documenti.DocumentoViewModel documento)
      {
         Imposta?.Invoke(documento, (int)valore);
      }
   }

   protected override void AvvisaValore(double? limite) =>
      pannello.Avvisa?.Invoke(limite is double valore ? Lingua.Istanza.F($"livelli.{chiave}.limite", (int)valore) : Testo("nonValida"));

   private string Testo(string nome) => Lingua.Istanza.T($"livelli.{chiave}.{nome}");
}
