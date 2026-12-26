namespace ARPhoto.Enums;

/// <summary>Come si passa da un colore all'altro in una sfumatura</summary>
public enum MetodoSfumatura
{
   /// <summary>Come li vede l'occhio: ogni passo sembra lungo uguale</summary>
   Percettivo,

   /// <summary>Come si mescola la luce</summary>
   Lineare,

   /// <summary>I valori dei canali così come sono</summary>
   Classico,

   /// <summary>Come il percettivo, senza spigoli nei punti di colore</summary>
   Uniforme,

   /// <summary>Nessun passaggio: ogni colore arriva fino al successivo</summary>
   Strisce
}
