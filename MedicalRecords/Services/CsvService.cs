using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using MedicalRecords.Models;

namespace MedicalRecords.Services;

/// <summary>
/// Uvoz laboratorijskih nalaza iz CSV datoteke i izvoz nalaza u CSV za lijecnika.
/// Ocekivani format ima zaglavlje, a razdjelnik je tocka-zarez:
/// Datum;NazivPretrage;Vrijednost;Jedinica;ReferentniMin;ReferentniMax
/// </summary>
public class CsvService
{
    private const char Razdjelnik = ';';

    public async Task<List<LabResult>> UveziNalazeAsync(string putanja)
    {
        var nalazi = new List<LabResult>();
        string[] linije = await File.ReadAllLinesAsync(putanja);

        // Prvi redak je zaglavlje pa ga preskacemo.
        for (int i = 1; i < linije.Length; i++)
        {
            string linija = linije[i].Trim();
            if (linija.Length == 0)
            {
                continue;
            }

            string[] polja = linija.Split(Razdjelnik);
            if (polja.Length < 6)
            {
                continue;
            }

            nalazi.Add(new LabResult
            {
                Datum = ParsirajDatum(polja[0]),
                NazivPretrage = polja[1].Trim(),
                Vrijednost = ParsirajBroj(polja[2]),
                Jedinica = polja[3].Trim(),
                ReferentniMin = ParsirajBroj(polja[4]),
                ReferentniMax = ParsirajBroj(polja[5])
            });
        }

        return nalazi;
    }

    public async Task IzveziZaLijecnikaAsync(IEnumerable<LabResult> nalazi, string putanja)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Datum;NazivPretrage;Vrijednost;Jedinica;ReferentniMin;ReferentniMax;Status");

        foreach (LabResult n in nalazi)
        {
            string status = n.UnutarReferentnih ? "uredno" : "odstupa";
            sb.Append(n.Datum.ToString("yyyy-MM-dd")).Append(Razdjelnik)
              .Append(n.NazivPretrage).Append(Razdjelnik)
              .Append(n.Vrijednost.ToString("F2", CultureInfo.InvariantCulture)).Append(Razdjelnik)
              .Append(n.Jedinica).Append(Razdjelnik)
              .Append(n.ReferentniMin.ToString("F2", CultureInfo.InvariantCulture)).Append(Razdjelnik)
              .Append(n.ReferentniMax.ToString("F2", CultureInfo.InvariantCulture)).Append(Razdjelnik)
              .Append(status);
            sb.AppendLine();
        }

        await File.WriteAllTextAsync(putanja, sb.ToString(), Encoding.UTF8);
    }

    private static DateTime ParsirajDatum(string tekst)
    {
        if (DateTime.TryParse(tekst.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d))
        {
            return d;
        }
        return DateTime.Today;
    }

    private static double ParsirajBroj(string tekst)
    {
        // Dopustamo i decimalni zarez i tocku radi razlicitih lokalnih formata.
        string ocisceno = tekst.Trim().Replace(',', '.');
        return double.TryParse(ocisceno, NumberStyles.Any, CultureInfo.InvariantCulture, out double v) ? v : 0;
    }
}
