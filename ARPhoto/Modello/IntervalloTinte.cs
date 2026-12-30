namespace ARPhoto.Modello;

/// <summary>
/// Un pezzo della ruota dei colori, in gradi: da <paramref name="Pieno"/> a <paramref name="FinePieno"/> l'effetto è intero, da <paramref name="Inizio"/> a <paramref name="Pieno"/> sale e da
/// <paramref name="FinePieno"/> a <paramref name="Fine"/> scende. Può passare dallo zero
/// </summary>
public readonly record struct IntervalloTinte(int Inizio, int Pieno, int FinePieno, int Fine)
{
   private const int Giro = ValoriTinta.Giro;

   //Quanto è lunga una parte di un intervallo nuovo
   private const int MezzoPieno = 15, Sfumato = 30;

   /// <summary>Un intervallo intorno a una tinta, grande come quelli di partenza</summary>
   public static IntervalloTinte Intorno(int tinta) => new IntervalloTinte(tinta - MezzoPieno - Sfumato, tinta - MezzoPieno, tinta + MezzoPieno, tinta + MezzoPieno + Sfumato).NelGiro();

   /// <summary>Quanti gradi sale</summary>
   public int Salita => Gradi(Pieno - Inizio);

   /// <summary>Per quanti gradi l'effetto è intero</summary>
   public int Intero => Gradi(FinePieno - Pieno);

   /// <summary>Quanti gradi scende</summary>
   public int Discesa => Gradi(Fine - FinePieno);

   /// <summary>La tinta a metà della parte piena</summary>
   public double Centro => (Pieno + (Intero / 2.0)) % Giro;

   private int Lungo => Salita + Intero + Discesa;

   /// <summary>I gradi fra 0 e 359</summary>
   public IntervalloTinte NelGiro() => new(Gradi(Inizio), Gradi(Pieno), Gradi(FinePieno), Gradi(Fine));

   /// <summary>Un grado qualsiasi, fra 0 e 359</summary>
   public static int Gradi(int gradi) => ((gradi % Giro) + Giro) % Giro;

   /// <summary>Lo stesso intervallo girato di tanti gradi</summary>
   public IntervalloTinte Sposta(int gradi) => new IntervalloTinte(Inizio + gradi, Pieno + gradi, FinePieno + gradi, Fine + gradi).NelGiro();

   /// <summary>Da quel grado in poi: l'intervallo ricostruito dalle sue lunghezze, che insieme non superano il giro</summary>
   private static IntervalloTinte Da(int pieno, int salita, int intero, int discesa) => new IntervalloTinte(pieno - salita, pieno, pieno + intero, pieno + intero + discesa).NelGiro();

   #region Le maniglie della barra

   /// <summary>Muove l'inizio della salita: si ferma dove comincia la parte piena, o dove finisce l'intervallo</summary>
   public IntervalloTinte ConInizio(int gradi) => Da(Pieno, Math.Clamp(Salita - gradi, 0, Giro - 1 - Intero - Discesa), Intero, Discesa);

   /// <summary>Muove la fine della discesa</summary>
   public IntervalloTinte ConFine(int gradi) => Da(Pieno, Salita, Intero, Math.Clamp(Discesa + gradi, 0, Giro - 1 - Intero - Salita));

   /// <summary>Muove l'inizio della parte piena, fra l'inizio della salita e la fine della parte piena</summary>
   public IntervalloTinte ConPieno(int gradi)
   {
      int quanto = Math.Clamp(gradi, -Salita, Intero);
      return Da(Pieno + quanto, Salita + quanto, Intero - quanto, Discesa);
   }

   /// <summary>Muove la fine della parte piena, fra il suo inizio e la fine della discesa</summary>
   public IntervalloTinte ConFinePieno(int gradi)
   {
      int quanto = Math.Clamp(gradi, -Intero, Discesa);
      return Da(Pieno, Salita, Intero + quanto, Discesa - quanto);
   }

   /// <summary>Muove tutta la salita: la parte piena si allunga o si accorcia</summary>
   public IntervalloTinte ConSalita(int gradi)
   {
      int quanto = Math.Clamp(gradi, -(Giro - 1 - Lungo), Intero);
      return Da(Pieno + quanto, Salita, Intero - quanto, Discesa);
   }

   /// <summary>Muove tutta la discesa: la parte piena si allunga o si accorcia</summary>
   public IntervalloTinte ConDiscesa(int gradi) => Da(Pieno, Salita, Math.Clamp(Intero + gradi, 0, Giro - 1 - Salita - Discesa), Discesa);

   #endregion

   #region I contagocce

   /// <summary>Lo stesso intervallo con quella tinta a metà della parte piena</summary>
   public IntervalloTinte ConCentro(int tinta) => Da(tinta - (Intero / 2), Salita, Intero, Discesa);

   /// <summary>La parte piena si allunga fino a quella tinta, dal capo più vicino; salita e discesa restano lunghe uguali, finché ci stanno</summary>
   public IntervalloTinte Con(int tinta)
   {
      if (Gradi(tinta - Pieno) <= Intero)
      {
         return this;
      }

      int dopo = Gradi(tinta - FinePieno), prima = Gradi(Pieno - tinta);
      return dopo <= prima ? ConPosto(Pieno, Intero + dopo) : ConPosto(tinta, Intero + prima);
   }

   /// <summary>Quella tinta e quelle dalla sua parte escono dall'intervallo, che continua a sfumare finché ci sta; se era già fuori non cambia niente</summary>
   public IntervalloTinte Senza(int tinta)
   {
      int posto = Gradi(tinta - Inizio), lungo = Lungo;
      if (posto > lungo)
      {
         return this;
      }

      //Resta la parte più lunga: di qua o di là dalla tinta tolta
      int primo = 0, pieno = Salita, finePieno = Salita + Intero, ultimo = lungo;
      if (posto * 2 >= lungo)
      {
         ultimo = Math.Max(0, posto - 1);
         finePieno = Math.Max(pieno, ultimo - Discesa);
      }
      else
      {
         primo = posto + 1;
         pieno = Math.Min(finePieno, primo + Salita);
      }

      return new IntervalloTinte(Inizio + primo, Inizio + Math.Clamp(pieno, primo, ultimo), Inizio + Math.Clamp(finePieno, primo, ultimo), Inizio + ultimo).NelGiro();
   }

   /// <summary>Le tinte che erano fuori: dove l'effetto scendeva sale, e viceversa</summary>
   public IntervalloTinte Inversi() => new(FinePieno, Fine, Inizio, Pieno);

   private IntervalloTinte ConPosto(int pieno, int intero)
   {
      //Insieme non superano il giro: se la parte piena è troppo lunga si accorciano salita e discesa
      int resto = Math.Max(0, Giro - 1 - intero), salita = Math.Min(Salita, resto), discesa = Math.Min(Discesa, resto);
      if (salita + discesa > resto)
      {
         salita = resto * Salita / Math.Max(1, Salita + Discesa);
         discesa = resto - salita;
      }

      return Da(pieno, salita, Math.Min(intero, Giro - 1), discesa);
   }

   #endregion
}
