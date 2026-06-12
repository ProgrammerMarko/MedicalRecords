namespace MedicalRecords.Models;

/// <summary>
/// Jedno mjerenje zdravstvenog pokazatelja u odredenom trenutku. Cuva se kao
/// vrijednost u <c>SortedList&lt;DateTime, Measurement&gt;</c> niza mjerenja.
/// </summary>
public class Measurement
{
    /// <summary>Izmjerena brojcana vrijednost.</summary>
    public double Vrijednost { get; set; }

    /// <summary>Oznaka pokazatelja ili jedinica (npr. "kg" ili "mmol/L").</summary>
    public string Oznaka { get; set; } = string.Empty;

    public Measurement()
    {
    }

    public Measurement(double vrijednost, string oznaka = "")
    {
        Vrijednost = vrijednost;
        Oznaka = oznaka;
    }
}
