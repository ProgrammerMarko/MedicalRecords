using System;
using System.Collections.Generic;
using System.Linq;

namespace MedicalRecords.Models;

/// <summary>
/// Niz mjerenja jednog zdravstvenog pokazatelja kroz vrijeme (npr. tjelesne tezine ili
/// kolesterola). Mjerenja se cuvaju u <see cref="SortedList{TKey, TValue}"/> kako bi
/// uvijek bila poredana po datumu, sto je pogodno za crtanje grafova trenda.
/// Implementira <see cref="IHealthMetric"/>.
/// </summary>
public class HealthMetricSeries : IHealthMetric
{
    private readonly SortedList<DateTime, Measurement> _mjerenja = new();

    /// <summary>Naziv pokazatelja (npr. "Tezina").</summary>
    public string Naziv { get; }

    /// <summary>Donja granica zdravog raspona.</summary>
    public double ZdravMin { get; }

    /// <summary>Gornja granica zdravog raspona.</summary>
    public double ZdravMax { get; }

    public HealthMetricSeries(string naziv, double zdravMin, double zdravMax)
    {
        Naziv = naziv;
        ZdravMin = zdravMin;
        ZdravMax = zdravMax;
    }

    /// <summary>Datumi svih mjerenja, poredani uzlazno.</summary>
    public IReadOnlyList<DateTime> Datumi => _mjerenja.Keys.ToList();

    /// <summary>Vrijednosti svih mjerenja, poredane po datumu.</summary>
    public IReadOnlyList<double> Vrijednosti => _mjerenja.Values.Select(m => m.Vrijednost).ToList();

    /// <inheritdoc/>
    public void RecordMeasurement(DateTime datum, double vrijednost)
    {
        // Ako mjerenje za isti trenutak vec postoji, azuriramo ga; inace dodajemo novo.
        _mjerenja[datum] = new Measurement(vrijednost, Naziv);
    }

    /// <inheritdoc/>
    public bool IsWithinRange(double vrijednost) => vrijednost >= ZdravMin && vrijednost <= ZdravMax;

    /// <inheritdoc/>
    public Trend GetTrend()
    {
        if (_mjerenja.Count < 2)
        {
            return Trend.Stabilan;
        }

        // Petlja kroz uzastopna mjerenja i zbrajanje ukupnog smjera promjene.
        double ukupnaPromjena = 0;
        IList<Measurement> vrijednosti = _mjerenja.Values;
        for (int i = 1; i < vrijednosti.Count; i++)
        {
            ukupnaPromjena += vrijednosti[i].Vrijednost - vrijednosti[i - 1].Vrijednost;
        }

        const double prag = 0.01;
        if (ukupnaPromjena > prag) return Trend.Rastuci;
        if (ukupnaPromjena < -prag) return Trend.Padajuci;
        return Trend.Stabilan;
    }
}
