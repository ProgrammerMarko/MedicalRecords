using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MedicalRecords.Models;
using MedicalRecords.ViewModels;

namespace MedicalRecords.Views;

/// <summary>
/// Prozor s grafovima trendova vitalnih znakova, unosom novih mjerenja, napretkom terapija
/// i analizom trendova. Podatke dobiva od glavnog view modela. Ovdje je i upravljanje
/// lijekovima (dodavanje, uredivanje, brisanje) kroz dijalog <see cref="LijekWindow"/>.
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

    private VitalSignsViewModel? Model => DataContext as VitalSignsViewModel;

    private async void DodajLijek_Click(object? sender, RoutedEventArgs e)
    {
        if (Model is null)
        {
            return;
        }

        var dijalog = new LijekWindow();
        Medication? rezultat = await dijalog.ShowDialog<Medication?>(this);
        if (rezultat != null)
        {
            await Model.DodajLijekAsync(rezultat);
        }
    }

    private async void UrediLijek_Click(object? sender, RoutedEventArgs e)
    {
        if (Model?.OdabranaTerapija is null)
        {
            return;
        }

        var dijalog = new LijekWindow(Model.OdabranaTerapija.Lijek);
        Medication? rezultat = await dijalog.ShowDialog<Medication?>(this);
        if (rezultat != null)
        {
            await Model.AzurirajLijekAsync(rezultat);
        }
    }

    private async void ObrisiLijek_Click(object? sender, RoutedEventArgs e)
    {
        if (Model?.OdabranaTerapija is null)
        {
            return;
        }

        await Model.ObrisiLijekAsync(Model.OdabranaTerapija.Lijek);
    }

    private async void Popijeno_Click(object? sender, RoutedEventArgs e)
    {
        if (Model?.OdabranaTerapija is null)
        {
            return;
        }

        await Model.OznaciPopijenoAsync(Model.OdabranaTerapija.Lijek);
    }
}
