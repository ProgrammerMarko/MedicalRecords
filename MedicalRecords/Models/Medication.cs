using System;

namespace MedicalRecords.Models;

/// <summary>
/// Lijek u terapiji s rasporedom uzimanja. Aktivni lijekovi cuvaju se u redu
/// (Queue) i periodicki provjeravaju radi generiranja podsjetnika.
/// </summary>
public class Medication
{
    public int Id { get; set; }

    /// <summary>Naziv lijeka.</summary>
    public string Naziv { get; set; } = string.Empty;

    /// <summary>Doza, npr. "1 tableta" ili "5 mg".</summary>
    public string Doza { get; set; } = string.Empty;

    /// <summary>Vrijeme tijekom dana kada se lijek uzima.</summary>
    public TimeOnly VrijemeUzimanja { get; set; }

    /// <summary>Datum pocetka terapije.</summary>
    public DateTime PocetakTerapije { get; set; } = DateTime.Today;

    /// <summary>Trajanje terapije u danima.</summary>
    public int TrajanjeDana { get; set; } = 7;

    /// <summary>Je li lijek trenutno u aktivnoj terapiji.</summary>
    public bool Aktivan { get; set; } = true;

    /// <summary>Koliko je puta doza zabiljezena kao popijena (kumulativno).</summary>
    public int BrojUzimanja { get; set; }

    /// <summary>Vrijeme zadnjeg zabiljezenog uzimanja (null ako jos nije).</summary>
    public DateTime? ZadnjeUzimanje { get; set; }

    /// <summary>
    /// Postotak proteklog dijela terapije (0 do 100), za prikaz na traci napretka.
    /// </summary>
    public double PostotakTerapije()
    {
        if (TrajanjeDana <= 0)
        {
            return 100;
        }

        double protekloDana = (DateTime.Today - PocetakTerapije.Date).TotalDays;
        double postotak = protekloDana / TrajanjeDana * 100.0;

        if (postotak < 0) return 0;
        if (postotak > 100) return 100;
        return postotak;
    }
}
