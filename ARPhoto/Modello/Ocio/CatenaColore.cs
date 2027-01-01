using ARPhoto.Servizi;

namespace ARPhoto.Modello.Ocio;

/// <summary>
/// Una trasformazione di una configurazione, sciolta in operazioni da fare una dopo l'altra. Chi la costruisce segue la configurazione: spazi, schermi, aspetti e trasformazioni dentro altre trasformazioni
/// </summary>
public sealed class CatenaColore
{
   private const int ProfonditaMassima = 40;

   private readonly ConfigurazioneColore _c;
   private readonly List<OperazioneColore> _fatte = [];
   private int _profondo;

   private CatenaColore(ConfigurazioneColore configurazione) => _c = configurazione;

   /// <summary>Le operazioni, nell'ordine in cui si fanno</summary>
   public IReadOnlyList<OperazioneColore> Operazioni => _fatte;

   /// <summary>Non cambia niente</summary>
   public bool Vuota => _fatte.Count == 0;

   public Colore Applica(Colore c)
   {
      foreach (OperazioneColore o in _fatte)
      {
         c = o.Applica(c);
      }

      return c;
   }

   private bool Vecchia => _c.Versione.StartsWith('1');

   private static CatenaColore Nuova(ConfigurazioneColore c, Action<CatenaColore> cosa)
   {
      CatenaColore catena = new(c);
      try
      {
         cosa(catena);
      }
      catch (InvalidDataException ex)
      {
         throw new ErroreConfigurazione(TipoErrore.Rovinata, ex.Message);
      }

      return catena;
   }

   #region Le quattro trasformazioni

   /// <summary>Da uno spazio a un altro</summary>
   public static CatenaColore Spazi(ConfigurazioneColore c, string da, string a) => Nuova(c, k => k.FraSpazi(da, a));

   /// <summary>Da uno spazio a come lo mostra uno schermo</summary>
   /// <param name="contraria">Dai colori dello schermo torna allo spazio</param>
   public static CatenaColore Schermo(ConfigurazioneColore c, string spazio, string schermo, string visione, bool contraria) => Nuova(c, k => k.VersoSchermo(spazio, schermo, visione, contraria, conAspetti: true, saltaDati: true));

   /// <summary>Una trasformazione con nome</summary>
   public static CatenaColore Nominata(ConfigurazioneColore c, string nome, bool contraria) =>
      Nuova(c, k => k.Nominata(c.Nominata(nome) ?? throw new ErroreConfigurazione(TipoErrore.NominataMancante, nome), contraria));

   /// <summary>Un'operazione fatta in un altro spazio: ci si va, la si fa e si torna</summary>
   public static CatenaColore InSpazio(ConfigurazioneColore c, string spazio, string lavoro, OperazioneColore cosa) => Nuova(c, k =>
   {
      k.FraSpazi(spazio, lavoro);
      k._fatte.Add(cosa);
      k.FraSpazi(lavoro, spazio);
   });

   /// <summary>Due trasformazioni di seguito</summary>
   public CatenaColore Poi(CatenaColore altra)
   {
      CatenaColore tutte = new(_c);
      tutte._fatte.AddRange(_fatte);
      tutte._fatte.AddRange(altra._fatte);
      return tutte;
   }

   #endregion

   #region Spazi

   private void FraSpazi(string da, string a, bool saltaDati = true)
   {
      (da, a) = (_c.ConVariabili(da), _c.ConVariabili(a));
      SpazioColore? prima = _c.Spazio(da), dopo = _c.Spazio(a);
      //Al posto di uno spazio può esserci una trasformazione con nome: l'altro spazio non conta
      if (prima is null)
      {
         Nominata(_c.Nominata(da) ?? throw new ErroreConfigurazione(TipoErrore.SpazioMancante, da), contraria: false);
         if (dopo is not null)
         {
            return;
         }
      }

      if (dopo is null)
      {
         Nominata(_c.Nominata(a) ?? throw new ErroreConfigurazione(TipoErrore.SpazioMancante, a), contraria: true);
         return;
      }

      FraSpazi(prima!, dopo, saltaDati);
   }

   private void FraSpazi(SpazioColore da, SpazioColore a, bool saltaDati)
   {
      if (da.Nome == a.Nome || (da.Gruppo.Length > 0 && da.Gruppo == a.Gruppo) || (saltaDati && (da.Dati || a.Dati)))
      {
         return;
      }

      AlRiferimento(da, saltaDati);
      CambiaRiferimento(da.Schermo, a.Schermo);
      DalRiferimento(a, saltaDati);
   }

   //Fra le due strade scritte si prende quella diretta, o il contrario dell'altra. Se non c'è nessuna, lo spazio è il riferimento
   private void Diretta(NodoYaml? diretta, NodoYaml? contraria)
   {
      if (diretta is not null)
      {
         Trasforma(diretta, contraria: false);
      }
      else if (contraria is not null)
      {
         Trasforma(contraria, contraria: true);
      }
   }

   private void AlRiferimento(SpazioColore s, bool saltaDati)
   {
      if (!(saltaDati && s.Dati))
      {
         Diretta(s.VersoRiferimento, s.DaRiferimento);
      }
   }

   private void DalRiferimento(SpazioColore s, bool saltaDati)
   {
      if (!(saltaDati && s.Dati))
      {
         Diretta(s.DaRiferimento, s.VersoRiferimento);
      }
   }

   //Dalla luce della scena a quella dello schermo, o il contrario
   private void CambiaRiferimento(bool daSchermo, bool aSchermo)
   {
      if (daSchermo == aSchermo)
      {
         return;
      }

      TrasformazioneVista v = _c.VistaPredefinita ?? throw new ErroreConfigurazione(TipoErrore.Rovinata, "view_transforms");
      if (aSchermo)
      {
         Diretta(v.DaRiferimento, v.VersoRiferimento);
      }
      else
      {
         Diretta(v.VersoRiferimento, v.DaRiferimento);
      }
   }

   private void Nominata(TrasformazioneNominata t, bool contraria)
   {
      if (contraria)
      {
         Diretta(t.Indietro, t.Avanti);
      }
      else
      {
         Diretta(t.Avanti, t.Indietro);
      }
   }

   #endregion

   #region Schermi

   private SpazioColore Spazio(string nome) => _c.Spazio(nome) ?? throw new ErroreConfigurazione(TipoErrore.SpazioMancante, nome);

   private void VersoSchermo(string spazio, string schermo, string visione, bool contraria, bool conAspetti, bool saltaDati)
   {
      SpazioColore da = Spazio(spazio);
      VisioneSchermo v = _c.Visione(schermo, visione) ?? throw new ErroreConfigurazione(TipoErrore.VisioneMancante, schermo + " / " + visione);
      TrasformazioneVista? vista = v.Vista.Length > 0 ? _c.Vista(v.Vista) : null;
      TrasformazioneNominata? vistaNominata = v.Vista.Length > 0 && vista is null ? _c.Nominata(v.Vista) ?? throw new ErroreConfigurazione(TipoErrore.VisioneMancante, v.Vista) : null;
      SpazioColore? uscita = _c.Spazio(v.Spazio);
      TrasformazioneNominata? uscitaNominata = uscita is null && v.Vista.Length == 0 ? _c.Nominata(v.Spazio) : null;
      if (uscita is null && uscitaNominata is null)
      {
         throw new ErroreConfigurazione(TipoErrore.SpazioMancante, v.Spazio);
      }

      if (saltaDati && (da.Dati || uscita?.Dati == true))
      {
         return;
      }

      string aspetti = conAspetti ? v.Aspetti : string.Empty;
      if (!contraria)
      {
         SpazioColore qui = Aspetti(aspetti, da, contrari: false);
         if (uscitaNominata is not null)
         {
            Nominata(uscitaNominata, contraria: false);
         }
         else if (vistaNominata is not null)
         {
            Nominata(vistaNominata, contraria: false);
            DalRiferimento(uscita!, saltaDati);
         }
         else if (vista is not null)
         {
            AlRiferimento(qui, saltaDati);
            CambiaRiferimento(qui.Schermo, vista.DaSchermo);
            Diretta(vista.DaRiferimento, vista.VersoRiferimento);
            DalRiferimento(uscita!, saltaDati);
         }
         else
         {
            FraSpazi(qui, uscita!, saltaDati);
         }

         return;
      }

      //Al contrario: gli aspetti lavorano nello spazio dell'ultimo, quindi è lì che si torna prima di toglierli
      SpazioColore dopo = SpazioDopo(aspetti) ?? da;
      if (uscitaNominata is not null)
      {
         Nominata(uscitaNominata, contraria: true);
      }
      else if (vistaNominata is not null)
      {
         AlRiferimento(uscita!, saltaDati);
         Nominata(vistaNominata, contraria: true);
      }
      else if (vista is not null)
      {
         AlRiferimento(uscita!, saltaDati);
         Diretta(vista.VersoRiferimento, vista.DaRiferimento);
         CambiaRiferimento(vista.DaSchermo, dopo.Schermo);
         DalRiferimento(dopo, saltaDati);
      }
      else
      {
         FraSpazi(uscita!, dopo, saltaDati);
      }

      if (aspetti.Length > 0)
      {
         FraSpazi(Aspetti(aspetti, dopo, contrari: true), da, saltaDati);
      }
   }

   //Più scelte separate da una barra: vale la prima i cui file ci sono. Un aspetto con un meno davanti si fa al contrario
   private static IReadOnlyList<IReadOnlyList<(string Nome, bool Contrario)>> Elenco(string aspetti) => [.. aspetti.Split('|').Select(scelta =>
      (IReadOnlyList<(string, bool)>)[.. scelta.Split([',', ':'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(a => (a.TrimStart('+', '-').Trim(), a.StartsWith('-')))])];

   private AspettoColore Aspetto(string nome) => _c.Aspetto(nome) ?? throw new ErroreConfigurazione(TipoErrore.AspettoMancante, nome);

   private SpazioColore? SpazioDopo(string aspetti) => aspetti.Length == 0 ? null : Elenco(aspetti)[0] is { Count: > 0 } primi ? _c.Spazio(Aspetto(primi[^1].Nome).Spazio) : null;

   //Fa gli aspetti e dice in che spazio si è arrivati
   private SpazioColore Aspetti(string aspetti, SpazioColore da, bool contrari)
   {
      if (string.IsNullOrWhiteSpace(aspetti))
      {
         return da;
      }

      IReadOnlyList<IReadOnlyList<(string Nome, bool Contrario)>> scelte = Elenco(aspetti);
      int prima = _fatte.Count;
      for (int i = 0; ; i++)
      {
         try
         {
            SpazioColore qui = da;
            foreach ((string nome, bool contrario) in contrari ? scelte[i].Reverse() : scelte[i])
            {
               AspettoColore a = Aspetto(nome);
               if (a.Spazio.Length > 0)
               {
                  SpazioColore suo = Spazio(a.Spazio);
                  FraSpazi(qui, suo, saltaDati: true);
                  qui = suo;
               }

               if (contrario != contrari)
               {
                  Diretta(a.Indietro, a.Avanti);
               }
               else
               {
                  Diretta(a.Avanti, a.Indietro);
               }
            }

            return qui;
         }
         catch (ErroreConfigurazione ex) when (ex.Tipo == TipoErrore.FileMancante && i < scelte.Count - 1)
         {
            _fatte.RemoveRange(prima, _fatte.Count - prima);
         }
      }
   }

   #endregion

   #region Trasformazioni scritte

   private void Aggiungi(IReadOnlyList<OperazioneColore> tutte, bool contraria) => _fatte.AddRange(contraria ? tutte.Reverse().Select(o => o.Inversa()) : tutte);

   private void Trasforma(NodoYaml n, bool contraria)
   {
      if (++_profondo > ProfonditaMassima)
      {
         throw new ErroreConfigurazione(TipoErrore.Cerchio, n.Tipo);
      }

      contraria ^= n.Scritto("direction").Equals("inverse", StringComparison.OrdinalIgnoreCase);
      string stile = n.Scritto("style");
      switch (n.Tipo)
      {
         case "GroupTransform":
            IReadOnlyList<NodoYaml> figli = n["children"]?.Elenco ?? [];
            foreach (NodoYaml figlio in contraria ? figli.Reverse() : figli)
            {
               Trasforma(figlio, contraria);
            }

            break;
         case "ColorSpaceTransform":
            (string da, string a) = (n.Scritto("src"), n.Scritto("dst"));
            FraSpazi(contraria ? a : da, contraria ? da : a, AccesoSeManca(n, "data_bypass"));
            break;
         case "DisplayViewTransform":
            VersoSchermo(n.Scritto("src"), n.Scritto("display"), n.Scritto("view"), contraria, !Acceso(n, "looks_bypass"), AccesoSeManca(n, "data_bypass"));
            break;
         case "LookTransform":
            SpazioColore parte = Spazio(n.Scritto(contraria ? "dst" : "src")), arriva = Spazio(n.Scritto(contraria ? "src" : "dst"));
            FraSpazi(Aspetti(n.Scritto("looks"), parte, contraria), arriva, saltaDati: true);
            break;
         case "BuiltinTransform":
            Aggiungi(TrasformazioniPronte.Trova(stile), contraria);
            break;
         case "FileTransform":
            Aggiungi(FileTrasformazioni.Leggi(_c.TrovaFile(n.Scritto("src")), n.Scritto("interpolation"), n.Scritto("cccid"), n.Scritto("cdl_style"), Vecchia), contraria);
            break;
         default:
            Aggiungi(Una(n, stile), contraria);
            break;
      }

      _profondo--;
   }

   private static bool AccesoSeManca(NodoYaml n, string chiave) => n[chiave] is null || Acceso(n, chiave);

   private static bool Acceso(NodoYaml n, string chiave) => n.Scritto(chiave).ToLowerInvariant() is "true" or "yes" or "1";

   //Una trasformazione che è un'operazione sola, o poche
   private OperazioneColore[] Una(NodoYaml n, string stile)
   {
      switch (n.Tipo)
      {
         case "MatrixTransform":
            return [OperazioneMatrice.DaQuattro(n["matrix"]?.Numeri, n["offset"]?.Numeri)];
         case "RangeTransform":
            return [new OperazioneLimiti(Numero("min_in_value"), Numero("max_in_value"), Numero("min_out_value"), Numero("max_out_value"), !stile.Equals("noclamp", StringComparison.OrdinalIgnoreCase))];
         case "ExponentTransform":
            return [new OperazionePotenza(Tre(n["value"], 1), Vecchia ? SottoZero.Taglia : stile.ToLowerInvariant() switch { "mirror" => SottoZero.Specchia, "pass_thru" => SottoZero.Lascia, _ => SottoZero.Taglia })];
         case "ExponentWithLinearTransform":
            return [new OperazionePotenzaRetta(Tre(n["gamma"], 1), Tre(n["offset"], 0), stile.Equals("mirror", StringComparison.OrdinalIgnoreCase), contraria: false)];
         case "LogTransform":
            return [OperazioneLogaritmo.Uguali(Numero("base") ?? 2, new(), versoLuce: false)];
         case "LogAffineTransform" or "LogCameraTransform":
            double[] pendenza = Tre(n["log_side_slope"], 1), somma = Tre(n["log_side_offset"], 0), luce = Tre(n["lin_side_slope"], 1), sommaLuce = Tre(n["lin_side_offset"], 0);
            double[]? rottura = n["lin_side_break"] is NodoYaml r ? Tre(r, 0) : null, retta = n["linear_slope"] is NodoYaml l ? Tre(l, 0) : null;
            return [new OperazioneLogaritmo(Numero("base") ?? 2, [.. Enumerable.Range(0, 3).Select(i => new CanaleLogaritmo(pendenza[i], somma[i], luce[i], sommaLuce[i], rottura?[i], retta?[i]))], versoLuce: false)];
         case "CDLTransform":
            return Cdl(Tre(n["slope"], 1), Tre(n["offset"], 0), Tre(n["power"], 1), Numero("sat") ?? Numero("saturation") ?? 1, stile, Vecchia);
         case "AllocationTransform":
            double[] v = n["vars"]?.Numeri ?? [];
            bool logaritmo = n.Scritto("allocation") == "lg2";
            OperazioneLimiti posto = new(v.Length > 1 ? v[0] : logaritmo ? -10 : 0, v.Length > 1 ? v[1] : logaritmo ? 6 : 1, 0, 1, taglia: false);
            return logaritmo ? [OperazioneLogaritmo.Uguali(2, new(SommaLuce: v.Length > 2 ? v[2] : 0), versoLuce: false), posto] : [posto];
         case "GradingRGBCurveTransform" when stile is "log" or "video":
            return [new OperazioneCurve([Curva(n["red"]), Curva(n["green"]), Curva(n["blue"])], Curva(n["master"]))];
         case "FixedFunctionTransform":
            double[] numeri = n["params"]?.Numeri ?? [];
            return stile.ToLowerInvariant() switch
            {
               "aces_glow03" => [new FunzioneAces(FunzioneAces.Tipo.Alone03, numeri)],
               "aces_glow10" => [new FunzioneAces(FunzioneAces.Tipo.Alone10, numeri)],
               "aces_redmod03" => [new FunzioneAces(FunzioneAces.Tipo.Rossi03, numeri)],
               "aces_redmod10" => [new FunzioneAces(FunzioneAces.Tipo.Rossi10, numeri)],
               "aces_darktodim10" => [new FunzioneAces(FunzioneAces.Tipo.BuioPenombra, numeri)],
               "aces_gamutcomp13" => [new FunzioneAces(FunzioneAces.Tipo.Rientro13, numeri)],
               "rec2100_surround" => [new FunzioneAces(FunzioneAces.Tipo.Ambiente, numeri)],
               "aces2_outputtransform" => [new UscitaAces(numeri)],
               _ => throw new ErroreConfigurazione(TipoErrore.TrasformazioneSconosciuta, n.Tipo + " " + stile)
            };
         default:
            throw new ErroreConfigurazione(TipoErrore.TrasformazioneSconosciuta, (n.Tipo + " " + stile).Trim());
      }

      double? Numero(string chiave) => n[chiave] is { Vuoto: false } x ? x.Numeri[0] : null;
   }

   private static double[] Tre(NodoYaml? n, double base0) => n?.Numeri switch
   {
      null => [base0, base0, base0],
      { Length: 1 } uno => [uno[0], uno[0], uno[0]],
      { Length: >= 3 } tre => tre[..3],
      _ => throw new InvalidDataException("Servono tre numeri")
   };

   //Le configurazioni della prima versione tagliano solo lo zero, prima della potenza
   internal static OperazioneColore[] Cdl(double[] pendenza, double[] somma, double[] potenza, double saturazione, string stile, bool vecchia) => vecchia
      ? [new OperazioneMatrice([pendenza[0], 0, 0, 0, pendenza[1], 0, 0, 0, pendenza[2]], somma), new OperazionePotenza(potenza, SottoZero.Taglia), new OperazioneCdl([1, 1, 1], [0, 0, 0], [1, 1, 1], saturazione, taglia: false)]
      : [new OperazioneCdl(pendenza, somma, potenza, saturazione, stile.Equals("asc", StringComparison.OrdinalIgnoreCase))];

   private static CurvaParabole? Curva(NodoYaml? n)
   {
      double[] punti = n?["control_points"]?.Numeri ?? [];
      return punti.Length < 4 || Enumerable.Range(0, punti.Length / 2).All(i => punti[i * 2] == punti[(i * 2) + 1]) && n?["slopes"] is null ? null
         : new([.. Enumerable.Range(0, punti.Length / 2).Select(i => (punti[i * 2], punti[(i * 2) + 1]))], n?["slopes"]?.Numeri);
   }

   #endregion
}
