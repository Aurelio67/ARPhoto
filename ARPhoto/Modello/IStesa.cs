namespace ARPhoto.Modello;

/// <summary>Colori stesi su tutto il quadro, che cambiano da un punto all'altro: una sfumatura o un pattern. Coprono un livello o riempiono la sua traccia</summary>
public interface IStesa
{
   /// <summary>Lascia vedere quello che c'è sotto</summary>
   bool ConTrasparenza { get; }

   /// <summary>I colori di un tratto di riga, premoltiplicati</summary>
   /// <param name="x">Il primo punto, contato sul documento</param>
   void Riga(int x, int y, Span<uint> colori);
}
