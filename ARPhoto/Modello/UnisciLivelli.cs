using System.Runtime.InteropServices;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>
/// Più livelli in uno: Unisci sotto, livelli selezionati, maschera di ritaglio, visibili, tutta l'immagine.
/// Timbra fa lo stesso, ma gli originali restano
/// </summary>
public static class UnisciLivelli
{
   #region Sotto, livelli selezionati, maschera di ritaglio

   /// <summary>Cosa succede unendo i livelli selezionati: dipende da quanti sono, da cosa hanno sotto e dai blocchi</summary>
   public static TipoUnione Tipo(StatoDocumento stato)
   {
      if (stato.Selezionati.Count == 0)
      {
         return TipoUnione.Nessuna;
      }

      if (stato.Selezionati.Count > 1)
      {
         return stato.Selezionati.Any(i => stato.Livelli[i].Visibile) && GruppiInteri(stato) ? TipoUnione.Livelli : TipoUnione.Nessuna;
      }

      int indice = stato.IndiceAttivo;
      Livello livello = stato.Livelli[indice];
      if (!livello.Visibile || BlocchiLivelli.Vale(livello, BlocchiLivello.Tutto))
      {
         return TipoUnione.Nessuna;
      }

      //Un fondo bloccato non assorbe i suoi ritagliati, ma può ancora entrare nel livello sotto
      if (FineGruppo(stato, indice) > indice + 1 && !livello.Ritaglio && !BlocchiLivelli.Vale(livello, BlocchiLivello.Immagine))
      {
         return TipoUnione.Ritaglio;
      }

      return indice > 0 && stato.Livelli[indice - 1] is { Visibile: true } sotto && !BlocchiLivelli.Vale(sotto, BlocchiLivello.Immagine)
         && (livello.Ritaglio || !sotto.Ritaglio) ? TipoUnione.Sotto : TipoUnione.Nessuna;
   }

   /// <summary>I livelli selezionati formano gruppi di ritaglio interi, o sono tutti ritagliati sullo stesso fondo: altrimenti il ritaglio di chi resta cambierebbe</summary>
   public static bool GruppiInteri(StatoDocumento stato) => SoloRitagliati(stato)
      || Enumerable.Range(0, stato.Livelli.Count).All(i => stato.Selezionati.Contains(i) == stato.Selezionati.Contains(VisibilitaLivelli.Fondo(stato, i)));

   /// <summary>
   /// Unisce i livelli selezionati secondo <see cref="Tipo"/>. Sotto: resta il livello che riceve, con nome, metodo, etichetta e blocchi.
   /// Ritaglio: resta il fondo, con tutte le sue proprietà. Livelli: uno normale al posto e con il nome del più alto, o lo Sfondo se è fra loro.
   /// I selezionati nascosti spariscono. Lo stesso stato se non si può
   /// </summary>
   public static StatoDocumento Unisci(StatoDocumento stato)
   {
      int indice = stato.IndiceAttivo;
      switch (Tipo(stato))
      {
         case TipoUnione.Sotto:
            return Sostituisci(stato, indice - 1, InSotto(stato, indice), i => i == indice);
         case TipoUnione.Ritaglio:
            int fine = FineGruppo(stato, indice);
            return Sostituisci(stato, indice, InFondo(stato, indice), i => i > indice && i < fine);
         case TipoUnione.Livelli:
            int posto = PostoSfondo(stato) ?? indice;
            Livello livello = stato.Livelli[posto];
            return Sostituisci(stato, posto,
               new Livello(livello.Nome, ComponiScelti(stato), livello.Sfondo) { Ritaglio = SoloRitagliati(stato) }, stato.Selezionati.Contains);
         default:
            return stato;
      }
   }

   /// <summary>
   /// Come <see cref="Unisci"/>, ma gli originali restano: un livello solo si stampa in quello sotto (il fondo prende i suoi ritagliati),
   /// più livelli in uno nuovo sopra il più alto, o nello Sfondo se è fra loro
   /// </summary>
   public static StatoDocumento Timbra(StatoDocumento stato, string nome)
   {
      int indice = stato.IndiceAttivo;
      switch (Tipo(stato))
      {
         case TipoUnione.Sotto:
            return Con(stato, indice - 1, InSotto(stato, indice));
         case TipoUnione.Ritaglio:
            return Con(stato, indice, InFondo(stato, indice));
         case TipoUnione.Livelli when PostoSfondo(stato) is int sfondo:
            return Con(stato, sfondo, stato.Livelli[sfondo] with { Pixel = ComponiScelti(stato) }).ConSelezionati([indice]);
         case TipoUnione.Livelli:
            return Inserisci(stato, new Livello(nome, ComponiScelti(stato), Sfondo: false));
         default:
            return stato;
      }
   }

   //Chi era ritagliato sul livello che riceve entra nel suo gruppo, che tiene opacità e riempimento; altrimenti passano nei pixel, e il livello torna al 100%
   private static Livello InSotto(StatoDocumento stato, int indice)
   {
      Livello livello = stato.Livelli[indice], sotto = stato.Livelli[indice - 1];
      bool sulFondo = livello.Ritaglio && !sotto.Ritaglio;
      SKBitmap pixel = Componi(stato,
         [sotto with { Metodo = MetodoFusione.Normale, Ritaglio = false, Opacita = sulFondo ? 1 : sotto.Opacita, Riempimento = sulFondo ? 1 : sotto.Riempimento }, livello with { Ritaglio = sulFondo }]);
      return sotto with { Pixel = pixel, Opacita = sulFondo ? sotto.Opacita : 1, Riempimento = sulFondo ? sotto.Riempimento : 1 };
   }

   private static Livello InFondo(StatoDocumento stato, int indice)
   {
      Livello fondo = stato.Livelli[indice];
      return fondo with
      {
         Pixel = Componi(stato, [fondo with { Metodo = MetodoFusione.Normale, Opacita = 1, Riempimento = 1 }, .. stato.Livelli.Take(FineGruppo(stato, indice)).Skip(indice + 1)])
      };
   }

   private static SKBitmap ComponiScelti(StatoDocumento stato)
   {
      bool liberi = SoloRitagliati(stato);
      return Componi(stato, [.. stato.Selezionati.Select(i => liberi ? stato.Livelli[i] with { Ritaglio = false } : stato.Livelli[i])]);
   }

   private static bool SoloRitagliati(StatoDocumento stato) => stato.Selezionati.All(i => stato.Livelli[i].Ritaglio)
      && stato.Selezionati.Select(i => VisibilitaLivelli.Fondo(stato, i)).Distinct().Count() == 1;

   //Lo Sfondo selezionato riceve gli altri; se è nascosto sparisce come loro
   private static int? PostoSfondo(StatoDocumento stato) =>
      stato.Selezionati.Where(i => stato.Livelli[i] is { Sfondo: true, Visibile: true }).Select(i => (int?)i).FirstOrDefault();

   #endregion

   #region Visibili

   /// <summary>Posti dei livelli che si vedono: chi è ritagliato su un livello nascosto non si vede</summary>
   public static IReadOnlyList<int> Visibili(StatoDocumento stato) =>
      [.. Enumerable.Range(0, stato.Livelli.Count).Where(i => stato.Livelli[i].Visibile && stato.Livelli[VisibilitaLivelli.Fondo(stato, i)].Visibile)];

   /// <summary>Si possono unire (o timbrare) i visibili: sono almeno due e il livello attivo, se c'è, è uno di loro</summary>
   public static bool PossibileVisibili(StatoDocumento stato) =>
      Visibili(stato) is { Count: > 1 } visibili && (stato.IndiceAttivo < 0 || visibili.Contains(stato.IndiceAttivo));

   /// <summary>
   /// I livelli visibili diventano uno solo, normale: lo Sfondo se c'è, altrimenti al posto del livello attivo (senza selezione, del più alto) con il suo nome
   /// e la sua etichetta. Quelli nascosti restano; chi era ritagliato su un livello unito torna libero, a meno che il suo fondo sia proprio quello che resta
   /// </summary>
   public static StatoDocumento UnisciVisibili(StatoDocumento stato)
   {
      if (!PossibileVisibili(stato))
      {
         return stato;
      }

      IReadOnlyList<int> visibili = Visibili(stato);
      int posto = stato.Livelli[visibili[0]].Sfondo ? visibili[0] : stato.IndiceAttivo >= 0 ? stato.IndiceAttivo : visibili[^1];
      Livello livello = stato.Livelli[posto];
      Livello unito = new(livello.Nome, stato.Unisci(), livello.Sfondo) { Colore = livello.Colore };
      return Sostituisci(stato, posto, unito, visibili.Contains, liberaOrfani: true);
   }

   /// <summary>
   /// L'immagine che si vede in un livello nuovo sopra quello attivo, con la sua etichetta; se quello attivo è vuoto e non è bloccato, dentro di lui.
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
      return stato.LivelloAttivo is { Sfondo: false } attivo && !BlocchiLivelli.Vale(attivo, BlocchiLivello.Trasparenza) && Vuoto(attivo.Pixel)
         ? Con(stato, indice, attivo with { Pixel = pixel, Opacita = 1, Riempimento = 1, Metodo = MetodoFusione.Normale }).ConSelezionati([indice])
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

   //Il primo posto dopo il livello e i ritagliati che lo seguono
   private static int FineGruppo(StatoDocumento stato, int indice)
   {
      int fine = indice + 1;
      while (fine < stato.Livelli.Count && stato.Livelli[fine].Ritaglio)
      {
         fine++;
      }

      return fine;
   }

   private static StatoDocumento Con(StatoDocumento stato, int indice, Livello livello) =>
      stato.ConLivelli([.. stato.Livelli.Select((l, i) => i == indice ? livello : l)]);

   //Il livello unito prende un posto, e resta il solo selezionato; gli altri uniti spariscono.
   //Chi era ritagliato su uno di loro può tornare libero; altrimenti passa al livello che ha preso il suo fondo
   private static StatoDocumento Sostituisci(StatoDocumento stato, int posto, Livello unito, Func<int, bool> uniti, bool liberaOrfani = false)
   {
      List<Livello> livelli = [];
      int attivo = 0;
      for (int i = 0; i < stato.Livelli.Count; i++)
      {
         Livello livello = stato.Livelli[i];
         if (i == posto)
         {
            attivo = livelli.Count;
            livelli.Add(unito);
         }
         else if (!uniti(i))
         {
            int fondo = VisibilitaLivelli.Fondo(stato, i);
            livelli.Add(liberaOrfani && livello.Ritaglio && fondo != posto && uniti(fondo) ? livello with { Ritaglio = false } : livello);
         }
      }

      return stato.ConLivelli(livelli, attivo);
   }

   //Sopra il più alto dei selezionati, o in cima. Mai in mezzo a un gruppo di ritaglio: i ritagliati sopra cambierebbero fondo
   private static StatoDocumento Inserisci(StatoDocumento stato, Livello livello)
   {
      int posto = stato.IndiceAttivo < 0 ? stato.Livelli.Count : FineGruppo(stato, stato.IndiceAttivo);
      return stato.ConLivelli([.. stato.Livelli.Take(posto), livello, .. stato.Livelli.Skip(posto)], posto);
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
