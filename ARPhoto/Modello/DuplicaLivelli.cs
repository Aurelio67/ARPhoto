using System.Globalization;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>Copia di uno o più livelli: accanto agli originali, in un altro documento o in uno nuovo</summary>
public static class DuplicaLivelli
{
   /// <summary>
   /// Lo stato con le copie, nello stesso ordine, subito sopra il più alto degli originali e nello stesso gruppo (posti dal basso, un nome per ognuno);
   /// diventano i livelli selezionati. Copia e originale usano la stessa bitmap, finché uno non cambia. Dello Sfondo si ha
   /// un livello normale. I ritagliati sopra un originale restano ritagliati (sulla copia).
   /// Le copie hanno i blocchi degli originali, tranne con <paramref name="senzaBlocchi"/>
   /// </summary>
   /// <param name="indici">Senza livelli compresi in un gruppo indicato (<see cref="GruppiLivelli.Principali"/>)</param>
   public static StatoDocumento Duplica(StatoDocumento stato, IReadOnlyList<int> indici, IReadOnlyList<string> nomi, bool senzaBlocchi = false)
   {
      if (indici.Count == 0)
      {
         return stato;
      }

      AlberoLivelli albero = AlberoLivelli.Da(stato);
      List<NodoLivello> copie = Copie(albero, indici, nomi, senzaBlocchi);
      NodoLivello alto = albero.Nodi[indici[^1]];
      int posto = alto.Indice + 1;
      //Una copia non ritagliata in mezzo a un gruppo di ritaglio altrui ne staccherebbe i livelli sopra: si va sopra il gruppo
      if (indici.Count > 1 && !indici.Contains((alto.Fondo ?? alto).Posto) && copie.Exists(c => !c.Livello.Ritaglio))
      {
         posto += AlberoLivelli.RitagliatiSopra(alto).Count();
      }

      alto.Padre!.Inserisci(posto, copie);
      return albero.Stato(stato, copie);
   }

   /// <summary>
   /// Le copie dei livelli indicati, da mettere nell'albero; di un gruppo cambia nome solo lui, non quello che contiene. Un livello solo diventa visibile
   /// e tiene il suo ritaglio; di più insieme restano nascosti se lo erano, e quelli ritagliati lo restano se si copia anche il loro fondo
   /// (o se sono tutti dello stesso gruppo di ritaglio). La copia di un livello solo si collega agli stessi livelli dell'originale;
   /// più copie insieme, o quelle dentro un gruppo, sono collegate solo fra loro, come lo erano gli originali
   /// </summary>
   internal static List<NodoLivello> Copie(AlberoLivelli albero, IReadOnlyList<int> indici, IReadOnlyList<string> nomi, bool senzaBlocchi = false, bool altroDocumento = false)
   {
      List<NodoLivello> originali = [.. indici.Select(i => albero.Nodi[i])];
      bool stessoGruppo = originali.TrueForAll(n => n.Fondo is not null) && originali.Select(n => n.Fondo).Distinct().Count() == 1;
      bool conOriginali = !altroDocumento && originali is [{ Livello.Gruppo: false }];
      Dictionary<long, long> collegamenti = [];
      Dictionary<NodoLivello, NodoLivello> copie = [];
      return [.. originali.Select((nodo, i) =>
      {
         NodoLivello copia = Copia(nodo);
         copia.Fondo = nodo.Fondo is null ? null : copie.GetValueOrDefault(nodo.Fondo) ?? (stessoGruppo ? nodo.Fondo : null);
         copia.Livello = copia.Livello with
         {
            Nome = nomi[i],
            Sfondo = false,
            Visibile = nodo.Livello.Visibile || (originali.Count == 1 && !nodo.Livello.Gruppo),
            Ritaglio = copia.Fondo is not null,
            Blocchi = senzaBlocchi ? BlocchiLivello.Nessuno : nodo.Livello.Blocchi
         };
         return copie[nodo] = copia;
      })];

      NodoLivello Copia(NodoLivello nodo)
      {
         NodoLivello copia = new(nodo.Livello.Collegamento == 0 ? nodo.Livello : nodo.Livello with { Collegamento = Collegamento(nodo.Livello.Collegamento), CollegamentoDisattivato = false }, -1);
         Dictionary<NodoLivello, NodoLivello> dentro = nodo.Figli.ToDictionary(f => f, Copia);
         copia.Inserisci(0, nodo.Figli.Select(f => dentro[f]));
         foreach ((NodoLivello originale, NodoLivello figlio) in dentro)
         {
            figlio.Fondo = originale.Fondo is null ? null : dentro[originale.Fondo];
         }

         return copia;
      }

      long Collegamento(long numero) => conOriginali ? numero
         : collegamenti.TryGetValue(numero, out long nuovo) ? nuovo : collegamenti[numero] = CollegaLivelli.Nuovo();
   }

   /// <summary>
   /// Le copie di più livelli di <paramref name="origine"/> in un altro documento, nello stesso ordine, dove nascerebbe un livello nuovo: diventano i livelli selezionati.
   /// I pixel non si ridimensionano: partono dallo stesso angolo in alto a sinistra o vanno al centro, e quello che esce dai bordi si perde
   /// </summary>
   public static StatoDocumento CopiaIn(StatoDocumento destinazione, StatoDocumento origine, IReadOnlyList<int> indici, IReadOnlyList<string> nomi, bool alCentro)
   {
      (int x, int y) = alCentro ? Centro(destinazione, origine) : (0, 0);
      List<NodoLivello> copie = Copie(AlberoLivelli.Da(origine), indici, nomi, altroDocumento: true);
      SKBitmap? regolazioni = RegolazioneLivello.Pronti(destinazione);
      foreach (NodoLivello nodo in copie.SelectMany(c => c.Tutti()))
      {
         nodo.Livello = nodo.Livello with { Maschera = MascheraLivelli.In(nodo.Livello.Maschera, destinazione.Larghezza, destinazione.Altezza, x, y) };
         if (nodo.Livello.Gruppo)
         {
            continue;
         }

         //Un riempimento copre tutto il quadro anche nell'altro documento
         if (nodo.Livello.Contenuto is RiempimentoLivello contenuto)
         {
            SKBitmap suoi = (contenuto is RegolazioneLivello ? regolazioni : null) ?? contenuto.Dipingi(destinazione.Larghezza, destinazione.Altezza, nodo.Livello.Maschera);
            regolazioni = contenuto is RegolazioneLivello ? suoi : regolazioni;
            nodo.Livello = nodo.Livello with { Pixel = suoi };
            continue;
         }

         SKBitmap pixel = StatoDocumento.NuovaBitmap(destinazione.Larghezza, destinazione.Altezza);
         pixel.Erase(SKColors.Transparent);
         using SKCanvas tela = new(pixel);
         tela.DrawBitmap(nodo.Livello.Pixel, x, y);
         nodo.Livello = nodo.Livello with { Pixel = pixel };
      }

      AlberoLivelli albero = AlberoLivelli.Da(destinazione);
      (NodoLivello padre, int posto) = albero.PostoNuovo(destinazione, sotto: false);
      //Fra livelli già ritagliati entrano nel ritaglio, come un livello nuovo; un gruppo lo interrompe
      bool dentro = NuovoLivello.DentroRitaglio(padre, posto);
      padre.Inserisci(posto, copie);
      for (int n = 0; n < copie.Count; n++)
      {
         Livello livello = copie[n].Livello;
         dentro &= !livello.Gruppo;
         copie[n].Livello = livello with { Ritaglio = posto + n > 0 && !livello.Gruppo && (livello.Ritaglio || dentro) };
      }

      return albero.Stato(destinazione, copie);
   }

   /// <summary>Documento nuovo grande come quello di partenza, con le copie dei livelli (lo Sfondo resta Sfondo)</summary>
   public static Documento InDocumentoNuovo(StatoDocumento stato, IReadOnlyList<int> indici, IReadOnlyList<string> nomi)
   {
      List<NodoLivello> copie = Copie(AlberoLivelli.Da(stato), indici, nomi, altroDocumento: true);
      for (int n = 0; n < copie.Count; n++)
      {
         copie[n].Livello = copie[n].Livello with { Sfondo = stato.Livelli[indici[n]].Sfondo, Ritaglio = n > 0 && copie[n].Livello.Ritaglio };
      }

      IReadOnlyList<Livello> livelli = AlberoLivelli.Pila(copie);
      return Documento.DaStato(stato.ConLivelli(livelli, Enumerable.Range(0, livelli.Count).Where(i => livelli[i].Profondita == 0)));
   }

   /// <summary>
   /// Nome della copia: "A" → "A copia", "A copia" → "A copia 2", "A copia 7" → "A copia 8"; se c'è già, il primo numero libero dopo quello
   /// </summary>
   public static string NomeCopia(IEnumerable<string> presenti, string nome, string suffisso)
   {
      string radice = nome;
      int numero = 0;
      string finale = " " + suffisso;
      int spazio = nome.LastIndexOf(' ');
      if (nome.Length > finale.Length && nome.EndsWith(finale, StringComparison.Ordinal))
      {
         radice = nome[..^finale.Length];
         numero = 1;
      }
      else if (spazio > finale.Length && nome[..spazio].EndsWith(finale, StringComparison.Ordinal)
         && int.TryParse(nome.AsSpan(spazio + 1), NumberStyles.None, CultureInfo.InvariantCulture, out int letto) && letto is > 0 and < int.MaxValue)
      {
         radice = nome[..(spazio - finale.Length)];
         numero = letto;
      }

      HashSet<string> usati = [.. presenti];
      string copia;
      do
      {
         numero++;
         copia = radice + finale + (numero > 1 ? " " + numero.ToString(CultureInfo.InvariantCulture) : string.Empty);
      }
      while (usati.Contains(copia) && numero < int.MaxValue);
      return copia;
   }

   private static (int X, int Y) Centro(StatoDocumento destinazione, StatoDocumento origine) =>
      ((int)Math.Floor((destinazione.Larghezza - origine.Larghezza) / 2.0), (int)Math.Floor((destinazione.Altezza - origine.Altezza) / 2.0));
}
