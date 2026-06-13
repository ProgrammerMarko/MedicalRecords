using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MedicalRecords.Models;

namespace MedicalRecords.Views;

/// <summary>
/// Dijalog za unos novog ili uredivanje postojeceg posjeta lijecniku. Vraca popunjeni
/// <see cref="DoctorVisit"/> kroz Close(...) ili null ako je korisnik odustao.
/// </summary>
public partial class PosjetWindow : Window
{
    private readonly DoctorVisit? _postojeci;

    public PosjetWindow() : this(null)
    {
    }

    public PosjetWindow(DoctorVisit? postojeci)
    {
        InitializeComponent();

        _postojeci = postojeci;
        VrstaCombo.ItemsSource = Enum.GetValues<VrstaPregleda>();

        if (postojeci != null)
        {
            Title = "Detalji / uredivanje posjeta";
            DatumPicker.SelectedDate = new DateTimeOffset(postojeci.Datum);
            VrstaCombo.SelectedItem = postojeci.Vrsta;
            LijecnikBox.Text = postojeci.Lijecnik;
            DijagnozaBox.Text = postojeci.Dijagnoza;
            NapomenaBox.Text = postojeci.Napomena;
            PostaviSimptome(postojeci.Simptomi);
        }
        else
        {
            DatumPicker.SelectedDate = DateTimeOffset.Now;
            VrstaCombo.SelectedItem = VrstaPregleda.Opci;
        }
    }

    private void PostaviSimptome(string[] simptomi)
    {
        // Poznate simptome oznacavamo kvacicom, a ostatak smjestamo u polje za dodatne.
        var skup = new HashSet<string>(simptomi, StringComparer.OrdinalIgnoreCase);
        ChkGlavobolja.IsChecked = skup.Remove("glavobolja");
        ChkVrtoglavica.IsChecked = skup.Remove("vrtoglavica");
        ChkUmor.IsChecked = skup.Remove("umor");
        ChkTemperatura.IsChecked = skup.Remove("temperatura");
        ChkKasalj.IsChecked = skup.Remove("kasalj");
        ChkMucnina.IsChecked = skup.Remove("mucnina");
        DodatniSimptomiBox.Text = string.Join(", ", skup);
    }

    private string[] PrikupiSimptome()
    {
        var lista = new List<string>();
        if (ChkGlavobolja.IsChecked == true) lista.Add("glavobolja");
        if (ChkVrtoglavica.IsChecked == true) lista.Add("vrtoglavica");
        if (ChkUmor.IsChecked == true) lista.Add("umor");
        if (ChkTemperatura.IsChecked == true) lista.Add("temperatura");
        if (ChkKasalj.IsChecked == true) lista.Add("kasalj");
        if (ChkMucnina.IsChecked == true) lista.Add("mucnina");

        if (!string.IsNullOrWhiteSpace(DodatniSimptomiBox.Text))
        {
            lista.AddRange(DodatniSimptomiBox.Text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }

        return lista.ToArray();
    }

    private void Spremi_Click(object? sender, RoutedEventArgs e)
    {
        DoctorVisit posjet = _postojeci ?? new DoctorVisit();
        posjet.Datum = DatumPicker.SelectedDate?.DateTime ?? DateTime.Now;
        posjet.Vrsta = VrstaCombo.SelectedItem is VrstaPregleda v ? v : VrstaPregleda.Opci;
        posjet.Lijecnik = LijecnikBox.Text?.Trim() ?? string.Empty;
        posjet.Dijagnoza = DijagnozaBox.Text?.Trim() ?? string.Empty;
        posjet.Napomena = NapomenaBox.Text?.Trim() ?? string.Empty;
        posjet.Simptomi = PrikupiSimptome();

        Close(posjet);
    }

    private void Odustani_Click(object? sender, RoutedEventArgs e) => Close(null);
}
