using System;
using MedicalRecords.Models;

namespace MedicalRecords.ViewModels;

/// <summary>Prikaz napretka jedne terapije (lijeka) za traku napretka i uredivanje.</summary>
public class TerapijaPrikaz
{
    /// <summary>Vezani lijek (potreban za uredivanje i brisanje).</summary>
    public Medication Lijek { get; }

    public string Naziv { get; }
    public double Postotak { get; }
    public string PostotakTekst { get; }
    public string UzimanjaTekst { get; }

    public TerapijaPrikaz(Medication lijek)
    {
        Lijek = lijek;
        Naziv = lijek.Naziv;
        Postotak = lijek.PostotakTerapije();
        PostotakTekst = lijek.Aktivan
            ? $"{Postotak:F0}% terapije ({lijek.Doza}, u {lijek.VrijemeUzimanja:HH\\:mm})"
            : $"neaktivan ({lijek.Doza})";
        UzimanjaTekst = lijek.ZadnjeUzimanje is DateTime z
            ? $"Popijeno: {lijek.BrojUzimanja}x  (zadnje {z:dd.MM. HH\\:mm})"
            : $"Popijeno: {lijek.BrojUzimanja}x";
    }
}
