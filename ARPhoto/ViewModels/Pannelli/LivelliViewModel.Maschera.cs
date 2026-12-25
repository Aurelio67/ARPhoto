using ARPhoto.Catalogo;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>
/// Le maschere nel pannello Livelli: la miniatura accanto a quella dei pixel, con il bordo su quella su cui si lavora, la catena fra le due,
/// i clic con i tasti, il menu della maschera e la maschera trascinata su un altro livello o sul cestino
/// </summary>
public sealed partial class LivelliViewModel
{
   /// <summary>Shift+clic sulla miniatura della maschera: la disattiva o la riattiva</summary>
   public Action<int>? DisattivaMaschera { get; set; }

   /// <summary>Clic sulla catena fra le miniature: la maschera segue il livello, o resta ferma</summary>
   public Action<int>? ScollegaMaschera { get; set; }

   /// <summary>Toglie la maschera di un livello; con true chiede prima se applicarla</summary>
   public Action<int, bool>? TogliMaschera { get; set; }

   /// <summary>Maschera trascinata: da un livello a un altro, copiata (Alt), invertita (Shift)</summary>
   public Action<int, int, bool, bool>? SpostaMaschera { get; set; }

   /// <summary>Accende o spegne sul quadro la maschera da sola o in sovrapposizione</summary>
   public Action<VistaMaschera>? VediMaschera { get; set; }

   /// <summary>Il quadro mostra una maschera: gli occhi si vedono attenuati e un clic su uno torna all'immagine</summary>
   public bool InVistaMaschera => Documento is { VistaMaschera: not VistaMaschera.Nessuna };

   /// <summary>Si vede solo la maschera: metodo, opacità e riempimento non si potrebbero vedere, e sono spenti</summary>
   internal bool SoloMaschera => Documento?.VistaMaschera == VistaMaschera.Sola;

   internal static string MotivoSoloMaschera => Lingua.Istanza.T("livelli.maschera.spento", "Il quadro mostra solo la maschera: qui si cambia tornando all'immagine (Alt+clic sulla miniatura della maschera)");

   /// <summary>Cestino con la maschera attiva: toglie lei</summary>
   private bool MascheraBersaglio => Documento?.MascheraAttiva == true;

   /// <summary>Clic sulla miniatura della maschera: si seleziona il livello e si lavora su di lei</summary>
   public void SelezionaMaschera(RigaLivello riga)
   {
      _ancora = riga.Indice;
      Documento?.SelezionaMaschera(riga.Indice);
   }

   /// <summary>Clic sulla miniatura dei pixel: si seleziona il livello e si lavora su di loro</summary>
   public void SelezionaPixel(RigaLivello riga)
   {
      Seleziona(riga);
      Documento?.LavoraSullaMaschera(false);
   }

   /// <summary>Un clic su un occhio mentre il quadro mostra la maschera: torna l'immagine, e l'occhio non cambia</summary>
   public bool EsciDallaVista()
   {
      if (!InVistaMaschera)
      {
         return false;
      }

      Documento!.MostraMaschera(VistaMaschera.Nessuna);
      return true;
   }

   /// <summary>La maschera di una riga può andare su un'altra</summary>
   public bool PuoSpostareMaschera(RigaLivello da, RigaLivello a, bool copia) => Stato is StatoDocumento s && MascheraLivelli.Spostabile(s, da.Indice, a.Indice, copia);

   public bool PuoTogliereMaschera(int indice) => Stato is StatoDocumento s && MascheraLivelli.Eliminabili(s.ConSelezionati([indice])).Count > 0;

   private string SuggerimentoPulsanteMaschera() =>
      Stato is StatoDocumento s && MascheraLivelli.Aggiungibili(s, TipoMaschera.MostraTutto).Count == 0
         ? Lingua.Istanza.T("cronologia.maschera.aggiungi", "Aggiungi maschera di livello") + Environment.NewLine + MainWindowViewModel.MotivoNoMaschera(s, TipoMaschera.MostraTutto)
         : Lingua.Istanza.T("livelli.maschera.pulsante", "Aggiungi una maschera di livello, tutta bianca: il livello si vede come prima · Alt+clic: tutta nera, il livello è nascosto");

   private void AggiornaMaschere()
   {
      foreach (RigaLivello riga in Righe)
      {
         riga.SuMaschera = riga is { Unico: true, HaMaschera: true } && MascheraBersaglio;
      }

      Maschera.AggiornaAttivo();
      OnPropertyChanged(nameof(InVistaMaschera));
   }

   //La maschera è attiva o no, o cambia la vista: le righe sono le stesse
   private void MascheraCambiata()
   {
      //Il messaggio che spiegava la vista non serve più
      if (_vistaMaschera && !InVistaMaschera)
      {
         Avvisa?.Invoke(string.Empty);
      }

      _vistaMaschera = InVistaMaschera;
      if (Righe.All(r => r.Indice < (Stato?.Livelli.Count ?? 0)))
      {
         AggiornaAttivo();
      }
   }

   private bool _vistaMaschera;

   #region Menu

   /// <summary>Tasto destro sulla miniatura della maschera</summary>
   public IReadOnlyList<VoceMenu> VociMaschera() =>
   [
      VoceMaschera("layer.layerMask.disattiva"),
      VoceMaschera("layer.layerMask.elimina"),
      VoceMaschera("layer.layerMask.applica"),
      VoceMaschera("layer.layerMask.scollega"),
      VoceMenu.Separatore,
      VoceMaschera("select.addLayerMask"),
      VoceMaschera("select.subtractLayerMask"),
      VoceMaschera("select.intersectLayerMask"),
      VoceMenu.Separatore,
      VoceMaschera("select.selectAndMask"),
      VoceMaschera("layer.layerMask.enhanceEdge"),
      VoceMenu.Separatore,
      VoceMaschera("view.layerMask"),
      VoceMaschera("layer.toggleMaskOverlay"),
      VoceMaschera("layer.layerMask.options")
   ];

   private VoceMenu VoceMaschera(string id)
   {
      VoceMenu voce = Voce(id, MascheraPossibile(Documento, id) ?? HaDocumento, TitoloMaschera(Stato, id, intero: true));
      voce.Spuntata = MascheraAccesa(Documento, id);
      return voce;
   }

   /// <summary>Se il comando si può usare con i livelli selezionati; null se non è delle maschere, o non è ancora realizzato</summary>
   public static bool? MascheraPossibile(DocumentoViewModel? documento, string id)
   {
      StatoDocumento? stato = documento?.Documento.Stato;
      return id switch
      {
         "layer.layerMask.mostraTutto" => stato is not null && MascheraLivelli.Aggiungibili(stato, TipoMaschera.MostraTutto).Count > 0,
         "layer.layerMask.nascondiTutto" => stato is not null && MascheraLivelli.Aggiungibili(stato, TipoMaschera.NascondiTutto).Count > 0,
         "layer.layerMask.daTrasparenza" => stato is not null && MascheraLivelli.Aggiungibili(stato, TipoMaschera.DaTrasparenza).Count > 0,
         "layer.layerMask.elimina" => stato is not null && MascheraLivelli.Eliminabili(stato).Count > 0,
         "layer.layerMask.applica" => stato is not null && MascheraLivelli.Applicabili(stato).Count > 0,
         "layer.layerMask.disattiva" or "layer.layerMask.scollega" => stato is not null && MascheraLivelli.ConMaschera(stato).Count > 0,
         "layer.layerMask.edit" or "view.layerMask" or "layer.toggleMaskOverlay" => documento?.MascheraSelezionata is not null,
         "layer.layerMask.moveTo" => stato?.Livelli.Any(l => l.Maschera is not null) == true,
         _ => null
      };
   }

   /// <summary>La voce ha la spunta: si lavora sulla maschera, o il quadro la mostra</summary>
   public static bool MascheraAccesa(DocumentoViewModel? documento, string id) => id switch
   {
      "layer.layerMask.edit" => documento?.MascheraAttiva == true,
      "view.layerMask" => documento?.VistaMaschera == VistaMaschera.Sola,
      "layer.toggleMaskOverlay" => documento?.VistaMaschera == VistaMaschera.Sovrapposta,
      _ => false
   };

   /// <summary>Il nome secondo le maschere selezionate: Disattiva o Attiva, Scollega o Collega. Nel menu Livello basta il verbo; <paramref name="intero"/> dice anche di che cosa</summary>
   public static string? TitoloMaschera(StatoDocumento? stato, string id, bool intero = false)
   {
      bool attiva = stato is not null && MascheraLivelli.ConMaschera(stato).Count > 0 && !MascheraLivelli.DaDisattivare(stato);
      bool collega = stato is not null && MascheraLivelli.ConMaschera(stato).Count > 0 && !MascheraLivelli.DaScollegare(stato);
      return id switch
      {
         "layer.layerMask.disattiva" when intero => attiva ? Lingua.Istanza.T("cronologia.maschera.attiva", "Attiva maschera di livello") : Lingua.Istanza.T("cronologia.maschera.disattiva", "Disattiva maschera di livello"),
         "layer.layerMask.scollega" when intero => collega ? Lingua.Istanza.T("cronologia.maschera.collega", "Collega maschera") : Lingua.Istanza.T("cronologia.maschera.scollega", "Scollega maschera"),
         "layer.layerMask.elimina" when intero => Lingua.Istanza.T("cronologia.maschera.elimina", "Elimina maschera di livello"),
         "layer.layerMask.applica" when intero => Lingua.Istanza.T("cronologia.maschera.applica", "Applica maschera di livello"),
         "layer.layerMask.disattiva" => attiva ? Lingua.Istanza.T("livelli.maschera.menuAttiva", "Attiva") : CatalogoFunzioni.Trova(id)?.Titolo,
         "layer.layerMask.scollega" => collega ? Lingua.Istanza.T("livelli.maschera.menuCollega", "Collega") : CatalogoFunzioni.Trova(id)?.Titolo,
         _ => null
      };
   }

   #endregion
}
