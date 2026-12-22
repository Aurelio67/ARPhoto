namespace ARPhoto.Modello;

/// <summary>
/// Come si comporta la cronologia dei documenti (finestra Opzioni cronologia): salvate nelle impostazioni
/// e lette da tutte le cronologie, così un cambio vale subito per i documenti aperti.
/// </summary>
public sealed class OpzioniCronologia
{
   /// <summary>Stati che si possono tenere al massimo</summary>
   public const int StatiLimite = 1000;

   /// <summary>All'apertura o alla creazione un'istantanea con il nome del documento</summary>
   public bool PrimaIstantaneaAutomatica { get; set; } = true;

   /// <summary>A ogni salvataggio un'istantanea con l'ora</summary>
   public bool IstantaneaAlSalvataggio { get; set; }

   /// <summary>Tornando a uno stato precedente e facendo un'operazione nuova, gli stati successivi restano</summary>
   public bool NonLineare { get; set; }

   /// <summary>Il pulsante Nuova istantanea chiede nome e origine (con Alt fa il contrario)</summary>
   public bool ChiediNomeIstantanea { get; set; }

   /// <summary>Mostrare o nascondere un livello è un'operazione che si annulla</summary>
   public bool VisibilitaAnnullabile { get; set; } = true;

   /// <summary>Stati tenuti per documento: oltre, si perdono i più vecchi</summary>
   public int StatiMassimi { get; set; } = 50;

   /// <summary>Memoria per la cronologia di ogni documento in MB (0 = un quarto della memoria del computer): oltre, si perdono gli stati più vecchi</summary>
   public int MemoriaMassimaMB { get; set; }

   /// <summary>Memoria massima in byte, con il valore automatico già calcolato</summary>
   public long MemoriaMassima => MemoriaMassimaMB > 0 ? MemoriaMassimaMB * 1024L * 1024 : MemoriaAutomatica;

   /// <summary>Un quarto della memoria del computer</summary>
   public static long MemoriaAutomatica => Math.Max(512L * 1024 * 1024, GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 4);

   public OpzioniCronologia Copia() => (OpzioniCronologia)MemberwiseClone();

   /// <summary>Prende i valori di un'altra copia (finestra confermata)</summary>
   public void Prendi(OpzioniCronologia altre)
   {
      PrimaIstantaneaAutomatica = altre.PrimaIstantaneaAutomatica;
      IstantaneaAlSalvataggio = altre.IstantaneaAlSalvataggio;
      NonLineare = altre.NonLineare;
      ChiediNomeIstantanea = altre.ChiediNomeIstantanea;
      VisibilitaAnnullabile = altre.VisibilitaAnnullabile;
      StatiMassimi = Math.Clamp(altre.StatiMassimi, 1, StatiLimite);
      MemoriaMassimaMB = Math.Max(0, altre.MemoriaMassimaMB);
   }
}
