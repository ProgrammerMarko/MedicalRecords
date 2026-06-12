using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Xml.Linq;
using MedicalRecords.Models;

namespace MedicalRecords.Services;

/// <summary>
/// Generira pojednostavljeni HL7-kompatibilni XML (u stilu CDA dokumenta) s podacima o
/// pacijentu i opservacijama (laboratorijski nalazi i krvni tlak) za dijeljenje s lijecnikom.
/// </summary>
public class Hl7ExportService
{
    private static readonly XNamespace Hl7 = "urn:hl7-org:v3";

    public string Generiraj(MedicalCard kartica)
    {
        var opservacije = new XElement(Hl7 + "observations");

        foreach (NalazIzvoz n in kartica.Nalazi)
        {
            opservacije.Add(new XElement(Hl7 + "observation",
                new XAttribute("classCode", "OBS"),
                new XElement(Hl7 + "code", new XAttribute("displayName", n.NazivPretrage)),
                new XElement(Hl7 + "effectiveTime", new XAttribute("value", n.Datum.ToString("yyyyMMdd"))),
                new XElement(Hl7 + "value",
                    new XAttribute("unit", n.Jedinica),
                    new XAttribute("value", n.Vrijednost.ToString("F2", CultureInfo.InvariantCulture))),
                new XElement(Hl7 + "referenceRange",
                    new XAttribute("low", n.ReferentniMin.ToString("F2", CultureInfo.InvariantCulture)),
                    new XAttribute("high", n.ReferentniMax.ToString("F2", CultureInfo.InvariantCulture)))));
        }

        foreach (VitalniIzvoz v in kartica.VitalniZnakovi)
        {
            opservacije.Add(new XElement(Hl7 + "observation",
                new XAttribute("classCode", "OBS"),
                new XElement(Hl7 + "code", new XAttribute("displayName", "Krvni tlak")),
                new XElement(Hl7 + "effectiveTime", new XAttribute("value", v.Datum.ToString("yyyyMMdd"))),
                new XElement(Hl7 + "value",
                    new XAttribute("unit", "mmHg"),
                    new XAttribute("value", $"{v.Sistolicki}/{v.Dijastolicki}"))));
        }

        var dokument = new XDocument(
            new XDeclaration("1.0", "UTF-8", null),
            new XElement(Hl7 + "ClinicalDocument",
                new XElement(Hl7 + "typeId", new XAttribute("extension", "POCD_HD000040")),
                new XElement(Hl7 + "title", "Medicinska kartica"),
                new XElement(Hl7 + "effectiveTime", new XAttribute("value", kartica.DatumIzvoza.ToString("yyyyMMddHHmm"))),
                new XElement(Hl7 + "recordTarget",
                    new XElement(Hl7 + "patientRole",
                        new XElement(Hl7 + "patient",
                            new XElement(Hl7 + "name", kartica.Pacijent)))),
                new XElement(Hl7 + "component", opservacije)));

        return dokument.Declaration + Environment.NewLine + dokument.ToString();
    }

    public async Task SpremiAsync(MedicalCard kartica, string putanja)
    {
        await File.WriteAllTextAsync(putanja, Generiraj(kartica));
    }
}
