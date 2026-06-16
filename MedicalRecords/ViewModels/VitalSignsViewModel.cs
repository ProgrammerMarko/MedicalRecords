using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using MedicalRecords.Models;

namespace MedicalRecords.ViewModels;

/// <summary>
/// View model prozora vitalnih znakova. Iz ucitanih podataka gradi grafove trendova
/// (krvni tlak, tezina, kolesterol), prikazuje napredak terapija i omogucuje unos novih
/// mjerenja te pokretanje asinkrone analize trendova.
/// </summary>
public partial class VitalSignsViewModel : ViewModelBase
{
    private readonly MainWindowViewModel _glavni;

    [ObservableProperty] private ISeries[] tlakSerije = Array.Empty<ISeries>();
    [ObservableProperty] private ISeries[] tezinaSerije = Array.Empty<ISeries>();
    [ObservableProperty] private ISeries[] kolesterolSerije = Array.Empty<ISeries>();

    [ObservableProperty] private Axis[] tlakOsi = DatumOs();
    [ObservableProperty] private Axis[] tezinaOsi = DatumOs();
    [ObservableProperty] private Axis[] kolesterolOsi = DatumOs();

    // Vrijednosti za unos novih mjerenja (vezane na NumericUpDown kontrole).
    [ObservableProperty] private decimal sistolicki = 120;
    [ObservableProperty] private decimal dijastolicki = 80;
    [ObservableProperty] private decimal puls = 70;
    [ObservableProperty] private decimal temperatura = 36.6m;
    [ObservableProperty] private decimal tezina = 80m;
    [ObservableProperty] private decimal kolesterol = 5.0m;

    [ObservableProperty] private string analizaTekst = "Pritisnite 'Analiziraj trendove' za izvjesce.";
    [ObservableProperty] private ObservableCollection<TerapijaPrikaz> terapije = new();
    [ObservableProperty] private TerapijaPrikaz? odabranaTerapija;

    // Popis laboratorijskih nalaza za prikaz u ListBox-u (Avalonia ekvivalent ListView-a).
    [ObservableProperty] private ObservableCollection<string> nalaziTekst = new();

    // Bezparametarski konstruktor sluzi dizajneru (preview).
    public VitalSignsViewModel() : this(new MainWindowViewModel())
    {
    }

    public VitalSignsViewModel(MainWindowViewModel glavni)
    {
        _glavni = glavni;
        Osvjezi();
    }

    private static Axis[] DatumOs() => new Axis[]
    {
        new Axis
        {
            Labeler = vrijednost => new DateTime((long)vrijednost).ToString("dd.MM."),
            UnitWidth = TimeSpan.FromDays(1).Ticks
        }
    };

    private void Osvjezi()
    {
        IReadOnlyList<VitalSignRecord> vitalni = _glavni.Vitalni;

        TlakSerije = new ISeries[]
        {
            new LineSeries<DateTimePoint>
            {
                Name = "Sistolicki",
                Values = vitalni.Select(v => new DateTimePoint(v.Datum, v.Sistolicki)).ToArray()
            },
            new LineSeries<DateTimePoint>
            {
                Name = "Dijastolicki",
                Values = vitalni.Select(v => new DateTimePoint(v.Datum, v.Dijastolicki)).ToArray()
            }
        };

        TezinaSerije = new ISeries[]
        {
            new LineSeries<DateTimePoint>
            {
                Name = "Tezina (kg)",
                Values = vitalni.Select(v => new DateTimePoint(v.Datum, v.Tezina)).ToArray()
            }
        };

        KolesterolSerije = new ISeries[]
        {
            new LineSeries<DateTimePoint>
            {
                Name = "Kolesterol",
                Values = vitalni.Select(v => new DateTimePoint(v.Datum, v.Kolesterol)).ToArray()
            }
        };

        TlakOsi = DatumOs();
        TezinaOsi = DatumOs();
        KolesterolOsi = DatumOs();

        // Prikazujemo sve lijekove (i neaktivne) kako bi se mogli urediti, obrisati ili reaktivirati.
        Terapije = new ObservableCollection<TerapijaPrikaz>(
            _glavni.Lijekovi.Select(l => new TerapijaPrikaz(l)));

        NalaziTekst = new ObservableCollection<string>(
            _glavni.Nalazi.Select(n => $"{n.Datum:dd.MM.yyyy.}  -  {n.GetSummary()}"));
    }

    [RelayCommand]
    private async Task AnalizirajAsync()
    {
        AnalizaTekst = "Analiza u tijeku...";
        AnalizaTekst = await _glavni.AnalizirajTrendoveAsync();
    }

    [RelayCommand]
    private async Task SpremiVitalneAsync()
    {
        var zapis = new VitalSignRecord
        {
            Datum = DateTime.Now,
            Sistolicki = (int)Sistolicki,
            Dijastolicki = (int)Dijastolicki,
            Puls = (int)Puls,
            Temperatura = (double)Temperatura,
            Tezina = (double)Tezina,
            Kolesterol = (double)Kolesterol
        };

        await _glavni.DodajVitalneAsync(zapis);
        Osvjezi();
    }

    /// <summary>Sprema novi lijek u terapiju i osvjezava prikaz.</summary>
    public async Task DodajLijekAsync(Medication lijek)
    {
        await _glavni.SpremiNoviLijekAsync(lijek);
        Osvjezi();
    }

    /// <summary>Azurira postojeci lijek i osvjezava prikaz.</summary>
    public async Task AzurirajLijekAsync(Medication lijek)
    {
        await _glavni.AzurirajLijekAsync(lijek);
        Osvjezi();
    }

    /// <summary>Brise lijek iz terapije i osvjezava prikaz.</summary>
    public async Task ObrisiLijekAsync(Medication lijek)
    {
        await _glavni.ObrisiLijekAsync(lijek);
        Osvjezi();
    }

    /// <summary>Biljezi da je doza popijena (brojac +1) i osvjezava prikaz.</summary>
    public async Task OznaciPopijenoAsync(Medication lijek)
    {
        await _glavni.OznaciPopijenoAsync(lijek);
        Osvjezi();
    }
}
