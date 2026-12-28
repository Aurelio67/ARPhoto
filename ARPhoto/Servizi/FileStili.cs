using System.Security.Cryptography;
using ARPhoto.Enums;
using ARPhoto.Modello;
using ARPhoto.Servizi.Salvataggio;
using SkiaSharp;

namespace ARPhoto.Servizi;

/// <summary>
/// I file con un elenco di stili (<c>.asl</c>): i pattern che servono, uno stile dopo l'altro e, in fondo, un descrittore con i gruppi.
/// Ogni stile ha due descrittori: il nome e quello che contiene. Un valore che manca è quello di un livello nuovo
/// </summary>
public static class FileStili
{
   public const string Estensione = "asl";

   private const int Versione = 2;
   private const int VersionePattern = 3;
   private const int StiliMassimi = 10000;
   private const long GrandezzaMassima = 1L << 30;

   //La scala di uno stile è riferita a questa risoluzione
   private const double PpiBase = StilePronto.RisoluzioneBase / 100;

   //I nomi dei metodi: quello lungo e, nei file più vecchi, quattro lettere
   private static readonly Dictionary<string, MetodoFusione> _metodi = Metodi();

   private static ReadOnlySpan<byte> Firma => "8BSL"u8;

   private static ReadOnlySpan<byte> Gruppi => "8BIMphry"u8;

   /// <summary>Gli stili di un file, nei loro gruppi: quello senza nome ha gli stili fuori da ogni gruppo. Se non è uno di questi file, o è rovinato: <see cref="InvalidDataException"/></summary>
   public static IReadOnlyList<GruppoStili> Leggi(string percorso)
   {
      if (new FileInfo(percorso).Length > GrandezzaMassima)
      {
         throw new InvalidDataException(percorso);
      }

      return DaByte(File.ReadAllBytes(percorso));
   }

   internal static IReadOnlyList<GruppoStili> DaByte(ReadOnlySpan<byte> letto)
   {
      LettoreVoci r = new(letto);
      if (r.U16() != Versione || !r.Prendi(Firma.Length).SequenceEqual(Firma) || r.U16() != VersionePattern)
      {
         throw new InvalidDataException("Non è un file di stili di questa versione");
      }

      Dictionary<string, Pattern> pattern = [];
      LettoreVoci disegni = new(r.Prendi(r.U32()));
      while (disegni.Restano >= 4)
      {
         int lunghi = disegni.U32();
         LettoreVoci uno = new(disegni.Prendi(lunghi));
         if (FilePattern.Uno(ref uno, out string id) is Pattern suo)
         {
            pattern[id] = suo;
         }

         _ = disegni.Prendi(Math.Min(disegni.Restano, -lunghi & 3));
      }

      int quanti = r.U32();
      if (quanti is < 0 or > StiliMassimi)
      {
         throw new InvalidDataException("Troppi stili");
      }

      StilePronto[] stili = new StilePronto[quanti];
      for (int i = 0; i < quanti; i++)
      {
         LettoreVoci uno = new(r.Prendi(r.U32()));
         Dictionary<string, object?> nome = Descrittore(ref uno), dati = Descrittore(ref uno);
         stili[i] = Stile(FilePattern.Nome(nome.GetValueOrDefault("Nm  ") as string ?? string.Empty), dati, pattern);
      }

      List<GruppoStili> gruppi = [];
      List<StilePronto> sciolti = [];
      int posto = 0;
      if (r.Restano > Gruppi.Length + 8 && r.Prendi(Gruppi.Length).SequenceEqual(Gruppi))
      {
         _ = r.U32();
         Stack<List<StilePronto>> aperti = new();
         foreach (Dictionary<string, object?> voce in (Descrittore(ref r).GetValueOrDefault("hierarchy") as List<object?> ?? []).OfType<Dictionary<string, object?>>())
         {
            switch (voce[LettoreVoci.Classe])
            {
               case "Grup":
                  aperti.Push([]);
                  gruppi.Add(new(FilePattern.Nome(voce.GetValueOrDefault("Nm  ") as string ?? string.Empty), aperti.Peek()));
                  break;
               case "groupEnd":
                  _ = aperti.TryPop(out _);
                  break;
               case "preset" when posto < quanti:
                  (aperti.TryPeek(out List<StilePronto>? gruppo) ? gruppo : sciolti).Add(stili[posto++]);
                  break;
            }
         }
      }

      sciolti.AddRange(stili.Skip(posto));
      return [.. gruppi.Prepend(new(string.Empty, sciolti)).Where(g => g.Stili.Count > 0)];
   }

   public static void Scrivi(string percorso, IReadOnlyList<GruppoStili> gruppi) => File.WriteAllBytes(percorso, InByte(gruppi));

   /// <param name="gruppi">Quelli senza nome restano fuori da ogni gruppo</param>
   internal static byte[] InByte(IReadOnlyList<GruppoStili> gruppi)
   {
      using MemoryStream uscita = new();
      ScrittoreVoci s = new(uscita);
      s.U16(Versione);
      uscita.Write(Firma);
      s.U16(VersionePattern);
      using (MemoryStream pattern = new())
      {
         foreach (Pattern uno in gruppi.SelectMany(g => g.Stili).SelectMany(x => x.Pattern).DistinctBy(p => p.Id))
         {
            using MemoryStream disegno = new();
            FilePattern.Scrivi(disegno, uno, FilePattern.Scritto(uno.Nome));
            Blocco(pattern, disegno, conRiempimento: false);
         }

         s.U32((int)pattern.Length);
         pattern.WriteTo(uscita);
      }

      s.U32(gruppi.Sum(g => g.Stili.Count));
      foreach (StilePronto stile in gruppi.SelectMany(g => g.Stili))
      {
         using MemoryStream uno = new();
         Scrivi(uno, stile);
         Blocco(uscita, uno, conRiempimento: true);
      }

      //I gruppi ci sono sempre, anche senza nomi
      using MemoryStream albero = new();
      ScrittoreVoci a = new(albero);
      a.U32(LettoreVoci.Versione);
      a.Inizio("null", 1);
      a.Elenco("hierarchy", gruppi.Sum(g => g.Stili.Count + (g.Nome.Length > 0 ? 2 : 0)));
      foreach (GruppoStili gruppo in gruppi)
      {
         if (gruppo.Nome.Length > 0)
         {
            a.Voce("Grup", 1);
            a.Testo("Nm  ", StiliInclusi.Scritto(gruppo.Nome));
         }

         for (int i = 0; i < gruppo.Stili.Count; i++)
         {
            a.Voce("preset", 0);
         }

         if (gruppo.Nome.Length > 0)
         {
            a.Voce("groupEnd", 0);
         }
      }

      uscita.Write(Gruppi);
      s.U32((int)albero.Length);
      albero.WriteTo(uscita);
      return uscita.ToArray();
   }

   //La lunghezza davanti; il riempimento fino a un multiplo di quattro ne fa parte solo negli stili
   private static void Blocco(MemoryStream dove, MemoryStream dati, bool conRiempimento)
   {
      int riempimento = (int)(-dati.Length & 3);
      new ScrittoreVoci(dove).U32((int)dati.Length + (conRiempimento ? riempimento : 0));
      dati.WriteTo(dove);
      dove.Write(stackalloc byte[riempimento]);
   }

   private static void Scrivi(MemoryStream uscita, StilePronto stile)
   {
      using MemoryStream dati = new();
      ScrittoreVoci d = new(dati);
      d.U32(LettoreVoci.Versione);
      d.Inizio("Styl", 1 + (stile.Effetti is null ? 0 : 1) + (stile.Opzioni is null ? 0 : 1));
      d.Oggetto("documentMode", "documentMode", 0);
      if (stile.Effetti is EffettiLivello effetti)
      {
         FormatoPsd.EffettiDiStile(dati, effetti, stile.Risoluzione / PpiBase);
      }

      if (stile.Opzioni is OpzioniStile opzioni)
      {
         Opzioni(d, opzioni);
      }

      string nome = StiliInclusi.Scritto(stile.Nome);
      ScrittoreVoci s = new(uscita);
      s.U32(LettoreVoci.Versione);
      s.Inizio("null", 2);
      s.Testo("Nm  ", nome);
      //Sempre la stessa per lo stesso stile
      s.Testo("Idnt", new Guid(MD5.HashData([.. System.Text.Encoding.UTF8.GetBytes(nome), .. dati.ToArray()])).ToString());
      dati.WriteTo(uscita);
   }

   //Solo quelle diverse da un livello nuovo
   private static void Opzioni(ScrittoreVoci s, OpzioniStile opzioni)
   {
      FusioneAvanzata avanzata = opzioni.Avanzata;
      List<Action> voci = [];
      Se(opzioni.Opacita != 1, () => s.Percento("Opct", opzioni.Opacita * 100));
      Se(opzioni.Metodo != MetodoFusione.Normale, () => s.Scelta("Md  ", "BlnM", FormatoPsd.NomeMetodo(opzioni.Metodo)));
      Se(opzioni.Riempimento != 1, () => s.Percento("fillOpacity", opzioni.Riempimento * 100));
      Se(!avanzata.RitagliatiInsieme, () => s.Vero("blendClipped", false));
      Se(avanzata.EffettiInsieme, () => s.Vero("blendInterior", true));
      Se(avanzata.Foratura != Foratura.Nessuna, () => s.Scelta("knockout", "knockout", avanzata.Foratura == Foratura.Profonda ? ScrittoreVoci.Profonda : "shallow"));
      Se(!avanzata.TrasparenzaForma, () => s.Vero("transparencyShapesLayer", false));
      Se(avanzata.MascheraNascondeEffetti, () => s.Vero("layerMaskAsGlobalMask", true));
      Se(avanzata.VettorialeNascondeEffetti, () => s.Vero("vectorMaskAsGlobalMask", true));
      CanaleFondiSe[] conSoglie = [.. Enum.GetValues<CanaleFondiSe>().Where(c => avanzata.Soglie(c, sotto: false) != SoglieFusione.Piene || avanzata.Soglie(c, sotto: true) != SoglieFusione.Piene)];
      Se(conSoglie.Length > 0, () =>
      {
         s.Elenco("Blnd", conSoglie.Length);
         foreach (CanaleFondiSe canale in conSoglie)
         {
            s.Voce("Blnd", 9);
            s.Riferimento("Chnl", "Chnl", NomeCanale(canale));
            SoglieFusione sue = avanzata.Soglie(canale, sotto: false), sotto = avanzata.Soglie(canale, sotto: true);
            s.Intero("SrcB", sue.NeroDa);
            s.Intero("Srcl", sue.NeroA);
            s.Intero("SrcW", sue.BiancoDa);
            s.Intero("Srcm", sue.BiancoA);
            s.Intero("DstB", sotto.NeroDa);
            s.Intero("Dstl", sotto.NeroA);
            s.Intero("DstW", sotto.BiancoDa);
            s.Intero("Dstt", sotto.BiancoA);
         }
      });
      Se(avanzata.Canali != CanaliFusione.Tutti, () => s.Scelte("channelRestrictions", "Chnl",
         [.. new[] { (CanaliFusione.Rosso, "Rd  "), (CanaliFusione.Verde, "Grn "), (CanaliFusione.Blu, "Bl  ") }.Where(c => avanzata.Canali.HasFlag(c.Item1)).Select(c => c.Item2)]));

      s.Oggetto("blendOptions", "blendOptions", voci.Count);
      voci.ForEach(v => v());

      void Se(bool diversa, Action scrivi)
      {
         if (diversa)
         {
            voci.Add(scrivi);
         }
      }
   }

   private static string NomeCanale(CanaleFondiSe canale) => canale switch { CanaleFondiSe.Rosso => "Rd  ", CanaleFondiSe.Verde => "Grn ", CanaleFondiSe.Blu => "Bl  ", _ => "Gry " };

   private static Dictionary<string, object?> Descrittore(ref LettoreVoci r) => r.U32() == LettoreVoci.Versione ? r.Oggetto(0) : throw new InvalidDataException("Descrittore di una versione sconosciuta");

   private static StilePronto Stile(string nome, Dictionary<string, object?> dati, Dictionary<string, Pattern> pattern)
   {
      Voce effetti = new(dati, pattern), opzioni = effetti.Dentro("blendOptions");
      bool conEffetti = dati.ContainsKey("Lefx");
      effetti = effetti.Dentro("Lefx");
      List<EffettoLivello> elenco = conEffetti ? Effetti(effetti) : [];
      return new StilePronto(nome, elenco.Count > 0 ? new() { Elenco = elenco } : null, dati.ContainsKey("blendOptions") ? Opzioni(opzioni) : null, effetti.Numero("Scl ", 100) * PpiBase).Sano();
   }

   private static OpzioniStile Opzioni(Voce v)
   {
      FusioneAvanzata avanzata = new()
      {
         RitagliatiInsieme = v.Vero("blendClipped", true), EffettiInsieme = v.Vero("blendInterior"), TrasparenzaForma = v.Vero("transparencyShapesLayer", true),
         MascheraNascondeEffetti = v.Vero("layerMaskAsGlobalMask"), VettorialeNascondeEffetti = v.Vero("vectorMaskAsGlobalMask"),
         Foratura = v.Scelta("knockout") switch { "shallow" => Foratura.Superficiale, ScrittoreVoci.Profonda => Foratura.Profonda, _ => Foratura.Nessuna },
         Canali = v.Elenco("channelRestrictions") is List<object?> canali
            ? canali.OfType<string>().Aggregate(CanaliFusione.Nessuno, (c, nome) => c | nome switch { "Rd  " => CanaliFusione.Rosso, "Grn " => CanaliFusione.Verde, "Bl  " => CanaliFusione.Blu, _ => CanaliFusione.Nessuno })
            : CanaliFusione.Tutti
      };
      foreach (Voce soglie in v.Oggetti("Blnd"))
      {
         CanaleFondiSe? canale = soglie.Scelta("Chnl") switch { "Gry " => CanaleFondiSe.Grigio, "Rd  " => CanaleFondiSe.Rosso, "Grn " => CanaleFondiSe.Verde, "Bl  " => CanaleFondiSe.Blu, _ => null };
         if (canale is CanaleFondiSe suo)
         {
            avanzata = avanzata.ConSoglia(suo, sotto: false, Quattro("SrcB", "Srcl", "SrcW", "Srcm")).ConSoglia(suo, sotto: true, Quattro("DstB", "Dstl", "DstW", "Dstt"));
         }

         SoglieFusione Quattro(string neroDa, string neroA, string biancoDa, string biancoA) => SoglieFusione.Piene
            .Con(nero: true, soglie.Intero(neroDa), soglie.Intero(neroA)).Con(nero: false, soglie.Intero(biancoDa, 255), soglie.Intero(biancoA, 255));
      }

      return new(v.Metodo("Md  "), v.Parte("Opct"), v.Parte("fillOpacity"), avanzata);
   }

   //Nell'ordine del programma; dello stesso tipo valgono tutte le copie, dalla più alta
   private static List<EffettoLivello> Effetti(Voce v)
   {
      List<EffettoLivello> letti = [];
      foreach ((string una, string copie, Func<Voce, EffettoLivello?> leggi) in new (string, string, Func<Voce, EffettoLivello?>)[]
      {
         ("ebbl", string.Empty, Smusso), ("FrFX", "frameFXMulti", Traccia), ("IrSh", "innerShadowMulti", x => Ombra(new OmbraInterna(), x)), ("IrGl", string.Empty, x => Bagliore(new BaglioreInterno
         {
            Origine = x.Scelta("glwS") == "SrcC" ? OrigineBagliore.Centro : OrigineBagliore.Bordo
         }, x)),
         ("ChFX", string.Empty, Finitura), ("SoFi", "solidFillMulti", x => new SovrapposizioneColore { Colore = x.Colore("Clr ") }),
         ("GrFl", "gradientFillMulti", x => new SovrapposizioneSfumatura { Stesura = x.Stesura("gs99") }),
         ("patternFill", string.Empty, x => x.Pattern() is Pattern suo ? new SovrapposizionePattern { Stesura = x.Stesura(suo) with { Angolo = x.Gradi("Angl", 0), Collegato = x.Vero("Algn", true) } } : null),
         ("OrGl", string.Empty, x => Bagliore(new BaglioreEsterno(), x)), ("DrSh", "dropShadowMulti", x => Ombra(new OmbraEsterna { Fora = x.Vero("layerConceals", true) }, x))
      })
      {
         //I posti vuoti dell'elenco di un livello non sono effetti
         Voce[] tutte = [.. copie.Length > 0 && v.Elenco(copie) is not null ? v.Oggetti(copie).Take(EffettiLivello.CopieMassime) : v.Oggetto(una) is Voce sola ? [sola] : []];
         letti.AddRange(tutte.Where(x => x.Vero("present", true)).Select(x => (Voce: x, Effetto: leggi(x))).Where(x => x.Effetto is not null)
            .Select(x => x.Effetto is SmussoRilievo r ? r with { Acceso = x.Voce.Vero("enab", true) } : x.Effetto! with { Acceso = x.Voce.Vero("enab", true), Metodo = x.Voce.Metodo("Md  "), Opacita = x.Voce.Parte("Opct") }));
      }

      return letti;
   }

   private static Traccia Traccia(Voce v)
   {
      Pattern? pattern = v.Scelta("PntT") == "Ptrn" ? v.Pattern() : null;
      return new()
      {
         Dimensione = v.Intero("Sz  ", 3), Posizione = v.Scelta("Styl") switch { "InsF" => PosizioneTraccia.Interna, "CtrF" => PosizioneTraccia.Centrata, _ => PosizioneTraccia.Esterna },
         Sovrastampa = v.Vero("overprint"), Colore = v.Colore("Clr "),
         Riempimento = v.Scelta("PntT") == "GrFl" ? RiempimentoTraccia.Sfumatura : pattern is null ? RiempimentoTraccia.Colore : RiempimentoTraccia.Pattern,
         Stesura = v.Scelta("PntT") == "GrFl" ? v.Stesura("gradientsInterpolationMethod") : new(),
         Disegno = pattern is null ? new() : v.Stesura(pattern) with { Angolo = v.Gradi("Angl", 0), Collegato = v.Vero("Lnkd", true) }
      };
   }

   private static EffettoLivello Ombra<T>(T ombra, Voce v) where T : Ombra => ombra with
   {
      Colore = v.Colore("Clr "), UsaLuceGlobale = v.Vero("uglg"), Angolo = v.Gradi("lagl", LuceGlobale.Predefinita.Angolo), Distanza = v.Intero("Dstn"), Estensione = v.Intero("Ckmt"),
      Dimensione = v.Intero("blur"), Disturbo = v.Intero("Nose"), AntiAlias = v.Vero("AntA"), Contorno = v.Contorno("TrnS")
   };

   private static EffettoLivello Bagliore<T>(T bagliore, Voce v) where T : Bagliore
   {
      Gradiente? sfumatura = v.Sfumatura();
      return bagliore with
      {
         Colore = v.Colore("Clr "), ConSfumatura = sfumatura is not null, Gradiente = sfumatura ?? GradientiInclusi.DiBagliore, MetodoColori = v.MetodoColori("gradientsInterpolationMethod"),
         Tecnica = v.Scelta("GlwT") == "PrBL" ? TecnicaBagliore.Preciso : TecnicaBagliore.Morbido, Estensione = v.Intero("Ckmt"), Dimensione = v.Intero("blur"), Disturbo = v.Intero("Nose"),
         Variazione = v.Intero("ShdN"), AntiAlias = v.Vero("AntA"), Contorno = v.Contorno("TrnS"), Intervallo = v.Intero("Inpr", 50)
      };
   }

   private static Finitura Finitura(Voce v) => new()
   {
      Colore = v.Colore("Clr "), AntiAlias = v.Vero("AntA"), Inverti = v.Vero("Invr"), Angolo = v.Gradi("lagl", 0), Distanza = v.Intero("Dstn", 1), Dimensione = v.Intero("blur"), Contorno = v.Contorno("MpgS")
   };

   private static SmussoRilievo Smusso(Voce v)
   {
      Pattern? trama = v.Pattern();
      bool conProfilo = v.Vero("useShape");
      return new()
      {
         Metodo = v.Metodo("hglM"), ColoreLuci = v.Colore("hglC"), Opacita = v.Parte("hglO"), MetodoOmbre = v.Metodo("sdwM"), ColoreOmbre = v.Colore("sdwC"), OpacitaOmbre = v.Parte("sdwO"),
         Tecnica = v.Scelta("bvlT") switch { "PrBL" => TecnicaSmusso.ScalpelloNetto, "Slmt" => TecnicaSmusso.ScalpelloMorbido, _ => TecnicaSmusso.Morbida },
         Stile = v.Scelta("bvlS") switch
         {
            "OtrB" => StileSmusso.Esterno, "Embs" => StileSmusso.Rilievo, "PlEb" => StileSmusso.Cuscinetto, "strokeEmboss" => StileSmusso.Traccia, _ => StileSmusso.Interno
         },
         UsaLuceGlobale = v.Vero("uglg"), Luce = new(v.Gradi("lagl", LuceGlobale.Predefinita.Angolo), v.Intero("Lald", LuceGlobale.Predefinita.Altezza)), Profondita = v.Intero("srgR", 100),
         Dimensione = v.Intero("blur"), Giu = v.Scelta("bvlD") == "Out ", Contorno = v.Contorno("TrnS"), AntiAlias = v.Vero("antialiasGloss"), Attenua = v.Intero("Sftn"),
         Profilo = conProfilo ? new(true, v.Contorno("MpgS"), v.Vero("AntA"), v.Intero("Inpr", ProfiloRilievo.IntervalloIniziale)) : ProfiloRilievo.Nessuno,
         //Un file più vecchio chiama InvT quello che ora ha un nome intero. Il punto di partenza c'è, ma il disegno comincia comunque dall'angolo del documento
         Trama = v.Vero("useTexture") && trama is not null
            ? new(true, v.Stesura(trama).DaCapo() with { Collegato = v.Vero("Algn", true) }, v.Intero("textureDepth", TramaRilievo.ProfonditaIniziale), v.Vero("invertTexture") || v.Vero("InvT")) : TramaRilievo.Nessuna
      };
   }

   /// <summary>Le voci di un oggetto letto, con il valore da usare quando una manca o non è quella che ci si aspetta</summary>
   private readonly record struct Voce(Dictionary<string, object?> Dati, Dictionary<string, Pattern> Disegni)
   {
      public Voce Dentro(string chiave) => Oggetto(chiave) ?? new([], Disegni);

      public Voce? Oggetto(string chiave) => Dati.GetValueOrDefault(chiave) is Dictionary<string, object?> dati ? new(dati, Disegni) : null;

      public List<object?>? Elenco(string chiave) => Dati.GetValueOrDefault(chiave) as List<object?>;

      public IEnumerable<Voce> Oggetti(string chiave)
      {
         Dictionary<string, Pattern> disegni = Disegni;
         return (Elenco(chiave) ?? []).OfType<Dictionary<string, object?>>().Select(d => new Voce(d, disegni));
      }

      public bool Vero(string chiave, bool mancante = false) => Dati.GetValueOrDefault(chiave) as bool? ?? mancante;

      public string Scelta(string chiave) => Dati.GetValueOrDefault(chiave) as string ?? string.Empty;

      public double Numero(string chiave, double mancante = 0) => Dati.GetValueOrDefault(chiave) is double valore && double.IsFinite(valore) ? Math.Clamp(valore, -1e6, 1e6) : mancante;

      public int Intero(string chiave, int mancante = 0) => (int)Math.Round(Numero(chiave, mancante), MidpointRounding.AwayFromZero);

      public int Gradi(string chiave, int mancante) => LuceGlobale.Giro(Intero(chiave, mancante));

      public double Parte(string chiave) => Numero(chiave, 100) / 100;

      public MetodoFusione Metodo(string chiave) => _metodi.GetValueOrDefault(Scelta(chiave), MetodoFusione.Normale);

      //Nei file che non lo dicono i colori passano come si faceva allora
      public MetodoSfumatura MetodoColori(string chiave)
      {
         string nome = Scelta(chiave);
         return Enum.GetValues<MetodoSfumatura>().Cast<MetodoSfumatura?>().FirstOrDefault(m => FormatoPsd.NomeMetodo(m!.Value) == nome) ?? MetodoSfumatura.Classico;
      }

      public SKColor Colore(string chiave) => Oggetto(chiave) is Voce colore ? FileSfumature.InRgb(colore.Dati) : SKColors.Black;

      public Contorno Contorno(string chiave)
      {
         if (Oggetto(chiave) is not Voce curva)
         {
            return Modello.Contorno.Lineare;
         }

         Contorno letto = new(FilePattern.Nome(curva.Scelta("Nm  ")), [.. curva.Oggetti("Crv ").Select(p => new PuntoContorno(p.Intero("Hrzn"), p.Intero("Vrtc"), !p.Vero("Cnty", true)))]);
         return letto.SenzaCambiamenti ? Modello.Contorno.Lineare : letto;
      }

      public Gradiente? Sfumatura() => Oggetto("Grad") is Voce sfumatura ? FileSfumature.Sfumatura(sfumatura.Dati) : null;

      public StesuraSfumatura Stesura(string metodo)
      {
         Voce spostamento = Dentro("Ofst");
         return new()
         {
            Gradiente = Sfumatura() ?? GradientiInclusi.Iniziale, Metodo = MetodoColori(metodo), Angolo = Gradi("Angl", 90), Scala = Intero("Scl ", 100), Inverti = Vero("Rvrs"), Dithering = Vero("Dthr"),
            AllineaLivello = Vero("Algn", true), SpostamentoX = spostamento.Numero("Hrzn"), SpostamentoY = spostamento.Numero("Vrtc"),
            Stile = Scelta("Type") switch
            {
               "Rdl " => StileSfumatura.Radiale, "Angl" => StileSfumatura.Angolo, "Rflc" => StileSfumatura.Riflessa, "Dmnd" => StileSfumatura.Rombo, "shapeburst" => StileSfumatura.EsplosioneForma, _ => StileSfumatura.Lineare
            }
         };
      }

      public StesuraPattern Stesura(Pattern pattern)
      {
         Voce inizio = Dentro("phase");
         return new() { Pattern = pattern, Scala = Intero("Scl ", 100), InizioX = inizio.Numero("Hrzn"), InizioY = inizio.Numero("Vrtc") };
      }

      /// <summary>Quello che il file porta con sé; null se non c'è</summary>
      public Pattern? Pattern() => Oggetto("Ptrn") is Voce suo ? Disegni.GetValueOrDefault(suo.Scelta("Idnt")) : null;
   }

   private static Dictionary<string, MetodoFusione> Metodi()
   {
      Dictionary<string, MetodoFusione> metodi = Enum.GetValues<MetodoFusione>().Where(m => m != MetodoFusione.Attraversa).ToDictionary(FormatoPsd.NomeMetodo);
      foreach ((string codice, MetodoFusione metodo) in new[]
      {
         ("Dslv", MetodoFusione.Dissolvi), ("Drkn", MetodoFusione.Scurisci), ("Mltp", MetodoFusione.Moltiplica), ("CBrn", MetodoFusione.ColoreBrucia), ("Lghn", MetodoFusione.Schiarisci),
         ("Scrn", MetodoFusione.Scolora), ("CDdg", MetodoFusione.ColoreScherma), ("Ovrl", MetodoFusione.Sovrapponi), ("SftL", MetodoFusione.LuceSoffusa), ("HrdL", MetodoFusione.LuceIntensa),
         ("Dfrn", MetodoFusione.Differenza), ("Xclu", MetodoFusione.Esclusione), ("H   ", MetodoFusione.Tonalita), ("Strt", MetodoFusione.Saturazione), ("Clr ", MetodoFusione.Colore), ("Lmns", MetodoFusione.Luminosita)
      })
      {
         metodi[codice] = metodo;
      }

      return metodi;
   }
}
