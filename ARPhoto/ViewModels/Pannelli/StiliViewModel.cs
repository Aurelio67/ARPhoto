using System.ComponentModel;
using ARPhoto.Modello;
using ARPhoto.ViewModels.Documenti;

namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Pannello Stili: l'elenco degli stili, che si danno ai livelli selezionati del documento attivo. L'elenco è lo stesso della finestra Stile livello</summary>
public sealed class StiliViewModel : PannelloViewModel
{
   /// <summary>L'elenco; lo mette la finestra principale, che ne decide l'uso</summary>
   public ElencoStiliViewModel? Elenco
   {
      get;
      set
      {
         if (field is not null)
         {
            field.PropertyChanged -= Elenco_PropertyChanged;
         }

         field = value;
         if (value is not null)
         {
            value.PropertyChanged += Elenco_PropertyChanged;
         }

         OnPropertyChanged();
         Aggiorna();
      }
   }

   /// <summary>Il pannello segue il documento attivo</summary>
   public DocumentoViewModel? Documento
   {
      get;
      set
      {
         if (field == value)
         {
            return;
         }

         if (field is not null)
         {
            field.Documento.Cambiato -= Aggiorna;
            field.Documento.AttivoCambiato -= Aggiorna;
         }

         field = value;
         if (value is not null)
         {
            value.Documento.Cambiato += Aggiorna;
            value.Documento.AttivoCambiato += Aggiorna;
         }

         Aggiorna();
      }
   }

   /// <summary>Il livello attivo ha uno stile, che può diventarne uno dell'elenco</summary>
   public bool PuoCreare => DaSalvare is not null;

   public bool PuoEliminare => Elenco?.Voce is not null;

   /// <summary>Lo stile del livello attivo, o null se non ne ha uno</summary>
   public StileDaSalvare? DaSalvare => Documento?.Documento.Stato is { LivelloAttivo: Livello livello } stato && !livello.Sfondo && GestioneStile.HaStile(livello)
      ? new(StileCopiato.Di(livello), stato.Risoluzione) : null;

   public override void AggiornaTesti()
   {
      base.AggiornaTesti();
      Elenco?.AggiornaTesti();
   }

   private void Elenco_PropertyChanged(object? sender, PropertyChangedEventArgs e) => OnPropertyChanged(nameof(PuoEliminare));

   private void Aggiorna()
   {
      OnPropertyChanged(nameof(PuoCreare));
      OnPropertyChanged(nameof(PuoEliminare));
   }
}
