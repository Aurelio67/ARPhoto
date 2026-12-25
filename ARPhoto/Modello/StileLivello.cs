using ARPhoto.Enums;

namespace ARPhoto.Modello;

/// <summary>Quello che si sceglie nella pagina Opzioni di fusione della finestra Stile livello</summary>
public sealed record OpzioniFusione(string Nome, MetodoFusione Metodo, double Opacita, double Riempimento, FusioneAvanzata Avanzata)
{
   public static OpzioniFusione Di(Livello livello) => new(livello.Nome, livello.Metodo, livello.Opacita, livello.Riempimento, livello.Avanzata);

   /// <summary>Le stesse scelte con i valori di un livello nuovo; il nome resta. Un gruppo parte da Attraversa</summary>
   public OpzioniFusione Predefinite(bool gruppo) =>
      new(Nome, gruppo ? MetodoFusione.Attraversa : MetodoFusione.Normale, 1, 1, FusioneAvanzata.Predefinita);
}

/// <summary>Lo stile di un livello: per ora le opzioni di fusione, più avanti gli effetti. Vale per un livello, o un gruppo, alla volta</summary>
public static class StileLivello
{
   /// <summary>È selezionato un livello solo, non è lo Sfondo e né lui né il suo gruppo hanno il blocco Tutto</summary>
   public static bool Possibile(StatoDocumento stato) =>
      stato.Selezionati is [int indice] && !stato.Livelli[indice].Sfondo && !BlocchiLivelli.Vale(stato, indice, BlocchiLivello.Tutto);

   /// <summary>Il livello al posto indicato con le opzioni scelte; un nome vuoto lascia il suo. Se non cambia niente lo stato resta lo stesso</summary>
   public static StatoDocumento Imposta(StatoDocumento stato, int indice, OpzioniFusione opzioni)
   {
      Livello prima = stato.Livelli[indice];
      StatoDocumento conNome = RinominaLivelli.Rinomina(stato, indice, opzioni.Nome);
      return OpzioniFusione.Di(prima) with { Nome = opzioni.Nome } == opzioni
         ? conNome
         : conNome.ConLivelli([.. conNome.Livelli.Select((l, i) => i != indice ? l : l with
         {
            Metodo = opzioni.Metodo, Opacita = opzioni.Opacita, Riempimento = opzioni.Riempimento, Avanzata = opzioni.Avanzata
         })]);
   }
}
