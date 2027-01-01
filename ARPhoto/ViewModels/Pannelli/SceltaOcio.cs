namespace ARPhoto.ViewModels.Pannelli;

/// <summary>Una riga del pannello con quello che si è scelto e un menu per cambiarlo</summary>
/// <param name="chiave">La chiave del suo nome; con ".suggerimento" in fondo, quella del suggerimento</param>
/// <param name="testo">Che cosa si è scelto</param>
/// <param name="voci">Il menu, fatto quando si apre</param>
/// <param name="attiva">Si può scegliere</param>
public sealed partial class SceltaOcio(string chiave, Func<string> testo, Func<IReadOnlyList<VoceMenu>> voci, Func<bool> attiva, Func<string?>? suggerimento = null) : ObservableObject
{
   public string Etichetta => Localizzazione.Lingua.Istanza.T(chiave);

   public string Suggerimento => suggerimento?.Invoke() ?? Localizzazione.Lingua.Istanza.T(chiave + ".suggerimento");

   public string Testo => testo();

   public bool Attiva => attiva();

   public IReadOnlyList<VoceMenu> Voci => voci();

   public void Aggiorna() => OnPropertyChanged(string.Empty);
}
