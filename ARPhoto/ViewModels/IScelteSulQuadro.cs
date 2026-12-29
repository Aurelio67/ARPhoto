using Avalonia;
using Avalonia.Input;

namespace ARPhoto.ViewModels;

/// <summary>Le scelte di una finestra che si fanno anche sul quadro: finché è aperta il mouse sul quadro passa da qui (<c>SoloQuadro</c>)</summary>
public interface IScelteSulQuadro
{
   /// <summary>Il puntatore sul quadro; null = quello normale</summary>
   StandardCursorType? Puntatore { get; }

   /// <summary>Premuto il tasto sinistro in un punto del documento, in pixel: vero se da qui si trascina</summary>
   bool PremiQuadro(Point punto);

   /// <summary>Il puntatore si è spostato, con il tasto premuto: dov'è e quanto si è mosso da dove si è cominciato, in pixel del documento</summary>
   void TrascinaQuadro(Point punto, Vector spostamento);

   /// <summary>Rilasciato il tasto, o interrotto il trascinamento</summary>
   void RilasciaQuadro();
}
