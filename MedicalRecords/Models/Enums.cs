namespace MedicalRecords.Models;

/// <summary>
/// Vrsta lijecnickog pregleda. Koristi se za filtriranje povijesti i grupiranje
/// zapisa u stablu po vrstama pregleda.
/// </summary>
public enum VrstaPregleda
{
    Opci,
    Specijalisticki,
    Hitni,
    Kontrolni,
    Preventivni
}

/// <summary>
/// Smjer kretanja zdravstvenog pokazatelja (npr. tlaka ili kolesterola) kroz vrijeme.
/// </summary>
public enum Trend
{
    Stabilan,
    Rastuci,
    Padajuci
}
