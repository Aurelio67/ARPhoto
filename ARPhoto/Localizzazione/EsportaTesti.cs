using System.Text.Encodings.Web;
using System.Text.Json;
using Avalonia.Controls;
using ARPhoto.Catalogo;
using ARPhoto.ViewModels.Pannelli;

namespace ARPhoto.Localizzazione;

/// <summary>
/// Raccoglie tutti i testi traducibili (file it.json, catalogo, fasi, pannelli, pannelli agganciabili) con il testo italiano,
/// e salva quelli che mancano in una lingua: è il punto di partenza per tradurre ARPhoto in una lingua nuova.
/// Dalla riga di comando: ARPhoto.exe --esporta-lingua en  →  Lingue\en.da-tradurre.json
/// </summary>
public static class EsportaTesti
{
   public static SortedDictionary<string, string> Tutti(IEnumerable<PannelloViewModel> pannelli, IResourceDictionary? testiDock)
   {
      SortedDictionary<string, string> testi = new(StringComparer.Ordinal);
      foreach ((string chiave, string testo) in Lingua.Istanza.TestiItaliani)
      {
         testi[chiave] = testo;
      }

      foreach (GruppoCatalogo gruppo in CatalogoFunzioni.Gruppi)
      {
         testi[gruppo.Id] = gruppo.TitoloBase;
      }

      foreach (Funzione funzione in CatalogoFunzioni.Tutte)
      {
         testi[funzione.Id] = funzione.TitoloBase;
      }

      foreach (FaseRoadmap fase in CatalogoFunzioni.Fasi)
      {
         testi[$"fase.{fase.Numero}.titolo"] = fase.TitoloBase;
         testi[$"fase.{fase.Numero}.descrizione"] = fase.DescrizioneBase;
      }

      foreach (PannelloViewModel pannello in pannelli)
      {
         testi[$"pannello.{pannello.Id}"] = pannello.TitoloBase;
         if (pannello.DescrizioneBase.Length > 0)
         {
            testi[$"pannello.{pannello.Id}.descrizione"] = pannello.DescrizioneBase;
         }

         for (int i = 0; i < pannello.ContenutiBase.Count; i++)
         {
            testi[$"pannello.{pannello.Id}.c{i + 1}"] = pannello.ContenutiBase[i];
         }
      }

      if (testiDock is not null)
      {
         foreach ((string chiave, string testo) in Stringhe(testiDock))
         {
            testi["dock." + chiave] = testo;
         }
      }

      return testi;
   }

   /// <summary>
   /// Testi di un dizionario di risorse. Le risorse caricate da XAML sono differite: enumerandole
   /// si avrebbe il contenuto da costruire, non la stringa, quindi ogni chiave si risolve con TryGetResource.
   /// </summary>
   public static IEnumerable<(string Chiave, string Testo)> Stringhe(IResourceDictionary dizionario)
   {
      foreach (object chiave in dizionario.Keys.ToList())
      {
         if (chiave is string k && dizionario.TryGetResource(k, null, out object? valore) && valore is string t)
         {
            yield return (k, t);
         }
      }
   }

   /// <summary>Salva i testi che la lingua indicata non ha ancora tradotto; restituisce il percorso del file</summary>
   public static string SalvaMancanti(string codice, SortedDictionary<string, string> tutti)
   {
      string attuale = Lingua.Istanza.Codice;
      Lingua.Istanza.Imposta(codice);
      SortedDictionary<string, string> mancanti = new(StringComparer.Ordinal);
      foreach ((string chiave, string testo) in tutti)
      {
         if (codice == Lingua.Italiano || !Lingua.Istanza.HaTraduzione(chiave))
         {
            mancanti[chiave] = testo;
         }
      }

      Lingua.Istanza.Imposta(attuale);
      string cartella = Path.Combine(Servizi.Sistema.CartellaDati, "Lingue");
      _ = Directory.CreateDirectory(cartella);
      string percorso = Path.Combine(cartella, codice + ".da-tradurre.json");
      File.WriteAllText(percorso, JsonSerializer.Serialize(mancanti, new JsonSerializerOptions
      {
         WriteIndented = true,
         Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
      }));
      return percorso;
   }
}
