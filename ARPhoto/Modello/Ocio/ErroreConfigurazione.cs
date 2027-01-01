namespace ARPhoto.Modello.Ocio;

/// <summary>Che cosa non va in una configurazione</summary>
public enum TipoErrore
{
   /// <summary>Il file non è scritto bene</summary>
   Rovinata,

   /// <summary>Lo spazio di colore non c'è</summary>
   SpazioMancante,

   /// <summary>Lo schermo o la sua visione non ci sono</summary>
   VisioneMancante,

   /// <summary>L'aspetto non c'è</summary>
   AspettoMancante,

   /// <summary>La trasformazione con nome non c'è</summary>
   NominataMancante,

   /// <summary>Un file che la configurazione usa non si trova</summary>
   FileMancante,

   /// <summary>Un file che la configurazione usa non si legge</summary>
   FileRovinato,

   /// <summary>Un tipo di trasformazione che ARPhoto non conosce</summary>
   TrasformazioneSconosciuta,

   /// <summary>Le trasformazioni si chiamano in cerchio</summary>
   Cerchio
}

/// <summary>Una configurazione non si legge, o una sua trasformazione non si può fare</summary>
/// <param name="tipo">Che cosa non va</param>
/// <param name="nome">Di che cosa si parla: uno spazio, un file, un tipo</param>
public sealed class ErroreConfigurazione(TipoErrore tipo, string nome) : Exception(tipo + ": " + nome)
{
   public TipoErrore Tipo => tipo;

   public string Nome => nome;
}
