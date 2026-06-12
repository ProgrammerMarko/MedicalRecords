using System;

namespace MedicalRecords.Models;

/// <summary>
/// Vlastita iznimka koja se baca kada izmjerena zdravstvena vrijednost izlazi izvan
/// dopustenih (sigurnih) granica, npr. ekstremno visok krvni tlak.
/// </summary>
public class AbnormalValueException : Exception
{
    /// <summary>Naziv pokazatelja kod kojeg je doslo do odstupanja.</summary>
    public string Pokazatelj { get; }

    /// <summary>Vrijednost koja je izazvala iznimku.</summary>
    public double Vrijednost { get; }

    public AbnormalValueException(string pokazatelj, double vrijednost, string poruka)
        : base(poruka)
    {
        Pokazatelj = pokazatelj;
        Vrijednost = vrijednost;
    }
}
