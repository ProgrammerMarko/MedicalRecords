using System;
using System.Globalization;

namespace MedicalRecords.Models;

/// <summary>
/// Vrijednosni tip (struct) koji objedinjuje vitalne znakove u jednom trenutku:
/// krvni tlak, puls, tjelesnu temperaturu, tezinu i kolesterol. Kao struct se kopira
/// po vrijednosti, sto je prikladno za male, samostalne skupine podataka.
/// </summary>
public struct VitalSigns
{
    public DateTime Datum { get; set; }
    public int Sistolicki { get; set; }
    public int Dijastolicki { get; set; }
    public int Puls { get; set; }
    public double Temperatura { get; set; }
    public double Tezina { get; set; }
    public double Kolesterol { get; set; }

    /// <summary>Formatira krvni tlak u obliku "120/80 mmHg".</summary>
    public readonly string FormatTlak() => $"{Sistolicki}/{Dijastolicki} mmHg";

    /// <summary>Procjenjuje je li krvni tlak povisen (pojednostavljeni kriterij).</summary>
    public readonly bool PovisenTlak() => Sistolicki >= 140 || Dijastolicki >= 90;

    public readonly override string ToString()
    {
        string tezinaTekst = Tezina.ToString("F1", CultureInfo.InvariantCulture);
        return $"{Datum:dd.MM.yyyy.} tlak {FormatTlak()}, puls {Puls}, tezina {tezinaTekst} kg";
    }
}
