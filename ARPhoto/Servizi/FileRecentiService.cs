namespace ARPhoto.Servizi;

/// <summary>
/// Elenco dei file aperti di recente (File › Apri recenti e Recenti della Home), dal più recente,
/// salvato nelle impostazioni. Un file riaperto torna in cima.
/// </summary>
public sealed class FileRecentiService(ImpostazioniService impostazioni)
{
   /// <summary>Quanti file ricorda l'elenco</summary>
   public const int Massimo = 20;

   private List<FileRecente> Recenti => impostazioni.Impostazioni.Recenti;

   /// <summary>I file dal più recente</summary>
   public IReadOnlyList<FileRecente> Elenco => Recenti;

   /// <summary>L'elenco è cambiato (file aperto, tolto, elenco cancellato)</summary>
   public event Action? Cambiato;

   /// <summary>Mette il file in cima all'elenco con l'ora di adesso</summary>
   public void Aggiungi(string percorso)
   {
      TogliDallElenco(percorso);
      Recenti.Insert(0, new FileRecente { Percorso = percorso, Aperto = DateTime.Now });
      if (Recenti.Count > Massimo)
      {
         Recenti.RemoveRange(Massimo, Recenti.Count - Massimo);
      }

      Salva();
   }

   /// <summary>Toglie un file dall'elenco (il file resta dov'è)</summary>
   public void Rimuovi(string percorso)
   {
      TogliDallElenco(percorso);
      Salva();
   }

   /// <summary>File › Apri recenti › Cancella elenco file recenti</summary>
   public void Svuota()
   {
      Recenti.Clear();
      Salva();
   }

   private void TogliDallElenco(string percorso) =>
      Recenti.RemoveAll(f => string.Equals(f.Percorso, percorso, StringComparison.OrdinalIgnoreCase));

   private void Salva()
   {
      impostazioni.Salva();
      Cambiato?.Invoke();
   }
}
