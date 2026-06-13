using System;
using MedicalRecords.Models;

namespace MedicalRecords.ViewModels;

/// <summary>
/// Redak za prikaz jednog medicinskog zapisa u tablici povijesti. Omata domenski zapis i
/// nudi gotove tekstualne vrijednosti za stupce tablice.
/// </summary>
public class ZapisPrikaz
{
    public MedicalRecord Zapis { get; }

    public ZapisPrikaz(MedicalRecord zapis)
    {
        Zapis = zapis;
    }

    public DateTime Datum => Zapis.Datum;

    public string DatumTekst => Zapis.Datum.ToString("dd.MM.yyyy.");

    public string Vrsta => Zapis switch
    {
        DoctorVisit v => $"Posjet - {v.Vrsta}",
        LabResult => "Nalaz",
        _ => "Zapis"
    };

    public string Sazetak => Zapis.GetSummary();
}
