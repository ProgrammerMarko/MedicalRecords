using System.Collections.ObjectModel;
using MedicalRecords.Models;

namespace MedicalRecords.ViewModels;

/// <summary>
/// Cvor stabla za grupirani prikaz povijesti (npr. Posjeti -> vrsta pregleda -> pojedini
/// zapis). Cvorovi kategorija nemaju vezani zapis, a listovi imaju.
/// </summary>
public class StabloCvor
{
    public string Naslov { get; set; } = string.Empty;

    public ObservableCollection<StabloCvor> Djeca { get; } = new();

    /// <summary>Vezani medicinski zapis (samo za listove stabla).</summary>
    public MedicalRecord? Zapis { get; set; }
}
