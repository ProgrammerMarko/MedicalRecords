using System;
using System.Threading;

namespace MedicalRecords.Services;

/// <summary>
/// Pozadinska dretva koja periodicki provjerava raspored uzimanja lijekova i salje
/// podsjetnike. Pristup zajednickim (osjetljivim) podacima stiti se Mutexom, a obavijesti
/// se prosljeduju korisnickom sucelju preko delegata <see cref="MedicalAlertHandler"/>.
/// </summary>
public class MedicationReminderService
{
    private readonly MedicalJournal _dnevnik;
    private readonly Mutex _mutex;
    private readonly int _intervalSekunde;

    private Thread? _dretva;

    // volatile jer zastavicu cita pozadinska dretva, a mijenja je glavna dretva.
    private volatile bool _radi;

    /// <summary>Delegat preko kojeg se salju upozorenja (sucelje ga postavlja).</summary>
    public MedicalAlertHandler? Upozorenje;

    public MedicationReminderService(MedicalJournal dnevnik, Mutex mutex, int intervalSekunde = 30)
    {
        _dnevnik = dnevnik;
        _mutex = mutex;
        _intervalSekunde = intervalSekunde < 1 ? 1 : intervalSekunde;

        // Pretplata na dogadaj dnevnika: kada je vrijeme za lijek, posalji upozorenje.
        _dnevnik.OnMedicationReminder += DnevnikPodsjetnik;
    }

    /// <summary>Pokrece pozadinsku dretvu ako vec ne radi.</summary>
    public void Pokreni()
    {
        if (_radi)
        {
            return;
        }

        _radi = true;
        _dretva = new Thread(Petlja)
        {
            IsBackground = true,
            Name = "PodsjetnikLijekova"
        };
        _dretva.Start();
    }

    /// <summary>Trazi od dretve da se zaustavi nakon tekuceg ciklusa.</summary>
    public void Zaustavi()
    {
        _radi = false;
    }

    private void Petlja()
    {
        while (_radi)
        {
            // Mutex stiti zajednicke podatke dok ih dretva cita i provjerava.
            _mutex.WaitOne();
            try
            {
                _dnevnik.ProvjeriPodsjetnike(DateTime.Now);
            }
            catch (Exception ex)
            {
                // Greska u jednom ciklusu ne smije ugasiti dretvu; javljamo je i nastavljamo.
                Upozorenje?.Invoke($"Greska podsjetnika: {ex.Message}", AlertRazina.Info);
            }
            finally
            {
                _mutex.ReleaseMutex();
            }

            // Spavamo u koracima od jedne sekunde da se zaustavljanje brzo odazove.
            for (int i = 0; i < _intervalSekunde && _radi; i++)
            {
                Thread.Sleep(1000);
            }
        }
    }

    private void DnevnikPodsjetnik(object? posiljatelj, Models.MedicationReminderEventArgs e)
    {
        string vrijeme = e.Lijek.VrijemeUzimanja.ToString("HH:mm");
        string poruka = $"Vrijeme je za lijek: {e.Lijek.Naziv} ({e.Lijek.Doza}) u {vrijeme}.";
        Upozorenje?.Invoke(poruka, AlertRazina.Upozorenje);
    }
}
