using System.Globalization;
using System.Text;

namespace ARPhoto.Modello.Ocio;

/// <summary>
/// Un pezzo di un file YAML: un testo, un elenco o un gruppo di voci, con la sua etichetta (<c>!&lt;Tipo&gt;</c>). Si legge solo la parte di YAML che le configurazioni di colore usano:
/// blocchi rientrati, elenchi e gruppi fra parentesi, testi con e senza virgolette, testi su più righe e commenti
/// </summary>
public sealed class NodoYaml
{
   private NodoYaml()
   {
   }

   /// <summary>Il tipo scritto davanti; vuoto se non c'è</summary>
   public string Tipo { get; private set; } = string.Empty;

   /// <summary>Il testo; null se è un elenco o un gruppo di voci</summary>
   public string? Testo { get; private set; }

   public IReadOnlyList<NodoYaml> Elenco { get; private set; } = [];

   public IReadOnlyList<(string Chiave, NodoYaml Valore)> Voci { get; private set; } = [];

   /// <summary>Non c'è scritto niente</summary>
   public bool Vuoto => string.IsNullOrEmpty(Testo) && Elenco.Count == 0 && Voci.Count == 0;

   /// <summary>La voce con quel nome; null se non c'è</summary>
   public NodoYaml? this[string chiave] => Voci.FirstOrDefault(v => v.Chiave == chiave).Valore;

   /// <summary>Il testo di una voce; vuoto se non c'è</summary>
   public string Scritto(string chiave) => this[chiave]?.Testo ?? string.Empty;

   /// <summary>I testi di un elenco</summary>
   public IReadOnlyList<string> Testi => [.. Elenco.Select(n => n.Testo ?? string.Empty)];

   /// <summary>I numeri di un elenco, o quello solo</summary>
   public double[] Numeri => Testo is null ? [.. Elenco.Select(n => Numero(n.Testo))] : [Numero(Testo)];

   private static double Numero(string? testo) => double.TryParse(testo, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && double.IsFinite(v) ? v : throw new InvalidDataException("Non è un numero: " + testo);

   /// <summary>Un file intero. Se non è scritto bene: <see cref="InvalidDataException"/></summary>
   public static NodoYaml Leggi(string testo) => new Lettore(testo).Tutto();

   private sealed class Lettore(string testo)
   {
      private const int ProfonditaMassima = 100;

      private int _dove, _inizio, _profondo;

      private int Colonna => _dove - _inizio;

      private bool Fine => _dove >= testo.Length;

      private char Qui => _dove < testo.Length ? testo[_dove] : '\0';

      private char Dopo => _dove + 1 < testo.Length ? testo[_dove + 1] : '\0';

      public NodoYaml Tutto()
      {
         if (Qui == '\uFEFF')
         {
            _dove = _inizio = 1;
         }

         Avanza();
         while (Colonna == 0 && testo.AsSpan(_dove).StartsWith("---") || Qui == '%')
         {
            FineRiga();
            Avanza();
         }

         NodoYaml nodo = Blocco(0);
         Avanza();
         return Fine || testo.AsSpan(_dove).StartsWith("...") ? nodo : throw Errore();
      }

      private InvalidDataException Errore() => new($"Riga {testo.AsSpan(0, Math.Min(_dove, testo.Length)).Count('\n') + 1} non riconosciuta");

      private static bool Spazio(char c) => c is ' ' or '\t' or '\r' or '\n' or '\0';

      //Fino al prossimo segno che conta, saltando righe vuote e commenti
      private void Avanza()
      {
         while (!Fine)
         {
            char c = testo[_dove];
            if (c == '\n')
            {
               _inizio = ++_dove;
            }
            else if (c is ' ' or '\t' or '\r')
            {
               _dove++;
            }
            else if (c == '#' && (_dove == _inizio || Spazio(testo[_dove - 1])))
            {
               FineRiga();
            }
            else
            {
               return;
            }
         }
      }

      private void FineRiga()
      {
         int fine = testo.AsSpan(_dove).IndexOf('\n');
         _dove = fine < 0 ? testo.Length : _dove + fine;
      }

      //Dopo gli spazi la riga è finita, o c'è solo un commento
      private bool RigaFinita()
      {
         while (Qui is ' ' or '\t' or '\r')
         {
            _dove++;
         }

         return Fine || Qui == '\n' || (Qui == '#' && Spazio(testo[_dove - 1]));
      }

      private NodoYaml Blocco(int colonna, bool conVoci = true)
      {
         Avanza();
         if (Fine || Colonna < colonna)
         {
            return new() { Testo = string.Empty };
         }

         if (++_profondo > ProfonditaMassima)
         {
            throw Errore();
         }

         NodoYaml nodo = Uno(colonna, conVoci);
         _profondo--;
         return nodo;
      }

      private NodoYaml Uno(int colonna, bool conVoci)
      {
         switch (Qui)
         {
            case '!':
               string tipo = Tipo();
               NodoYaml dentro = Blocco(colonna, RigaFinita());
               dentro.Tipo = tipo;
               return dentro;
            case '-' when Spazio(Dopo):
               return Elencati();
            case '{' or '[':
               return Raccolto();
            case '|' or '>':
               return new() { Testo = Righe(colonna) };
            case '&' or '*' or '@' or '`':
               throw Errore();
         }

         int da = _dove;
         if (conVoci && Chiave() is not null)
         {
            _dove = da;
            return Gruppo();
         }

         _dove = da;
         return new() { Testo = Qui is '"' or '\'' ? FraVirgolette() : Libero(colonna) };
      }

      private string Tipo()
      {
         int da = ++_dove;
         while (!Spazio(Qui))
         {
            _dove++;
         }

         return testo[da.._dove].Trim('<', '>', '!');
      }

      private NodoYaml Elencati()
      {
         int colonna = Colonna;
         List<NodoYaml> elenco = [];
         while (!Fine && Colonna == colonna && Qui == '-' && Spazio(Dopo))
         {
            _dove++;
            elenco.Add(Blocco(colonna + 1));
            Avanza();
         }

         return new() { Elenco = elenco };
      }

      private NodoYaml Gruppo()
      {
         int colonna = Colonna;
         List<(string, NodoYaml)> voci = [];
         while (!Fine && Colonna == colonna && !(Qui == '-' && Spazio(Dopo)))
         {
            string chiave = Chiave() ?? throw Errore();
            NodoYaml valore;
            if (RigaFinita())
            {
               Avanza();
               //Un elenco può stare sotto la sua chiave senza rientrare
               valore = !Fine && Colonna == colonna && Qui == '-' && Spazio(Dopo) ? Elencati() : Blocco(colonna + 1);
            }
            else
            {
               valore = Blocco(colonna + 1, conVoci: false);
            }

            voci.Add((chiave, valore));
            Avanza();
         }

         return Colonna > colonna && !Fine ? throw Errore() : new() { Voci = voci };
      }

      //Una chiave con i suoi due punti; null se la riga non ne ha una
      private string? Chiave()
      {
         string chiave;
         if (Qui is '"' or '\'')
         {
            chiave = FraVirgolette();
            _ = RigaFinita();
            if (Qui != ':' || !Spazio(Dopo))
            {
               return null;
            }

            _dove++;
            return chiave;
         }

         int da = _dove;
         while (!Fine && Qui != '\n')
         {
            if (Qui == ':' && Spazio(Dopo))
            {
               chiave = testo[da.._dove].Trim();
               _dove++;
               return chiave;
            }

            if (Qui == '#' && _dove > da && Spazio(testo[_dove - 1]))
            {
               return null;
            }

            _dove++;
         }

         return null;
      }

      private string FraVirgolette()
      {
         char quale = Qui;
         StringBuilder scritto = new();
         _dove++;
         while (true)
         {
            if (Fine)
            {
               throw Errore();
            }

            char c = testo[_dove++];
            if (c == quale)
            {
               if (quale == '\'' && Qui == '\'')
               {
                  _dove++;
                  _ = scritto.Append('\'');
                  continue;
               }

               return scritto.ToString();
            }

            if (c == '\\' && quale == '"')
            {
               _ = Speciale(scritto);
            }
            else if (c == '\n')
            {
               //Una riga nuova vale uno spazio
               _inizio = _dove;
               while (scritto.Length > 0 && scritto[^1] is ' ' or '\t' or '\r')
               {
                  scritto.Length--;
               }

               Avanza();
               _ = scritto.Append(' ');
            }
            else
            {
               _ = scritto.Append(c);
            }
         }
      }

      private StringBuilder Speciale(StringBuilder scritto)
      {
         char c = Qui;
         _dove++;
         int cifre = c switch { 'x' => 2, 'u' => 4, 'U' => 8, _ => 0 };
         if (cifre > 0)
         {
            if (_dove + cifre > testo.Length || !int.TryParse(testo.AsSpan(_dove, cifre), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int codice) || !Rune.IsValid(codice))
            {
               throw Errore();
            }

            _dove += cifre;
            return scritto.Append(new Rune(codice).ToString());
         }

         if (c == '\n')
         {
            _inizio = _dove;
            Avanza();
            return scritto;
         }

         return scritto.Append(c switch { 'n' => '\n', 't' => '\t', 'r' => '\r', '0' => '\0', _ => c });
      }

      //Un testo senza virgolette, che può continuare nelle righe più rientrate
      private string Libero(int colonna)
      {
         StringBuilder scritto = new();
         while (true)
         {
            int da = _dove;
            while (!Fine && Qui != '\n' && !(Qui == '#' && _dove > da && Spazio(testo[_dove - 1])))
            {
               _dove++;
            }

            if (scritto.Length > 0)
            {
               _ = scritto.Append(' ');
            }

            _ = scritto.Append(testo.AsSpan(da, _dove - da).Trim());
            if (Qui == '#')
            {
               return scritto.ToString();
            }

            Avanza();
            if (Fine || Colonna < Math.Max(colonna, 1) || colonna == 0 || (Qui == '-' && Spazio(Dopo)))
            {
               return scritto.ToString();
            }

            int prima = _dove;
            bool voce = Chiave() is not null;
            _dove = prima;
            if (voce)
            {
               return scritto.ToString();
            }
         }
      }

      //Un testo su più righe: "|" le tiene, ">" le unisce
      private string Righe(int colonna)
      {
         bool unite = Qui == '>';
         _dove++;
         bool senzaFine = Qui == '-';
         FineRiga();
         List<string> righe = [];
         int rientro = -1;
         //Il valore di una chiave si riconosce solo dal rientro: più della riga che lo apre
         int minimo = Math.Max(colonna, testo.AsSpan(_inizio).IndexOfAnyExcept(' ') + 1);
         while (!Fine)
         {
            int da = _dove + 1, spazi = 0;
            while (da + spazi < testo.Length && testo[da + spazi] == ' ')
            {
               spazi++;
            }

            int fine = da >= testo.Length ? -1 : testo.AsSpan(da).IndexOf('\n');
            int a = fine < 0 ? testo.Length : da + fine;
            string riga = da >= testo.Length ? string.Empty : testo[da..a].TrimEnd('\r');
            bool bianca = string.IsNullOrWhiteSpace(riga);
            if (!bianca && rientro < 0)
            {
               rientro = spazi;
            }

            if (!bianca && (spazi < minimo || spazi < rientro))
            {
               break;
            }

            righe.Add(bianca ? string.Empty : riga[rientro..]);
            _inizio = Math.Min(da, testo.Length);
            _dove = a;
         }

         string tutto = string.Join('\n', righe).TrimEnd();
         return unite ? tutto.Replace("\n\n", "\0").Replace('\n', ' ').Replace('\0', '\n') : senzaFine ? tutto : tutto + "\n";
      }

      //Fra parentesi quadre o graffe, anche su più righe
      private NodoYaml Raccolto()
      {
         if (++_profondo > ProfonditaMassima)
         {
            throw Errore();
         }

         bool gruppo = Qui == '{';
         char fine = gruppo ? '}' : ']';
         List<NodoYaml> elenco = [];
         List<(string, NodoYaml)> voci = [];
         _dove++;
         while (true)
         {
            Avanza();
            if (Fine)
            {
               throw Errore();
            }

            if (Qui == fine)
            {
               _dove++;
               _profondo--;
               return gruppo ? new() { Voci = voci } : new() { Elenco = elenco };
            }

            if (gruppo)
            {
               string chiave = Qui is '"' or '\'' ? FraVirgolette() : Corto();
               Avanza();
               if (Qui == ':')
               {
                  _dove++;
                  voci.Add((chiave, Dentro()));
               }
               else
               {
                  voci.Add((chiave, new() { Testo = string.Empty }));
               }
            }
            else
            {
               elenco.Add(Dentro());
            }

            Avanza();
            if (Qui == ',')
            {
               _dove++;
            }
            else if (Qui != fine)
            {
               throw Errore();
            }
         }
      }

      private NodoYaml Dentro()
      {
         Avanza();
         if (Qui == '!')
         {
            string tipo = Tipo();
            NodoYaml nodo = Dentro();
            nodo.Tipo = tipo;
            return nodo;
         }

         return Qui is '{' or '[' ? Raccolto() : new() { Testo = Qui is '"' or '\'' ? FraVirgolette() : Corto() };
      }

      private string Corto()
      {
         StringBuilder scritto = new();
         while (!Fine && Qui is not (',' or ']' or '}' or '[' or '{') && !(Qui == ':' && (Spazio(Dopo) || Dopo is ',' or ']' or '}')))
         {
            if (Qui == '\n')
            {
               Avanza();
               _ = scritto.Append(' ');
               continue;
            }

            _ = scritto.Append(Qui);
            _dove++;
         }

         return scritto.ToString().Trim();
      }
   }
}
