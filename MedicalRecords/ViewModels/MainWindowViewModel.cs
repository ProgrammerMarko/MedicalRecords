namespace MedicalRecords.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    // Naslov i osnovni podaci aplikacije; ostatak sucelja dolazi u kasnijim fazama.
    public string Naslov => "MedicalRecords - osobna medicinska kartica";

    public string Podnaslov => "Zdravstveni dnevnik: posjeti, lijekovi, nalazi i vitalni znakovi";
}
