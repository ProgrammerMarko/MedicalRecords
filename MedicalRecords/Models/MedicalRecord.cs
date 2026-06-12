using System;

namespace MedicalRecords.Models;

/// <summary>
/// Apstraktna bazna klasa za sve medicinske zapise (posjeti lijecniku, laboratorijski
/// nalazi i slicno). Definira zajednicke podatke i ponasanje, a izvedene klase moraju
/// nadjacati <see cref="GetSummary"/> i mogu nadjacati <see cref="GenerateHealthReport"/>.
/// </summary>
public abstract class MedicalRecord
{
    // Enkapsulacija: pozadinsko polje nije dostupno izvana, vrijednost se postavlja
    // iskljucivo kroz svojstvo koje cisti unos.
    private string _napomena = string.Empty;

    /// <summary>Primarni kljuc zapisa u bazi podataka.</summary>
    public int Id { get; set; }

    /// <summary>Datum i vrijeme na koji se zapis odnosi.</summary>
    public DateTime Datum { get; set; } = DateTime.Now;

    /// <summary>Slobodna napomena uz zapis (visak razmaka se uklanja pri unosu).</summary>
    public string Napomena
    {
        get => _napomena;
        set => _napomena = (value ?? string.Empty).Trim();
    }

    /// <summary>
    /// Vraca kratki jednolinijski sazetak zapisa. Svaka izvedena klasa daje vlastiti
    /// prikaz, sto je primjer polimorfizma kroz apstraktnu metodu.
    /// </summary>
    public abstract string GetSummary();

    /// <summary>
    /// Generira tekstualno zdravstveno izvjesce za zapis. Bazna implementacija daje
    /// opci oblik; izvedene klase ga nadjacuju i dodaju vlastite pojedinosti.
    /// </summary>
    public virtual string GenerateHealthReport()
    {
        return $"Zapis od {Datum:dd.MM.yyyy.}{Environment.NewLine}{GetSummary()}";
    }
}
