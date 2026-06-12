using System;
using System.Collections.Generic;
using MedicalRecords.Models;

namespace MedicalRecords.Services;

/// <summary>
/// Radni (in-memory) dnevnik koji objedinjuje medicinske podatke ucitane iz baze i nudi
/// ih kroz prikladne kolekcije: cjelovitu povijest (List), nalaze grupirane po vrsti
/// (Dictionary) i red aktivnih lijekova (Queue). Takoder javlja podsjetnike na uzimanje
/// lijekova kroz dogadaj <see cref="OnMedicationReminder"/>.
/// </summary>
public class MedicalJournal
{
    // Cjelovita kronoloska povijest svih zapisa (posjeti + nalazi).
    private readonly List<MedicalRecord> _povijest = new();

    // Laboratorijski nalazi grupirani po nazivu pretrage radi brzog pregleda trenda.
    private readonly Dictionary<string, List<LabResult>> _nalaziPoVrsti = new();

    // Red (FIFO) aktivnih lijekova koje treba ciklicki provjeravati.
    private readonly Queue<Medication> _aktivniLijekovi = new();

    // Pamti zadnji okinuti podsjetnik po lijeku da se isti ne ponavlja unutar iste minute.
    private readonly Dictionary<string, DateTime> _zadnjiPodsjetnik = new();

    /// <summary>Dogadaj koji se okida kada je vrijeme za uzimanje lijeka.</summary>
    public event EventHandler<MedicationReminderEventArgs>? OnMedicationReminder;

    public IReadOnlyList<MedicalRecord> Povijest => _povijest;

    public IReadOnlyDictionary<string, List<LabResult>> NalaziPoVrsti => _nalaziPoVrsti;

    public int BrojAktivnihLijekova => _aktivniLijekovi.Count;

    /// <summary>Dodaje zapis u povijest i, ako je laboratorijski nalaz, u grupu po vrsti.</summary>
    public void DodajZapis(MedicalRecord zapis)
    {
        _povijest.Add(zapis);

        if (zapis is LabResult nalaz)
        {
            if (!_nalaziPoVrsti.TryGetValue(nalaz.NazivPretrage, out List<LabResult>? lista))
            {
                lista = new List<LabResult>();
                _nalaziPoVrsti[nalaz.NazivPretrage] = lista;
            }
            lista.Add(nalaz);
        }
    }

    /// <summary>Puni dnevnik iz ucitanih podataka (npr. iz baze).</summary>
    public void Ucitaj(IEnumerable<MedicalRecord> zapisi, IEnumerable<Medication> lijekovi)
    {
        _povijest.Clear();
        _nalaziPoVrsti.Clear();
        _aktivniLijekovi.Clear();
        _zadnjiPodsjetnik.Clear();

        foreach (MedicalRecord zapis in zapisi)
        {
            DodajZapis(zapis);
        }

        foreach (Medication lijek in lijekovi)
        {
            if (lijek.Aktivan)
            {
                _aktivniLijekovi.Enqueue(lijek);
            }
        }
    }

    /// <summary>
    /// Provjerava red lijekova i okida podsjetnik za svaki lijek cije je vrijeme uzimanja
    /// nastupilo. Metodu periodicki poziva pozadinska dretva (u kasnijoj fazi).
    /// </summary>
    public void ProvjeriPodsjetnike(DateTime sada)
    {
        // Prolazimo kroz trenutni sadrzaj reda; svaki lijek izvadimo, provjerimo i vratimo
        // na kraj reda kako bi se ciklicki provjeravao u svakom prolazu.
        int brojZaProvjeru = _aktivniLijekovi.Count;
        for (int i = 0; i < brojZaProvjeru; i++)
        {
            Medication lijek = _aktivniLijekovi.Dequeue();

            if (JeVrijemeZaLijek(lijek, sada) && !VecPodsjeceno(lijek, sada))
            {
                _zadnjiPodsjetnik[KljucLijeka(lijek)] = sada;
                OnMedicationReminder?.Invoke(this, new MedicationReminderEventArgs(lijek, sada));
            }

            _aktivniLijekovi.Enqueue(lijek);
        }
    }

    private static bool JeVrijemeZaLijek(Medication lijek, DateTime sada)
    {
        var trenutno = TimeOnly.FromDateTime(sada);
        return trenutno.Hour == lijek.VrijemeUzimanja.Hour
            && trenutno.Minute == lijek.VrijemeUzimanja.Minute;
    }

    private static string KljucLijeka(Medication lijek) => $"{lijek.Naziv}@{lijek.VrijemeUzimanja}";

    private bool VecPodsjeceno(Medication lijek, DateTime sada)
    {
        if (_zadnjiPodsjetnik.TryGetValue(KljucLijeka(lijek), out DateTime zadnji))
        {
            // Smatramo ponavljanjem ako je vec poslan podsjetnik u istoj minuti.
            return zadnji.Date == sada.Date && zadnji.Hour == sada.Hour && zadnji.Minute == sada.Minute;
        }
        return false;
    }
}
