using ARPhoto.Enums;
using ARPhoto.Modello;
using SkiaSharp;

namespace ARPhoto.ViewModels.Documenti;

/// <summary>
/// La maschera del livello selezionato: se si lavora su di lei invece che sui pixel, e se sul quadro si vede da sola o in sovrapposizione.
/// Non fa parte del documento: non sta nella cronologia né nel file, e finisce scegliendo un altro livello
/// </summary>
public sealed partial class DocumentoViewModel
{
   //Il livello la cui maschera è attiva: con un altro livello, o senza la maschera, si torna ai pixel
   private long? _livelloMaschera;

   //Si sta passando dalla maschera di un livello a quella di un altro: la vista resta
   private bool _passaggio;

   private SKColor _coloreMaschera = SKColors.Red.WithAlpha(128);

   /// <summary>È cambiato su che cosa si lavora, livello o maschera, o come si vede la maschera</summary>
   public event Action? MascheraCambiata;

   /// <summary>Si lavora sulla maschera del livello selezionato, non sui suoi pixel</summary>
   public bool MascheraAttiva => MascheraSelezionata is not null && _livelloMaschera == Documento.LivelloAttivo?.Id;

   /// <summary>Come si vede sul quadro la maschera attiva</summary>
   public VistaMaschera VistaMaschera { get; private set; }

   /// <summary>La maschera del livello selezionato, se è uno solo e ce l'ha</summary>
   public MascheraLivello? MascheraSelezionata => Documento.Stato.Selezionati.Count == 1 ? Documento.LivelloAttivo?.Maschera : null;

   //Quella dello stato di prova, se il quadro ne mostra uno
   private MascheraLivello? MascheraDaVedere => MascheraSelezionata is MascheraLivello maschera
      ? _anteprima is StatoDocumento prova && prova.LivelloAttivo?.Id == Documento.LivelloAttivo!.Id ? prova.LivelloAttivo.Maschera : maschera : null;

   /// <summary>Colore della sovrapposizione; l'alfa è quanto copre l'immagine</summary>
   public SKColor ColoreMaschera
   {
      get => _coloreMaschera;
      set
      {
         if (_coloreMaschera != value)
         {
            _coloreMaschera = value;
            if (VistaMaschera == VistaMaschera.Sovrapposta)
            {
               Ridisegna();
            }
         }
      }
   }

   /// <summary>Clic sulla miniatura della maschera (vero) o dei pixel (falso) del livello selezionato; tornando ai pixel il quadro mostra di nuovo l'immagine</summary>
   public void LavoraSullaMaschera(bool maschera)
   {
      long? livello = maschera && MascheraSelezionata is not null ? Documento.LivelloAttivo!.Id : null;
      if (livello == _livelloMaschera)
      {
         return;
      }

      _livelloMaschera = livello;
      if (livello is null && VistaMaschera != VistaMaschera.Nessuna)
      {
         VistaMaschera = VistaMaschera.Nessuna;
         Ridisegna();
      }

      AvvisaMaschera();
   }

   /// <summary>Sceglie un livello e la sua maschera; se si stava guardando quella di un altro livello, si passa a guardare questa</summary>
   public void SelezionaMaschera(int indice)
   {
      _passaggio = VistaMaschera != VistaMaschera.Nessuna && Documento.Livelli[indice].Maschera is not null;
      bool vista = _passaggio;
      Documento.SelezionaLivello(indice);
      _passaggio = false;
      LavoraSullaMaschera(true);
      if (vista)
      {
         Ridisegna();
      }
   }

   /// <summary>Cambia come si vede la maschera del livello selezionato, che diventa attiva</summary>
   public void MostraMaschera(VistaMaschera vista)
   {
      if (vista != VistaMaschera.Nessuna && MascheraSelezionata is null)
      {
         return;
      }

      if (vista != VistaMaschera.Nessuna)
      {
         LavoraSullaMaschera(true);
      }

      if (vista != VistaMaschera)
      {
         VistaMaschera = vista;
         Ridisegna();
         AvvisaMaschera();
      }
   }

   //È cambiata la selezione o il documento: se la maschera attiva non c'è più si torna ai pixel. Dice se il quadro va ridisegnato
   private bool LasciaMaschera()
   {
      if (_passaggio || _livelloMaschera is null || MascheraAttiva)
      {
         return false;
      }

      bool vista = VistaMaschera != VistaMaschera.Nessuna;
      _livelloMaschera = null;
      VistaMaschera = VistaMaschera.Nessuna;
      MascheraCambiata?.Invoke();
      return vista;
   }

   private void SelezioneCambiata()
   {
      if (LasciaMaschera())
      {
         Ridisegna();
      }

      CronologiaCambiata();
   }

   private void Ridisegna()
   {
      AggiornaImmagine();
      OnPropertyChanged(nameof(Immagine));
   }

   private void AvvisaMaschera()
   {
      MascheraCambiata?.Invoke();
      CronologiaCambiata();
   }
}
