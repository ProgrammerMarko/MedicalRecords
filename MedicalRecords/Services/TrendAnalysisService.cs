using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MedicalRecords.Generics;
using MedicalRecords.Models;

namespace MedicalRecords.Services;

/// <summary>
/// Analiza zdravstvenih trendova kroz duze vremensko razdoblje. Racunanje se izvodi na
/// pozadinskom zadatku (Task.Run) kako ne bi blokiralo sucelje, a pristup zajednickim
/// podacima stiti se istim Mutexom kao i kod podsjetnika na lijekove. Za izrazito losije
/// trendove salje medicinsko upozorenje preko delegata.
/// </summary>
public class TrendAnalysisService
{
    private readonly Mutex _mutex;

    /// <summary>Delegat za slanje upozorenja sucelju.</summary>
    public MedicalAlertHandler? Upozorenje;

    public TrendAnalysisService(Mutex mutex)
    {
        _mutex = mutex;
    }

    /// <summary>
    /// Asinkrono analizira nalaze i vitalne znakove te vraca tekstualno izvjesce. Posao se
    /// odvija na pozadinskom zadatku, a UI ostaje slobodan.
    /// </summary>
    public Task<string> AnalizirajAsync(IReadOnlyList<LabResult> nalazi, IReadOnlyList<VitalSignRecord> vitalni)
    {
        return Task.Run(() =>
        {
            _mutex.WaitOne();
            try
            {
                return Analiziraj(nalazi, vitalni);
            }
            finally
            {
                _mutex.ReleaseMutex();
            }
        });
    }

    private string Analiziraj(IReadOnlyList<LabResult> nalazi, IReadOnlyList<VitalSignRecord> vitalni)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Analiza zdravstvenih trendova");
        sb.AppendLine("-----------------------------");

        // Nalaze grupiramo po vrsti pretrage i za svaku genericki racunamo statistiku.
        foreach (IGrouping<string, LabResult> grupa in nalazi.GroupBy(n => n.NazivPretrage))
        {
            var analizator = new HealthAnalyzer<LabResult>(n => n.Vrijednost);
            analizator.DodajRaspon(grupa.OrderBy(n => n.Datum));

            Trend trend = analizator.IzracunajTrend();
            sb.AppendLine($"{grupa.Key}: prosjek {analizator.Prosjek():F2}, min {analizator.Najmanja():F2}, " +
                          $"max {analizator.Najveca():F2}, trend {trend}");

            if (grupa.Key.Equals("Kolesterol", StringComparison.OrdinalIgnoreCase) && trend == Trend.Rastuci)
            {
                Upozorenje?.Invoke("Kolesterol pokazuje rastuci trend, preporuca se kontrola.", AlertRazina.Upozorenje);
            }
        }

        if (vitalni.Count > 0)
        {
            var tezina = new HealthAnalyzer<VitalSignRecord>(v => v.Tezina);
            tezina.DodajRaspon(vitalni.OrderBy(v => v.Datum));
            sb.AppendLine($"Tezina: prosjek {tezina.Prosjek():F1} kg, trend {tezina.IzracunajTrend()}");

            var sistolicki = new HealthAnalyzer<VitalSignRecord>(v => v.Sistolicki);
            sistolicki.DodajRaspon(vitalni.OrderBy(v => v.Datum));
            sb.AppendLine($"Sistolicki tlak: prosjek {sistolicki.Prosjek():F0} mmHg, max {sistolicki.Najveca():F0} mmHg");
        }

        return sb.ToString();
    }
}
