using MedicalRecords.Models;

namespace MedicalRecords.ViewModels;

/// <summary>Prikaz napretka jedne terapije (lijeka) za traku napretka.</summary>
public class TerapijaPrikaz
{
    public string Naziv { get; }
    public double Postotak { get; }
    public string PostotakTekst { get; }

    public TerapijaPrikaz(Medication lijek)
    {
        Naziv = lijek.Naziv;
        Postotak = lijek.PostotakTerapije();
        PostotakTekst = $"{Postotak:F0}% ({lijek.Doza})";
    }
}
