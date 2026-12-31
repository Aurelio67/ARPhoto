namespace ARPhoto.Enums;

/// <summary>Da che tipo di file viene una tabella di colori</summary>
public enum FormatoTabella
{
   /// <summary>Testo con i colori a virgola mobile (.cube)</summary>
   Cube,

   /// <summary>Testo con i colori a numeri interi (.3dl)</summary>
   Tridielle,

   /// <summary>Testo con le curve d'ingresso davanti alla tabella (.csp)</summary>
   Csp,

   /// <summary>XML con i numeri in esadecimale (.look)</summary>
   Look,

   /// <summary>Una curva per canale, in testo (.1dls)</summary>
   Curve,

   /// <summary>Una tabella a tre dimensioni in testo, scritta in uno degli altri modi (.3dls)</summary>
   Testo,

   /// <summary>Profilo colore che va da RGB a RGB (device link)</summary>
   DeviceLink,

   /// <summary>Profilo colore astratto: cambia i colori come li vede l'occhio, in Lab o XYZ</summary>
   Astratto
}
