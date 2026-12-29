namespace ARPhoto.Enums;

/// <summary>Che cosa contiene un livello: Regolazione comprende i livelli di riempimento</summary>
[Flags]
public enum TipoLivello
{
   Nessuno = 0,
   Pixel = 1,
   Regolazione = 2,
   Testo = 4,
   Forma = 8,
   OggettoAvanzato = 16
}
