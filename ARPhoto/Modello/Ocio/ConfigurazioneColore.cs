using System.Text.RegularExpressions;

namespace ARPhoto.Modello.Ocio;

/// <summary>Uno spazio di colore di una configurazione: come si arriva al riferimento e come si torna</summary>
/// <param name="Schermo">Il suo riferimento è la luce dello schermo, non quella della scena</param>
/// <param name="Dati">Non sono colori: non si trasforma mai</param>
/// <param name="Gruppo">Due spazi con lo stesso gruppo sono uguali</param>
public sealed record SpazioColore(string Nome, IReadOnlyList<string> Alias, string Famiglia, string Descrizione, string Codifica, bool Schermo, bool Dati, string Gruppo, NodoYaml? VersoRiferimento, NodoYaml? DaRiferimento);

/// <summary>Una trasformazione con un nome, che non dipende dagli spazi</summary>
public sealed record TrasformazioneNominata(string Nome, IReadOnlyList<string> Alias, string Famiglia, string Descrizione, NodoYaml? Avanti, NodoYaml? Indietro);

/// <summary>Come la luce della scena diventa quella di uno schermo</summary>
public sealed record TrasformazioneVista(string Nome, string Descrizione, bool DaSchermo, NodoYaml? VersoRiferimento, NodoYaml? DaRiferimento);

/// <summary>Un aspetto: una correzione da fare in un suo spazio</summary>
public sealed record AspettoColore(string Nome, string Spazio, string Descrizione, NodoYaml? Avanti, NodoYaml? Indietro);

/// <summary>Una visione di uno schermo</summary>
/// <param name="Spazio">Lo spazio in cui esce</param>
/// <param name="Vista">La trasformazione da fare prima; vuota se basta lo spazio</param>
/// <param name="Aspetti">Gli aspetti da applicare</param>
public sealed record VisioneSchermo(string Nome, string Spazio, string Vista, string Aspetti, string Descrizione);

/// <summary>Uno schermo e i modi di vedere un'immagine su di lui</summary>
public sealed record SchermoColore(string Nome, IReadOnlyList<VisioneSchermo> Visioni);

/// <summary>
/// Una configurazione OpenColorIO (<c>.ocio</c>): gli spazi di colore, gli schermi e le trasformazioni di un modo di lavorare. Non cambia mai, e si riconosce da <see cref="Id"/>
/// </summary>
public sealed partial class ConfigurazioneColore : IEquatable<ConfigurazioneColore>
{
   private const string ComeLoSchermo = "<USE_DISPLAY_NAME>";

   private static readonly string[] _delDocumento = ["srgb_rec709_scene", "srgb_texture", "srgb_tx", "sRGB - Texture", "Utility - sRGB - Texture", "sRGB", "texture_paint", "color_picking", "matte_paint", "default"];

   private readonly Dictionary<string, SpazioColore> _spazi = new(StringComparer.OrdinalIgnoreCase);
   private readonly Dictionary<string, TrasformazioneNominata> _nominate = new(StringComparer.OrdinalIgnoreCase);
   private readonly Dictionary<string, TrasformazioneVista> _viste = new(StringComparer.OrdinalIgnoreCase);
   private readonly Dictionary<string, AspettoColore> _aspetti = new(StringComparer.OrdinalIgnoreCase);
   private readonly Dictionary<string, string> _variabili = [];
   private readonly string _vistaPredefinita;
   private readonly string? _cartella;
   private readonly IReadOnlyList<string> _cartelle;

   private ConfigurazioneColore(NodoYaml n, string id, string? percorso, string? cartella)
   {
      (Id, Percorso, _cartella) = (id, percorso, cartella ?? Path.GetDirectoryName(Path.GetFullPath(percorso ?? ".")));
      Nome = percorso is null ? id : Path.GetFileNameWithoutExtension(percorso);
      NomeInterno = n.Scritto("name");
      Descrizione = n.Scritto("description").Trim();
      Versione = n.Scritto("ocio_profile_version");
      if (Versione.Split('.')[0] is not ("1" or "2"))
      {
         throw new ErroreConfigurazione(TipoErrore.Rovinata, Versione.Length == 0 ? "ocio_profile_version" : "ocio_profile_version " + Versione);
      }

      foreach ((string chiave, NodoYaml valore) in n["environment"]?.Voci ?? [])
      {
         _variabili[chiave] = Environment.GetEnvironmentVariable(chiave) ?? valore.Testo ?? string.Empty;
      }

      Separatore = n.Scritto("family_separator") is { Length: 1 } s ? s[0] : '/';
      _cartelle = Cartelle(n["search_path"]);
      _vistaPredefinita = n.Scritto("default_view_transform");

      List<SpazioColore> spazi = [.. Spazi(n["display_colorspaces"], true), .. Spazi(n["colorspaces"], false)];
      if (spazi.Count == 0)
      {
         throw new ErroreConfigurazione(TipoErrore.Rovinata, "colorspaces");
      }

      Aggiungi(_spazi, spazi, x => x.Nome, x => x.Alias);
      List<TrasformazioneNominata> nominate = [.. (n["named_transforms"]?.Elenco ?? []).Select(t => new TrasformazioneNominata(Pieno(t, "name"), Alias(t), t.Scritto("family"), t.Scritto("description").Trim(), t["transform"], t["inverse_transform"]))];
      Aggiungi(_nominate, nominate, x => x.Nome, x => x.Alias);
      foreach (NodoYaml v in n["view_transforms"]?.Elenco ?? [])
      {
         bool scena = v["to_scene_reference"] is not null || v["from_scene_reference"] is not null || v["to_reference"] is not null || v["from_reference"] is not null;
         _viste[Pieno(v, "name")] = new(Pieno(v, "name"), v.Scritto("description").Trim(), !scena, v["to_scene_reference"] ?? v["to_reference"] ?? v["to_display_reference"], v["from_scene_reference"] ?? v["from_reference"] ?? v["from_display_reference"]);
      }

      foreach (NodoYaml l in n["looks"]?.Elenco ?? [])
      {
         _aspetti[Pieno(l, "name")] = new(Pieno(l, "name"), l.Scritto("process_space"), l.Scritto("description").Trim(), l["transform"], l["inverse_transform"]);
      }

      //I ruoli sono altri nomi degli spazi: si mostrano per primi, con lo spazio fra parentesi
      Ruoli = [.. (n["roles"]?.Voci ?? []).Select(r => (r.Chiave, Spazio: _spazi.GetValueOrDefault(r.Valore.Testo ?? string.Empty))).Where(r => r.Spazio is not null).Select(r => (r.Chiave, r.Spazio!))];
      foreach ((string ruolo, SpazioColore spazio) in Ruoli)
      {
         _spazi[ruolo] = spazio;
      }

      HashSet<string> spenti = new(Attivi(n["inactive_colorspaces"]), StringComparer.OrdinalIgnoreCase);
      SpaziMostrati = [.. spazi.Where(x => !spenti.Contains(x.Nome))];
      Nominate = [.. nominate.Where(x => !spenti.Contains(x.Nome))];
      Schermi = LeggiSchermi(n);
   }

   /// <summary>Il nome di quella inclusa, o l'impronta del file</summary>
   public string Id { get; }

   /// <summary>Il nome da mostrare</summary>
   public string Nome { get; }

   /// <summary>Il nome scritto dentro; può mancare</summary>
   public string NomeInterno { get; }

   public string Descrizione { get; }

   public string Versione { get; }

   /// <summary>Il file da cui viene; null se è inclusa</summary>
   public string? Percorso { get; }

   /// <summary>Lo spazio in cui sono i colori di un documento: sRGB, con il nome che ha in questa configurazione</summary>
   public SpazioColore DelDocumento => _delDocumento.Select(Spazio).OfType<SpazioColore>().FirstOrDefault(s => !s.Dati) ?? SpaziMostrati[0];

   /// <summary>Che cosa separa i nomi delle famiglie una dentro l'altra</summary>
   public char Separatore { get; }

   public IReadOnlyList<(string Ruolo, SpazioColore Spazio)> Ruoli { get; }

   /// <summary>Gli spazi da mostrare negli elenchi, senza quelli che la configurazione nasconde</summary>
   public IReadOnlyList<SpazioColore> SpaziMostrati { get; }

   public IReadOnlyList<TrasformazioneNominata> Nominate { get; }

   public IReadOnlyList<SchermoColore> Schermi { get; }

   /// <summary>Lo spazio con quel nome, o con quell'altro nome, o con quel ruolo; null se non c'è</summary>
   public SpazioColore? Spazio(string? nome) => nome is null ? null : _spazi.GetValueOrDefault(nome);

   public TrasformazioneNominata? Nominata(string? nome) => nome is null ? null : _nominate.GetValueOrDefault(nome);

   public TrasformazioneVista? Vista(string? nome) => nome is null ? null : _viste.GetValueOrDefault(nome);

   public AspettoColore? Aspetto(string? nome) => nome is null ? null : _aspetti.GetValueOrDefault(nome);

   public SchermoColore? Schermo(string? nome) => Schermi.FirstOrDefault(s => string.Equals(s.Nome, nome, StringComparison.OrdinalIgnoreCase));

   public VisioneSchermo? Visione(string? schermo, string? nome) => Schermo(schermo)?.Visioni.FirstOrDefault(v => string.Equals(v.Nome, nome, StringComparison.OrdinalIgnoreCase));

   /// <summary>Come si passa dalla luce della scena a quella dello schermo quando nessuno lo dice</summary>
   public TrasformazioneVista? VistaPredefinita => Vista(_vistaPredefinita) is { DaSchermo: false } v ? v : _viste.Values.FirstOrDefault(x => !x.DaSchermo);

   /// <summary>Una configurazione dal suo testo. Se non è scritta bene: <see cref="ErroreConfigurazione"/></summary>
   /// <param name="id">Il nome di quella inclusa, o l'impronta del file</param>
   /// <param name="percorso">Dove sta il file</param>
   /// <param name="cartella">Da dove si cercano i file che usa, se non è la cartella del file</param>
   public static ConfigurazioneColore Leggi(string testo, string id, string? percorso, string? cartella = null)
   {
      try
      {
         return new(NodoYaml.Leggi(testo), id, percorso, cartella);
      }
      catch (InvalidDataException ex)
      {
         throw new ErroreConfigurazione(TipoErrore.Rovinata, ex.Message);
      }
   }

   private static string Pieno(NodoYaml n, string chiave) => n.Scritto(chiave) is { Length: > 0 } testo ? testo : throw new ErroreConfigurazione(TipoErrore.Rovinata, chiave);

   private static IReadOnlyList<string> Alias(NodoYaml n) => n["aliases"] is NodoYaml a ? a.Testo is null ? a.Testi : [a.Testo] : [];

   private static void Aggiungi<T>(Dictionary<string, T> dove, IReadOnlyList<T> tutti, Func<T, string> nome, Func<T, IReadOnlyList<string>> alias)
   {
      foreach (T uno in tutti)
      {
         dove[nome(uno)] = uno;
      }

      foreach (T uno in tutti)
      {
         foreach (string altro in alias(uno))
         {
            _ = dove.TryAdd(altro, uno);
         }
      }
   }

   private static IEnumerable<SpazioColore> Spazi(NodoYaml? n, bool schermo) => (n?.Elenco ?? []).Select(s => new SpazioColore(Pieno(s, "name"), Alias(s), s.Scritto("family"), s.Scritto("description").Trim(), s.Scritto("encoding"),
      schermo, s.Scritto("isdata") is "true" or "True" or "yes", s.Scritto("equalitygroup"),
      schermo ? s["to_display_reference"] : s["to_scene_reference"] ?? s["to_reference"], schermo ? s["from_display_reference"] : s["from_scene_reference"] ?? s["from_reference"]));

   #region Schermi

   private IReadOnlyList<SchermoColore> LeggiSchermi(NodoYaml n)
   {
      Dictionary<string, VisioneSchermo> comuni = new(StringComparer.OrdinalIgnoreCase);
      foreach (NodoYaml v in n["shared_views"]?.Elenco ?? [])
      {
         comuni[Pieno(v, "name")] = Visione(v);
      }

      IReadOnlyList<string> schermiAttivi = Attivi(n["active_displays"]), visioniAttive = Attivi(n["active_views"]);
      List<SchermoColore> schermi = [];
      foreach ((string nome, NodoYaml elenco) in n["displays"]?.Voci ?? [])
      {
         List<VisioneSchermo> visioni = [];
         foreach (NodoYaml v in elenco.Elenco)
         {
            visioni.AddRange(v.Tipo == "Views" ? v.Testi.Select(t => comuni.GetValueOrDefault(t)).OfType<VisioneSchermo>() : [Visione(v)]);
         }

         //Una visione in comune può uscire nello spazio che si chiama come lo schermo
         visioni = [.. visioni.Select(v => v.Spazio == ComeLoSchermo ? v with { Spazio = nome } : v)];
         schermi.Add(new(nome, Ordinati(visioni, visioniAttive, v => v.Nome)));
      }

      return Ordinati(schermi, schermiAttivi, s => s.Nome);

      static VisioneSchermo Visione(NodoYaml v) => new(Pieno(v, "name"), v.Scritto("view_transform").Length > 0 ? v.Scritto("display_colorspace") : v.Scritto("colorspace"), v.Scritto("view_transform"),
         v.Scritto("looks") is { Length: > 0 } piu ? piu : v.Scritto("look"), v.Scritto("description").Trim());
   }

   private static IReadOnlyList<string> Attivi(NodoYaml? n) => n is null ? [] : [.. n.Testo is null ? n.Elenco.Select(x => x.Testo ?? string.Empty) : n.Testo.Split(n.Testo.Contains(',') ? ',' : ':', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)];

   //L'elenco di quelli attivi dice anche l'ordine; se non c'è, o non ne resta nessuno, valgono tutti
   private static IReadOnlyList<T> Ordinati<T>(IReadOnlyList<T> tutti, IReadOnlyList<string> attivi, Func<T, string> nome)
   {
      List<T> scelti = [.. attivi.Select(a => tutti.FirstOrDefault(t => string.Equals(nome(t), a, StringComparison.OrdinalIgnoreCase))).OfType<T>()];
      return scelti.Count > 0 ? scelti : tutti;
   }

   #endregion

   #region File

   private IReadOnlyList<string> Cartelle(NodoYaml? n)
   {
      if (Percorso is null)
      {
         return [];
      }

      string sua = _cartella!;
      IEnumerable<string> scritte = n is null ? [] : n.Testo is null ? n.Elenco.Select(x => x.Testo ?? string.Empty) : DuePunti().Split(n.Testo);
      return [.. scritte.Select(c => ConVariabili(c.Trim())).Where(c => c.Length > 0).Select(c => Path.GetFullPath(c, sua)), sua];
   }

   //I due punti separano le cartelle, ma non quando dividono un disco dal suo percorso
   [GeneratedRegex(@"(?<!^[A-Za-z])(?<!:[A-Za-z]):|(?<=^[A-Za-z]|:[A-Za-z]):(?![\\/])")]
   private static partial Regex DuePunti();

   [GeneratedRegex(@"\$\{(\w+)\}|\$(\w+)|%(\w+)%")]
   private static partial Regex Variabile();

   internal string ConVariabili(string testo) => Variabile().Replace(testo, m =>
   {
      string nome = m.Groups.Values.Skip(1).First(g => g.Success).Value;
      return _variabili.TryGetValue(nome, out string? valore) ? valore : Environment.GetEnvironmentVariable(nome) ?? m.Value;
   });

   /// <summary>Dove sta un file che la configurazione usa</summary>
   internal string TrovaFile(string scritto)
   {
      string nome = ConVariabili(scritto).Replace('\\', '/');
      if (Percorso is not null && Path.IsPathRooted(nome) && File.Exists(nome))
      {
         return nome;
      }

      return _cartelle.Select(c => Path.Combine(c, nome)).FirstOrDefault(File.Exists) ?? throw new ErroreConfigurazione(TipoErrore.FileMancante, scritto);
   }

   #endregion

   public bool Equals(ConfigurazioneColore? altra) => altra is not null && altra.Id == Id;

   public override bool Equals(object? obj) => Equals(obj as ConfigurazioneColore);

   public override int GetHashCode() => Id.GetHashCode();

   public override string ToString() => Nome;
}
