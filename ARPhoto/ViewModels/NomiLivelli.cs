using System.Globalization;
using System.Text.RegularExpressions;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using ARPhoto.Enums;
using ARPhoto.Localizzazione;
using ARPhoto.Modello;

namespace ARPhoto.ViewModels;

/// <summary>Nomi tradotti dei metodi di fusione, dei colori, dei blocchi e del contenuto dei livelli, e le tinte delle etichette</summary>
public static class NomiLivelli
{
   private static readonly Dictionary<ColoreLivello, IBrush> _tinte = new()
   {
      [ColoreLivello.Rosso] = Tinta("#FF756E"),
      [ColoreLivello.Arancione] = Tinta("#FAA855"),
      [ColoreLivello.Giallo] = Tinta("#E3DB5D"),
      [ColoreLivello.Verde] = Tinta("#94DF7D"),
      [ColoreLivello.VerdeAcqua] = Tinta("#1B959A"),
      [ColoreLivello.Blu] = Tinta("#89BDF8"),
      [ColoreLivello.Indaco] = Tinta("#6767EC"),
      [ColoreLivello.Magenta] = Tinta("#D83790"),
      [ColoreLivello.Fucsia] = Tinta("#C038CC"),
      [ColoreLivello.Viola] = Tinta("#A38DDD"),
      [ColoreLivello.Grigio] = Tinta("#ACACAC")
   };

   /// <summary>I metodi che aprono un gruppo dell'elenco: prima di loro va una riga di separazione</summary>
   public static IReadOnlySet<MetodoFusione> IniziGruppo { get; } = new HashSet<MetodoFusione>
   {
      MetodoFusione.Scurisci, MetodoFusione.Schiarisci, MetodoFusione.Sovrapponi, MetodoFusione.Differenza, MetodoFusione.Tonalita
   };

   /// <summary>Prima del metodo va una riga di separazione; con Attraversa in cima anche prima di Normale</summary>
   public static bool Separato(MetodoFusione metodo, bool conAttraversa) => IniziGruppo.Contains(metodo) || (conAttraversa && metodo == MetodoFusione.Normale);

   public static string Metodo(MetodoFusione metodo) => Lingua.Istanza.T("fusione." + Chiave(metodo.ToString()), metodo.ToString());

   //La lettera che, con Shift e Alt, dà il metodo ai livelli selezionati. Quattro metodi non ne hanno una; Attraversa vale solo per i gruppi
   private static readonly Dictionary<MetodoFusione, char> _lettere = new()
   {
      [MetodoFusione.Normale] = 'N', [MetodoFusione.Dissolvi] = 'I',
      [MetodoFusione.Scurisci] = 'K', [MetodoFusione.Moltiplica] = 'M', [MetodoFusione.ColoreBrucia] = 'B', [MetodoFusione.LineareBrucia] = 'A',
      [MetodoFusione.Schiarisci] = 'G', [MetodoFusione.Scolora] = 'S', [MetodoFusione.ColoreScherma] = 'D', [MetodoFusione.LineareScherma] = 'W',
      [MetodoFusione.Sovrapponi] = 'O', [MetodoFusione.LuceSoffusa] = 'F', [MetodoFusione.LuceIntensa] = 'H', [MetodoFusione.LuceVivida] = 'V',
      [MetodoFusione.LuceLineare] = 'J', [MetodoFusione.LucePuntiforme] = 'Z', [MetodoFusione.MiscelaDura] = 'L',
      [MetodoFusione.Differenza] = 'E', [MetodoFusione.Esclusione] = 'X',
      [MetodoFusione.Tonalita] = 'U', [MetodoFusione.Saturazione] = 'T', [MetodoFusione.Colore] = 'C', [MetodoFusione.Luminosita] = 'Y',
      [MetodoFusione.Attraversa] = 'P'
   };

   /// <summary>Il metodo che si sceglie con Shift, Alt e questa lettera; null se la lettera è libera</summary>
   public static MetodoFusione? MetodoDaLettera(char lettera) => _lettere.Where(v => v.Value == lettera).Select(v => (MetodoFusione?)v.Key).FirstOrDefault();

   /// <summary>Che cosa fa il metodo e, se li ha, i suoi tasti</summary>
   public static string SpiegaMetodo(MetodoFusione metodo) => Lingua.Istanza.T("fusione." + Chiave(metodo.ToString()) + ".descrizione", Metodo(metodo))
      + (_lettere.TryGetValue(metodo, out char lettera) ? Environment.NewLine + "Shift+Alt+" + lettera : string.Empty);

   public static string Colore(ColoreLivello colore) => Lingua.Istanza.T("coloreLivello." + Chiave(colore.ToString()), colore.ToString());

   /// <summary>Tinta dell'etichetta; null senza colore</summary>
   public static IBrush? Pennello(ColoreLivello colore) => _tinte.GetValueOrDefault(colore);

   public static string Blocco(BlocchiLivello blocco) => Lingua.Istanza.T("blocco." + Chiave(blocco.ToString()), blocco.ToString());

   /// <summary>Cosa impedisce il blocco</summary>
   public static string SpiegaBlocco(BlocchiLivello blocco) => Lingua.Istanza.T("blocco." + Chiave(blocco.ToString()) + ".descrizione", Blocco(blocco));

   /// <summary>I blocchi messi, separati da virgole; con Tutto basta lui</summary>
   public static string Blocchi(BlocchiLivello blocchi) => blocchi.HasFlag(BlocchiLivello.Tutto)
      ? Blocco(BlocchiLivello.Tutto)
      : string.Join(", ", BlocchiLivelli.Tutti.Where(b => blocchi.HasFlag(b)).Select(Blocco));

   public static MaterialIconKind Icona(BlocchiLivello blocco) => blocco switch
   {
      BlocchiLivello.Trasparenza => MaterialIconKind.Checkerboard,
      BlocchiLivello.Immagine => MaterialIconKind.Brush,
      BlocchiLivello.Posizione => MaterialIconKind.CursorMove,
      BlocchiLivello.Annidamento => MaterialIconKind.Crop,
      _ => MaterialIconKind.Lock
   };

   /// <summary>Nome per un livello secondo quello che contiene: "Cerchio giallo" o, con il posto, "Cerchio giallo in alto a destra"</summary>
   public static string Contenuto(DescrizioneLivello descrizione, bool conPosto)
   {
      string nome = Lingua.Istanza.F("contenuto." + Chiave(descrizione.Forma.ToString()), Lingua.Istanza.T("tinta." + Chiave(descrizione.Tinta.ToString())));
      if (conPosto)
      {
         nome += " " + Lingua.Istanza.T($"posto.{descrizione.Riga}{descrizione.Colonna}");
      }

      return nome.Length == 0 ? nome : char.ToUpper(nome[0], CultureInfo.CurrentCulture) + nome[1..];
   }

   /// <summary>Il nome è di quelli dati da ARPhoto ("Livello 3", "Tinta unita 1", anche con "copia" o "(unito)"), nella lingua di adesso, in italiano o in inglese</summary>
   public static bool Automatico(string nome) => Automatico(nome, Lingua.Istanza.T("livello.nome", "Livello {0}"), "Livello {0}", "Layer {0}", Lingua.Istanza.T("riempimento.tinta.nome", "Tinta unita {0}"), "Tinta unita {0}", "Color Fill {0}",
         Lingua.Istanza.T("riempimento.sfumatura.nome", "Sfumatura {0}"), "Sfumatura {0}", "Gradient Fill {0}",
         Lingua.Istanza.T("riempimento.pattern.nome", "Pattern {0}"), "Pattern {0}", "Pattern Fill {0}");

   /// <summary>Il nome viene da uno di questi modelli, con un numero al posto di {0}, anche con "copia" o "(unito)"</summary>
   public static bool Automatico(string nome, params string[] modelli)
   {
      string livello = Una(modelli).Replace(Regex.Escape("{0}"), @"\d+");
      string copia = Una(Lingua.Istanza.T("duplica.suffisso", "copia"), "copia", "copy");
      string unito = Una(Lingua.Istanza.T("livelli.unisci.nomeTimbro", "{0} (unito)"), "{0} (unito)", "{0} (merged)").Replace(Regex.Escape("{0}"), string.Empty);
      return Regex.IsMatch(nome, $@"^(?:{livello})(?: (?:{copia})(?: \d+)?|(?:{unito}))*$", RegexOptions.CultureInvariant);

      static string Una(params string[] testi) => string.Join('|', testi.Distinct().Select(Regex.Escape));
   }

   private static string Chiave(string nome) => char.ToLowerInvariant(nome[0]) + nome[1..];

   private static ImmutableSolidColorBrush Tinta(string colore) => new(Color.Parse(colore));
}
