namespace ARPhoto.Enums;

/// <summary>I canali che un livello cambia: negli altri si vede quello che c'è sotto</summary>
[Flags]
public enum CanaliFusione
{
   Nessuno = 0,
   Rosso = 1,
   Verde = 2,
   Blu = 4,
   Tutti = Rosso | Verde | Blu
}
