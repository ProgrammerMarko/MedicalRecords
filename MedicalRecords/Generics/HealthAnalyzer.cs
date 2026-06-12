using System;
using System.Collections.Generic;
using MedicalRecords.Models;

namespace MedicalRecords.Generics;

/// <summary>
/// Genericki analizator koji nad proizvoljnom vrstom stavki racuna osnovne statistike
/// (najmanju, najvecu i prosjecnu vrijednost) te smjer trenda. Vrijednost iz svake
/// stavke izvlaci se predanom funkcijom (selektorom), pa se isti analizator moze
/// koristiti za laboratorijske nalaze, mjerenja tezine, kolesterola i drugo.
/// </summary>
/// <typeparam name="T">Vrsta stavke koja se analizira (npr. LabResult ili Measurement).</typeparam>
public class HealthAnalyzer<T>
{
    private readonly List<T> _stavke = new();
    private readonly Func<T, double> _selektor;

    public HealthAnalyzer(Func<T, double> selektor)
    {
        _selektor = selektor ?? throw new ArgumentNullException(nameof(selektor));
    }

    /// <summary>Broj stavki u analizi.</summary>
    public int Broj => _stavke.Count;

    public void Dodaj(T stavka) => _stavke.Add(stavka);

    public void DodajRaspon(IEnumerable<T> stavke)
    {
        foreach (T stavka in stavke)
        {
            _stavke.Add(stavka);
        }
    }

    /// <summary>Prosjecna vrijednost svih stavki.</summary>
    public double Prosjek()
    {
        if (_stavke.Count == 0)
        {
            return 0;
        }

        double zbroj = 0;
        foreach (T stavka in _stavke)
        {
            zbroj += _selektor(stavka);
        }
        return zbroj / _stavke.Count;
    }

    /// <summary>Najmanja vrijednost medu stavkama.</summary>
    public double Najmanja()
    {
        if (_stavke.Count == 0)
        {
            return 0;
        }

        double min = double.MaxValue;
        foreach (T stavka in _stavke)
        {
            double v = _selektor(stavka);
            if (v < min)
            {
                min = v;
            }
        }
        return min;
    }

    /// <summary>Najveca vrijednost medu stavkama.</summary>
    public double Najveca()
    {
        if (_stavke.Count == 0)
        {
            return 0;
        }

        double max = double.MinValue;
        foreach (T stavka in _stavke)
        {
            double v = _selektor(stavka);
            if (v > max)
            {
                max = v;
            }
        }
        return max;
    }

    /// <summary>Smjer trenda na temelju prve i zadnje stavke.</summary>
    public Trend IzracunajTrend()
    {
        if (_stavke.Count < 2)
        {
            return Trend.Stabilan;
        }

        double promjena = _selektor(_stavke[_stavke.Count - 1]) - _selektor(_stavke[0]);
        if (promjena > 0) return Trend.Rastuci;
        if (promjena < 0) return Trend.Padajuci;
        return Trend.Stabilan;
    }

    /// <summary>
    /// Provjerava sve vrijednosti i baca <see cref="AbnormalValueException"/> za prvu
    /// koja izlazi izvan zadanih sigurnih granica.
    /// </summary>
    public void ProvjeriGranice(string pokazatelj, double min, double max)
    {
        foreach (T stavka in _stavke)
        {
            double v = _selektor(stavka);
            if (v < min || v > max)
            {
                throw new AbnormalValueException(pokazatelj, v,
                    $"Vrijednost {v} za pokazatelj {pokazatelj} izlazi izvan sigurnog raspona ({min} - {max}).");
            }
        }
    }
}
