namespace ARPhoto.Modello;

/// <summary>
/// Un pattern steso sul documento. Sotto il 50% si parte dal disegno già dimezzato, così le righe sottili non spariscono; quello che resta della scala, e la rotazione,
/// mescolano i quattro punti più vicini. Opacità e colori si mescolano per conto loro
/// </summary>
public sealed class StesaPattern : IStesa
{
   //Quante volte si può dimezzare: per un'immagine in piccolo di più, perché lì contano i colori e non il disegno
   private const int Dimezzamenti = 3, DimezzamentiInPiccolo = 12;

   private readonly Mattonella _disegno;
   private readonly double _inizioX, _inizioY, _passo, _coseno, _seno;
   private readonly bool _dritto, _aPassi;

   /// <param name="scala">Sotto 1 per un'immagine in piccolo</param>
   /// <param name="aPassi">I quattro punti si mescolano in 256 passi interi. Per una texture conta: anche un solo livello di grigio in più è un gradino che prende luce</param>
   public StesaPattern(StesuraPattern stesura, double scala = 1, bool aPassi = false)
   {
      _aPassi = aPassi;
      double grande = stesura.Scala / 100.0 * scala;
      int volte = 0;
      for (int massimo = scala < 1 ? DimezzamentiInPiccolo : Dimezzamenti; volte < massimo && grande <= 0.5; volte++)
      {
         grande *= 2;
      }

      _disegno = stesura.Pattern.Ridotta(volte);
      _passo = 1 / grande;
      _inizioX = Math.Floor((stesura.InizioX * scala) + 0.5);
      _inizioY = Math.Floor((stesura.InizioY * scala) + 0.5);
      double angolo = stesura.Angolo * Math.PI / 180;
      _coseno = Math.Round(Math.Cos(angolo), 12);
      _seno = Math.Round(Math.Sin(angolo), 12);
      _dritto = stesura.Angolo == 0;
      ConTrasparenza = stesura.Pattern.ConTrasparenza;
   }

   public bool ConTrasparenza { get; }

   public void Riga(int x, int y, Span<uint> colori)
   {
      if (!_dritto)
      {
         //Il disegno gira attorno al suo inizio, contando dal centro dei pixel
         double dx = x + 0.5 - _inizioX, dy = y + 0.5 - _inizioY, avantiU = _coseno * _passo, avantiV = _seno * _passo;
         double inizioU = (((dx * _coseno) - (dy * _seno)) * _passo) - 0.5, inizioV = (((dx * _seno) + (dy * _coseno)) * _passo) - 0.5;
         for (int i = 0; i < colori.Length; i++)
         {
            (int u, float parteU) = Posto(inizioU + (avantiU * i), _disegno.Larghezza);
            (int v, float parteV) = Posto(inizioV + (avantiV * i), _disegno.Altezza);
            colori[i] = Mescolato(u, Passo(parteU), _disegno.Colori.AsSpan(v * _disegno.Larghezza, _disegno.Larghezza), Sotto(v), Passo(parteV));
         }

         return;
      }

      (int riga, float parte) = Posto((y - _inizioY) * _passo, _disegno.Altezza);
      if (_passo == 1)
      {
         ReadOnlySpan<uint> interi = _disegno.Premoltiplicati.AsSpan(riga * _disegno.Larghezza, _disegno.Larghezza);
         int da = Posto(x - _inizioX, _disegno.Larghezza).Intero;
         while (!colori.IsEmpty)
         {
            int quanti = Math.Min(colori.Length, interi.Length - da);
            interi.Slice(da, quanti).CopyTo(colori);
            colori = colori[quanti..];
            da = 0;
         }

         return;
      }

      ReadOnlySpan<uint> sopra = _disegno.Colori.AsSpan(riga * _disegno.Larghezza, _disegno.Larghezza), sotto = Sotto(riga);
      double inizio = (x - _inizioX) * _passo;
      for (int i = 0; i < colori.Length; i++)
      {
         (int u, float parteU) = Posto(inizio + (_passo * i), _disegno.Larghezza);
         colori[i] = Mescolato(u, Passo(parteU), sopra, sotto, Passo(parte));
      }
   }

   private float Passo(float parte) => _aPassi ? MathF.Floor(parte * 256) / 256 : parte;

   private ReadOnlySpan<uint> Sotto(int riga) => _disegno.Colori.AsSpan((riga + 1 == _disegno.Altezza ? 0 : riga + 1) * _disegno.Larghezza, _disegno.Larghezza);

   //Il punto intero dentro il disegno e quanto si è avanti verso il prossimo
   private static (int Intero, float Parte) Posto(double posto, int misura)
   {
      const double Quasi = 1e-7;
      double intero = Math.Floor(posto + Quasi);
      int resto = (int)((long)intero % misura);
      return (resto < 0 ? resto + misura : resto, (float)Math.Max(0, posto - intero));
   }

   private static uint Mescolato(int u, float parteU, ReadOnlySpan<uint> sopra, ReadOnlySpan<uint> sotto, float parteV)
   {
      int dopo = u + 1 == sopra.Length ? 0 : u + 1;
      uint a = sopra[u], b = sopra[dopo], c = sotto[u], d = sotto[dopo];
      if (a == b && c == d && a == c)
      {
         return Mattonella.Premoltiplica(a);
      }

      float pesoB = parteU * (1 - parteV), pesoC = (1 - parteU) * parteV, pesoD = parteU * parteV, pesoA = 1 - pesoB - pesoC - pesoD;
      return Mattonella.Premoltiplica(Canale(0) | (Canale(8) << 8) | (Canale(16) << 16) | (Canale(24) << 24));

      uint Canale(int quale) => (uint)((((a >> quale) & 255) * pesoA) + (((b >> quale) & 255) * pesoB) + (((c >> quale) & 255) * pesoC) + (((d >> quale) & 255) * pesoD) + 0.5f);
   }
}
