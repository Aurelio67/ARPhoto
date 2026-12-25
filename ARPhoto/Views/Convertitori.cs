using Avalonia.Data.Converters;
using Avalonia.Input;
using ARPhoto.Catalogo;

namespace ARPhoto.Views;

/// <summary>Convertitori usati nello XAML</summary>
public static class Convertitori
{
   /// <summary>Scorciatoia del catalogo ("Ctrl+Shift+S") → gesto da mostrare nei menu</summary>
   public static FuncValueConverter<string?, KeyGesture?> Gesto { get; } = new(MostraGesto);

   //Avalonia scrive «|» per il tasto della barra rovesciata, che da solo dà «\»: nei menu si mostra quello che si preme
   private static KeyGesture? MostraGesto(string? scorciatoia) =>
      ParseGesto(scorciatoia) is { Key: Key.Oem5 } gesto ? new KeyGesture(Key.OemBackslash, gesto.KeyModifiers) : ParseGesto(scorciatoia);

   /// <summary>Icona sotto un file recente: la cartella, o l'avviso se il file non c'è più</summary>
   public static FuncValueConverter<bool, MaterialIconKind> IconaEsiste { get; } =
      new(esiste => esiste ? MaterialIconKind.FolderOutline : MaterialIconKind.FileAlertOutline);

   public static KeyGesture? ParseGesto(string? scorciatoia)
   {
      if (string.IsNullOrWhiteSpace(scorciatoia))
      {
         return null;
      }

      try
      {
         return KeyGesture.Parse(scorciatoia);
      }
      catch (Exception)
      {
         //Scorciatoia non riconosciuta da Avalonia: la voce resta senza gesto
         return null;
      }
   }
}

/// <summary>Funzioni del catalogo richiamate da pulsanti fissi della finestra</summary>
public static class Funzioni
{
   public static Funzione? Tema => CatalogoFunzioni.Trova("view.theme");

   public static Funzione? Cerca => CatalogoFunzioni.Trova("edit.search");

   public static Funzione? Estensioni => CatalogoFunzioni.Trova("ext.manager");

   public static Funzione? AreaDiLavoro => CatalogoFunzioni.Trova("window.workspace.reset");

   public static Funzione? MascheraVeloce => CatalogoFunzioni.Trova("select.quickMask");

   public static Funzione? ModoSchermo => CatalogoFunzioni.Trova("view.screenMode.next");

   public static Funzione? Roadmap => CatalogoFunzioni.Trova("help.roadmap");

   public static Funzione? ApriRecente => CatalogoFunzioni.Trova("file.recent.open");

   public static Funzione? MostraNellaCartella => CatalogoFunzioni.Trova("file.recent.showInFolder");

   public static Funzione? RimuoviRecente => CatalogoFunzioni.Trova("file.recent.remove");
}
