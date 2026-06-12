using System.Globalization;

namespace MedicalRecords.Models;

/// <summary>
/// Laboratorijski nalaz (npr. kolesterol, glukoza, krvna slika) s izmjerenom
/// vrijednoscu i referentnim rasponom. Nasljeduje <see cref="MedicalRecord"/>.
/// </summary>
public class LabResult : MedicalRecord
{
    // Enkapsulirana izmjerena vrijednost: ne dopustamo fizikalno nemogucu negativnu vrijednost.
    private double _vrijednost;

    /// <summary>Naziv pretrage, npr. "Kolesterol" ili "Glukoza".</summary>
    public string NazivPretrage { get; set; } = string.Empty;

    /// <summary>Mjerna jedinica, npr. "mmol/L".</summary>
    public string Jedinica { get; set; } = string.Empty;

    /// <summary>Izmjerena vrijednost nalaza.</summary>
    public double Vrijednost
    {
        get => _vrijednost;
        set => _vrijednost = value < 0 ? 0 : value;
    }

    /// <summary>Donja granica referentnog raspona.</summary>
    public double ReferentniMin { get; set; }

    /// <summary>Gornja granica referentnog raspona.</summary>
    public double ReferentniMax { get; set; }

    /// <summary>Je li izmjerena vrijednost unutar referentnog raspona.</summary>
    public bool UnutarReferentnih => Vrijednost >= ReferentniMin && Vrijednost <= ReferentniMax;

    /// <summary>
    /// Formatira referentni raspon za uredan tablicni prikaz. Koristi interpolaciju
    /// stringa, fiksni broj decimala i poravnanje desno (PadLeft).
    /// </summary>
    public string FormatReferentniRaspon()
    {
        string min = ReferentniMin.ToString("F2", CultureInfo.InvariantCulture).PadLeft(7);
        string max = ReferentniMax.ToString("F2", CultureInfo.InvariantCulture).PadLeft(7);
        return $"{min} - {max} {Jedinica}";
    }

    /// <inheritdoc/>
    public override string GetSummary()
    {
        string oznaka = UnutarReferentnih ? "uredno" : "odstupa";
        string vrijednost = Vrijednost.ToString("F2", CultureInfo.InvariantCulture);
        return $"{NazivPretrage}: {vrijednost} {Jedinica} ({oznaka})";
    }

    /// <inheritdoc/>
    public override string GenerateHealthReport()
    {
        // Nadjacavamo baznu metodu kako bismo dodali referentni raspon uz osnovni sazetak.
        string osnovno = base.GenerateHealthReport();
        return $"{osnovno}{System.Environment.NewLine}Referentni raspon: {FormatReferentniRaspon()}";
    }
}
