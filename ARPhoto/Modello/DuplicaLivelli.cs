using System.Globalization;
using ARPhoto.Enums;
using SkiaSharp;

namespace ARPhoto.Modello;

/// <summary>Copia di uno o più livelli: accanto agli originali, in un altro documento o in uno nuovo</summary>
public static class DuplicaLivelli
{
   /// <summary>
   /// Lo stato con le copie, nello stesso ordine, subito sopra il più alto degli originali (posti dal basso, un nome per ognuno);
   /// diventano i livelli selezionati. Copia e originale usano la stessa bitmap, finché uno non cambia. Dello Sfondo si ha
   /// un livello normale. I ritagliati sopra un originale restano ritagliati (sulla copia).
   /// Le copie hanno i blocchi degli originali, tranne con <paramref name="senzaBlocchi"/>
   /// </summary>
   public static StatoDocumento Duplica(StatoDocumento stato, IReadOnlyList<int> indici, IReadOnlyList<string> nomi, bool senzaBlocchi = false)
   {
      if (indici.Count == 0)
      {
         return stato;
      }

      IReadOnlyList<Livello> copie = Scelti(stato, indici);
      int posto = indici[^1] + 1;
      //Una copia non ritagliata in mezzo a un gruppo di ritaglio altrui ne staccherebbe i livelli sopra: si va sopra il gruppo
      if (indici.Count > 1 && !indici.Contains(VisibilitaLivelli.Fondo(stato, indici[^1])) && copie.Any(c => !c.Ritaglio))
      {
         while (posto < stato.Livelli.Count && stato.Livelli[posto].Ritaglio)
         {
            posto++;
         }
      }

      List<Livello> livelli = [.. stato.Livelli];
      livelli.InsertRange(posto, copie.Select((c, n) => c with { Nome = nomi[n], Sfondo = false, Blocchi = senzaBlocchi ? BlocchiLivello.Nessuno : c.Blocchi }));
      return stato.ConLivelli(livelli, Enumerable.Range(posto, copie.Count));
   }

   /// <summary>
   /// I livelli indicati, pronti da copiare. Uno solo diventa visibile e tiene il suo ritaglio; di più insieme restano nascosti se lo erano,
   /// e quelli ritagliati lo restano se si copia anche il loro fondo (o se sono tutti dello stesso gruppo)
   /// </summary>
   public static IReadOnlyList<Livello> Scelti(StatoDocumento stato, IReadOnlyList<int> indici)
   {
      if (indici.Count == 1)
      {
         return [stato.Livelli[indici[0]] with { Visibile = true }];
      }

      bool stessoGruppo = indici.All(i => stato.Livelli[i].Ritaglio) && indici.Select(i => VisibilitaLivelli.Fondo(stato, i)).Distinct().Count() == 1;
      return [.. indici.Select(i => stato.Livelli[i] with { Ritaglio = stato.Livelli[i].Ritaglio && (stessoGruppo || indici.Contains(VisibilitaLivelli.Fondo(stato, i))) })];
   }

   /// <summary>Le copie di più livelli in un altro documento, nello stesso ordine: diventano i livelli selezionati</summary>
   public static StatoDocumento CopiaIn(StatoDocumento destinazione, IReadOnlyList<Livello> livelli, IReadOnlyList<string> nomi, bool alCentro)
   {
      int posto = NuovoLivello.Posto(destinazione, sotto: false);
      for (int n = 0; n < livelli.Count; n++)
      {
         destinazione = CopiaIn(destinazione, livelli[n], nomi[n], alCentro);
      }

      return destinazione.ConSelezionati(Enumerable.Range(posto, livelli.Count));
   }

   /// <summary>
   /// Lo stato di <paramref name="destinazione"/> con la copia di un livello di un altro documento, sopra i suoi livelli selezionati.
   /// I pixel non si ridimensionano: partono dallo stesso angolo in alto a sinistra o vanno al centro, e quello che esce dai bordi si perde
   /// </summary>
   private static StatoDocumento CopiaIn(StatoDocumento destinazione, Livello livello, string nome, bool alCentro)
   {
      SKBitmap pixel = StatoDocumento.NuovaBitmap(destinazione.Larghezza, destinazione.Altezza);
      pixel.Erase(SKColors.Transparent);
      (int x, int y) = alCentro ? Centro(destinazione, livello) : (0, 0);
      using (SKCanvas tela = new(pixel))
      {
         tela.DrawBitmap(livello.Pixel, x, y);
      }

      int posto = NuovoLivello.Posto(destinazione, sotto: false);
      List<Livello> livelli = [.. destinazione.Livelli];
      livelli.Insert(posto, livello with
      {
         Nome = nome,
         Pixel = pixel,
         Sfondo = false,
         //Fra livelli già ritagliati entra nel ritaglio, come un livello nuovo
         Ritaglio = posto > 0 && (livello.Ritaglio || NuovoLivello.DentroRitaglio(destinazione, sotto: false))
      });
      return destinazione.ConLivelli(livelli, posto);
   }

   /// <summary>Documento nuovo grande come quello di partenza, con le copie dei livelli (lo Sfondo resta Sfondo)</summary>
   public static Documento InDocumentoNuovo(StatoDocumento stato, IReadOnlyList<int> indici, IReadOnlyList<string> nomi) =>
      Documento.DaStato(stato.ConLivelli([.. Scelti(stato, indici).Select((l, n) => l with { Nome = nomi[n], Ritaglio = n > 0 && l.Ritaglio })], Enumerable.Range(0, indici.Count)));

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

   private static (int X, int Y) Centro(StatoDocumento destinazione, Livello livello) =>
      ((int)Math.Floor((destinazione.Larghezza - livello.Pixel.Width) / 2.0), (int)Math.Floor((destinazione.Altezza - livello.Pixel.Height) / 2.0));
}
