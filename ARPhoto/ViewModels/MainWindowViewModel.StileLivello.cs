using Avalonia.Threading;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.ViewModels;

/// <summary>
/// La finestra Stile livello, con le opzioni di fusione e gli effetti: si provano sul quadro e valgono alla conferma, in una sola operazione.
/// Gli occhi, la freccia e il cestino delle righe degli effetti nel pannello Livelli
/// </summary>
public sealed partial class MainWindowViewModel
{
   /// <summary>La finestra mostra Stile livello per un documento: vero se si conferma</summary>
   public event Func<StileLivelloViewModel, DocumentoViewModel, Task<bool>>? RichiestaStileLivello;

   /// <summary>Apre la finestra per il livello attivo, sulla pagina di un effetto (che si accende) o sulle opzioni di fusione</summary>
   /// <param name="scegli">Che cosa scegliere nella finestra prima di mostrarla</param>
   /// <param name="posto">Quale degli effetti del livello, se ne ha più copie</param>
   private async Task MostraStileLivello(TipoEffetto? pagina = null, Action<StileLivelloViewModel>? scegli = null, int posto = -1)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento || RichiestaStileLivello is null)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      if (!StileLivello.Possibile(stato))
      {
         Messaggio = MotivoNoStile(stato);
         return;
      }

      int indice = stato.IndiceAttivo;
      bool finita = false;
      StileLivelloViewModel? finestra = null;
      try
      {
         finestra = new(stato.Livelli[indice], pagina, _impostazioni.Impostazioni, _impostazioni.Salva, SoloUltima<OpzioniFusione>(Componi), stato.Luce, new SkiaSharp.SKSizeI(stato.Larghezza, stato.Altezza), posto) { EffettiNascosti = stato.EffettiNascosti, Risoluzione = stato.Risoluzione };
         finestra.PrendiStili(Stili);
         scegli?.Invoke(finestra);
         if (await RichiestaStileLivello(finestra, documento))
         {
            OpzioniFusione scelte = finestra.Conferma();
            Modifica(documento, Lingua.Istanza.T("stileLivello.titolo", "Stile livello"), IdPagina(finestra.PaginaEffetto), s =>
               //Con l'opzione spenta il primo effetto di un livello arriva con le righe già chiuse
               ConRigheChiuse(StileLivello.Imposta(s, indice, scelte), indice, stato.Livelli[indice].Effetti.Vuoto && !scelte.Effetti.Vuoto && !_impostazioni.Impostazioni.PannelloLivelli.EspandiEffetti));
         }
      }
      finally
      {
         finita = true;
         finestra?.LasciaStili();
         //Dopo l'operazione: così il quadro non torna un attimo com'era
         documento.MostraAnteprima(null);
         _factory.Livelli.ProvaEffetti(indice, null);
      }

      void Componi(OpzioniFusione? ultima)
      {
         if (!finita)
         {
            documento.MostraAnteprima(ultima is null ? null : StileLivello.Imposta(stato, indice, ultima));
            _factory.Livelli.ProvaEffetti(indice, ultima?.Effetti);
         }
      }
   }

   //Doppio clic nel pannello: il livello è già quello attivo
   private void ApriEffetto(int indice, int posto)
   {
      if (DocumentoPerCronologia?.Documento.Stato is StatoDocumento stato && indice == stato.IndiceAttivo && stato.Livelli[indice].Effetti.Elenco.ElementAtOrDefault(posto) is EffettoLivello effetto)
      {
         _ = MostraStileLivello(effetto.Tipo, posto: posto);
      }
   }

   //Lo stile che il livello ha già: la finestra si apre sul suo effetto più alto fra quelli accesi o, se non ne ha, sulle opzioni di fusione
   private void ModificaStile()
   {
      EffettiLivello? effetti = DocumentoPerCronologia?.Documento.Stato.LivelloAttivo?.Effetti;
      int posto = effetti is null ? -1 : effetti.Elenco.ToList().FindIndex(e => e.Acceso);
      _ = MostraStileLivello(posto < 0 ? null : effetti!.Elenco[posto].Tipo, posto: posto);
   }

   /// <summary>La finestra mostra Luce globale: vero se si conferma</summary>
   public event Func<LuceGlobaleViewModel, Task<bool>>? RichiestaLuceGlobale;

   /// <summary>Cambia la luce di tutti gli effetti del documento che la seguono, con qualunque livello selezionato</summary>
   private async Task MostraLuceGlobale()
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento || RichiestaLuceGlobale is null)
      {
         return;
      }

      StatoDocumento stato = documento.Documento.Stato;
      bool finita = false;
      Action<StatoDocumento?> mostra = SoloUltima<StatoDocumento>(prova =>
      {
         if (!finita)
         {
            documento.MostraAnteprima(prova);
         }
      });
      try
      {
         LuceGlobaleViewModel finestra = new(stato.Luce, luce => mostra(luce is LuceGlobale l ? stato.ConLuce(l) : null));
         if (await RichiestaLuceGlobale(finestra))
         {
            Modifica(documento, Lingua.Istanza.T("luceGlobale.titolo", "Luce globale"), "layer.layerStyle.globalLight", s => s.ConLuce(finestra.Luce));
         }
      }
      finally
      {
         finita = true;
         documento.MostraAnteprima(null);
      }
   }

   /// <summary>La finestra mostra l'elenco dei contorni e comincia dal comando indicato</summary>
   public event Func<ElencoContorniViewModel, string, Task>? RichiestaContorni;

   private void MostraContorni(string comando) => _ = RichiestaContorni?.Invoke(new ElencoContorniViewModel(_impostazioni.Impostazioni, _impostazioni.Salva), comando);

   /// <summary>La finestra mostra l'elenco delle sfumature, o dei pattern, e comincia dal comando indicato</summary>
   public event Func<ElencoGruppiViewModel, string, Task>? RichiestaElenco;

   private void MostraSfumature(string comando) => _ = RichiestaElenco?.Invoke(new ElencoSfumatureViewModel(_impostazioni.Impostazioni, _impostazioni.Salva), comando);

   private void MostraPattern(string comando) => _ = RichiestaElenco?.Invoke(new ElencoPatternViewModel(_impostazioni.Impostazioni, _impostazioni.Salva), comando);

   //Prima i movimenti del mouse già arrivati: su un'immagine grande si compone solo l'ultima scelta, e il cursore non resta indietro
   private static Action<T?> SoloUltima<T>(Action<T?> componi) where T : class
   {
      bool inAttesa = false;
      T? ultima = null;
      return prova =>
      {
         ultima = prova;
         if (!inAttesa)
         {
            inAttesa = true;
            Dispatcher.UIThread.Post(() =>
            {
               inAttesa = false;
               componi(ultima);
            }, DispatcherPriority.Background);
         }
      };
   }

   private static StatoDocumento ConRigheChiuse(StatoDocumento stato, int indice, bool chiuse) =>
      chiuse ? stato.ConLivelli([.. stato.Livelli.Select((l, i) => i == indice ? l with { EffettiAperti = false } : l)]) : stato;

   private static string IdPagina(TipoEffetto? pagina) => pagina is TipoEffetto tipo ? VoceStile.IdFunzione(tipo) : "layer.layerStyle.opzioniDiFusione";

   /// <summary>L'occhio di un effetto o, con <paramref name="posto"/> negativo, di tutti: un'operazione per clic</summary>
   private void CommutaEffetto(int indice, int posto)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento || EffettiBloccati(documento.Documento.Stato, indice))
      {
         return;
      }

      EffettiLivello effetti = documento.Documento.Livelli[indice].Effetti;
      bool acceso = posto < 0 ? effetti.Visibili : effetti.Elenco[posto].Acceso;
      EffettiLivello nuovi = posto < 0
         ? effetti with { Visibili = !acceso }
         : effetti with { Elenco = [.. effetti.Elenco.Select((e, i) => i == posto ? e with { Acceso = !acceso } : e)] };
      CambiaVisibilita(acceso ? Lingua.Istanza.T("effetti.disattiva", "Disattiva effetti di livello") : Lingua.Istanza.T("effetti.attiva", "Attiva effetti di livello"),
         "layer.setEffectsVisible", s => StileLivello.ImpostaEffetti(s, indice, nuovi));
   }

   private static string MotivoNoEffetti => Lingua.Istanza.T("effetti.nessuno", "I livelli selezionati non hanno effetti");

   /// <summary>Gli effetti dei livelli selezionati si nascondono o, se lo sono già tutti, si mostrano</summary>
   private void CommutaEffettiSelezionati()
   {
      if (DocumentoPerCronologia?.Documento.Stato is not StatoDocumento stato || !LivelliViewModel.PossibileEffetti(stato))
      {
         Messaggio = MotivoNoEffetti;
         return;
      }

      List<int> indici = [.. stato.Selezionati.Where(i => !stato.Livelli[i].Effetti.Vuoto && !BlocchiLivelli.Vale(stato, i, BlocchiLivello.Tutto))];
      bool mostra = !indici.Exists(i => stato.Livelli[i].Effetti.Visibili);
      CambiaVisibilita(LivelliViewModel.TitoloMostraEffetti(stato), "layer.setEffectsVisible",
         s => indici.Aggregate(s, (x, i) => StileLivello.ImpostaEffetti(x, i, x.Livelli[i].Effetti with { Visibili = mostra })));
   }

   /// <summary>Toglie un effetto o, con <paramref name="posto"/> negativo, tutti (trascinati sul cestino)</summary>
   private void EliminaEffetto(int indice, int posto)
   {
      if (DocumentoPerCronologia is not DocumentoViewModel documento || EffettiBloccati(documento.Documento.Stato, indice))
      {
         return;
      }

      Modifica(documento, posto < 0 ? Lingua.Istanza.T("effetti.eliminaTutti", "Elimina effetti di livello") : Lingua.Istanza.T("effetti.elimina", "Elimina effetto di livello"), "layer.delete",
         s => StileLivello.ImpostaEffetti(s, indice, posto < 0 ? EffettiLivello.Nessuno : s.Livelli[indice].Effetti.Senza(posto)));
   }

   private bool EffettiBloccati(StatoDocumento stato, int indice)
   {
      if (!BlocchiLivelli.Vale(stato, indice, BlocchiLivello.Tutto))
      {
         return false;
      }

      Messaggio = Lingua.Istanza.F("stileLivello.bloccato", stato.Livelli[indice].Nome);
      return true;
   }

   /// <summary>Le righe degli effetti dei livelli indicati si aprono o si chiudono</summary>
   private void EspandiEffetti(IReadOnlyList<int> indici)
   {
      if (DocumentoPerCronologia?.Documento is Documento documento)
      {
         List<int> conEffetti = [.. indici.Where(i => !documento.Livelli[i].Effetti.Vuoto)];
         documento.ApriEffetti(conEffetti, conEffetti.Exists(i => !documento.Livelli[i].EffettiAperti));
      }
   }

   /// <summary>Perché la finestra non si può aprire: nessun livello, più di uno, lo Sfondo o un livello bloccato</summary>
   internal static string MotivoNoStile(StatoDocumento stato) =>
      stato.Selezionati.Count == 0 ? Lingua.Istanza.T("livelli.nessunoSelezionato", "Nessun livello è selezionato")
      : stato.Selezionati.Count > 1 ? Lingua.Istanza.T("stileLivello.uno", "Lo stile si cambia a un livello per volta: selezionane uno solo")
      : stato.LivelloAttivo!.Sfondo ? Lingua.Istanza.T("stileLivello.sfondo", "Lo Sfondo non può avere uno stile: prima trasformalo in un livello")
      : Lingua.Istanza.F("stileLivello.bloccato", stato.LivelloAttivo.Nome);
}
