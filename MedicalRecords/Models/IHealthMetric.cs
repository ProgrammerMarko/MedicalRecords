using System;

namespace MedicalRecords.Models;

/// <summary>
/// Ugovor za zdravstveni pokazatelj koji se prati kroz vrijeme, primjerice krvni
/// tlak, tjelesnu tezinu ili kolesterol. Implementaciju s kolekcijama mjerenja daje
/// klasa u kasnijoj fazi.
/// </summary>
public interface IHealthMetric
{
    /// <summary>Biljezi novo mjerenje s pripadajucim datumom.</summary>
    void RecordMeasurement(DateTime datum, double vrijednost);

    /// <summary>Vraca smjer kretanja pokazatelja na temelju zabiljezenih mjerenja.</summary>
    Trend GetTrend();

    /// <summary>Provjerava je li zadana vrijednost unutar zdravog raspona.</summary>
    bool IsWithinRange(double vrijednost);
}
