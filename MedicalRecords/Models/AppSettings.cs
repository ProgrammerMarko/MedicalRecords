namespace MedicalRecords.Models;

/// <summary>
/// Korisnicke postavke aplikacije koje se spremaju u JSON datoteku (System.Text.Json).
/// </summary>
public class AppSettings
{
    /// <summary>Ime vlasnika kartice (prikazuje se i u izvozu).</summary>
    public string Pacijent { get; set; } = "Korisnik";

    /// <summary>Razmak izmedu provjera podsjetnika na lijekove, u sekundama.</summary>
    public int IntervalPodsjetnikaSekunde { get; set; } = 30;

    /// <summary>Treba li izvoz kartice biti sifriran AES-om.</summary>
    public bool SifrirajIzvoz { get; set; } = true;

    /// <summary>Zadnja koristena putanja izvoza.</summary>
    public string ZadnjaPutanjaIzvoza { get; set; } = string.Empty;
}
