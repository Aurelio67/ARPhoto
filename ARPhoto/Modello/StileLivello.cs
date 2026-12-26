using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>Quello che si sceglie nella finestra Stile livello: le opzioni di fusione e gli effetti</summary>
public sealed record OpzioniFusione(string Nome, MetodoFusione Metodo, double Opacita, double Riempimento, FusioneAvanzata Avanzata, EffettiLivello Effetti)
{
   /// <summary>La luce di tutto il documento: la cambia l'angolo di un'ombra che la segue</summary>
   public LuceGlobale Luce { get; init; } = LuceGlobale.Predefinita;

   public static OpzioniFusione Di(Livello livello, LuceGlobale luce) =>
      new(livello.Nome, livello.Metodo, livello.Opacita, livello.Riempimento, livello.Avanzata, livello.Effetti) { Luce = luce };

   /// <summary>Le stesse scelte con le opzioni di fusione di un livello nuovo; il nome e gli effetti restano. Un gruppo parte da Attraversa</summary>
   public OpzioniFusione Predefinite(bool gruppo) =>
      new(Nome, gruppo ? MetodoFusione.Attraversa : MetodoFusione.Normale, 1, 1, FusioneAvanzata.Predefinita, Effetti) { Luce = Luce };
}

/// <summary>Lo stile di un livello: le opzioni di fusione e gli effetti. Vale per un livello, o un gruppo, alla volta</summary>
public static class StileLivello
{
   /// <summary>È selezionato un livello solo, non è lo Sfondo e né lui né il suo gruppo hanno il blocco Tutto</summary>
   public static bool Possibile(StatoDocumento stato) =>
      stato.Selezionati is [int indice] && !stato.Livelli[indice].Sfondo && !BlocchiLivelli.Vale(stato, indice, BlocchiLivello.Tutto);

   /// <summary>Il livello al posto indicato con le opzioni scelte, e la luce del documento; un nome vuoto lascia il suo. Se non cambia niente lo stato resta lo stesso</summary>
   public static StatoDocumento Imposta(StatoDocumento stato, int indice, OpzioniFusione opzioni)
   {
      Livello prima = stato.Livelli[indice];
      StatoDocumento conNome = RinominaLivelli.Rinomina(stato, indice, opzioni.Nome).ConLuce(opzioni.Luce);
      return OpzioniFusione.Di(prima, opzioni.Luce) with { Nome = opzioni.Nome } == opzioni
         ? conNome
         : conNome.ConLivelli([.. conNome.Livelli.Select((l, i) => i != indice ? l : l with
         {
            Metodo = opzioni.Metodo, Opacita = opzioni.Opacita, Riempimento = opzioni.Riempimento, Avanzata = opzioni.Avanzata, Effetti = opzioni.Effetti
         })]);
   }

   /// <summary>Gli effetti del livello al posto indicato, senza passare dalla finestra (gli occhi e il cestino del pannello)</summary>
   public static StatoDocumento ImpostaEffetti(StatoDocumento stato, int indice, EffettiLivello effetti) => stato.Livelli[indice].Effetti == effetti
      ? stato
      : stato.ConLivelli([.. stato.Livelli.Select((l, i) => i == indice ? l with { Effetti = effetti } : l)]);
}
