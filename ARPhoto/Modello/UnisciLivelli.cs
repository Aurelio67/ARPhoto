using System.Runtime.InteropServices;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Più livelli in uno: Unisci sotto, livelli selezionati, maschera di ritaglio, gruppo, visibili, tutta l'immagine.
/// Timbra fa lo stesso, ma gli originali restano
/// </summary>
public static class UnisciLivelli
{
   #region Sotto, livelli selezionati, maschera di ritaglio

   /// <summary>Cosa succede unendo i livelli selezionati: dipende da quanti sono, da cosa hanno sotto e dai blocchi. Un gruppo selezionato comprende il suo contenuto</summary>
   public static TipoUnione Tipo(StatoDocumento stato)
   {
      if (stato.Selezionati.Count == 0)
      {
         return TipoUnione.Nessuna;
      }

      AlberoLivelli albero = AlberoLivelli.Da(stato);
      List<NodoLivello> scelti = albero.Scelti(stato.Selezionati);
      if (scelti.Count > 1)
      {
         //Solo regolazioni: unite non avrebbero pixel, e l'immagine cambierebbe
         return scelti.Exists(n => n.Livello.Visibile) && scelti.Exists(n => n.Livello.Contenuto is not RegolazioneLivello) && RitagliInteri(albero, scelti) ? TipoUnione.Livelli : TipoUnione.Nessuna;
      }

      NodoLivello nodo = scelti[0];
      if (nodo.Livello.Gruppo)
      {
         return nodo.Livello.Visibile ? TipoUnione.Gruppo : TipoUnione.Nessuna;
      }

      if (!nodo.Livello.Visibile || BlocchiLivelli.Vale(stato, nodo.Posto, BlocchiLivello.Tutto))
      {
         return TipoUnione.Nessuna;
      }

      //Un fondo bloccato non assorbe i suoi ritagliati, ma può ancora entrare nel livello sotto
      if (nodo.Fondo is null && AlberoLivelli.RitagliatiSopra(nodo).Any() && !BlocchiLivelli.Vale(nodo.Livello, BlocchiLivello.Immagine))
      {
         return TipoUnione.Ritaglio;
      }

      return Sotto(nodo)?.Livello is { Visibile: true, Gruppo: false } sotto && !BlocchiLivelli.Vale(sotto, BlocchiLivello.Immagine)
         && (nodo.Fondo is not null || !sotto.Ritaglio) ? TipoUnione.Sotto : TipoUnione.Nessuna;
   }

   /// <summary>Il posto del livello, o del gruppo, subito sotto quello attivo nello stesso gruppo (-1 = nessuno)</summary>
   public static int PostoSotto(StatoDocumento stato) =>
      stato.IndiceAttivo < 0 ? -1 : Sotto(AlberoLivelli.Da(stato).Nodi[stato.IndiceAttivo])?.Posto ?? -1;

   private static NodoLivello? Sotto(NodoLivello nodo) => nodo.Indice > 0 ? nodo.Padre!.Figli[nodo.Indice - 1] : null;

   //I livelli selezionati formano gruppi di ritaglio interi, o sono tutti ritagliati sullo stesso fondo: altrimenti il ritaglio di chi resta cambierebbe
   private static bool RitagliInteri(AlberoLivelli albero, List<NodoLivello> scelti)
   {
      HashSet<NodoLivello> tutti = [.. scelti.SelectMany(n => n.Tutti())];
      return SoloRitagliati(scelti) || albero.Nodi.All(n => n.Fondo is null || tutti.Contains(n) == tutti.Contains(n.Fondo));
   }

   /// <summary>
   /// Unisce i livelli selezionati secondo <see cref="Tipo"/>. Sotto: resta il livello che riceve, con nome, metodo, etichetta, blocchi e maschera.
   /// Ritaglio: resta il fondo, con tutte le sue proprietà. Gruppo: un livello con nome e proprietà del gruppo. Livelli: uno normale al posto e con il nome
   /// del più alto, o lo Sfondo se è fra loro. I selezionati nascosti spariscono. Chi resta tiene il suo collegamento. Lo stesso stato se non si può
   /// </summary>
   /// <param name="stato">Il documento</param>
   /// <param name="applicaMaschera">Con <see cref="TipoUnione.Sotto"/>: la maschera del livello che riceve si applica prima ai suoi pixel. Altrimenti resta, e nasconde anche quello che arriva</param>
   public static StatoDocumento Unisci(StatoDocumento stato, bool applicaMaschera = false)
   {
      TipoUnione tipo = Tipo(stato);
      if (tipo == TipoUnione.Nessuna)
      {
         return stato;
      }

      AlberoLivelli albero = AlberoLivelli.Da(stato);
      List<NodoLivello> scelti = albero.Scelti(stato.Selezionati);
      NodoLivello nodo = scelti[^1];
      switch (tipo)
      {
         case TipoUnione.Sotto:
            NodoLivello sotto = Sotto(nodo)!;
            return Sostituisci(stato, albero, sotto, InSotto(stato, nodo, sotto, applicaMaschera), [nodo]);
         case TipoUnione.Ritaglio:
            return Sostituisci(stato, albero, nodo, InFondo(stato, nodo), [.. AlberoLivelli.RitagliatiSopra(nodo)]);
         case TipoUnione.Gruppo:
            return Sostituisci(stato, albero, nodo, InLivello(stato, nodo), []);
         default:
            NodoLivello posto = PostoSfondo(scelti) ?? nodo;
            return Sostituisci(stato, albero, posto,
               new Livello(posto.Livello.Nome, ComponiScelti(stato, scelti), posto.Livello.Sfondo)
               {
                  Ritaglio = SoloRitagliati(scelti), Collegamento = posto.Livello.Collegamento, CollegamentoDisattivato = posto.Livello.CollegamentoDisattivato
               }, scelti);
      }
   }

   /// <summary>
   /// Come <see cref="Unisci"/>, ma gli originali restano: un livello solo si stampa in quello sotto (il fondo prende i suoi ritagliati),
   /// un gruppo in un livello nuovo sopra di lui, con le sue proprietà, più livelli in uno nuovo sopra il più alto, o nello Sfondo se è fra loro
   /// </summary>
   public static StatoDocumento Timbra(StatoDocumento stato, string nome, bool applicaMaschera = false)
   {
      TipoUnione tipo = Tipo(stato);
      if (tipo == TipoUnione.Nessuna)
      {
         return stato;
      }

      AlberoLivelli albero = AlberoLivelli.Da(stato);
      List<NodoLivello> scelti = albero.Scelti(stato.Selezionati);
      NodoLivello nodo = scelti[^1];
      switch (tipo)
      {
         case TipoUnione.Sotto:
            NodoLivello sotto = Sotto(nodo)!;
            return Con(stato, sotto.Posto, InSotto(stato, nodo, sotto, applicaMaschera));
         case TipoUnione.Ritaglio:
            return Con(stato, nodo.Posto, InFondo(stato, nodo));
         case TipoUnione.Gruppo:
            Livello timbro = InLivello(stato, nodo);
            return Inserisci(stato, new Livello(nome, timbro.Pixel, Sfondo: false)
            {
               Opacita = timbro.Opacita, Riempimento = timbro.Riempimento, Metodo = timbro.Metodo, Colore = timbro.Colore, Blocchi = timbro.Blocchi,
               Collegamento = timbro.Collegamento, Maschera = timbro.Maschera, Avanzata = timbro.Avanzata
            });
         default:
            return PostoSfondo(scelti) is NodoLivello sfondo
               ? Con(stato, sfondo.Posto, sfondo.Livello with { Pixel = ComponiScelti(stato, scelti) }).ConSelezionati([nodo.Posto])
               : Inserisci(stato, new Livello(nome, ComponiScelti(stato, scelti), Sfondo: false));
      }
   }

   /// <summary>Unendo, o timbrando, il livello attivo in quello sotto bisogna scegliere che cosa fare della maschera di quello sotto</summary>
   public static bool ChiedeMaschera(StatoDocumento stato) =>
      Tipo(stato) == TipoUnione.Sotto && MascheraLivelli.Attiva(stato.Livelli[PostoSotto(stato)]) is not null;

   //La maschera di chi arriva si applica sempre; quella di chi riceve resta sua, se non si è chiesto di applicarla.
   //Chi era ritagliato sul livello che riceve entra nel suo gruppo, che tiene opacità e riempimento; altrimenti passano nei pixel, e il livello torna al 100%.
   //Gli effetti di chi arriva entrano nei pixel; chi riceve tiene i suoi, che coprono tutto, e con loro il suo riempimento
   private static Livello InSotto(StatoDocumento stato, NodoLivello nodo, NodoLivello nodoSotto, bool applicaMaschera)
   {
      Livello livello = nodo.Livello, sotto = nodoSotto.Livello;
      MascheraLivello? resta = applicaMaschera ? null : sotto.Maschera;
      bool sulFondo = livello.Ritaglio && !sotto.Ritaglio;
      SKBitmap pixel = Componi(stato,
         [
            sotto with
            {
               Metodo = MetodoFusione.Normale, Ritaglio = false, Opacita = sulFondo ? 1 : sotto.Opacita, Riempimento = sulFondo ? 1 : sotto.Riempimento, Profondita = 0,
               Maschera = applicaMaschera ? sotto.Maschera : null, Avanzata = FusioneAvanzata.Predefinita, Effetti = EffettiLivello.Nessuno
            },
            livello with { Ritaglio = sulFondo, Profondita = 0 }
         ]);
      return sotto with { Pixel = pixel, Maschera = resta, Opacita = sulFondo ? sotto.Opacita : 1, Riempimento = sulFondo || !sotto.Effetti.Vuoto ? sotto.Riempimento : 1 };
   }

   private static Livello InFondo(StatoDocumento stato, NodoLivello nodo)
   {
      Livello fondo = nodo.Livello;
      return fondo with
      {
         Pixel = Componi(stato,
            [
               fondo with { Metodo = MetodoFusione.Normale, Opacita = 1, Riempimento = 1, Profondita = 0, Maschera = null, Avanzata = FusioneAvanzata.Predefinita, Effetti = EffettiLivello.Nessuno },
               .. AlberoLivelli.RitagliatiSopra(nodo).Select(n => n.Livello with { Profondita = 0 })
            ])
      };
   }

   //Il contenuto si unisce da solo, senza quello che c'è sotto il gruppo: le proprietà del gruppo passano al livello.
   //I suoi effetti entrano nei pixel, e con loro il riempimento, che altrimenti velerebbe anche gli effetti
   private static Livello InLivello(StatoDocumento stato, NodoLivello nodo)
   {
      Livello gruppo = nodo.Livello;
      IReadOnlyList<Livello> pila = AlberoLivelli.Pila(nodo.Figli);
      if (gruppo.Effetti.SiVedono)
      {
         pila = AlberoLivelli.Pila([nodo]);
         pila = [.. pila.Take(pila.Count - 1), pila[^1] with { Metodo = MetodoFusione.Normale, Opacita = 1, Maschera = null, Ritaglio = false, Avanzata = new FusioneAvanzata { EffettiInsieme = gruppo.Avanzata.EffettiInsieme, TrasparenzaForma = gruppo.Avanzata.TrasparenzaForma } }];
      }

      return gruppo with
      {
         Pixel = Componi(stato, pila),
         Gruppo = false,
         Aperto = false,
         Riempimento = gruppo.Effetti.SiVedono ? 1 : gruppo.Riempimento,
         Effetti = EffettiLivello.Nessuno,
         Metodo = gruppo.Metodo == MetodoFusione.Attraversa ? MetodoFusione.Normale : gruppo.Metodo
      };
   }

   private static SKBitmap ComponiScelti(StatoDocumento stato, List<NodoLivello> scelti)
   {
      bool liberi = SoloRitagliati(scelti);
      return Componi(stato, [.. AlberoLivelli.Pila(scelti).Select(l => liberi ? l with { Ritaglio = false } : l)]);
   }

   private static bool SoloRitagliati(List<NodoLivello> scelti) => scelti[0].Fondo is NodoLivello fondo && scelti.TrueForAll(n => n.Fondo == fondo);

   //Lo Sfondo selezionato riceve gli altri; se è nascosto sparisce come loro
   private static NodoLivello? PostoSfondo(List<NodoLivello> scelti) => scelti.Find(n => n.Livello is { Sfondo: true, Visibile: true });

   #endregion

   #region Visibili

   /// <summary>Posti dei livelli e dei gruppi che si vedono: chi è ritagliato su un livello nascosto, o sta in un gruppo nascosto, non si vede</summary>
   public static IReadOnlyList<int> Visibili(StatoDocumento stato) =>
      [.. Enumerable.Range(0, stato.Livelli.Count).Where(i => GruppiLivelli.Visibile(stato, i))];

   /// <summary>Si possono unire (o timbrare) i visibili: sono almeno due e il livello attivo, se c'è, è uno di loro</summary>
   public static bool PossibileVisibili(StatoDocumento stato) =>
      Visibili(stato) is { Count: > 1 } visibili && (stato.IndiceAttivo < 0 || visibili.Contains(stato.IndiceAttivo));

   /// <summary>
   /// I livelli visibili diventano uno solo, normale e fuori da ogni gruppo: lo Sfondo se c'è, altrimenti al posto del livello attivo (senza selezione, del più alto)
   /// con il suo nome e la sua etichetta. Quelli nascosti restano, ed escono dai gruppi visibili, che spariscono; chi era ritagliato su un livello unito
   /// torna libero, a meno che il suo fondo sia proprio quello che resta
   /// </summary>
   public static StatoDocumento UnisciVisibili(StatoDocumento stato)
   {
      if (!PossibileVisibili(stato))
      {
         return stato;
      }

      IReadOnlyList<int> visibili = Visibili(stato);
      AlberoLivelli albero = AlberoLivelli.Da(stato);
      NodoLivello posto = albero.Nodi[stato.Livelli[visibili[0]].Sfondo ? visibili[0] : stato.IndiceAttivo >= 0 ? stato.IndiceAttivo : visibili[^1]];
      HashSet<NodoLivello> uniti = [.. visibili.Select(i => albero.Nodi[i])];
      Livello livello = posto.Livello;
      NodoLivello unito = new(new Livello(livello.Nome, stato.Unisci(), livello.Sfondo)
      {
         Colore = livello.Colore, Collegamento = livello.Collegamento, CollegamentoDisattivato = livello.CollegamentoDisattivato
      }, -1);
      List<NodoLivello> restano = [];
      Raccogli(albero.Radice);
      albero.Radice.Figli.Clear();
      albero.Radice.Inserisci(0, restano);
      return albero.Stato(stato, [unito]);

      void Raccogli(NodoLivello padre)
      {
         foreach (NodoLivello nodo in padre.Figli)
         {
            if (uniti.Contains(nodo))
            {
               Raccogli(nodo);
               if (nodo == posto)
               {
                  restano.Add(unito);
               }
            }
            else
            {
               if (nodo.Fondo is NodoLivello fondo && fondo != posto && uniti.Contains(fondo))
               {
                  nodo.Livello = nodo.Livello with { Ritaglio = false };
               }

               restano.Add(nodo);
            }
         }
      }
   }

   /// <summary>
   /// L'immagine che si vede in un livello nuovo sopra quello attivo, con la sua etichetta; se quello attivo è vuoto, senza maschera e non è bloccato, dentro di lui.
   /// Gli originali restano
   /// </summary>
   public static StatoDocumento TimbraVisibili(StatoDocumento stato, string nome)
   {
      if (!PossibileVisibili(stato))
      {
         return stato;
      }

      int indice = stato.IndiceAttivo;
      SKBitmap pixel = stato.Unisci();
      return stato.LivelloAttivo is { Sfondo: false, Gruppo: false, Maschera: null } attivo && !BlocchiLivelli.Vale(stato, indice, BlocchiLivello.Trasparenza) && Vuoto(attivo.Pixel)
         ? Con(stato, indice, attivo with { Pixel = pixel, Opacita = 1, Riempimento = 1, Metodo = MetodoFusione.Normale, Avanzata = FusioneAvanzata.Predefinita, Effetti = EffettiLivello.Nessuno }).ConSelezionati([indice])
         : Inserisci(stato, new Livello(nome, pixel, Sfondo: false) { Colore = stato.LivelloAttivo?.Colore ?? ColoreLivello.Nessuno });
   }

   #endregion

   #region Immagine

   /// <summary>Non c'è solo lo Sfondo visibile</summary>
   public static bool PossibileImmagine(StatoDocumento stato) => stato.Livelli.Count > 0 && stato.Livelli is not [{ Sfondo: true, Visibile: true }];

   /// <summary>Tutta l'immagine diventa lo Sfondo: i livelli nascosti spariscono e le parti trasparenti si riempiono del colore indicato, come se fosse sotto a tutto</summary>
   public static StatoDocumento UnisciImmagine(StatoDocumento stato, string nome, SKColor colore)
   {
      if (!PossibileImmagine(stato))
      {
         return stato;
      }

      //Il colore va sotto alla fine: il livello più basso non deve mescolarsi con lui con il suo metodo di fusione
      SKBitmap pixel = stato.Unisci();
      using SKCanvas tela = new(pixel);
      tela.DrawColor(colore.WithAlpha(255), SKBlendMode.DstOver);
      return stato.ConLivelli([new Livello(nome, pixel, Sfondo: true)], 0);
   }

   #endregion

   private static StatoDocumento Con(StatoDocumento stato, int indice, Livello livello) =>
      stato.ConLivelli([.. stato.Livelli.Select((l, i) => i == indice ? livello : l)]);

   //Il livello unito prende il posto di un nodo, e resta il solo selezionato; gli altri uniti spariscono.
   //Chi era ritagliato su uno di loro passa al livello che ha preso il suo fondo. Un gruppo rimasto vuoto resta
   private static StatoDocumento Sostituisci(StatoDocumento stato, AlberoLivelli albero, NodoLivello posto, Livello unito, List<NodoLivello> uniti)
   {
      posto.Figli.Clear();
      posto.Livello = unito;
      uniti.Where(n => n != posto).ToList().ForEach(n => n.Togli());
      return albero.Stato(stato, [posto]);
   }

   //Sopra il più alto dei selezionati, nello stesso gruppo, o in cima. Mai in mezzo a un gruppo di ritaglio: i ritagliati sopra cambierebbero fondo
   private static StatoDocumento Inserisci(StatoDocumento stato, Livello livello)
   {
      AlberoLivelli albero = AlberoLivelli.Da(stato);
      NodoLivello nuovo = new(livello, -1);
      if (stato.IndiceAttivo < 0)
      {
         albero.Radice.Inserisci(albero.Radice.Figli.Count, [nuovo]);
      }
      else
      {
         NodoLivello attivo = albero.Scelti(stato.Selezionati)[^1];
         attivo.Padre!.Inserisci(attivo.Indice + 1 + AlberoLivelli.RitagliatiSopra(attivo).Count(), [nuovo]);
      }

      return albero.Stato(stato, [nuovo]);
   }

   private static SKBitmap Componi(StatoDocumento stato, IReadOnlyList<Livello> livelli)
   {
      SKBitmap risultato = StatoDocumento.NuovaBitmap(stato.Larghezza, stato.Altezza);
      try
      {
         Fusione.Componi(livelli, risultato);
         return risultato;
      }
      catch
      {
         risultato.Dispose();
         throw;
      }
   }

   private static bool Vuoto(SKBitmap pixel) => MemoryMarshal.Cast<byte, uint>(pixel.GetPixelSpan()).IndexOfAnyExcept(0u) < 0;
}
