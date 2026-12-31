namespace ARPhoto.Enums;

/// <summary>Che cosa rovescia la regolazione Inverti</summary>
public enum ParteInvertita
{
   /// <summary>Colori e luminosità, come in un negativo</summary>
   Tutto,

   /// <summary>Il chiaro diventa scuro e lo scuro chiaro; la tinta resta</summary>
   Luminosita,

   /// <summary>Ogni tinta diventa quella opposta; chiaro e scuro restano, e i grigi non cambiano</summary>
   Colori
}
