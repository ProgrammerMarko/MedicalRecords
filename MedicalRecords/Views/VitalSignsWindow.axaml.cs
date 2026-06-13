using Avalonia.Controls;
using MedicalRecords.ViewModels;

namespace MedicalRecords.Views;

/// <summary>
/// Prozor s grafovima trendova vitalnih znakova, unosom novih mjerenja, napretkom terapija
/// i analizom trendova. Podatke dobiva od glavnog view modela.
/// </summary>
public partial class VitalSignsWindow : Window
{
    public VitalSignsWindow()
    {
        InitializeComponent();
    }

    public VitalSignsWindow(MainWindowViewModel glavni)
    {
        InitializeComponent();
        DataContext = new VitalSignsViewModel(glavni);
    }
}
