using System.Diagnostics;
using ARPhoto.Catalogo;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Servizi;
using ARPhoto.Servizi.Salvataggio;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.ViewModels;

/// <summary>File scelto nella finestra Salva con nome e il formato in cui scriverlo</summary>
public sealed record SceltaSalvataggio(string Percorso, FormatoSalvataggio Formato);

/// <summary>Cosa mostra la finestra Salva con nome: cartella di partenza, nome proposto e formato proposto</summary>
public sealed record RichiestaSalvataggio(string? Cartella, string Nome, FormatoSalvataggio Formato);

/// <summary>
/// File › Salva e Salva con nome, e la domanda sulle modifiche non salvate quando si chiude un documento o l'app.
/// Le finestre (scelta del file, qualità del JPG, domanda) le mostra la View, attraverso gli eventi.
/// </summary>
public sealed partial class MainWindowViewModel
{
   //Una domanda alla volta: mentre si chiede di un documento, altre richieste di chiusura si ignorano
   private bool _chiusuraInCorso;

   /// <summary>La finestra mostra Salva con nome: restituisce il file scelto, o null se si annulla</summary>
   public event Func<RichiestaSalvataggio, Task<SceltaSalvataggio?>>? RichiestaFileDaSalvare;

   /// <summary>
   /// La finestra mostra le opzioni del formato (con il peso stimato grazie alla funzione che scrive il file in memoria):
   /// true se si conferma
   /// </summary>
   public event Func<OpzioniFormato, Func<OpzioniFormato, byte[]>, Task<bool>>? RichiestaOpzioniFormato;

   /// <summary>La finestra chiede se salvare le modifiche del documento prima di chiuderlo (secondo valore: ci sono altri documenti da chiudere dopo)</summary>
   public event Func<DocumentoViewModel, bool, Task<RispostaChiusura>>? RichiestaConfermaChiusura;

   /// <summary>Almeno un documento ha modifiche non salvate (chiusura dell'app)</summary>
   public bool CiSonoModifiche => _factory.Documenti.Any(d => d.Documento.Modificato);

   /// <summary>
   /// Salva il documento. Salva riscrive il file da cui viene, se è in un formato in cui si salva; altrimenti, o con Salva con nome,
   /// si sceglie il file. Restituisce false se si annulla o se il salvataggio non riesce (l'errore è già stato mostrato).
   /// </summary>
   public async Task<bool> Salva(DocumentoViewModel documento, bool conNome)
   {
      string? percorso = documento.Percorso;
      FormatoSalvataggio? formato = SalvataggioImmagini.FormatoDa(percorso);
      if (conNome || percorso is null || formato is null)
      {
         if (RichiestaFileDaSalvare is null)
         {
            return false;
         }

         string cartella = Path.GetDirectoryName(percorso) ?? _impostazioni.Impostazioni.UltimaCartella ?? string.Empty;
         string nome = Path.GetFileNameWithoutExtension(documento.Nome);
         SceltaSalvataggio? scelta = await RichiestaFileDaSalvare(new RichiestaSalvataggio(cartella, nome, formato ?? FormatoSalvataggio.Png));
         if (scelta is null)
         {
            return false;
         }

         (percorso, formato) = (scelta.Percorso, scelta.Formato);
         _impostazioni.Impostazioni.UltimaCartella = Path.GetDirectoryName(percorso);
      }

      string nomeFile = Path.GetFileName(percorso);
      FormatoSalvataggio scritto = formato.Value;
      string titolo = CatalogoFunzioni.Trova(conNome ? "file.saveAs" : "file.save")?.Titolo ?? "ARPhoto";
      Messaggio = Lingua.Istanza.F("salva.preparazione", nomeFile);
      OpzioniFormato? opzioni;
      ImmagineDaSalvare immagine;
      try
      {
         //I livelli si uniscono una volta sola: le opzioni, la stima del peso e la scrittura usano la stessa immagine
         string file = percorso;
         (immagine, opzioni) = await Task.Run(() =>
         {
            ImmagineDaSalvare composta = ImmagineDaSalvare.Da(documento.Documento);
            return (composta, SalvataggioImmagini.Di(scritto).Opzioni?.Invoke(composta, file));
         });
      }
      catch (OutOfMemoryException ex)
      {
         Log.Warning(ex, "Non salvato {File}", percorso);
         Messaggio = string.Empty;
         Avviso?.Invoke(titolo, Lingua.Istanza.F("salva.errore", nomeFile, Lingua.Istanza.T("apri.memoria", "memoria insufficiente per un'immagine così grande")));
         return false;
      }

      Messaggio = string.Empty;
      if (opzioni is not null)
      {
         opzioni.Applica(_impostazioni.Impostazioni.OpzioniFormati.GetValueOrDefault(scritto));
         string file = percorso;
         if (RichiestaOpzioniFormato is null || !await RichiestaOpzioniFormato(opzioni, o => SalvataggioImmagini.Codifica(immagine, scritto, o, file)))
         {
            return false;
         }

         _impostazioni.Impostazioni.OpzioniFormati[scritto] = opzioni.Valori();
      }

      Messaggio = Lingua.Istanza.F("salva.inCorso", nomeFile);
      OpzioniFormato? scelte = opzioni?.Istantanea();
      try
      {
         string file = percorso;
         await Task.Run(() => SalvataggioImmagini.Salva(immagine, file, scritto, scelte));
      }
      catch (ImmagineNonSalvataException ex)
      {
         Log.Warning(ex, "Non salvato {File}", percorso);
         Messaggio = string.Empty;
         Avviso?.Invoke(titolo, Lingua.Istanza.F("salva.errore", nomeFile, ex.Message));
         return false;
      }

      documento.SalvatoIn(percorso);
      _recenti.Aggiungi(documento.Percorso!);
      _impostazioni.Salva();
      Messaggio = Lingua.Istanza.F("salva.fatto", nomeFile);
      OnPropertyChanged(nameof(TitoloFinestra));
      Log.Information("Salvato {File} ({Formato}, opzioni {Opzioni})", percorso, formato, opzioni?.Valori());
      if (scelte?.Casella("apriDopo") == true)
      {
         ApriConIlProgrammaPredefinito(percorso);
      }

      return true;
   }

   //PDF con "Apri dopo il salvataggio": lo apre il programma che il sistema usa per quel tipo di file
   private static void ApriConIlProgrammaPredefinito(string percorso)
   {
      try
      {
         _ = Process.Start(new ProcessStartInfo(percorso) { UseShellExecute = true });
      }
      catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
      {
         Log.Warning(ex, "Non aperto dopo il salvataggio {File}", percorso);
      }
   }

   //File › Salva: senza modifiche non c'è niente da scrivere (e il file resta com'è)
   private async Task SalvaAttivo(bool conNome)
   {
      if (_factory.DocumentoAttivo is not DocumentoViewModel documento)
      {
         return;
      }

      if (!conNome && !documento.Documento.Modificato && SalvataggioImmagini.FormatoDa(documento.Percorso) is not null)
      {
         Messaggio = Lingua.Istanza.T("salva.nienteDaSalvare", "Nessuna modifica da salvare");
         return;
      }

      _ = await Salva(documento, conNome);
   }

   /// <summary>
   /// Chiude i documenti uno dopo l'altro; per quelli con modifiche non salvate chiede prima cosa fare.
   /// Restituisce false se si annulla (o non si salva): quelli non ancora chiusi restano aperti.
   /// </summary>
   public async Task<bool> ChiudiDocumenti(IReadOnlyList<DocumentoViewModel> documenti)
   {
      if (_chiusuraInCorso)
      {
         return false;
      }

      _chiusuraInCorso = true;
      _factory.Livelli.ConfermaInSospeso();
      try
      {
         bool nessunoDaSalvare = false;
         for (int i = 0; i < documenti.Count; i++)
         {
            DocumentoViewModel documento = documenti[i];
            if (documento.Documento.Modificato && !nessunoDaSalvare && RichiestaConfermaChiusura is not null)
            {
               //Il documento di cui si chiede si vede
               _factory.AttivaDocumento(documento);
               HomeVisibile = false;
               bool altri = documenti.Skip(i + 1).Any(d => d.Documento.Modificato);
               switch (await RichiestaConfermaChiusura(documento, altri))
               {
                  case RispostaChiusura.Annulla:
                     return false;
                  case RispostaChiusura.Salva when !await Salva(documento, conNome: false):
                     return false;
                  case RispostaChiusura.NonSalvareNessuno:
                     nessunoDaSalvare = true;
                     break;
               }
            }

            documento.ChiusuraConfermata = true;
            _factory.Chiudi(documento);
         }

         return true;
      }
      finally
      {
         _chiusuraInCorso = false;
      }
   }

   /// <summary>Prima di chiudere l'app: chiede dei documenti modificati e li chiude; false se si annulla</summary>
   public Task<bool> ChiudiPerUscire() => ChiudiDocumenti([.. _factory.Documenti.Where(d => d.Documento.Modificato)]);

   //File › Chiudi, Chiudi tutto, Chiudi altri
   private void Chiudi(Func<DocumentoViewModel, bool> condizione) => _ = ChiudiDocumenti([.. _factory.Documenti.Where(condizione)]);
}
