using System;
using System.Text;

namespace MedicalRecords.Models;

/// <summary>
/// Posjet lijecniku s vrstom pregleda, dijagnozom i popisom simptoma.
/// Nasljeduje <see cref="MedicalRecord"/> i nadjacava njegove metode.
/// </summary>
public class DoctorVisit : MedicalRecord
{
    /// <summary>Vrsta pregleda (opci, hitni, kontrolni...).</summary>
    public VrstaPregleda Vrsta { get; set; } = VrstaPregleda.Opci;

    /// <summary>Ime lijecnika ili naziv zdravstvene ustanove.</summary>
    public string Lijecnik { get; set; } = string.Empty;

    /// <summary>Postavljena dijagnoza.</summary>
    public string Dijagnoza { get; set; } = string.Empty;

    /// <summary>Niz prijavljenih simptoma (primjer koristenja polja).</summary>
    public string[] Simptomi { get; set; } = Array.Empty<string>();

    /// <inheritdoc/>
    public override string GetSummary()
    {
        // Petlja kroz niz simptoma radi sastavljanja citljivog popisa odvojenog zarezima.
        var sb = new StringBuilder();
        for (int i = 0; i < Simptomi.Length; i++)
        {
            sb.Append(Simptomi[i]);
            if (i < Simptomi.Length - 1)
            {
                sb.Append(", ");
            }
        }

        string simptomiTekst = sb.Length > 0 ? sb.ToString() : "bez navedenih simptoma";
        return $"{Vrsta} pregled kod {Lijecnik}: {Dijagnoza} [{simptomiTekst}]";
    }

    /// <inheritdoc/>
    public override string GenerateHealthReport()
    {
        // Pozivamo baznu implementaciju pa nadogradimo vlastitim pojedinostima.
        string osnovno = base.GenerateHealthReport();
        return $"{osnovno}{Environment.NewLine}Lijecnik: {Lijecnik}{Environment.NewLine}Dijagnoza: {Dijagnoza}";
    }
}
