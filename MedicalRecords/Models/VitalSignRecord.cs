using System;

namespace MedicalRecords.Models;

/// <summary>
/// Zapis vitalnih znakova u bazi (tablica VitalSigns). Cuva pojedinacne stupce, a metoda
/// <see cref="ToVitalSigns"/> vraca odgovarajuci <see cref="VitalSigns"/> struct za analizu
/// i crtanje grafova. Entitet (referentni tip) potreban je jer EF Core ne mapira strukture.
/// </summary>
public class VitalSignRecord
{
    public int Id { get; set; }
    public DateTime Datum { get; set; } = DateTime.Now;
    public int Sistolicki { get; set; }
    public int Dijastolicki { get; set; }
    public int Puls { get; set; }
    public double Temperatura { get; set; }
    public double Tezina { get; set; }
    public double Kolesterol { get; set; }

    /// <summary>Pretvara zapis iz baze u vrijednosni tip <see cref="VitalSigns"/>.</summary>
    public VitalSigns ToVitalSigns() => new VitalSigns
    {
        Datum = Datum,
        Sistolicki = Sistolicki,
        Dijastolicki = Dijastolicki,
        Puls = Puls,
        Temperatura = Temperatura,
        Tezina = Tezina,
        Kolesterol = Kolesterol
    };
}
