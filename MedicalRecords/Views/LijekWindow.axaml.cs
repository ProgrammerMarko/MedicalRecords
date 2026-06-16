using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MedicalRecords.Models;

namespace MedicalRecords.Views;

/// <summary>
/// Dijalog za unos novog ili uredivanje postojeceg lijeka u terapiji. Vraca popunjeni
/// <see cref="Medication"/> kroz Close(...) ili null ako je korisnik odustao.
/// </summary>
public partial class LijekWindow : Window
{
    private readonly Medication? _postojeci;

    public LijekWindow() : this(null)
    {
    }

    public LijekWindow(Medication? postojeci)
    {
        InitializeComponent();

        _postojeci = postojeci;

        if (postojeci != null)
        {
            Title = "Uredivanje lijeka";
            NazivBox.Text = postojeci.Naziv;
            DozaBox.Text = postojeci.Doza;
            VrijemePicker.SelectedTime = postojeci.VrijemeUzimanja.ToTimeSpan();
            PocetakPicker.SelectedDate = new DateTimeOffset(postojeci.PocetakTerapije);
            TrajanjeBox.Value = postojeci.TrajanjeDana;
            AktivanChk.IsChecked = postojeci.Aktivan;
        }
        else
        {
            VrijemePicker.SelectedTime = new TimeSpan(8, 0, 0);
            PocetakPicker.SelectedDate = DateTimeOffset.Now;
        }
    }

    private void Spremi_Click(object? sender, RoutedEventArgs e)
    {
        Medication lijek = _postojeci ?? new Medication();
        lijek.Naziv = NazivBox.Text?.Trim() ?? string.Empty;
        lijek.Doza = DozaBox.Text?.Trim() ?? string.Empty;
        lijek.VrijemeUzimanja = VrijemePicker.SelectedTime is TimeSpan t
            ? TimeOnly.FromTimeSpan(t)
            : new TimeOnly(8, 0);
        lijek.PocetakTerapije = PocetakPicker.SelectedDate?.DateTime ?? DateTime.Today;
        lijek.TrajanjeDana = (int)(TrajanjeBox.Value ?? 7);
        lijek.Aktivan = AktivanChk.IsChecked == true;

        Close(lijek);
    }

    private void Odustani_Click(object? sender, RoutedEventArgs e) => Close(null);
}
